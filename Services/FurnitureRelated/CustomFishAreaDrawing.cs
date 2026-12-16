using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using System.Reflection.Emit;

namespace Ts_Core.Services.FurnitureRelated
{
    internal enum FishAreaShadowMode
    {
        Bottom,
        FollowFish,
        RandomFollowFish,
        None
    }

    /// <summary>仮想水槽だけに適用する底生生物・装飾品・影の描画補正です。</summary>
    internal static class CustomFishAreaDrawing
    {
        private static IMonitor monitor = null!;
        private static AccessTools.FieldRef<TankFish, FishTankFurniture> getTank = null!;
        private static bool shadowReady;
        private static bool worldPositionReady;
        private static bool bubbleReady;
        internal static bool BottomFishReady => shadowReady && worldPositionReady && bubbleReady;
        internal static bool DecorationReady { get; private set; }

        internal static void Initialize(Harmony harmony, IMonitor modMonitor)
        {
            monitor = modMonitor;
            try
            {
                getTank = AccessTools.FieldRefAccess<TankFish, FishTankFurniture>("_tank");
                harmony.Patch(AccessTools.Method(typeof(TankFish), nameof(TankFish.Draw)),
                    prefix: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(BeforeFishDraw)),
                    transpiler: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(ReplaceShadowDraw)));
                harmony.Patch(AccessTools.Method(typeof(TankFish), nameof(TankFish.GetWorldPosition)),
                    postfix: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(AfterGetWorldPosition)));
                worldPositionReady = true;
                harmony.Patch(AccessTools.Method(typeof(TankFish), nameof(TankFish.Update)),
                    prefix: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(BeforeFishUpdate)),
                    postfix: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(AfterFishUpdate)));
                bubbleReady = true;
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomFishAreas fish placement hooks unavailable: {ex.Message}", LogLevel.Warn);
            }

            try
            {
                harmony.Patch(AccessTools.Method(typeof(FishTankFurniture), nameof(FishTankFurniture.draw),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
                    transpiler: new HarmonyMethod(typeof(CustomFishAreaDrawing), nameof(ReplaceDecorationDepth)));
            }
            catch (Exception ex)
            {
                DecorationReady = false;
                monitor.Log($"CustomFishAreas decoration depth hook unavailable: {ex.Message}", LogLevel.Warn);
            }
        }

        internal static bool IsBottomFish(TankFish fish) => fish.fishType is
            TankFish.FishType.Ground or TankFish.FishType.Crawl or TankFish.FishType.Hop or TankFish.FishType.Static;

        //----------------------------------------
        // 底生生物・泡
        //----------------------------------------

        /// <summary>バニラの移動座標は変更せず、描画位置だけ個体別に移動します。</summary>
        private static void AfterGetWorldPosition(TankFish __instance, ref Vector2 __result)
        {
            if (getTank(__instance) is VirtualFishAreaTank tank)
                __result.Y -= tank.GetFloorOffset(__instance);
        }

        private struct FishUpdateState
        {
            internal int BubbleStart;
            internal Vector2 PreviousPosition;
            internal bool CheckExclusion;
            internal bool CanUpdate;
        }

        /// <summary>描画前にも確認し、初回描画や配置不能な領域から魚が見えないようにします。</summary>
        private static bool BeforeFishDraw(TankFish __instance)
        {
            return getTank(__instance) is not VirtualFishAreaTank tank || !tank.HasExclusions ||
                tank.EnsureFishAllowed(__instance);
        }

        private static bool BeforeFishUpdate(TankFish __instance, out FishUpdateState __state)
        {
            __state = new FishUpdateState { BubbleStart = -1, CanUpdate = true };
            if (getTank(__instance) is not VirtualFishAreaTank tank)
                return true;
            if (tank.HasExclusions)
            {
                __state.CheckExclusion = true;
                __state.CanUpdate = tank.EnsureFishAllowed(__instance);
                if (!__state.CanUpdate)
                    return false;
                __state.PreviousPosition = __instance.position;
            }
            if (tank.GetFloorOffset(__instance) > 0 || tank.HasExclusions)
                __state.BubbleStart = tank.bubbles.Count;
            return true;
        }

        /// <summary>移動を補正し、この個体が今回生成した泡だけ海底基準位置に合わせます。</summary>
        private static void AfterFishUpdate(TankFish __instance, FishUpdateState __state)
        {
            if (!__state.CanUpdate || getTank(__instance) is not VirtualFishAreaTank tank)
                return;
            bool allowed = !__state.CheckExclusion || tank.ResolveFishMovement(__instance, __state.PreviousPosition);
            if (__state.BubbleStart < 0)
                return;
            float offset = tank.GetFloorOffset(__instance);
            for (int i = tank.bubbles.Count - 1; i >= __state.BubbleStart; i--)
            {
                if (!allowed)
                {
                    tank.bubbles.RemoveAt(i);
                    continue;
                }
                var bubble = tank.bubbles[i];
                bubble.Y += offset;
                tank.bubbles[i] = bubble;
            }
            if (tank.HasExclusions)
                tank.RemoveExcludedBubbles();
        }

        //----------------------------------------
        // 魚の影
        //----------------------------------------

        /// <summary>shadowTextureを使用する唯一のVector2スケール描画を置き換えます。</summary>
        private static IEnumerable<CodeInstruction> ReplaceShadowDraw(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var shadow = AccessTools.Field(typeof(Game1), nameof(Game1.shadowTexture));
            var draw = AccessTools.Method(typeof(SpriteBatch), nameof(SpriteBatch.Draw),
                new[] { typeof(Texture2D), typeof(Vector2), typeof(Rectangle?), typeof(Color), typeof(float),
                    typeof(Vector2), typeof(Vector2), typeof(SpriteEffects), typeof(float) });
            var replacement = AccessTools.Method(typeof(CustomFishAreaDrawing), nameof(DrawShadow));
            if (shadow == null || draw == null || replacement == null)
            {
                shadowReady = false;
                monitor.Log("CustomFishAreas: shadow draw members were not found; vanilla shadow positions retained.", LogLevel.Warn);
                return codes;
            }
            var matches = new List<int>();
            for (int i = 0; i < codes.Count; i++)
            {
                if (!codes[i].LoadsField(shadow))
                    continue;
                int next = codes.FindIndex(i + 1, c => c.Calls(draw));
                if (next >= 0 && next - i < 65)
                    matches.Add(next);
            }
            var unique = matches.Distinct().ToArray();
            shadowReady = unique.Length == 1 && matches.Count == 3 && replacement != null;
            if (!shadowReady)
            {
                monitor.Log("CustomFishAreas: shadow draw IL did not match; vanilla shadow positions retained.", LogLevel.Warn);
                return codes;
            }
            int index = unique[0];
            var original = codes[index];
            var loadFish = new CodeInstruction(OpCodes.Ldarg_0);
            loadFish.labels.AddRange(original.labels);
            loadFish.blocks.AddRange(original.blocks);
            codes[index] = loadFish;
            codes.Insert(index + 1, new CodeInstruction(OpCodes.Call, replacement));
            return codes;
        }

        private static void DrawShadow(SpriteBatch batch, Texture2D texture, Vector2 position, Rectangle? source,
            Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth, TankFish fish)
        {
            if (getTank(fish) is VirtualFishAreaTank tank)
            {
                if (IsBottomFish(fish))
                    position.Y -= tank.GetFloorOffset(fish);
                else if (tank.ShadowMode == FishAreaShadowMode.None)
                    return;
                else if (tank.ShadowMode == FishAreaShadowMode.RandomFollowFish && tank.ShadowArea is { } shadowArea)
                {
                    float width = (source?.Width ?? texture.Width) * Math.Abs(scale.X);
                    float height = (source?.Height ?? texture.Height) * Math.Abs(scale.Y);
                    float left = origin.X * Math.Abs(scale.X);
                    float top = origin.Y * Math.Abs(scale.Y);
                    if (!TryGetShadowAreaPosition(shadowArea, fish.GetWorldPosition(), tank.GetShadowFraction(fish),
                        left, top, width - left, height - top, out var world))
                        return;
                    position = Game1.GlobalToLocal(world);
                }
                else if (tank.ShadowMode != FishAreaShadowMode.Bottom)
                {
                    var bounds = tank.GetTankBounds();
                    var world = fish.GetWorldPosition();
                    float halfHeight = texture.Height * Math.Abs(scale.Y) / 2f;
                    float maximum = Math.Max(bounds.Top, bounds.Bottom - halfHeight);
                    world.Y = Math.Min(maximum, world.Y + tank.GetShadowDistance(fish));
                    world.Y = Math.Max(Math.Min(maximum, bounds.Top + halfHeight), world.Y);
                    float halfWidth = texture.Width * Math.Abs(scale.X) / 2f;
                    float minX = Math.Min(bounds.Center.X, bounds.Left + halfWidth);
                    float maxX = Math.Max(bounds.Center.X, bounds.Right - halfWidth);
                    world.X = Math.Clamp(world.X, minX, maxX);
                    position = Game1.GlobalToLocal(world);
                }
                if (tank.HasExclusions)
                {
                    Vector2 world = position - Game1.GlobalToLocal(Vector2.Zero);
                    float width = (source?.Width ?? texture.Width) * Math.Abs(scale.X);
                    float height = (source?.Height ?? texture.Height) * Math.Abs(scale.Y);
                    float left = origin.X * Math.Abs(scale.X);
                    float top = origin.Y * Math.Abs(scale.Y);
                    if (tank.IntersectsExcluded(world, left, top, width - left, height - top))
                        return;
                }
            }
            batch.Draw(texture, position, source, color, rotation, origin, scale, effects, depth);
        }

        /// <summary>影の画像全体を指定範囲に収め、魚の下に描画できる座標を取得します。</summary>
        internal static bool TryGetShadowAreaPosition(Rectangle area, Vector2 fishPosition, float fraction,
            float left, float top, float right, float bottom, out Vector2 position)
        {
            position = default;
            float minX = area.Left + left;
            float maxX = area.Right - right;
            float minY = area.Top + top;
            float maxY = area.Bottom - bottom;
            // 画像が領域に収まらない場合や、魚より下に描画できない場合は表示しません。
            if (minX > maxX || minY > maxY || fishPosition.Y >= maxY)
                return false;

            // 個体別の基準Yは固定し、魚が低い位置を泳ぐ場合だけ下方向へ補正します。
            float preferredY = minY + (maxY - minY) * Math.Clamp(fraction, 0f, 1f);
            position = new Vector2(Math.Clamp(fishPosition.X, minX, maxX), Math.Max(preferredY, fishPosition.Y + Math.Min(1f, maxY - fishPosition.Y)));
            return true;
        }

        //----------------------------------------
        // 装飾品の描画深度
        //----------------------------------------

        /// <summary>装飾品の高さだけを正規化し、バニラの水槽描画深度範囲を維持します。</summary>
        private static IEnumerable<CodeInstruction> ReplaceDecorationDepth(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var lerp = AccessTools.Method(typeof(Utility), nameof(Utility.Lerp),
                new[] { typeof(float), typeof(float), typeof(float) });
            var yField = AccessTools.Field(typeof(Vector2), nameof(Vector2.Y));
            var replacement = AccessTools.Method(typeof(CustomFishAreaDrawing), nameof(GetDecorationDepth));
            var matches = lerp == null ? Array.Empty<int>() :
                codes.Select((c, i) => (c, i)).Where(x => x.c.Calls(lerp)).Select(x => x.i).ToArray();
            DecorationReady = yField != null && replacement != null && matches.Length == 3 && matches[1] >= 4 &&
                codes[matches[1] - 4].LoadsField(yField) &&
                codes[matches[1] - 2].opcode == OpCodes.Ldc_R4 &&
                Equals(codes[matches[1] - 2].operand, 20f);
            if (!DecorationReady)
            {
                monitor.Log("CustomFishAreas: decoration depth IL did not match; vanilla decoration placement retained.", LogLevel.Warn);
                return codes;
            }
            int index = matches[1];
            var original = codes[index];
            var loadTank = new CodeInstruction(OpCodes.Ldarg_0);
            loadTank.labels.AddRange(original.labels);
            loadTank.blocks.AddRange(original.blocks);
            codes[index] = loadTank;
            codes.Insert(index + 1, new CodeInstruction(OpCodes.Call, replacement));
            return codes;
        }

        private static float GetDecorationDepth(float start, float end, float value, FishTankFurniture furniture)
        {
            if (furniture is VirtualFishAreaTank tank && tank.SpreadFloorDecorations)
                value = Math.Clamp(value * 80f / Math.Max(1f, tank.GetTankBounds().Height), 0f, 1f);
            return Utility.Lerp(start, end, value);
        }
    }
}
