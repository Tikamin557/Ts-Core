namespace Ts_Core.Models.ObjectRelated
{
    /// <summary>
    /// 1つのロケーションに登録するObject自動生成定義です。
    /// </summary>
    public sealed class CustomObjectSpawnModel
    {
        /// <summary>対象ロケーションの内部名です。</summary>
        public string Location { get; set; } = "";

        /// <summary>全エリアの対象ItemIdをロケーション全体で合計した上限です。省略時は上限なしです。</summary>
        public int? MaxCount { get; set; }

        /// <summary>エリアごとの生成定義です。</summary>
        public List<CustomObjectSpawnAreaModel> Areas { get; set; } = new();
    }

    /// <summary>1つの長方形エリアに対する毎日の生成設定です。</summary>
    public sealed class CustomObjectSpawnAreaModel
    {
        /// <summary>開始X座標（両端を含む）。4座標とも省略するとBackレイヤー全体が対象です。</summary>
        public int? StartX { get; set; }
        /// <summary>開始Y座標です。</summary>
        public int? StartY { get; set; }
        /// <summary>終了X座標です。</summary>
        public int? EndX { get; set; }
        /// <summary>終了Y座標です。</summary>
        public int? EndY { get; set; }

        /// <summary>許可するBackのTypeです。Allは全Type、NoneはType未設定、nullはAllと同じです。</summary>
        public List<string>? AllowedTileTypes { get; set; }

        /// <summary>対象ItemIdのエリア内合計上限です。省略時は上限なしです。</summary>
        public int? MaxCount { get; set; }

        /// <summary>1日あたりの生成数を決めるウェイト抽選です。</summary>
        public List<CustomObjectSpawnAmountModel> SpawnAmounts { get; set; } = new();

        /// <summary>生成するObjectを1個ずつ抽選する候補です。</summary>
        public List<CustomObjectSpawnItemModel> Items { get; set; } = new();
    }

    /// <summary>生成数とその抽選ウェイトです。</summary>
    public sealed class CustomObjectSpawnAmountModel
    {
        /// <summary>生成する個数です。0も指定できます。</summary>
        public int Amount { get; set; }
        /// <summary>相対抽選ウェイトです。0は抽選対象外です。</summary>
        public double Weight { get; set; } = 1;
    }

    /// <summary>生成する通常Objectと抽選条件です。</summary>
    public sealed class CustomObjectSpawnItemModel
    {
        /// <summary>破壊可能Objectの個別名称またはグループ名称です。</summary>
        public string Item { get; set; } = "";
        /// <summary>相対抽選ウェイトです。0は抽選対象外です。</summary>
        public double Weight { get; set; } = 1;
        /// <summary>この名称に対応する全ItemIdのエリア内合計上限です。省略時は上限なしです。</summary>
        public int? MaxCount { get; set; }
    }
}
