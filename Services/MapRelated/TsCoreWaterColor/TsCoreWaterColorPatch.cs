using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using System.Globalization;
using System.Runtime.CompilerServices;
using xTile;

namespace Ts_Core.Services.MapRelated.TsCoreWaterColor
{
    /// <summary>
    /// TsCoreWaterColorで指定された色と透明度倍率を水面エフェクトの描画に適用します。
    /// Water Tileの判定やアニメーション、同期されるwaterColorは変更しません。
    /// </summary>
    internal static class TsCoreWaterColorPatch
    {
        private const string MapPropertyName = "TsCoreWaterColor";
        private static readonly ConditionalWeakTable<Map, CachedColor> _cachedColors = new();
        private static IMonitor? _monitor;
        private static bool _propertyErrorLogged;

        private sealed class CachedColor
        {
            internal string? RawValue;
            internal Color? Value;
        }

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// 描画色を受け取るdrawWaterTileのオーバーロードへパッチを適用します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;

            try
            {
                var target = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.drawWaterTile),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(Color) });

                if (target == null || target.ReturnType != typeof(void))
                {
                    monitor.Log("TsCoreWaterColor was disabled: drawWaterTile was not found.", LogLevel.Warn);
                    return;
                }

                harmony.Patch(target, prefix: new HarmonyMethod(
                    typeof(TsCoreWaterColorPatch), nameof(BeforeDrawWaterTile)));
            }
            catch (Exception ex)
            {
                monitor.Log($"TsCoreWaterColor was disabled: {ex.Message}", LogLevel.Warn);
            }
        }

        //----------------------------------------
        // Water Color
        //----------------------------------------

        /// <summary>
        /// 有効なMap Propertyがある場合だけ描画色を差し替えます。
        /// マップごとに解析結果を保持し、設定変更時にのみ再解析します。
        /// </summary>
        private static void BeforeDrawWaterTile(GameLocation __instance, ref Color __3)
        {
            try
            {
                var map = __instance.map;
                if (map == null || !map.Properties.TryGetValue(MapPropertyName, out var propertyValue))
                    return;

                string rawValue = propertyValue?.ToString() ?? string.Empty;
                var cached = _cachedColors.GetValue(map, static _ => new CachedColor());

                if (!string.Equals(rawValue, cached.RawValue, StringComparison.Ordinal))
                {
                    cached.RawValue = rawValue;
                    cached.Value = TryParseColor(rawValue, out var color) ? color : null;

                    if (!cached.Value.HasValue)
                    {
                        _monitor?.Log($"Invalid {MapPropertyName} in '{__instance.NameOrUniqueName}': '{rawValue}'. Expected R G B opacity (0-255, 0-1).", LogLevel.Warn);
                    }
                }

                if (cached.Value.HasValue)
                    __3 = cached.Value.Value;
            }
            catch (Exception ex)
            {
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreWaterColor could not read the map property: {ex.Message}", LogLevel.Warn);
                }
            }
        }

        /// <summary>
        /// R G B 透明度倍率を解析し、Vanillaと同様のColor乗算を行います。
        /// 不正な値は補正せず、元の描画色を維持します。
        /// </summary>
        private static bool TryParseColor(string value, out Color color)
        {
            color = default;
            string[] parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != 4
                || !byte.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte r)
                || !byte.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte g)
                || !byte.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte b)
                || !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float opacity)
                || !float.IsFinite(opacity) || opacity < 0f || opacity > 1f)
            {
                return false;
            }

            color = new Color(r, g, b) * opacity;
            return true;
        }
    }
}
