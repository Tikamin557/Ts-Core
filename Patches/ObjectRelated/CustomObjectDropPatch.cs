using HarmonyLib;
using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using Ts_Core.Services.ObjectRelated;
using SObject = StardewValley.Object;

namespace Ts_Core.Patches.ObjectRelated
{
    /// <summary>
    /// バニラの破壊経路でのみ追加ドロップを発生させます。
    /// ObjectListChangedや単純な配置解除は監視しません。
    /// </summary>
    internal static class CustomObjectDropPatch
    {
        private static IMonitor monitor = null!;

        private sealed record DestroyedObject(GameLocation Location, Vector2 Tile, SObject Object, string Id);

        private sealed class ExplosionState
        {
            public readonly GameLocation Location;
            public readonly bool Authoritative;
            public readonly ExplosionState? Previous;
            public readonly Dictionary<Vector2, DestroyedObject> Objects = new();

            public ExplosionState(GameLocation location, bool authoritative, ExplosionState? previous)
            {
                Location = location;
                Authoritative = authoritative;
                Previous = previous;
            }
        }

        [ThreadStatic] private static ExplosionState? explosion;

        //----------------------------------------
        // Harmony registration
        //----------------------------------------

        /// <summary>参照DLLで確認した破壊メソッドに限定してパッチを適用します。</summary>
        internal static void Apply(Harmony harmony, IMonitor modMonitor)
        {
            monitor = modMonitor;
            Patch(harmony, typeof(BreakableContainer), "releaseContents",
                new[] { typeof(Farmer) }, nameof(ContainerContentsPrefix), null);
            Patch(harmony, typeof(BreakableContainer), nameof(BreakableContainer.performToolAction),
                new[] { typeof(Tool) }, nameof(ContainerRestorePrefix), nameof(ContainerHealthPostfix));
            Patch(harmony, typeof(BreakableContainer), nameof(BreakableContainer.onExplosion),
                new[] { typeof(Farmer) }, nameof(ContainerRestorePrefix), null);
            Patch(harmony, typeof(SObject), nameof(SObject.checkForAction),
                new[] { typeof(Farmer), typeof(bool) }, nameof(ContainerActionPrefix), null);
            // 爆発中の破壊は設置者のローカル判定とは別に扱います。
            // スコープの登録に失敗した場合は不完全な爆発対応を有効にしません。
            bool explosionReady = Patch(harmony, typeof(GameLocation), nameof(GameLocation.explode),
                new[] { typeof(Vector2), typeof(int), typeof(Farmer), typeof(bool), typeof(int), typeof(bool) },
                nameof(ExplosionPrefix), nameof(ExplosionPostfix), nameof(ExplosionFinalizer));

            Patch(harmony, typeof(GameLocation), nameof(GameLocation.OnStoneDestroyed),
                new[] { typeof(string), typeof(int), typeof(int), typeof(Farmer) },
                nameof(StonePrefix), nameof(StonePostfix));

            Patch(harmony, typeof(SObject), nameof(SObject.performToolAction),
                new[] { typeof(Tool) }, nameof(ToolPrefix), nameof(ToolPostfix));

            if (explosionReady)
                Patch(harmony, typeof(SObject), nameof(SObject.onExplosion),
                    new[] { typeof(Farmer) }, nameof(ObjectExplosionPrefix), null);
        }

        /// <summary>中身を指定して生成したコンテナだけ、保存済みの抽選結果を放出します。</summary>
        private static bool ContainerContentsPrefix(BreakableContainer __instance)
            => !SpawnContainerService.ReleaseContents(__instance);

        /// <summary>セーブに保存されないコンテナの内部フィールドを、破壊処理の直前に復元します。</summary>
        private static void ContainerRestorePrefix(BreakableContainer __instance,
            NetInt ___health, NetInt ___debris, NetString ___hitSound, NetString ___breakSound,
            NetRectangle ___breakDebrisSource, NetRectangle ___breakDebrisSource2)
        {
            if (!SpawnContainerService.IsManaged(__instance))
                return;

            if (string.IsNullOrEmpty(___hitSound.Value))
            {
                if (___health.Value <= 0)
                    ___health.Value = SpawnContainerService.GetSavedHealth(__instance);
                ___hitSound.Value = "woodWhack";
            }
            if (string.IsNullOrEmpty(___breakSound.Value))
                ___breakSound.Value = "barrelBreak";
            if (___debris.Value == 0)
                ___debris.Value = 12;
            if (___breakDebrisSource.Value == Rectangle.Empty)
                ___breakDebrisSource.Value = new Rectangle(598, 1275, 13, 4);
            if (___breakDebrisSource2.Value == Rectangle.Empty)
                ___breakDebrisSource2.Value = new Rectangle(611, 1275, 10, 4);
        }

        /// <summary>次回のロード時に残り耐久値を復元できるよう、打撃後の値を保存します。</summary>
        private static void ContainerHealthPostfix(BreakableContainer __instance, NetInt ___health)
        {
            if (SpawnContainerService.IsManaged(__instance))
                SpawnContainerService.SaveHealth(__instance, ___health.Value);
        }

        /// <summary>生成した樽・木箱への通常クリックで、Objectの回収処理が実行されないようにします。</summary>
        private static bool ContainerActionPrefix(SObject __instance, ref bool __result)
        {
            if (__instance is not BreakableContainer container || !SpawnContainerService.IsManaged(container))
                return true;

            __result = false;
            return false;
        }

