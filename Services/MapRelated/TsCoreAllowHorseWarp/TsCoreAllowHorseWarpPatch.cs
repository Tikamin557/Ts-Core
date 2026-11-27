using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;

namespace Ts_Core.Services.MapRelated.TsCoreAllowHorseWarp
{
    /// <summary>
    /// TsCoreAllowHorseWarpが有効な屋内マップへのワープ時に、
    /// 馬から降りる判定だけを無効化します。
    /// 馬とプレイヤーの移動・同期はVanillaの処理を使用します。
    /// </summary>
    internal static class TsCoreAllowHorseWarpPatch
    {
        private const string MapPropertyName = "TsCoreAllowHorseWarp";
        private static IMonitor? _monitor;
        private static bool _propertyErrorLogged;

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// ワープ時に馬から降りる必要があるかを判定するメソッドへパッチを適用します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;

            try
            {
                var target = AccessTools.Method(typeof(Game1), "ShouldDismountOnWarp",
                    new[] { typeof(Horse), typeof(GameLocation), typeof(GameLocation) });

                if (target == null || target.ReturnType != typeof(bool))
                {
                    monitor.Log("TsCoreAllowHorseWarp was disabled: ShouldDismountOnWarp was not found.", LogLevel.Warn);
                    return;
                }

                harmony.Patch(target, postfix: new HarmonyMethod(
                    typeof(TsCoreAllowHorseWarpPatch), nameof(AfterShouldDismountOnWarp)));
            }
            catch (Exception ex)
            {
                monitor.Log($"TsCoreAllowHorseWarp was disabled: {ex.Message}", LogLevel.Warn);
            }
        }

        //----------------------------------------
        // Dismount Check
        //----------------------------------------

        /// <summary>
        /// 屋外から屋内へのワープ時のみ、移動先のMap Propertyを確認します。
        /// 未設定・無効の場合や、その他のワープでは元の判定を維持します。
        /// </summary>
        private static void AfterShouldDismountOnWarp(
            Horse? __0, GameLocation? __1, GameLocation? __2, ref bool __result)
        {
            if (!__result || __0 == null || __1 == null || __2 == null)
                return;

            try
            {
                if (!__1.IsOutdoors || __2.IsOutdoors)
                    return;

                var map = __2.Map;
                if (map == null || !map.Properties.TryGetValue(MapPropertyName, out var propertyValue))
                    return;

                string value = propertyValue?.ToString()?.Trim() ?? string.Empty;
                if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(value, "T", StringComparison.OrdinalIgnoreCase))
                {
                    __result = false;
                }
            }
            catch (Exception ex)
            {
                // マップ情報を取得できない場合はVanillaの判定を維持します。
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreAllowHorseWarp could not read the destination map: {ex.Message}", LogLevel.Warn);
                }
            }
        }
    }
}
