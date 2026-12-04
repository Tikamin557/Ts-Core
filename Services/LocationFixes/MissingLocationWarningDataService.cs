using StardewModdingAPI.Events;

namespace Ts_Core.Services.LocationFixes
{
    /// <summary>
    /// CPから廃止済みロケーションの警告抑制設定を登録するData Assetを提供します。
    /// </summary>
    internal static class MissingLocationWarningDataService
    {
        public const string AssetName = "TsCore/IgnoreMissingLocationWarnings";

        /// <summary>ロケーション名と警告抑制の有効・無効を定義する辞書を提供します。</summary>
        internal static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo(AssetName))
                return;

            e.LoadFrom(
                () => new Dictionary<string, bool>(StringComparer.Ordinal),
                AssetLoadPriority.Exclusive);
        }
    }
}