        private static bool Patch(Harmony harmony, Type type, string name, Type[] parameters,
            string prefix, string? postfix, string? finalizer = null)
        {
            try
            {
                var method = AccessTools.DeclaredMethod(type, name, parameters);
                if (method == null)
                    throw new MissingMethodException(type.FullName, name);
                harmony.Patch(method,
                    prefix: new HarmonyMethod(typeof(CustomObjectDropPatch), prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(CustomObjectDropPatch), postfix),
                    finalizer: finalizer == null ? null : new HarmonyMethod(typeof(CustomObjectDropPatch), finalizer));
                return true;
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomObjectDrops: could not patch {type.Name}.{name}: {ex}", LogLevel.Warn);
                return false;
            }
        }

        //----------------------------------------
        // Stones / Ores
        //----------------------------------------

        /// <summary>実際に鉱脈が破壊される呼び出しでのみ、元のObjectを取得します。</summary>
        private static void StonePrefix(GameLocation __instance, string __0, int __1, int __2,
            Farmer? __3, out DestroyedObject? __state)
        {
            __state = null;
            try
            {
                if (!Context.IsWorldReady || !IsAuthoritative(__instance, __3))
                    return;
                var tile = new Vector2(__1, __2);
                if (__instance.Objects.TryGetValue(tile, out var obj) && obj.IsBreakableStone() &&
                    (obj.ItemId == __0 || obj.QualifiedItemId == __0))
                    __state = Capture(__instance, tile, obj);
            }
            catch (Exception ex) { Log(ex); }
        }

        /// <summary>バニラの鉱脈ドロップ処理が終了してから追加分を生成します。</summary>
        private static void StonePostfix(DestroyedObject? __state, bool __runOriginal)
        {
            if (__runOriginal && __state != null)
                Emit(__state);
        }

        //----------------------------------------
        // Weeds / Twigs (tool destruction)
        //----------------------------------------

        private static void ToolPrefix(SObject __instance, Tool? __0, out DestroyedObject? __state)
        {
            __state = null;
            try
            {
                if (!Context.IsWorldReady || explosion != null || __0 == null ||
                    __0.getLastFarmerToUse()?.IsLocalPlayer != true ||
                    (!__instance.IsWeeds() && !__instance.IsTwig()))
                    return;
                if (__instance.Location is GameLocation location)
                    __state = Capture(location, __instance.TileLocation, __instance);
            }
            catch (Exception ex) { Log(ex); }
        }

        /// <summary>通常の工具処理が破壊成功を返した雑草・小枝だけを対象にします。</summary>
        private static void ToolPostfix(SObject __instance, bool __result, DestroyedObject? __state, bool __runOriginal)
        {
            if (__runOriginal && __result && __state != null && __instance.fragility.Value == 2)
                Emit(__state);
        }

        //----------------------------------------
        // Explosions
        //----------------------------------------

        /// <summary>爆発実行中の権限と対象Objectを呼び出し単位で保持します。</summary>
        private static void ExplosionPrefix(GameLocation __instance, Farmer? __2, out ExplosionState __state)
        {
            // バニラの設置爆弾はホストが爆発させます。指輪・投射物等のローカル爆発にも対応します。
            __state = new ExplosionState(__instance,
                Context.IsWorldReady && (Game1.IsMasterGame || __2?.IsLocalPlayer == true), explosion);
            explosion = __state;
        }

        /// <summary>爆発で実際に影響を受ける通常Objectを記録します。鉱脈は専用パッチで処理します。</summary>
        private static void ObjectExplosionPrefix(SObject __instance)
        {
            try
            {
                if (explosion is not { Authoritative: true } state || __instance.IsBreakableStone())
                    return;
                var tile = __instance.TileLocation;
                var captured = Capture(state.Location, tile, __instance);
                if (captured != null)
                    state.Objects.TryAdd(tile, captured);
            }
            catch (Exception ex) { Log(ex); }
        }

        /// <summary>爆発終了時に実際に消滅したObjectだけを対象にします。</summary>
        private static void ExplosionPostfix(ExplosionState __state, bool __runOriginal)
        {
            if (!__runOriginal || !__state.Authoritative)
                return;
            try
            {
                foreach (var item in __state.Objects.Values)
                {
                    if (!item.Location.Objects.TryGetValue(item.Tile, out var current) ||
                        !ReferenceEquals(item.Object, current))
                        Emit(item);
                }
            }
            catch (Exception ex) { Log(ex); }
        }

        /// <summary>バニラ・他Modで例外が起きても爆発スコープを解除します。</summary>
        private static Exception? ExplosionFinalizer(ExplosionState? __state, Exception? __exception)
        {
            if (__state != null)
                explosion = __state.Previous;
            return __exception;
        }

        //----------------------------------------
        // Common helpers
        //----------------------------------------

        private static bool IsAuthoritative(GameLocation location, Farmer? who)
        {
            if (explosion != null && ReferenceEquals(explosion.Location, location))
                return explosion.Authoritative;
            return who?.IsLocalPlayer == true;
        }

        private static DestroyedObject? Capture(GameLocation location, Vector2 tile, SObject obj)
        {
            if (!obj.QualifiedItemId.StartsWith("(O)", StringComparison.Ordinal) ||
                !location.Objects.TryGetValue(tile, out var current) || !ReferenceEquals(current, obj))
                return null;
            return new DestroyedObject(location, tile, obj, obj.QualifiedItemId);
        }

        private static void Emit(DestroyedObject destroyed)
        {
            try { CustomObjectDropService.OnObjectDestroyed(destroyed.Location, destroyed.Tile, destroyed.Id); }
            catch (Exception ex) { Log(ex); }
        }

        private static void Log(Exception ex) => monitor.Log($"CustomObjectDrops: {ex}", LogLevel.Warn);
    }
}
