using StardewModdingAPI.Events;
using Ts_Core.Models.ObjectRelated;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>
    /// Content PatcherからObject自動生成定義を登録するData Assetを提供します。
    /// </summary>
    internal static class CustomObjectSpawnDataService
    {
        public const string AssetName = "TsCore/CustomObjectSpawns";

        /// <summary>対象Assetが要求された時、空の定義辞書を提供します。</summary>
        internal static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo(AssetName))
                return;

            e.LoadFrom(
                () => new Dictionary<string, CustomObjectSpawnModel>(StringComparer.OrdinalIgnoreCase),
                AssetLoadPriority.Exclusive);
        }
    }
}
