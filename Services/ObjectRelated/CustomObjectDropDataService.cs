using StardewModdingAPI.Events;
using Ts_Core.Models.ObjectRelated;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>Content Patcherから追加ドロップ定義を登録するData Assetを提供します。</summary>
    internal static class CustomObjectDropDataService
    {
        public const string AssetName = "TsCore/CustomObjectDrops";

        /// <summary>対象Assetが要求された時、空の定義辞書を提供します。</summary>
        internal static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo(AssetName))
                return;

            e.LoadFrom(
                () => new Dictionary<string, CustomObjectDropModel>(StringComparer.OrdinalIgnoreCase),
                AssetLoadPriority.Exclusive);
        }
    }
}
