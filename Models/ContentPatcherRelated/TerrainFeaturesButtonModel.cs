namespace Ts_Core.Models.ContentPatcherRelated
{
    /// <summary>
    /// Content Patcher Content PackのGMCMへ追加する、
    /// 地形要素管理を実行するボタンの定義です。
    /// </summary>
    public sealed class TerrainFeaturesButtonModel
    {
        /// <summary>対象Content PackのUniqueIDです。</summary>
        public string ContentPackId { get; set; } = "";

        /// <summary>GMCMに表示する項目名です。未指定時はTsCore標準の翻訳を使用します。</summary>
        public string GMCM_Name { get; set; } = "";

        /// <summary>GMCMの項目説明です。未指定時はTsCore標準の翻訳を使用します。</summary>
        public string GMCM_Description { get; set; } = "";

        /// <summary>GMCMボタンに表示する文字列です。未指定時はTsCore標準の翻訳を使用します。</summary>
        public string GMCM_Button { get; set; } = "";

        /// <summary>セーブ未読込時にボタン上へ表示する説明です。未指定時はTsCore標準の翻訳を使用します。</summary>
        public string GMCM_WorldRequired { get; set; } = "";

        /// <summary>ホスト以外の場合のHover Textです。</summary>
        public string GMCM_HostRequired { get; set; } = "";

        /// <summary>指定ロケーションが存在しない場合のHover Textです。</summary>
        public string GMCM_LocationRequired { get; set; } = "";

        /// <summary>対象ロケーションのID（カンマ区切り）です。</summary>
        public string Locations { get; set; } = "";

        /// <summary>確認画面専用のロケーション表示名です。キーはロケーションID、値は翻訳済みの表示名です。</summary>
        public Dictionary<string, string> LocationDisplayNames { get; set; } = new();

        /// <summary>対象地形要素の識別名（カンマ区切り）です。</summary>
        public string Targets { get; set; } = "";

        /// <summary>Reset / Clear / Generate のいずれかです。</summary>
        public string Operation { get; set; } = "";

        /// <summary>GMCMでボタンをこのConfig項目の直前へ表示します。</summary>
        public string BeforeField { get; set; } = "";

        /// <summary>GMCMでボタンをこのConfig項目の直後へ表示します。</summary>
        public string AfterField { get; set; } = "";
    }
}
