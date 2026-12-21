using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using System.Globalization;
using Ts_Core.Models.ObjectRelated;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>通常の収納箱と、鉱山風の報酬箱を初期内容物付きで生成します。</summary>
    internal static class SpawnChestService
    {
        internal const string Treasure = "TreasureChest";
        private const string TreasureKey = "Tikamin557.TsCore/TreasureChest";
        private const string SourceKey = "Tikamin557.TsCore/TreasureChestSource";
        private const string SourceAreaKey = "Tikamin557.TsCore/TreasureChestSourceArea";
        private static IMonitor monitor = null!;
        private static bool refreshPending;

        private sealed record TreasureDefinition(string Id, int AreaIndex, CustomObjectSpawnAreaModel Area, bool CanBreak, int? LightUntilOpened);
        private static readonly Dictionary<string, string> ChestIds = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Chest"] = "(BC)130",
            ["StoneChest"] = "(BC)232",
            ["BigChest"] = "(BC)BigChest",
            ["BigStoneChest"] = "(BC)BigStoneChest",
            [Treasure] = Treasure
        };

        internal static bool TreasureReady { get; set; }

        internal static bool TryGetId(string name, out string id) =>
            ChestIds.TryGetValue(name, out id!);

        internal static bool IsTreasure(SObject obj) =>
            obj is Chest && obj.modData.ContainsKey(TreasureKey);

        internal static bool IsEmpty(Chest chest) =>
            !chest.Items.Any(item => item != null && item.Stack > 0);

        internal static bool CanBreak(Chest chest) =>
            IsEmpty(chest) && chest.modData.TryGetValue(TreasureKey, out string? value) && value == "1";

        //----------------------------------------
        // Existing treasure / Configuration refresh
        //----------------------------------------

        /// <summary>ロードとCPの設定変更後に、既存の報酬箱の破壊可否とライト設定を同期します。</summary>
        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.GameLoop.SaveLoaded += (_, _) =>
            {
                if (Context.IsMainPlayer && Context.ScreenId == 0)
                    refreshPending = true;
            };
            helper.Events.Content.AssetsInvalidated += (_, e) =>
            {
                if (e.NamesWithoutLocale.Any(p => p.IsEquivalentTo(CustomObjectSpawnDataService.AssetName)))
                    refreshPending = true;
            };
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                if (Context.ScreenId == 0)
                    refreshPending = false;
            };
            SpawnTreasureLightService.Initialize(helper, modMonitor);
        }

        /// <summary>Asset無効化の完了後、ホストの現在の定義を読み込みます。</summary>
        [EventPriority(EventPriority.Low)]
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!refreshPending || !Context.IsWorldReady || !Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            refreshPending = false;
            try
            {
                var definitions = Game1.content.Load<Dictionary<string, CustomObjectSpawnModel>>(
                    CustomObjectSpawnDataService.AssetName);
                RefreshSettings(definitions);
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomObjectSpawns: could not refresh treasure settings: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>新規生成時にCPの定義キーと元のエリア番号を保存します。</summary>
        internal static void BindTreasureSource(SObject obj, string id, int areaIndex)
        {
            if (!IsTreasure(obj))
                return;

            obj.modData[SourceKey] = id;
            obj.modData[SourceAreaKey] = areaIndex.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>生成履歴や中身に触れず、現在の定義で既存の報酬箱の破壊可否とライト設定を更新します。</summary>
        internal static void RefreshSettings(Dictionary<string, CustomObjectSpawnModel> definitions)
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            try
            {
                var byLocation = new Dictionary<GameLocation, List<TreasureDefinition>>();
                foreach (var pair in definitions)
                {
                    var definition = pair.Value;
                    if (definition == null || string.IsNullOrWhiteSpace(definition.Location) || definition.Areas == null)
                        continue;

                    GameLocation? location = null;
                    for (int i = 0; i < definition.Areas.Count; i++)
                    {
                        var area = definition.Areas[i];
                        if (area?.Items == null)
                            continue;
                        var items = area.Items.Where(item => item != null &&
                            string.IsNullOrWhiteSpace(item.ForageItemId) &&
                            string.Equals(item.Item?.Trim(), Treasure, StringComparison.OrdinalIgnoreCase)).ToArray();
                        if (items.Length != 1)
                            continue;

                        location ??= Game1.getLocationFromName(definition.Location);
                        if (location == null)
                            break;
                        if (!byLocation.TryGetValue(location, out var candidates))
                            byLocation.Add(location, candidates = new());
                        candidates.Add(new TreasureDefinition(pair.Key, i, area, items[0].CanBreakAfterOpen, items[0].LightUntilOpened));
                    }
                }

                foreach (var entry in byLocation)
                {
                    foreach (var pair in entry.Key.Objects.Pairs)
                    {
                        SObject obj = pair.Value;
                        if (!IsTreasure(obj))
                            continue;

                        var matches = entry.Value.Where(p => ContainsTile(p.Area, pair.Key));
                        if (obj.modData.TryGetValue(SourceKey, out string? id))
                        {
                            // 生成元を記録済みの箱は別の定義へ自動で付け替えません。
                            if (!obj.modData.TryGetValue(SourceAreaKey, out string? areaIndex))
                                continue;
                            matches = matches.Where(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase) &&
                                p.AreaIndex.ToString(CultureInfo.InvariantCulture) == areaIndex);
                        }
                        var matched = matches.Take(2).ToArray();
                        // beta.6以前の箱は範囲から一意に特定できる場合のみ引き継ぎます。
                        // 定義がWhen等で消えている場合、または候補が重なる場合は保存済みの設定を維持します。
                        if (matched.Length != 1)
                            continue;

                        TreasureDefinition source = matched[0];
                        if (!obj.modData.ContainsKey(SourceKey))
                            BindTreasureSource(obj, source.Id, source.AreaIndex);

                        string value = source.CanBreak ? "1" : "0";
                        if (obj.modData[TreasureKey] != value)
                            obj.modData[TreasureKey] = value;
                        SpawnTreasureLightService.SetLight((Chest)obj, source.LightUntilOpened);
                    }
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomObjectSpawns: could not synchronize treasure settings: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>生成時と同じ両端を含む矩形（4座標省略時は全体）で照合します。</summary>
        private static bool ContainsTile(CustomObjectSpawnAreaModel area, Vector2 tile)
        {
            if (area.StartX == null && area.StartY == null && area.EndX == null && area.EndY == null)
                return true;
            return area.StartX.HasValue && area.StartY.HasValue && area.EndX.HasValue && area.EndY.HasValue &&
                tile.X >= area.StartX.Value && tile.X <= area.EndX.Value &&
                tile.Y >= area.StartY.Value && tile.Y <= area.EndY.Value;
        }

        //----------------------------------------
        // Validation / Chest creation
        //----------------------------------------

        /// <summary>配置前に内容物、スタック上限、収納容量を確認します。</summary>
        internal static bool Validate(string id, CustomObjectSpawnItemModel definition, out string error)
        {
            try
            {
                if (id == Treasure && !TreasureReady)
                    throw new InvalidOperationException("TreasureChest interaction patches are unavailable.");
                // 報酬箱は抽選せず、全ての有効な候補の生成可否とスタック上限を検証します。
                // 通常箱は従来通り、未配置の箱で収納容量を検証します。
                if (id == Treasure)
                {
                    foreach (var entry in GetTreasureCandidates(definition))
                        CreateChest(Vector2.Zero, id, definition, new[] { entry });
                }
                else
                    Create(Vector2.Zero, id, definition);
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>通常箱はバニラの収納・容量・操作を使用し、報酬箱は専用マーカーを付けます。</summary>
        internal static Chest Create(Vector2 tile, string id, CustomObjectSpawnItemModel definition)
        {
            if (id == Treasure)
            {
                var candidates = GetTreasureCandidates(definition);
                return CreateChest(tile, id, definition, new[] { PickTreasureContent(candidates) });
            }

            return CreateChest(tile, id, definition, definition.ChestContents ?? new List<ChestContentModel>());
        }

        /// <summary>正のウェイトを持つ報酬候補を取得します。不正なウェイトや候補なしは定義エラーとします。</summary>
        private static List<ChestContentModel> GetTreasureCandidates(CustomObjectSpawnItemModel definition)
        {
            var candidates = new List<ChestContentModel>();
            foreach (var entry in definition.ChestContents ?? new List<ChestContentModel>())
            {
                if (entry == null || !double.IsFinite(entry.Weight) || entry.Weight < 0)
                    throw new InvalidOperationException($"Invalid TreasureChest ChestContents Weight: ItemId='{entry?.ItemId ?? "<null>"}', Amount={entry?.Amount.ToString() ?? "<null>"}, Weight={entry?.Weight.ToString() ?? "<null>"}.");

                if (entry.Weight > 0)
                    candidates.Add(entry);
            }

            if (candidates.Count == 0)
                throw new InvalidOperationException("TreasureChest requires at least one ChestContents entry with positive Weight.");

            return candidates;
        }

        /// <summary>生成時に1種類だけ抽選します。単一候補の場合は乱数を消費しません。</summary>
        private static ChestContentModel PickTreasureContent(List<ChestContentModel> candidates)
        {
            if (candidates.Count == 1)
                return candidates[0];

            // 最大値で正規化し、大きなウェイトでも合計値がオーバーフローしないようにします。
            double max = candidates.Max(p => p.Weight);
            double total = candidates.Sum(p => p.Weight / max);
            double roll = Game1.random.NextDouble() * total;
            foreach (var entry in candidates)
            {
                roll -= entry.Weight / max;
                if (roll < 0)
                    return entry;
            }

            return candidates[candidates.Count - 1];
        }

        /// <summary>選択済みの報酬、または通常箱の全内容物を従来の方法で生成します。</summary>
        private static Chest CreateChest(Vector2 tile, string id, CustomObjectSpawnItemModel definition, IEnumerable<ChestContentModel> contents)
        {
            bool treasure = id == Treasure;
            Chest? chest = null;
            if (!treasure)
            {
                chest = new Chest(true, tile, id.Substring(4));
                chest.SetSpecialChestType();
            }

            foreach (ChestContentModel entry in contents)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.ItemId) ||
                    !entry.ItemId.StartsWith("(", StringComparison.Ordinal) ||
                    entry.Amount <= 0 || ItemRegistry.GetData(entry.ItemId) is not { IsErrorItem: false })
                    throw new InvalidOperationException($"Invalid ChestContents ItemId or Amount: ItemId='{entry?.ItemId ?? "<null>"}', Amount={entry?.Amount.ToString() ?? "<null>"}.");

                int remaining = entry.Amount;
                while (remaining > 0)
                {
                    Item item = ItemRegistry.Create(entry.ItemId, allowNull: true)
                        ?? throw new InvalidOperationException($"Could not create '{entry.ItemId}' (Amount={entry.Amount}).");
                    int maxStack = Math.Max(1, item.maximumStackSize());
                    if (treasure && remaining > maxStack)
                        throw new InvalidOperationException($"TreasureChest Amount exceeds the item's stack limit: ItemId='{entry.ItemId}', Amount={entry.Amount}, MaxStack={maxStack}.");

                    item.Stack = Math.Min(remaining, maxStack);
                    remaining -= item.Stack;
                    if (treasure)
                    {
                        chest = new Chest(new List<Item> { item }, tile, false, 0, false);
                        chest.synchronized.Value = true;
                        chest.CanBeGrabbed = false;
                        chest.IsSpawnedObject = false;
                        chest.modData[TreasureKey] = definition.CanBreakAfterOpen ? "1" : "0";
                        SpawnTreasureLightService.SetLight(chest, definition.LightUntilOpened);
                    }
                    else if (chest!.addItem(item) != null)
                        throw new InvalidOperationException($"ChestContents exceeds the chest's capacity: ItemId='{entry.ItemId}', Amount={entry.Amount}.");
                }
            }
            return chest!;
        }
    }
}
