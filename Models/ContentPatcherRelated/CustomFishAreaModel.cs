namespace Ts_Core.Models.ContentPatcherRelated
{
    /// <summary>マップ上に描画する仮想水槽の定義です。座標はタイル単位です。</summary>
    public sealed class CustomFishAreaModel
    {
        public string LocationName { get; set; } = string.Empty;
        public CustomFishAreaRectangle FishArea { get; set; } = new();
        public List<CustomFishAreaRectangle> ExcludedAreas { get; set; } = new();
        public bool SpreadFloorDecorations { get; set; }
        public bool SpreadBottomFish { get; set; }
        public string FishShadowMode { get; set; } = "Bottom";
        /// <summary>RandomFollowFish用の影の描画範囲です。マップ上の絶対タイル座標で指定します。</summary>
        public CustomFishAreaRectangle? FishShadowArea { get; set; }
        public List<CustomFishAreaItem> Items { get; set; } = new();
    }

    public sealed class CustomFishAreaRectangle
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }

    public sealed class CustomFishAreaItem
    {
        public string ItemId { get; set; } = string.Empty;
        /// <summary>生成条件（Game State Query）。未指定の場合は常に有効です。</summary>
        public string? Condition { get; set; }
        public int Count { get; set; } = 1;
    }
}
