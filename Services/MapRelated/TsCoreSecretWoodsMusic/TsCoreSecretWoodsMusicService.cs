using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Locations;

namespace Ts_Core.Services.MapRelated.TsCoreSecretWoodsMusic
{
    /// <summary>
    /// TsCoreSecretWoodsMusicが有効なLocationのBGM選択時に、
    /// 秘密の森（Woods）のLocationDataを参照します。
    /// LocationData自体は編集せず、BGM以外の処理には影響しません。
    /// </summary>
    internal static class TsCoreSecretWoodsMusicService
    {
        private const string MapPropertyName = "TsCoreSecretWoodsMusic";

        //----------------------------------------
        // Map Property
        //----------------------------------------

        /// <summary>
        /// バニラのWoodsを除き、trueまたはTが設定されたLocationを対象とします。
        /// </summary>
        private static bool IsEnabled(GameLocation location)
        {
            if (location is Woods
                || location.Map == null
                || !location.Map.Properties.TryGetValue(MapPropertyName, out var propertyValue))
            {
                return false;
            }

            string value = propertyValue?.ToString()?.Trim() ?? string.Empty;
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "T", StringComparison.OrdinalIgnoreCase);
        }

        //----------------------------------------
        // Music Data
        //----------------------------------------

        /// <summary>
        /// BGM関連メソッド内でのみ、対象Locationの代わりにWoodsの定義を返します。
        /// 条件判定・再生・停止はゲーム本体に任せます。
        /// </summary>
        internal static LocationData? GetMusicData(GameLocation location)
        {
            if (TsCoreSecretWoodsMusicPatch.IsActive && IsEnabled(location))
            {
                LocationData? woodsData = GameLocation.GetData("Woods");
                if (woodsData != null)
                    return woodsData;
            }

            return location.GetData();
        }

        /// <summary>
        /// 対象マップの旧Musicプロパティによって、Woodsの条件に合わない時間帯でも
        /// BGMが選ばれることを防ぎます。対象外のマップでは元の判定を維持します。
        /// </summary>
        internal static string[] GetMusicMapProperty(GameLocation location, string propertyName)
        {
            if (TsCoreSecretWoodsMusicPatch.IsActive
                && propertyName == "Music"
                && IsEnabled(location)
                && GameLocation.GetData("Woods") != null)
            {
                return Array.Empty<string>();
            }

            return location.GetMapPropertySplitBySpaces(propertyName);
        }
    }
}
