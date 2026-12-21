using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using System.Globalization;
using Ts_Core.Models.ObjectRelated;
using Ts_Core.Services.MapRelated.TsCoreTransferChest;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>
    /// CustomObjectSpawnsで生成した設備の回収・破壊保護を現在の定義に同期します。
    /// 既存実体や生成履歴、設備の内容物は変更しません。
    /// </summary>
    internal static class SpawnEquipmentService
    {
        private const string SourceKey = "Tikamin557.TsCore/ProtectedEquipmentSource";
        private const string SourceAreaKey = "Tikamin557.TsCore/ProtectedEquipmentSourceArea";
        private const string OriginalFlagsKey = "Tikamin557.TsCore/ProtectedEquipmentOriginalFlags";
        private const string FixedMigrationPrefix = "Tikamin557.TsCore/EquipmentMigration/";
        private static IMonitor monitor = null!;
        private static bool refreshPending;

        private sealed record EquipmentDefinition(string Id, int AreaIndex, CustomObjectSpawnAreaModel Area,
            CustomObjectSpawnItemModel Item, string ItemId, bool Fixed);

        //----------------------------------------
        // Initialization / Configuration refresh
        //----------------------------------------

        /// <summary>セーブ読込およびCPの定義更新後に既存設備の保護状態を更新します。</summary>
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
        }

        /// <summary>アセット無効化の完了後に読み込み、生成処理を呼ばず保護状態だけを更新します。</summary>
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
                monitor.Log($"CustomObjectSpawns: could not refresh equipment settings: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>新規設備は保護が無効でも生成元を記録し、後から保護を付与できるようにします。</summary>
        internal static void BindEquipment(SObject obj, string id, int areaIndex, bool protect)
        {
            BindSource(obj, id, areaIndex);
            if (protect)
                Protect(obj);
        }

        private static void BindSource(SObject obj, string id, int areaIndex)
        {
            obj.modData[SourceKey] = id;
            obj.modData[SourceAreaKey] = areaIndex.ToString(CultureInfo.InvariantCulture);
        }

        //----------------------------------------
        // Existing equipment / Legacy migration
        //----------------------------------------

        /// <summary>現在の定義と生成元を照合し、既存の対象設備だけに設定を反映します。</summary>
        internal static void RefreshSettings(Dictionary<string, CustomObjectSpawnModel> definitions)
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            try
            {
                var byLocation = new Dictionary<GameLocation, List<EquipmentDefinition>>();
                foreach (var pair in definitions)
                {
                    var definition = pair.Value;
                    if (definition == null || string.IsNullOrWhiteSpace(definition.Location) || definition.MaxCount < 0 || definition.Areas == null)
                        continue;

                    GameLocation? location = null;
                    for (int i = 0; i < definition.Areas.Count; i++)
                    {
                        var area = definition.Areas[i];
                        if (area?.Items == null || area.MaxCount < 0)
                            continue;

                        foreach (var item in area.Items)
                        {
                            if (item == null || !string.IsNullOrWhiteSpace(item.ForageItemId) ||
                                string.IsNullOrWhiteSpace(item.Item))
                                continue;

                            string name = item.Item.Trim();
                            if (!SpawnChestService.TryGetId(name, out string itemId))
                            {
                                if (!name.StartsWith("(BC)", StringComparison.Ordinal))
                                    continue;
                                itemId = name;
                            }

                            location ??= Game1.getLocationFromName(definition.Location);
                            if (location == null)
                                break;
                            if (!byLocation.TryGetValue(location, out var candidates))
                                byLocation.Add(location, candidates = new());

                            bool fixedEquipment = definition.SpawnOnce && definition.Areas.Count == 1 &&
                                area.Items.Count == 1 && area.StartX.HasValue && area.StartY.HasValue &&
                                area.EndX == area.StartX && area.EndY == area.StartY;
                            candidates.Add(new EquipmentDefinition(pair.Key, i, area, item, itemId, fixedEquipment));
                        }
                    }
                }

                foreach (var entry in byLocation)
                {
                    GameLocation location = entry.Key;
                    var candidates = entry.Value;

                    // 旧版の固定設備は初回に限り、座標とIDを確認して生成元を引き継ぎます。
                    // 移行済みの定義では、回収後に同じ座標へ置いた別の設備を取り込みません。
                    foreach (EquipmentDefinition source in candidates.Where(p => p.Fixed))
                    {
                        string migrationKey = FixedMigrationPrefix + source.Id;
                        if (location.modData.ContainsKey(migrationKey))
                            continue;

                        var tile = new Vector2(source.Area.StartX!.Value, source.Area.StartY!.Value);
                        string onceKey = $"Tikamin557.TsCore/CustomObjectSpawns/{source.Id}";
                        if (location.Objects.TryGetValue(tile, out var obj) && !obj.modData.ContainsKey(SourceKey) &&
                            Matches(source, tile, obj))
                        {
                            // 生成履歴がない旧設備は、従来どおり保護指定時にのみ引き継ぎます。
                            // falseで見つかった場合は、後のtrueへの切替時に再判定できるようにします。
                            if (!source.Item.PreventRemoval && !location.modData.ContainsKey(onceKey) &&
                                !obj.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
                                continue;
                            if (candidates.Count(p => Matches(p, tile, obj)) == 1)
                            {
                                BindSource(obj, source.Id, source.AreaIndex);
                                // 旧版（FTM等）で既に設置済みの設備も再生成しません。
                                location.modData[onceKey] = "1";
                            }
                        }

                        location.modData[migrationKey] = "1";
                    }

                    foreach (var pair in location.Objects.Pairs)
                    {
                        SObject obj = pair.Value;
                        bool hasSource = obj.modData.TryGetValue(SourceKey, out string? id);
                        // 旧版の保護済み設備以外は、生成元が未記録なら変更しません。
                        if (!hasSource && !obj.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
                            continue;

                        var matches = candidates.Where(p => Matches(p, pair.Key, obj));
                        if (hasSource)
                        {
                            if (!obj.modData.TryGetValue(SourceAreaKey, out string? areaIndex))
                                continue;
                            matches = matches.Where(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase) &&
                                p.AreaIndex.ToString(CultureInfo.InvariantCulture) == areaIndex);
                        }

                        var matched = matches.Take(2).ToArray();
                        // 定義が無効・削除済み、または候補が複数なら保存済みの状態を維持します。
                        if (matched.Length != 1)
                            continue;

                        var source = matched[0];
                        try
                        {
                            if (!hasSource)
                                BindSource(obj, source.Id, source.AreaIndex);

                            if (source.Item.PreventRemoval)
                                Protect(obj);
                            else
                                Unprotect(obj, source);
                        }
                        catch (Exception ex)
                        {
                            monitor.Log($"CustomObjectSpawns '{source.Id}': could not synchronize equipment at {pair.Key}: {ex}", LogLevel.Warn);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomObjectSpawns: could not synchronize equipment settings: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>生成候補のIDと範囲を照合します。通常の収納箱と報酬箱は区別します。</summary>
        private static bool Matches(EquipmentDefinition source, Vector2 tile, SObject obj)
        {
            if (!obj.bigCraftable.Value || (obj is Chest chest && TransferChestService.IsTransferChest(chest)))
                return false;

            string itemId = SpawnChestService.IsTreasure(obj) ? SpawnChestService.Treasure : obj.QualifiedItemId;
            if (!string.Equals(source.ItemId, itemId, StringComparison.Ordinal))
                return false;

            var area = source.Area;
            if (area.StartX == null && area.StartY == null && area.EndX == null && area.EndY == null)
                return true;
            return area.StartX.HasValue && area.StartY.HasValue && area.EndX.HasValue && area.EndY.HasValue &&
                tile.X >= area.StartX.Value && tile.X <= area.EndX.Value &&
                tile.Y >= area.StartY.Value && tile.Y <= area.EndY.Value;
        }

        //----------------------------------------
        // Protection / Restore vanilla flags
        //----------------------------------------

        /// <summary>初回の保護時に元のフラグを保存し、ツール・爆発での回収・破壊を禁止します。</summary>
        private static void Protect(SObject obj)
        {
            if (!obj.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
            {
                obj.modData[OriginalFlagsKey] =
                    obj.Fragility.ToString(CultureInfo.InvariantCulture) + ":" + (obj.CanBeGrabbed ? "1" : "0");
                obj.modData[CustomObjectSpawnService.ProtectedKey] = "1";
            }

            if (obj.Fragility != 2)
                obj.Fragility = 2;
            if (obj.CanBeGrabbed)
                obj.CanBeGrabbed = false;
        }

        /// <summary>保存していたフラグを復元し、保護マーカーだけを取り除きます。</summary>
        private static void Unprotect(SObject obj, EquipmentDefinition source)
        {
            if (!obj.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
                return;

            int fragility;
            bool canBeGrabbed;
            string[]? flags = obj.modData.TryGetValue(OriginalFlagsKey, out string? saved) ? saved.Split(':') : null;
            if (flags is { Length: 2 } && int.TryParse(flags[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out fragility) &&
                (flags[1] == "0" || flags[1] == "1"))
            {
                canBeGrabbed = flags[1] == "1";
            }
            else
            {
                // beta.6以前は元のフラグを保存していません。未配置の同種設備から初期値だけを取得します。
                // 実体の中身・稼働状態・位置は変更しません。
                SObject template;
                if (source.ItemId == SpawnChestService.Treasure)
                    template = SpawnChestService.Create(Vector2.Zero, source.ItemId, source.Item);
                else if (SpawnChestService.TryGetId(source.Item.Item.Trim(), out _))
                {
                    var chest = new Chest(true, Vector2.Zero, source.ItemId.Substring(4));
                    chest.SetSpecialChestType();
                    template = chest;
                }
                else
                    template = ItemRegistry.Create(source.ItemId, allowNull: true) as SObject
                        ?? throw new InvalidOperationException($"Could not resolve equipment defaults for '{source.ItemId}'.");

                fragility = template.Fragility;
                canBeGrabbed = template.CanBeGrabbed;
            }

            obj.Fragility = fragility;
            obj.CanBeGrabbed = canBeGrabbed;
            obj.modData.Remove(CustomObjectSpawnService.ProtectedKey);
            obj.modData.Remove(OriginalFlagsKey);
        }
    }
}
