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

        /// <summary>最初に1個以上配置した日のみ生成します。履歴はロケーションと定義キーごとに保存します。</summary>
        public bool SpawnOnce { get; set; }

        /// <summary>残存する生成物を指定日に再抽選します。None、Daily、Weekly、Monthly/Seasonal、曜日名を指定できます。SpawnOnceが優先されます。</summary>
        public string? ResetTiming { get; set; }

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

        /// <summary>歩行可能な水タイルへの生成を許可します。他の配置条件は維持します。</summary>
        public bool AllowWaterTiles { get; set; }

        /// <summary>配置判定から除外する装飾レイヤーの正確な名前です。Front・AlwaysFront系は全候補、番号付きBuildingsは採取物だけに適用します。</summary>
        public List<string>? IgnoreFrontLayers { get; set; }

        /// <summary>当日生成した未回収の採取物を就寝時に取り除きます。</summary>
        public bool RemoveForageAtDayEnd { get; set; }

        /// <summary>樽・木箱に入れるアイテムの独立抽選です。省略時はゲーム標準のドロップです。</summary>
        public List<ContainerDropModel>? ContainerDrops { get; set; }

        /// <summary>対象ItemIdのエリア内合計上限です。省略時は上限なしです。</summary>
        public int? MaxCount { get; set; }

        /// <summary>1日あたりの生成数を決めるウェイト抽選です。</summary>
        public List<CustomObjectSpawnAmountModel> SpawnAmounts { get; set; } = new();

        /// <summary>生成するObjectを1個ずつ抽選する候補です。</summary>
        public List<CustomObjectSpawnItemModel> Items { get; set; } = new();
    }

    /// <summary>樽・木箱1個に対して個別に抽選する中身です。</summary>
    public sealed class ContainerDropModel
    {
        public string ItemId { get; set; } = "";
        public int Amount { get; set; } = 1;
        /// <summary>抽選確率（0～1）。</summary>
        public double Chance { get; set; } = 1;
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
        /// <summary>破壊可能Objectまたは箱の個別名称・グループ名称です。</summary>
        public string Item { get; set; } = "";
        /// <summary>リセット時期の個別設定です。省略時は定義全体を継承し、Noneは対象外にします。</summary>
        public string? ResetTiming { get; set; }
        /// <summary>生成した設備または収納箱をツール・爆発から保護します。既存の対象設備にも現在の設定を反映します。</summary>
        public bool PreventRemoval { get; set; }
        /// <summary>拾える通常Objectの完全修飾IDです。Itemとはどちらか片方を指定します。</summary>
        public string? ForageItemId { get; set; }
        /// <summary>箱の初期内容物です。TreasureChestではウェイトに従って候補から1種類を抽選します。</summary>
        public List<ChestContentModel>? ChestContents { get; set; }
        /// <summary>TreasureChestの中身を受け取った後に破壊を許可します。既存の箱にも現在の設定を反映します。</summary>
        public bool CanBreakAfterOpen { get; set; }
        /// <summary>TreasureChestが未開封の間だけ表示する、マッププロパティLightと同じ種類番号です。省略または0は表示なしです。</summary>
        public int? LightUntilOpened { get; set; }
        /// <summary>相対抽選ウェイトです。0は抽選対象外です。</summary>
        public double Weight { get; set; } = 1;
        /// <summary>この名称に対応する全ItemIdのエリア内合計上限です。省略時は上限なしです。</summary>
        public int? MaxCount { get; set; }
    }
    /// <summary>箱の初期内容物を完全修飾IDと個数で指定します。</summary>
    public sealed class ChestContentModel
    {
        public string ItemId { get; set; } = "";
        public int Amount { get; set; } = 1;
        /// <summary>TreasureChest専用の相対抽選ウェイトです。0は抽選対象外です。通常の収納箱では使用しません。</summary>
        public double Weight { get; set; } = 1;
    }
}
