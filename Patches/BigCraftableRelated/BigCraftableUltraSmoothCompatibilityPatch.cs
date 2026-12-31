using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using System.Reflection;
using System.Reflection.Emit;
using Ts_Core.Services.BigCraftableRelated;

namespace Ts_Core.Patches.BigCraftableRelated
{
    /// <summary>
    /// Adds BigCraftable Extension texture culling support
    /// to Ultra Smooth's optimized object renderer.
    /// </summary>
    internal static class BigCraftableUltraSmoothCompatibilityPatch
    {
        private const string TargetTypeName =
            "UltraSmooth.Optimizers.WorldRenderOptimizer";

        private const string TargetMethodName =
            "DrawObjectsOptimized";

        private const string RenderingTypeName =
            "UltraSmooth.Optimizers.RenderingOptimizer";

        private const string RenderingMethodName =
            "ObjectDraw_Prefix";

        private static IMonitor? Monitor;

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// Ultra Smoothの旧Object描画ループと、
        /// 新しいObject単位のカリングに対応します。
        /// </summary>
        public static void Apply(
            Harmony harmony,
            IMonitor monitor)
        {
            Monitor = monitor;

            try
            {
                Type? legacyType =
                    AccessTools.TypeByName(TargetTypeName);

                Type? renderingType =
                    AccessTools.TypeByName(RenderingTypeName);

                if (legacyType == null && renderingType == null)
                {
                    return;
                }

                MethodInfo? legacyMethod =
                    legacyType == null
                        ? null
                        : AccessTools.DeclaredMethod(
                            legacyType,
                            TargetMethodName,
                            new[]
                            {
                                typeof(GameLocation),
                                typeof(SpriteBatch)
                            });

                MethodInfo? renderingMethod =
                    renderingType == null
                        ? null
                        : AccessTools.DeclaredMethod(
                            renderingType,
                            RenderingMethodName,
                            new[]
                            {
                                typeof(StardewValley.Object),
                                typeof(int),
                                typeof(int)
                            });

                //----------------------------------------
                // Legacy: DrawObjectsOptimized
                //----------------------------------------

                if (legacyMethod != null)
                {
                    harmony.Patch(
                        original: legacyMethod,
                        transpiler: new HarmonyMethod(
                            typeof(BigCraftableUltraSmoothCompatibilityPatch),
                            nameof(Transpiler)));
                }

                //----------------------------------------
                // Current: ObjectDraw_Prefix
                //----------------------------------------

                if (renderingMethod != null
                    && renderingMethod.IsStatic
                    && renderingMethod.ReturnType == typeof(bool))
                {
                    harmony.Patch(
                        original: renderingMethod,
                        transpiler: new HarmonyMethod(
                            typeof(BigCraftableUltraSmoothCompatibilityPatch),
                            nameof(ObjectDrawTranspiler)));
                }
                else if (legacyMethod == null)
                {
                    monitor.Log(
                        "Ultra Smooth was detected, but no supported "
                        + "object culling method could be found. "
                        + "BigCraftable Extension texture culling "
                        + "compatibility could not be applied.",
                        LogLevel.Warn);
                }
            }
            catch (Exception ex)
            {
                monitor.Log(
                    "Failed to apply BigCraftable Extension "
                    + "texture culling compatibility for Ultra Smooth.\n"
                    + ex,
                    LogLevel.Warn);
            }
        }

        //----------------------------------------
        // Object Draw Transpiler (Ultra Smooth 2.9.22)
        //----------------------------------------

        /// <summary>
        /// ObjectDraw_Prefixの左側カリング判定だけを差し替えます。
        /// 他方向の判定、設定、カリング件数はUltra Smoothに任せます。
        /// </summary>
        private static IEnumerable<CodeInstruction> ObjectDrawTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes =
                new(instructions);

            MethodInfo getX =
                AccessTools.PropertyGetter(
                    typeof(xTile.Dimensions.Rectangle),
                    nameof(xTile.Dimensions.Rectangle.X));

            MethodInfo helper =
                AccessTools.Method(
                    typeof(BigCraftableUltraSmoothCompatibilityPatch),
                    nameof(IsOutsideLeft));

            List<int> matches =
                new();

            //----------------------------------------
            // worldX < viewport.X - 256f
            //----------------------------------------

            for (int i = 0; i + 4 < codes.Count; i++)
            {
                if (!codes[i].Calls(getX)
                    || codes[i + 1].opcode != OpCodes.Conv_R4
                    || codes[i + 2].opcode != OpCodes.Ldc_R4
                    || codes[i + 2].operand is not float margin
                    || margin != 256f
                    || codes[i + 3].opcode != OpCodes.Sub
                    || (codes[i + 4].opcode != OpCodes.Blt
                        && codes[i + 4].opcode != OpCodes.Blt_S))
                {
                    continue;
                }

                matches.Add(i + 3);
            }

            // 将来ILが変わった場合に、別の判定を誤って変更しない。
            if (matches.Count != 1
                || codes[matches[0] + 1].labels.Count != 0
                || codes[matches[0]].blocks.Count != 0
                || codes[matches[0] + 1].blocks.Count != 0)
            {
                Monitor?.Log(
                    "Could not patch Ultra Smooth's ObjectDraw_Prefix "
                    + "for BigCraftable Extension texture culling. "
                    + "Extended BigCraftables may be culled too early "
                    + "near the edge of the screen.",
                    LogLevel.Warn);

                return codes;
            }

