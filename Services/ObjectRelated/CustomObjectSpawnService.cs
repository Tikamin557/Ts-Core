using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Ts_Core.Models.ObjectRelated;
using Ts_Core.Services.BigCraftableRelated;
using xTile.Layers;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>
    /// 毎朝、登録されたエリアに指定Objectを生成します。
    /// 既存の配置は変更せず、ホストのみが生成処理を行います。
    /// </summary>
    internal static class CustomObjectSpawnService
    {
        private static IMonitor monitor = null!;

        // Idsは全季節の現存数判定用、SpawnIdsは当日の生成抽選用です。
        private sealed record SpawnItem(string Name, string[] Ids, string[] SpawnIds, double Weight, int? MaxCount);
        private sealed record SpawnArea(Rectangle Bounds, HashSet<string>? Types,
            int? MaxCount, List<CustomObjectSpawnAmountModel> Amounts, List<SpawnItem> Items);
        private sealed record AreaState(SpawnArea Area, Dictionary<string, int> Counts);

        //----------------------------------------
        // Initialization / DayStarted
        //----------------------------------------

        /// <summary>生成処理を登録します。</summary>
        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
        }

        /// <summary>CPの当日分の更新後に、現在の定義を取得して生成します。</summary>
        [EventPriority(EventPriority.Low)]
        private static void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            Dictionary<string, CustomObjectSpawnModel> definitions;
            try
            {
                definitions = Game1.content.Load<Dictionary<string, CustomObjectSpawnModel>>(
                    CustomObjectSpawnDataService.AssetName);
            }
            catch (Exception ex)
            {
                monitor.Log($"Could not load {CustomObjectSpawnDataService.AssetName}: {ex}", LogLevel.Warn);
                return;
            }

            foreach (var pair in definitions)
            {
                try
                {
                    SpawnDefinition(pair.Key, pair.Value);
                }
                catch (Exception ex)
                {
                    monitor.Log($"CustomObjectSpawns '{pair.Key}' failed: {ex}", LogLevel.Warn);
                }
            }
        }

        //----------------------------------------
        // Definition / Area validation
        //----------------------------------------

        /// <summary>ロケーションを取得し、各エリアを定義順に処理します。</summary>
        private static void SpawnDefinition(string id, CustomObjectSpawnModel? definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Location) ||
                definition.MaxCount < 0 || definition.Areas == null || definition.Areas.Count == 0)
            {
                Warn(id, "Invalid location, MaxCount or Areas.");
                return;
            }

            GameLocation? location = Game1.getLocationFromName(definition.Location);
            Layer? back = location?.Map?.GetLayer("Back");
            if (location == null || back == null)
                return;

            Season season = location.GetSeason();
            var areas = new List<(int Index, SpawnArea Area)>();
            for (int i = 0; i < definition.Areas.Count; i++)
            {
                try
                {
                    SpawnArea? area = PrepareArea($"{id}/Areas[{i}]", definition.Areas[i], back, season);
                    if (area != null)
                        areas.Add((i, area));
                }
                catch (Exception ex)
                {
                    Warn($"{id}/Areas[{i}]", ex.Message);
                }
            }

            var allIds = new HashSet<string>(areas.SelectMany(p => p.Area.Items).SelectMany(p => p.Ids), StringComparer.Ordinal);
            int remaining = GetRemaining(definition.MaxCount,
                location.Objects.Pairs.Count(p => allIds.Contains(p.Value.QualifiedItemId)));

            // 重複エリアについても、各エリアの上限が維持されるように現存数を共有します。
            var states = areas.Select(p => new AreaState(p.Area,
                p.Area.Items.SelectMany(item => item.Ids).Distinct(StringComparer.Ordinal)
                    .ToDictionary(itemId => itemId, _ => 0, StringComparer.Ordinal))).ToList();
            foreach (var pair in location.Objects.Pairs)
            {
                foreach (AreaState state in states)
                {
                    if (state.Area.Bounds.Contains((int)pair.Key.X, (int)pair.Key.Y) &&
                        state.Counts.ContainsKey(pair.Value.QualifiedItemId))
                    {
                        state.Counts[pair.Value.QualifiedItemId]++;
                    }
                }
            }

            for (int i = 0; i < areas.Count; i++)
            {
                var entry = areas[i];
                if (remaining == 0)
                    break;
                try
                {
                    SpawnInArea(location, states[i], states, ref remaining);
                }
                catch (Exception ex)
                {
                    Warn($"{id}/Areas[{entry.Index}]", ex.Message);
                }
            }
        }

        /// <summary>範囲をマップ内に制限し、無効な数値・Object名称を除外します。</summary>
        private static SpawnArea? PrepareArea(string id, CustomObjectSpawnAreaModel? area, Layer back, Season season)
        {
            if (area == null || area.MaxCount < 0 || area.SpawnAmounts == null || area.Items == null)
            {
                Warn(id, "Invalid area, MaxCount, SpawnAmounts or Items.");
                return null;
            }

            int specified = new[] { area.StartX, area.StartY, area.EndX, area.EndY }.Count(p => p.HasValue);
            if (specified != 0 && specified != 4)
            {
                Warn(id, "Specify all four area coordinates, or omit all four.");
                return null;
            }

            int x1 = Math.Max(0, area.StartX ?? 0);
            int y1 = Math.Max(0, area.StartY ?? 0);
            int x2 = Math.Min(back.LayerWidth - 1, area.EndX ?? (back.LayerWidth - 1));
            int y2 = Math.Min(back.LayerHeight - 1, area.EndY ?? (back.LayerHeight - 1));
            if (x1 > x2 || y1 > y2)
            {
                Warn(id, "Area is empty, reversed or outside the map.");
                return null;
            }

            var amounts = area.SpawnAmounts.Where(p => p != null && p.Amount >= 0 && IsValidWeight(p.Weight)).ToList();
            if (amounts.Count != area.SpawnAmounts.Count)
                Warn(id, "Ignored invalid SpawnAmounts entries.");
            if (!amounts.Any(p => p.Weight > 0))
            {
                Warn(id, "SpawnAmounts has no positive weight.");
                return null;
            }

            var items = new List<SpawnItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in area.Items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Item) || !IsValidWeight(item.Weight) || item.MaxCount < 0)
                {
                    Warn(id, "Ignored invalid Items entry.");
                    continue;
                }

                // グループは1つのウェイト候補として扱い、各IDの破壊可否を個別に検証します。
                string name = item.Item.Trim();
                var resolved = CustomObjectNameService.Resolve(name);
                if (resolved.Count == 0)
                {
                    Warn(id, $"Unknown spawn Item '{name}'. Use a supported Object name.");
                    continue;
                }
                if (!seen.Add(name))
                {
                    Warn(id, $"Duplicate Item '{name}' ignored.");
                    continue;
                }

                var ids = new List<string>();
                foreach (string itemId in resolved)
                {
                    if (CustomObjectNameService.IsSupportedId(itemId))
                        ids.Add(itemId);
                    else
                        Warn(id, $"Unsupported spawn Item '{name}' ({itemId}). Only breakable stones, weeds and twigs are supported.");
                }
                if (ids.Count > 0)
                    items.Add(new SpawnItem(name, ids.ToArray(),
                        CustomObjectNameService.GetSpawnIds(name, season, ids), item.Weight, item.MaxCount));
            }
            if (!items.Any(p => p.Weight > 0))
            {
                Warn(id, "Items has no valid positive-weight Object.");
                return null;
            }

            var types = area.AllowedTileTypes == null ? null : new HashSet<string>(
                area.AllowedTileTypes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()),
                StringComparer.Ordinal);
            return new SpawnArea(new Rectangle(x1, y1, x2 - x1 + 1, y2 - y1 + 1), types, area.MaxCount, amounts, items);
        }

        //----------------------------------------
        // Count / Weighted selection / Spawn
        //----------------------------------------

        /// <summary>対象Objectの現存数を確認し、空きタイルに1個ずつ抽選して生成します。</summary>
        private static void SpawnInArea(GameLocation location, AreaState state,
            List<AreaState> allStates, ref int locationRemaining)
        {
            SpawnArea area = state.Area;
            var counts = state.Counts;
            // 冬など、季節に合う生成候補がない場合は正常にスキップします。
            if (!area.Items.Any(p => p.Weight > 0 && p.SpawnIds.Length > 0))
                return;

            int amount = Math.Min(PickWeighted(area.Amounts, p => p.Weight).Amount,
                Math.Min(locationRemaining, GetRemaining(area.MaxCount, counts.Values.Sum())));
            if (amount <= 0)
                return;

            var candidates = new List<Vector2>();
            for (int y = area.Bounds.Top; y < area.Bounds.Bottom; y++)
            for (int x = area.Bounds.Left; x < area.Bounds.Right; x++)
            {
                var tile = new Vector2(x, y);
                if (CanSpawnAt(location, tile, area.Types))
                    candidates.Add(tile);
            }

            for (int spawned = 0; spawned < amount && candidates.Count > 0;)
            {
                var available = area.Items.Where(p => p.Weight > 0 && p.SpawnIds.Length > 0 && GetRemaining(p.MaxCount, CountItem(state, p)) > 0).ToList();
                if (available.Count == 0)
                    break;

                int index = Game1.random.Next(candidates.Count);
                Vector2 tile = candidates[index];
                candidates[index] = candidates[^1];
                candidates.RemoveAt(candidates.Count - 1);
                // 他のObject追加処理によって占有された場合にも上書きしません。
                if (!CanSpawnAt(location, tile, area.Types))
                    continue;

                // 範囲が重複する場合は、他のエリアの上限も超えないItemだけを抽選します。
                var overlapping = allStates.Where(p => p.Area.Bounds.Contains((int)tile.X, (int)tile.Y)).ToList();
                // 先に名称を抽選し、その後に現在の上限を満たす外見を均等抽選します。
                // 個別名称とグループ名称が重複しても、該当する全上限を守ります。
                var choices = available.Select(p => (Item: p, Ids: p.SpawnIds
                    .Where(itemId => overlapping.All(other => CanAddItem(other, itemId))).ToArray()))
                    .Where(p => p.Ids.Length > 0).ToList();
                if (choices.Count == 0)
                    continue;

                var selected = PickWeighted(choices, p => p.Item.Weight);
                string itemId = selected.Ids.Length == 1 ? selected.Ids[0] :
                    selected.Ids[Game1.random.Next(selected.Ids.Length)];
                if (ItemRegistry.Create(itemId, allowNull: true) is not SObject obj ||
                    !CustomObjectNameService.IsSupported(obj, itemId))
                    continue;

                obj.TileLocation = tile;
                location.Objects.Add(tile, obj);
                foreach (AreaState other in overlapping)
                {
                    if (other.Counts.ContainsKey(itemId))
                        other.Counts[itemId]++;
                }
                locationRemaining--;
                spawned++;
            }
        }

        /// <summary>グループに含まれる全IDの現存数を合計します。</summary>
        private static int CountItem(AreaState state, SpawnItem item) =>
            item.Ids.Sum(id => state.Counts[id]);

        /// <summary>対象IDに関係するエリア上限と全名称の個別上限を確認します。</summary>
        private static bool CanAddItem(AreaState state, string id)
        {
            if (!state.Counts.ContainsKey(id))
                return true;
            return GetRemaining(state.Area.MaxCount, state.Counts.Values.Sum()) > 0 &&
                state.Area.Items.Where(p => p.Ids.Contains(id, StringComparer.Ordinal))
                    .All(p => GetRemaining(p.MaxCount, CountItem(state, p)) > 0);
        }

        /// <summary>省略された上限は無制限として扱います。</summary>
        private static int GetRemaining(int? limit, int current) => limit.HasValue ? Math.Max(0, limit.Value - current) : int.MaxValue;

        private static bool IsValidWeight(double weight) => double.IsFinite(weight) && weight >= 0;

        /// <summary>最大ウェイトで正規化し、合計が100でなくても相対確率で抽選します。</summary>
        private static T PickWeighted<T>(IReadOnlyList<T> options, Func<T, double> weight)
        {
            double max = options.Max(weight);
            double total = options.Sum(p => weight(p) / max);
            double roll = Game1.random.NextDouble() * total;
            T last = options.First(p => weight(p) > 0);
            foreach (T option in options)
            {
                if (weight(option) <= 0)
                    continue;
                last = option;
                roll -= weight(option) / max;
                if (roll < 0)
                    return option;
            }
            return last;
        }

        //----------------------------------------
        // Map / Occupancy checks
        //----------------------------------------

        /// <summary>Back系のタイルだけが存在し、既存の配置や水と衝突しない座標を許可します。</summary>
        private static bool CanSpawnAt(GameLocation location, Vector2 tile, HashSet<string>? types)
        {
            int x = (int)tile.X;
            int y = (int)tile.Y;
            Layer? back = location.Map.GetLayer("Back");
            if (back == null || !HasTile(back, x, y))
                return false;

            foreach (Layer layer in location.Map.Layers)
            {
                if (!IsBackLayer(layer.Id) && HasTile(layer, x, y))
                    return false;
            }

            if (types != null && !types.Contains("All", StringComparer.OrdinalIgnoreCase))
            {
                string? type = location.doesTileHaveProperty(x, y, "Type", "Back");
                if (!types.Contains(type ?? "None"))
                    return false;
            }

            if (location.isWaterTile(x, y) ||
                location.doesTileHaveProperty(x, y, "Water", "Back") != null ||
                !location.isTilePassable(tile) ||
                location.objects.ContainsKey(tile) || location.terrainFeatures.ContainsKey(tile) ||
                location.IsTileOccupiedBy(tile, CollisionMask.All, CollisionMask.None, false) ||
                location.resourceClumps.Any(p => p.occupiesTile(x, y)) ||
                (location is StardewValley.Locations.Forest forest && forest.obsolete_log?.occupiesTile(x, y) == true) ||
                BigCraftableExtensionCollisionService.TryGetCollisionObject(location, tile, out _))
            {
                return false;
            }

            return true;
        }

        private static bool HasTile(Layer layer, int x, int y) =>
            x >= 0 && y >= 0 && x < layer.LayerWidth && y < layer.LayerHeight && layer.Tiles[x, y] != null;

        /// <summary>Back、Back2、Back-1など、Backまたは数字付きBackレイヤーを判定します。</summary>
        private static bool IsBackLayer(string id)
        {
            if (id == "Back")
                return true;
            if (!id.StartsWith("Back", StringComparison.Ordinal))
                return false;
            string suffix = id.Substring(4);
            if (suffix.StartsWith("-", StringComparison.Ordinal))
                suffix = suffix.Substring(1);
            return suffix.Length > 0 && suffix.All(c => c >= '0' && c <= '9');
        }

        private static void Warn(string id, string message) =>
            monitor.Log($"CustomObjectSpawns '{id}': {message}", LogLevel.Warn);
    }
}
