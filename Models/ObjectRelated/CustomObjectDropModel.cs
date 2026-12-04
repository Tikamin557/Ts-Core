namespace Ts_Core.Models.ObjectRelated
{
    /// <summary>指定したObjectの破壊時に追加ドロップを抽選する定義です。</summary>
    public sealed class CustomObjectDropModel
    {
        /// <summary>対象ロケーションの内部名です。省略時は全ロケーションが対象です。</summary>
        public string? Location { get; set; }

        /// <summary>破壊対象Objectの個別名称またはグループ名称です。</summary>
        public string Object { get; set; } = "";

        /// <summary>対象の長方形範囲です。省略時はロケーション全体が対象です。</summary>
        public List<CustomObjectDropAreaModel>? Areas { get; set; }

        /// <summary>破壊1回ごとに、この中から1つの候補を抽選します。</summary>
        public List<CustomObjectDropOptionModel> DropOptions { get; set; } = new();
    }

    /// <summary>追加ドロップを有効にする範囲です。開始・終了の両座標を含みます。</summary>
    public sealed class CustomObjectDropAreaModel
    {
        public int? StartX { get; set; }
        public int? StartY { get; set; }
        public int? EndX { get; set; }
        public int? EndY { get; set; }
    }

    /// <summary>追加ドロップのアイテム・個数・相対抽選ウェイトです。</summary>
    public sealed class CustomObjectDropOptionModel
    {
        /// <summary>ドロップするItemIdです。Amountが0の場合は省略できます。</summary>
        public string? ItemId { get; set; }

        /// <summary>ドロップ個数です。0はドロップなしです。</summary>
        public int Amount { get; set; } = 1;

        /// <summary>相対抽選ウェイトです。0は抽選対象外です。</summary>
        public double Weight { get; set; } = 1;
    }
}