            int index =
                matches[0];

            // stack: worldX, viewportX, vanillaMargin
            // Objectを追加して、拡張Textureを考慮した判定に変更。
            codes[index].opcode =
                OpCodes.Ldarg_0;
            codes[index].operand =
                null;

            codes[index + 1].opcode =
                OpCodes.Brtrue;

            codes.Insert(
                index + 1,
                new CodeInstruction(
                    OpCodes.Call,
                    helper));

            Monitor?.Log(
                "Applied BigCraftable Extension texture culling "
                + "compatibility for Ultra Smooth (ObjectDraw_Prefix).",
                LogLevel.Trace);

            return codes;
        }

        //----------------------------------------
        // Object Draw Culling
        //----------------------------------------

        /// <summary>
        /// Ultra Smoothの通常の左側判定で範囲外になる場合のみ、
        /// 拡張BigCraftableのTexture Widthを考慮します。
        /// </summary>
        private static bool IsOutsideLeft(
            float worldX,
            float viewportX,
            float vanillaMargin,
            StardewValley.Object obj)
        {
            if (!(worldX < viewportX - vanillaMargin))
            {
                return false;
            }

            // 最大Texture Widthが通常の余白内なら追加検索は不要。
            if (worldX < viewportX - Math.Max(
                    vanillaMargin,
                    BigCraftableExtensionDataService.MaxTextureWidth * 4f)
                || !obj.bigCraftable.Value)
            {
                return true;
            }

            if (!BigCraftableExtensionDataService.TryGetExtensionData(
                    obj,
                    out _,
                    out var extension))
            {
                return true;
            }

            // 16px = 1 Tile (64 world pixels)。
            // 拡張Textureが画面右方向へ伸びる分だけ左の余白を拡張。
            float margin =
                Math.Max(
                    vanillaMargin,
                    extension.TextureWidth * 4f);

            return worldX < viewportX - margin;
        }

        //----------------------------------------
        // Legacy Transpiler
        //----------------------------------------

        /// <summary>
        /// 旧DrawObjectsOptimizedのX探索開始位置を拡張します。
        /// </summary>
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes =
                new(instructions);

            MethodInfo helper =
                AccessTools.Method(
                    typeof(BigCraftableDrawCullingPatch),
                    nameof(BigCraftableDrawCullingPatch.GetObjectDrawStartX));

            bool patched = false;

            for (int i = 0; i < codes.Count; i++)
            {
                if (!IsStoreLocal(
                    codes[i].opcode,
                    out _))
                {
                    continue;
                }

                int storeIndex = i;

                int subIndex = storeIndex - 1;

                if (subIndex < 0
                    || codes[subIndex].opcode != OpCodes.Sub)
                {
                    continue;
                }

                int oneIndex = subIndex - 1;

                if (oneIndex < 0
                    || !IsLoadInt(
                        codes[oneIndex],
                        1))
                {
                    continue;
                }

                int divIndex = oneIndex - 1;

                if (divIndex < 0
                    || codes[divIndex].opcode != OpCodes.Div)
                {
                    continue;
                }

                int sixtyFourIndex = divIndex - 1;

                if (sixtyFourIndex < 0
                    || !IsLoadInt(
                        codes[sixtyFourIndex],
                        64))
                {
                    continue;
                }

                /*
                 * Ultra Smooth has both:
                 *
                 * minY = viewport.Y / 64 - 1;
                 * minX = viewport.X / 64 - 1;
                 *
                 * They have the same arithmetic IL pattern.
                 *
                 * minY appears first, so skip the first match
                 * and patch the second one.
                 */

                if (!patched)
                {
                    patched = true;
                    continue;
                }

                codes.Insert(
                    storeIndex,
                    new CodeInstruction(
                        OpCodes.Call,
                        helper));

                return codes;
            }

            Monitor?.Log(
                "Could not patch Ultra Smooth's "
                + "DrawObjectsOptimized method for "
                + "BigCraftable Extension texture culling. "
                + "Extended BigCraftables may be culled too early "
                + "near the edge of the screen.",
                LogLevel.Warn);

            return codes;
        }

        private static bool IsStoreLocal(
            OpCode opcode,
            out int localIndex)
        {
            localIndex = -1;

            if (opcode == OpCodes.Stloc_0)
            {
                localIndex = 0;
                return true;
            }

            if (opcode == OpCodes.Stloc_1)
            {
                localIndex = 1;
                return true;
            }

            if (opcode == OpCodes.Stloc_2)
            {
                localIndex = 2;
                return true;
            }

            if (opcode == OpCodes.Stloc_3)
            {
                localIndex = 3;
                return true;
            }

            if (opcode == OpCodes.Stloc
                || opcode == OpCodes.Stloc_S)
            {
                return true;
            }

            return false;
        }

        private static bool IsLoadInt(
            CodeInstruction instruction,
            int value)
        {
            if (value == 1
                && instruction.opcode == OpCodes.Ldc_I4_1)
            {
                return true;
            }

            if (instruction.opcode == OpCodes.Ldc_I4
                && instruction.operand is int intValue
                && intValue == value)
            {
                return true;
            }

            if (instruction.opcode == OpCodes.Ldc_I4_S)
            {
                if (instruction.operand is sbyte sbyteValue
                    && sbyteValue == value)
                {
                    return true;
                }

                if (instruction.operand is byte byteValue
                    && byteValue == value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}