using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using System.Text.Json;
using Ts_Core.Models.ObjectRelated;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>鉱山の樽・木箱の生成、外見別のカウント、指定された中身の保存と放出を扱います。</summary>
    internal static class SpawnContainerService
    {
        private const string Barrel = "MineBarrel";
        private const string Crate = "MineCrate";
        private const string ContentsKey = "Tikamin557.TsCore/ContainerContents";
        private const string ContainerKey = "Tikamin557.TsCore/MineContainer";
        private const string HealthKey = "Tikamin557.TsCore/ContainerHealth";
        private static IMonitor monitor = null!;

        private sealed record StoredDrop(string ItemId, int Amount);

        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        }

        /// <summary>beta.4の収納用Chestをロード時に専用データへ移行します。</summary>
        private static void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            Utility.ForEachLocation(location =>
            {
                foreach (SObject obj in location.Objects.Values)
                    if (obj is BreakableContainer container && IsManaged(container))
                        MigrateContents(container);
                return true;
            }, true, false);
        }

        internal static bool IsManaged(BreakableContainer container) =>
            container.ItemId == BreakableContainer.barrelId &&
            (container.modData.ContainsKey(ContainerKey) || container.modData.ContainsKey(ContentsKey));

        /// <summary>旧版の中身を再抽選せず、IDと個数を保存して収納用Chestを取り外します。</summary>
        private static void MigrateContents(BreakableContainer container)
        {
            if (!container.modData.TryGetValue(ContentsKey, out string? data) || data != "1")
                return;

            var drops = new List<StoredDrop>();
            if (container.heldObject.Value is Chest chest)
            {
                foreach (Item item in chest.Items)
                    if (item != null && item.Stack > 0)
                        drops.Add(new StoredDrop(item.QualifiedItemId, item.Stack));
            }

            container.modData[ContentsKey] = JsonSerializer.Serialize(drops);
            container.modData[ContainerKey] = "1";
            if (container.heldObject.Value is Chest)
                container.heldObject.Value = null;
        }

        /// <summary>保存していた残り耐久値を取得します。旧版は初期耐久値を使用します。</summary>
        internal static int GetSavedHealth(BreakableContainer container) =>
            container.modData.TryGetValue(HealthKey, out string? value) &&
            int.TryParse(value, out int health) && health > 0 && health <= 3 ? health : 3;

        internal static void SaveHealth(BreakableContainer container, int health)
        {
            if (health > 0 && health <= 3)
                container.modData[HealthKey] = health.ToString();
        }

        /// <summary>2種類は同じItemIdを持つため、上限判定には外見別の名前を使用します。</summary>
        internal static string CountId(SObject obj) =>
            obj is BreakableContainer && obj.ItemId == BreakableContainer.barrelId
                ? (obj.showNextIndex.Value ? Crate : Barrel)
                : obj.QualifiedItemId;

        internal static bool TryGetId(string name, out string id)
        {
            id = name.Equals(Barrel, StringComparison.OrdinalIgnoreCase) ? Barrel :
                name.Equals(Crate, StringComparison.OrdinalIgnoreCase) ? Crate : "";
            return id.Length != 0;
        }

        internal static bool IsContainerId(string id) => id == Barrel || id == Crate;

        /// <summary>鉱山と同じ耐久値・効果音を設定し、中身を指定した場合は生成時に各項目を抽選します。</summary>
        internal static BreakableContainer Create(Vector2 tile, string id, List<ContainerDropModel>? drops)
        {
            var container = new BreakableContainer(tile, BreakableContainer.barrelId, 3, 12, "woodWhack", "barrelBreak");
            container.showNextIndex.Value = id == Crate;
            container.modData[ContainerKey] = "1";
            SaveHealth(container, 3);
            if (drops == null)
                return container;

            // 抽選結果はmodDataに保存し、通常のObjectの回収処理からアクセスされないようにします。
            var contents = new List<StoredDrop>();
            foreach (var drop in drops)
                if (Game1.random.NextDouble() < drop.Chance)
                    contents.Add(new StoredDrop(drop.ItemId, drop.Amount));
            container.modData[ContentsKey] = JsonSerializer.Serialize(contents);
            return container;
        }

        /// <summary>ツール・爆発共通の破壊処理で、設定した中身を一度だけ放出します。</summary>
        internal static bool ReleaseContents(BreakableContainer container)
        {
            if (!IsManaged(container) || !container.modData.ContainsKey(ContentsKey))
                return false;

            MigrateContents(container);
            if (container.Location is not GameLocation location)
                return true;

            List<StoredDrop>? contents;
            try
            {
                contents = JsonSerializer.Deserialize<List<StoredDrop>>(container.modData[ContentsKey]);
            }
            catch (JsonException ex)
            {
                monitor.Log($"CustomObjectSpawns: invalid saved container contents: {ex.Message}", LogLevel.Warn);
                return true;
            }

            // 破壊処理が再度呼ばれても、同じ中身を放出しないようにします。
            container.modData[ContentsKey] = "[]";
            var position = container.TileLocation * Game1.tileSize + new Vector2(Game1.tileSize / 2f);
            foreach (var drop in contents ?? new List<StoredDrop>())
            {
                int remaining = drop.Amount;
                while (remaining > 0)
                {
                    Item? item = ItemRegistry.Create(drop.ItemId, allowNull: true);
                    if (item == null)
                        break;
                    item.Stack = Math.Min(remaining, Math.Max(1, item.maximumStackSize()));
                    remaining -= item.Stack;
                    Game1.createItemDebris(item, position, -1, location);
                }
            }
            return true;
        }
    }
}
