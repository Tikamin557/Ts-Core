namespace Ts_Core.Models.MapRelated
{
    /// <summary>
    /// 指定ロケーションのタイルシート画像を差し替える定義です。
    /// </summary>
    public class MapTilesheetOverrideModel
    {
        public string Location { get; set; } = string.Empty;

        public string TilesheetId { get; set; } = string.Empty;

        /// <summary>
        /// 差し替え先のゲームコンテンツアセット名。
        /// </summary>
        public string Texture { get; set; } = string.Empty;
    }
}
