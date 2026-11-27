using StardewModdingAPI.Events;
using Ts_Core.Models.ContentPatcherRelated;

namespace Ts_Core.Services.ContentPatcherRelated
{
    /// <summary>
    /// 地形要素管理ボタン定義をContent Patcherから登録するための
    /// Data Asset <c>TsCore/TerrainFeaturesButtons</c> を提供します。
    /// </summary>
    internal static class TerrainFeaturesButtonDataService
    {
        /// <summary>Content Patcher側がEditDataする対象Asset名です。</summary>
        public const string AssetName = "TsCore/TerrainFeaturesButtons";

        /// <summary>
        /// SMAPIから対象Assetを要求された時、空の定義辞書をベースとして提供します。
        /// </summary>
        internal static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo(AssetName))
                return;

            e.LoadFrom(
                () => new Dictionary<string, TerrainFeaturesButtonModel>(StringComparer.OrdinalIgnoreCase),
                AssetLoadPriority.Exclusive);
        }
    }
}
