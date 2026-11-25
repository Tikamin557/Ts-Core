namespace Ts_Core.Models.Migration
{
    /// <summary>
    /// ID Migration定義1件分です。
    /// </summary>
    public sealed class MigrationModel
    {
        /// <summary>
        /// Migrationの種類です。
        /// </summary>
        public string Type { get; set; } = "";

        /// <summary>
        /// 移行元となる旧IDです。
        /// </summary>
        public string OldId { get; set; } = "";

        /// <summary>
        /// 移行先となる新IDです。
        /// </summary>
        public string NewId { get; set; } = "";

        /// <summary>水槽の中身が空であることを確認できた場合だけ移行します。</summary>
        public bool EmptyFishTankOnly { get; set; }

        /// <summary>水槽内の魚や装飾品を維持したまま移行することを許可します。</summary>
        public bool PreserveFishTankContents { get; set; }
    }
}