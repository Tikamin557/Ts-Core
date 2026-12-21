using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace Ts_Core.Services.MapRelated.TsCorePreventDebrisSinking
{
    /// <summary>
    /// 指定した歩行可能な水タイルでDebrisが水没し始めることを防ぎます。
    /// 水の判定・描画・釣り・足音・通常のアイテム回収は変更しません。
    /// </summary>
    internal static class TsCorePreventDebrisSinkingPatch
    {
        private const string PropertyName = "TsCorePreventDebrisSinking";
        private static IMonitor? _monitor;
        private static bool _propertyErrorLogged;

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>PC版・Android版共通の水没開始判定にパッチを適用します。</summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;
            try
            {
                var target = AccessTools.Method(typeof(GameLocation), "doesTileSinkDebris",
                    new[] { typeof(int), typeof(int), typeof(Debris.DebrisType) });
                if (target == null || target.ReturnType != typeof(bool))
                {
                    monitor.Log("TsCorePreventDebrisSinking was disabled: doesTileSinkDebris was not found.", LogLevel.Warn);
                    return;
                }

                harmony.Patch(target, prefix: new HarmonyMethod(
                    typeof(TsCorePreventDebrisSinkingPatch), nameof(BeforeDoesTileSinkDebris)));
            }
            catch (Exception ex)
            {
                monitor.Log($"TsCorePreventDebrisSinking was disabled: {ex.Message}", LogLevel.Warn);
            }
        }

        //----------------------------------------
        // Debris Sinking
        //----------------------------------------

        /// <summary>設定された水タイルだけ水没開始を抑止し、それ以外はVanillaへ戻します。</summary>
        private static bool BeforeDoesTileSinkDebris(GameLocation __instance, int __0, int __1, ref bool __result)
        {
            try
            {
                var back = __instance.map?.GetLayer("Back");
                if (back == null || __0 < 0 || __1 < 0 || __0 >= back.LayerWidth || __1 >= back.LayerHeight)
                    return true;

                var tile = back.Tiles[__0, __1];
                if (tile == null)
                    return true;

                // 個別タイルの設定を優先する。Fや不正値でタイルシート側の設定を上書き可能。
                if (!tile.Properties.TryGetValue(PropertyName, out var value)
                    && !tile.TileIndexProperties.TryGetValue(PropertyName, out value))
                    return true;

                string? raw = value?.ToString()?.Trim();
                if (!string.Equals(raw, "T", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase))
                    return true;

                // 水ではないタイルや歩けない水は、設定があっても通常判定に従う。
                if (!__instance.isWaterTile(__0, __1) || !__instance.isTilePassable(new Vector2(__0, __1)))
                    return true;

                __result = false;
                return false;
            }
            catch (Exception ex)
            {
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCorePreventDebrisSinking could not read a tile property: {ex.Message}", LogLevel.Warn);
                }
                return true;
            }
        }
    }
}
