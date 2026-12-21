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
    /// マップまたはタイルのTsCoreWaterColorで指定された色と透明度倍率を水面エフェクトの描画に適用します。
    /// Water Tileの判定やアニメーション、同期されるwaterColorは変更しません。
    /// </summary>
    internal static class TsCoreWaterColorPatch
    {
        private const string MapPropertyName = "TsCoreWaterColor";
        private static readonly ConditionalWeakTable<Map, CachedColor> _cachedColors = new();
        private static readonly ConditionalWeakTable<Map, CachedTileColors> _cachedTileColors = new();
        private const int MaxCachedTileColors = 256;
        private const int MaxInvalidTileWarnings = 32;
        private static IMonitor? _monitor;
        private static bool _propertyErrorLogged;

        private sealed class CachedColor
        {
            internal string? RawValue;
            internal Color? Value;
        }

        private sealed class CachedTileColors
        {
            internal readonly Dictionary<string, Color?> Values = new(StringComparer.Ordinal);
            internal readonly HashSet<string> Warned = new(StringComparer.Ordinal);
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
        /// 有効なタイルまたはマップのプロパティがある場合だけ描画色を差し替えます。
        /// タイル指定を優先し、未指定・無効な場合は従来のマップ指定へフォールバックします。
        /// </summary>
        private static void BeforeDrawWaterTile(GameLocation __instance, int __1, int __2, ref Color __3)
        {
            try
            {
                var map = __instance.map;
                if (map == null)
                    return;

                // 描画座標に該当するタイルの色だけ変更する。Water判定や同期色には触れない。
                if (TryGetTileColor(__instance, map, __1, __2, "Buildings", out Color tileColor)
                    || TryGetTileColor(__instance, map, __1, __2, "Back", out tileColor))
                {
                    __3 = tileColor;
                    return;
                }

                if (!map.Properties.TryGetValue(MapPropertyName, out var propertyValue))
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
                    _monitor?.Log($"TsCoreWaterColor could not read a water color property: {ex.Message}", LogLevel.Warn);
                }
            }
        }

        /// <summary>
        /// タイル個別プロパティを優先し、なければタイルシートのプロパティを読みます。
        /// 描画ごとに現在の値を参照し、解析結果だけをキャッシュすることでCPリロードにも対応します。
        /// 無効値の警告もマップ単位で抑え、キャッシュ更新時に同じ警告を繰り返さないようにします。
        /// </summary>
        private static bool TryGetTileColor(GameLocation location, Map map, int x, int y, string layerName, out Color color)
        {
            color = default;
            try
            {
                var layer = map.GetLayer(layerName);
                if (layer == null || x < 0 || y < 0 || x >= layer.LayerWidth || y >= layer.LayerHeight)
                    return false;

                var tile = layer.Tiles[x, y];
                if (tile == null)
                    return false;

                if (!tile.Properties.TryGetValue(MapPropertyName, out var value)
                    && !tile.TileIndexProperties.TryGetValue(MapPropertyName, out value))
                    return false;

                string rawValue = value?.ToString() ?? string.Empty;
                var cached = _cachedTileColors.GetValue(map, static _ => new CachedTileColors());
                if (!cached.Values.TryGetValue(rawValue, out Color? parsed))
                {
                    // CPなどによる長期の色変更でキャッシュが無制限に増えないよう上限を設ける。
                    if (cached.Values.Count >= MaxCachedTileColors)
                        cached.Values.Clear();

                    parsed = TryParseColor(rawValue, out Color result) ? result : null;
                    cached.Values[rawValue] = parsed;
                    if (!parsed.HasValue && cached.Warned.Count < MaxInvalidTileWarnings && cached.Warned.Add(rawValue))
                        _monitor?.Log($"Invalid tile {MapPropertyName} in '{location.NameOrUniqueName}' ({x}, {y}, {layerName}): '{rawValue}'. Expected R G B opacity (0-255, 0-1).", LogLevel.Warn);
                }

                if (parsed.HasValue)
                {
                    color = parsed.Value;
                    return true;
                }
            }
            catch (Exception ex)
            {
                // タイル側の取得失敗でもマップ全体の色指定を維持する。
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreWaterColor could not read a tile property: {ex.Message}", LogLevel.Warn);
                }
            }

            return false;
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
