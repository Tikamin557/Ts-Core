using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Network;
using StardewValley.Objects;
using System.Globalization;
using Ts_Core.Services.BigCraftableRelated;

namespace Ts_Core.Services.MapRelated.TsCoreTransferChest
{
    /// <summary>
    /// マップに設置する共有の転送箱と、自宅に到着する取り出し専用の受取箱を管理します。
    /// 実体と転送期限はバニラのChest及びmodDataに保存し、転送・生成・削除はホストのみが行います。
    /// </summary>
    internal static class TransferChestService
    {
        internal const string Property = "TsCoreTransferChest";
        private const string MessageProperty = Property + "Message";
        private const string LostMessageProperty = Property + "LostAndFoundMessage";
        internal const string AssetName = "Mods/Tikamin557.TsCore/TransferChest";
        private const string Prefix = "Tikamin557.TsCore/TransferChest/";
        private const string RoleKey = Prefix + "Role";
        private const string DestinationKey = Prefix + "Destination";
        private const string DelayKey = Prefix + "Delay";
        private const string DueKey = Prefix + "Due";
        private const string OverflowKey = Prefix + "Overflow";
        private const string NoticeType = "TransferChestNotice";
        private static readonly Point[] Directions = { new(0, 1), new(1, 0), new(-1, 0), new(0, -1) };
        private static readonly HashSet<string> Warnings = new(StringComparer.Ordinal);
        private static readonly List<PlacedChest> Tracked = new();
        private static readonly HashSet<GameLocation> RelevantLocations = new();
        private static IModHelper helper = null!;
        private static IMonitor monitor = null!;
        private static Texture2D? texture;
        private static bool textureFailed;
        private static bool refresh = true;
        internal static bool Ready { get; set; }

        private sealed record Definition(string Destination, int Days);
        private sealed record PlacedChest(GameLocation Location, Vector2 Tile, Chest Chest, bool Retired);
        public sealed class Notice
        {
            public string? Key { get; set; }
            public bool LostAndFound { get; set; }
        }

        //----------------------------------------
        // Initialization / Content
        //----------------------------------------

        internal static void Initialize(IModHelper modHelper, IMonitor modMonitor)
        {
            helper = modHelper;
            monitor = modMonitor;
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.Content.AssetsInvalidated += OnAssetsInvalidated;
            helper.Events.GameLoop.SaveLoaded += (_, _) => refresh = true;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.GameLoop.DayEnding += OnDayEnding;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Player.Warped += (_, _) => refresh = true;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                Tracked.Clear();
                RelevantLocations.Clear();
                Warnings.Clear();
                refresh = true;
            };
            helper.Events.Multiplayer.ModMessageReceived += OnMessageReceived;
        }

        private static bool IsHost => Context.IsWorldReady && Context.IsMainPlayer && Context.ScreenId == 0;

        private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (e.Name.LocaleCode == null && e.NameWithoutLocale.IsEquivalentTo(AssetName))
                e.LoadFromModFile<Texture2D>("assets/TransferChest/TransferChest.png", AssetLoadPriority.Low);
        }

        private static void OnAssetsInvalidated(object? sender, AssetsInvalidatedEventArgs e)
        {
            foreach (var name in e.NamesWithoutLocale)
            {
                if (name.IsEquivalentTo(AssetName))
                {
                    texture = null;
                    textureFailed = false;
                }
                if (name.Name.StartsWith("Maps/", StringComparison.OrdinalIgnoreCase))
                    refresh = true;
            }
        }

        internal static Texture2D? GetTexture()
        {
            if (textureFailed)
                return null;
            try
            {
                texture ??= helper.GameContent.Load<Texture2D>(AssetName);
                if (texture.Width != 96 || texture.Height != 32)
                    throw new InvalidOperationException("Transfer chest texture must be 96x32 pixels.");
                return texture;
            }
            catch (Exception ex)
            {
                textureFailed = true;
                Warn("texture", $"'{AssetName}': {ex.Message} The original chest image will be used.");
                return null;
            }
        }

        internal static bool IsSource(Chest chest) => chest.modData.TryGetValue(RoleKey, out string? role) && role == "Source";
        internal static bool IsReceiving(Chest chest) => chest.modData.TryGetValue(RoleKey, out string? role) && role == "Receiving";
        internal static bool IsTransferChest(Chest chest) => IsSource(chest) || IsReceiving(chest);

        /// <summary>収納ウインドウの案内文を、保存された箱の種類・設定日数から取得します。</summary>
        internal static string GetMenuDescription(Chest chest)
        {
            if (IsReceiving(chest))
                return helper.Translation.Get("transferChest.menu.receiving").ToString();

            if (chest.modData.TryGetValue(DelayKey, out string? delay) &&
                int.TryParse(delay, NumberStyles.None, CultureInfo.InvariantCulture, out int days))
            {
                if (days <= 1)
                    return helper.Translation.Get("transferChest.menu.nextDay").ToString();
                return helper.Translation.Get("transferChest.menu.days", new { days }).ToString();
            }

            return helper.Translation.Get("transferChest.menu.source").ToString();
        }
        private static bool Empty(Chest chest) => !chest.Items.Any(item => item != null && item.Stack > 0);
        private static bool IsPlaced(PlacedChest entry) =>
            entry.Location.Objects.TryGetValue(entry.Tile, out var obj) && ReferenceEquals(obj, entry.Chest);

        //----------------------------------------
        // Map property / Persistent chests
        //----------------------------------------

        [EventPriority(EventPriority.Low)]
        private static void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            if (!IsHost || !Ready)
                return;
            Refresh();
            Process();
        }

        private static void OnDayEnding(object? sender, DayEndingEventArgs e)
        {
            if (!IsHost || !Ready)
                return;
            if (refresh)
                Refresh();
            foreach (var entry in Tracked)
                if (IsPlaced(entry) && IsSource(entry.Chest) && !entry.Retired)
                    ObserveDeadline(entry.Chest);
        }

        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!IsHost || !Ready)
                return;
            // マップ更新・新規ロケーションのほか、CPの遅延更新や設置妨害の解消も再確認します。
            if (refresh)
                Refresh();
            else if (e.IsMultipleOf(600))
            {
                foreach (var location in RelevantLocations.ToArray())
                    TryRefreshLocation(location);
            }
            if (e.IsMultipleOf(15))
                Process();
        }

        /// <summary>実際のマップから定義を読み、既存のプレイヤー所有物を上書きせずに設置を調整します。</summary>
        private static void Refresh()
        {
            refresh = false;
            Tracked.Clear();
            RelevantLocations.Clear();
            Utility.ForEachLocation(location =>
            {
                TryRefreshLocation(location);
                return true;
            });
        }

        private static void TryRefreshLocation(GameLocation location)
        {
            try { RefreshLocation(location); }
            catch (Exception ex) { Warn("map:" + location.NameOrUniqueName, $"Could not refresh '{location.NameOrUniqueName}': {ex.Message}"); }
        }

        private static void RefreshLocation(GameLocation location)
        {
            if (location.Map == null)
                return;
            var definitions = ReadDefinitions(location);
            Tracked.RemoveAll(p => ReferenceEquals(p.Location, location));
            RelevantLocations.Remove(location);
            if (definitions.Count > 0)
                RelevantLocations.Add(location);
            foreach (var pair in location.Objects.Pairs.ToArray())
            {
                if (pair.Value is not Chest chest || !IsTransferChest(chest))
                    continue;
                bool retired = IsSource(chest) && (!definitions.TryGetValue(pair.Key, out var def) || !Matches(chest, def));
                Tracked.Add(new(location, pair.Key, chest, retired));
                RelevantLocations.Add(location);
            }
            foreach (var pair in definitions)
            {
                if (location.Objects.TryGetValue(pair.Key, out var existing))
                {
                    if (existing is not Chest chest || !IsSource(chest))
                        Warn($"blocked:{location.NameOrUniqueName}:{pair.Key}", $"'{location.NameOrUniqueName}' {pair.Key}: the transfer chest tile is occupied; no existing object will be removed.");
                    continue;
                }
                if (!CanPlace(location, pair.Key, receiving: false))
                {
                    Warn($"blocked:{location.NameOrUniqueName}:{pair.Key}", $"'{location.NameOrUniqueName}' {pair.Key}: the transfer chest tile is not safe for placement.");
                    continue;
                }
                var chestToPlace = Create(pair.Key, "Source", pair.Value.Destination);
                chestToPlace.modData[DelayKey] = pair.Value.Days.ToString(CultureInfo.InvariantCulture);
                location.Objects.Add(pair.Key, chestToPlace);
                Tracked.Add(new(location, pair.Key, chestToPlace, false));
            }
        }

        private static Dictionary<Vector2, Definition> ReadDefinitions(GameLocation location)
        {
            var result = new Dictionary<Vector2, Definition>();
            if (!location.Map.Properties.TryGetValue(Property, out var value))
                return result;
            foreach (string part in value.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] fields = part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length != 4 ||
                    !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out int x) ||
                    !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int y) ||
                    !int.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out int days) ||
                    !(fields[2].Equals("Valley", StringComparison.OrdinalIgnoreCase) || fields[2].Equals("Island", StringComparison.OrdinalIgnoreCase)))
                {
                    Warn($"definition:{location.NameOrUniqueName}:{part}", $"'{location.NameOrUniqueName}': invalid {Property} entry '{part}'. Expected X Y Valley|Island Days.");
                    continue;
                }
                if (!result.TryAdd(new Vector2(x, y), new(fields[2].Equals("Valley", StringComparison.OrdinalIgnoreCase) ? "Valley" : "Island", Math.Max(1, days))))
                    Warn($"duplicate:{location.NameOrUniqueName}:{x}:{y}", $"'{location.NameOrUniqueName}': duplicate {Property} tile {x},{y}; the first definition is used.");
            }
            return result;
        }

        private static bool Matches(Chest chest, Definition def) =>
            chest.modData.TryGetValue(DestinationKey, out string? dest) && dest == def.Destination &&
            chest.modData.TryGetValue(DelayKey, out string? delay) && int.TryParse(delay, out int days) && days == def.Days;

        private static Chest Create(Vector2 tile, string role, string destination)
        {
            var chest = new Chest(true, tile, "130");
            chest.modData[RoleKey] = role;
            chest.modData[DestinationKey] = destination;
            chest.lidFrameCount.Value = 5;
            chest.resetLidFrame();
            return chest;
        }

        //----------------------------------------
        // Deadline / Host authority
        //----------------------------------------

        /// <summary>最初の投入時だけ期限を設定し、空になった場合は次の荷物に備えて期限を解除します。</summary>
        private static void ObserveDeadline(Chest chest)
        {
            if (Empty(chest))
            {
                chest.modData.Remove(DueKey);
                chest.modData.Remove(OverflowKey);
                return;
            }
            if (chest.modData.TryGetValue(DueKey, out string? raw) && long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                return;
            if (chest.modData.TryGetValue(DelayKey, out string? delay) && int.TryParse(delay, out int days))
                chest.modData[DueKey] = ((long)Game1.Date.TotalDays + Math.Max(1, days)).ToString(CultureInfo.InvariantCulture);
        }

        // ホストの通常の収納操作直後にも記録します。ゲストの操作は同期後のホスト側で検出されます。
        internal static void ObserveInventory(Chest chest)
        {
            if (!IsHost || !IsSource(chest))
                return;
            try { ObserveDeadline(chest); }
            catch (Exception ex) { Warn("deadline:" + chest.Location?.NameOrUniqueName + ":" + chest.TileLocation, $"Could not update the transfer deadline: {ex.Message}"); }
        }

        private static void Process()
        {
            foreach (var entry in Tracked.ToArray())
            {
                if (!IsPlaced(entry))
                    continue;
                try
                {
                    if (IsReceiving(entry.Chest))
                    {
                        if (Empty(entry.Chest))
                            WithLock(entry.Chest.GetMutex(), () => RemoveReceiving(entry));
                        continue;
                    }
                    if (entry.Retired)
                    {
                        WithLock(entry.Chest.GetMutex(), () => Retire(entry));
                        continue;
                    }
                    ObserveDeadline(entry.Chest);
                    if (!Empty(entry.Chest) && entry.Chest.modData.TryGetValue(DueKey, out string? raw) &&
                        long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out long due) && due <= Game1.Date.TotalDays)
                        WithLock(entry.Chest.GetMutex(), () => Transfer(entry));
                }
                catch (Exception ex)
                {
                    Warn($"process:{entry.Location.NameOrUniqueName}:{entry.Tile}", $"Transfer chest at '{entry.Location.NameOrUniqueName}' {entry.Tile}: {ex}");
                }
            }
        }

        /// <summary>
        /// 他プレイヤーが開いている箱は変更しません。ホストのロック要求を通常のNetMutexで処理し、
        /// 遅延・競合の場合は次の更新で再試行します。非滞在ロケーションでもオンライン農夫全員を対象にします。
        /// </summary>
        private static void WithLock(NetMutex mutex, Action action)
        {
            var farmers = Game1.getOnlineFarmers();
            mutex.Update(farmers);
            if (mutex.IsLocked())
                return;
            bool active = true;
            try
            {
                mutex.RequestLock(() =>
                {
                    try { if (active && IsHost && mutex.IsLockHeld()) action(); }
                    finally { if (mutex.IsLockHeld()) mutex.ReleaseLock(); }
                });
                mutex.Update(farmers);
            }
            finally { active = false; }
        }

        //----------------------------------------
        // Transfer / Lost and found
        //----------------------------------------

        private static void Transfer(PlacedChest entry)
        {
            if (!IsPlaced(entry) || Empty(entry.Chest))
                return;
            var source = entry.Chest;
            if (!source.modData.TryGetValue(DestinationKey, out string? destination))
                return;
            GameLocation? home = GetHome(destination);
            if (home != null)
            {
                var receiver = home.Objects.Pairs
                    .Where(p => p.Value is Chest c && IsReceiving(c))
                    .Select(p => new PlacedChest(home, p.Key, (Chest)p.Value, false))
                    .FirstOrDefault(p => p.Chest.modData.TryGetValue(DestinationKey, out string? dest) && dest == destination);

                if (receiver == null && TryFindReceivingTile(home, out Vector2 tile))
                {
                    var chest = Create(tile, "Receiving", destination);
                    home.Objects.Add(tile, chest);
                    receiver = new(home, tile, chest, false);
                    Tracked.Add(receiver);
                    RelevantLocations.Add(home);
                }

                if (receiver != null)
                {
                    // 使用中の受取箱を落とし物扱いにせず、閉じられるまで待機します。
                    if (receiver.Chest.GetMutex().IsLocked())
                        return;
                    bool acquired = false;
                    WithLock(receiver.Chest.GetMutex(), () =>
                    {
                        if (!IsPlaced(receiver) || !IsPlaced(entry))
                            return;
                        acquired = true;
                        MoveIntoChest(source, receiver.Chest);
                    });
                    if (!acquired)
                        return;
                }
            }

            if (!Empty(source))
                MoveToLostAndFound(source);
            if (!Empty(source))
                return;
            bool lost = source.modData.ContainsKey(OverflowKey);
            source.modData.Remove(DueKey);
            source.modData.Remove(OverflowKey);
            Notify(entry.Location, lost);
        }

        /// <summary>収納上限までは既存のスタックに加え、残りを空きスロットに移します。アイテムは再生成しません。</summary>
        private static void MoveIntoChest(Chest source, Chest target)
        {
            int capacity = target.GetActualCapacity();
            for (int i = 0; i < source.Items.Count;)
            {
                var item = source.Items[i];
                if (item == null || item.Stack <= 0)
                {
                    i++;
                    continue;
                }
                bool removed = false;
                foreach (var existing in target.Items.ToArray())
                {
                    if (existing == null || !existing.canStackWith(item) || !SameModData(existing, item))
                        continue;
                    int moved = Math.Min(item.Stack, Math.Max(0, existing.maximumStackSize() - existing.Stack));
                    if (moved <= 0)
                        continue;
                    int before = existing.Stack;
                    existing.Stack = before + moved;
                    try
                    {
                        if (moved == item.Stack)
                        {
                            source.Items.RemoveAt(i);
                            removed = true;
                            break;
                        }
                        item.Stack -= moved;
                    }
                    catch
                    {
                        existing.Stack = before;
                        throw;
                    }
                }
                if (removed)
                    continue;
                int slot = -1;
                for (int j = 0; j < Math.Min(capacity, target.Items.Count); j++)
                    if (target.Items[j] == null) { slot = j; break; }
                if (slot < 0 && target.Items.Count >= capacity)
                {
                    i++;
                    continue;
                }
                if (slot >= 0)
                    target.Items[slot] = item;
                else
                    target.Items.Add(item);
                try { source.Items.RemoveAt(i); }
                catch
                {
                    if (slot >= 0) target.Items[slot] = null!;
                    else target.Items.RemoveAt(target.Items.Count - 1);
                    throw;
                }
            }
        }

        private static bool SameModData(Item a, Item b) =>
            a.modData.Count() == b.modData.Count() && a.modData.Pairs.All(p => b.modData.TryGetValue(p.Key, out string? v) && v == p.Value);

        /// <summary>ルイスの家の標準落とし物BOXに、受取箱に収まらない実アイテムを移動します。</summary>
        private static void MoveToLostAndFound(Chest source)
        {
            var team = Game1.MasterPlayer.team;
            WithLock(team.returnedDonationsMutex, () =>
            {
                for (int i = 0; i < source.Items.Count;)
                {
                    var item = source.Items[i];
                    if (item == null || item.Stack <= 0)
                    {
                        i++;
                        continue;
                    }
                    team.returnedDonations.Add(item);
                    try { source.Items.RemoveAt(i); }
                    catch
                    {
                        team.returnedDonations.Remove(item);
                        throw;
                    }
                    source.modData[OverflowKey] = "T";
                    team.newLostAndFoundItems.Value = true;
                }
            });
        }

        private static void Retire(PlacedChest entry)
        {
            if (!IsPlaced(entry))
                return;
            bool hadItems = !Empty(entry.Chest) || entry.Chest.modData.ContainsKey(OverflowKey);
            if (!Empty(entry.Chest))
                MoveToLostAndFound(entry.Chest);
            if (!Empty(entry.Chest))
                return;
            entry.Location.Objects.Remove(entry.Tile);
            refresh = true;
            if (hadItems)
                Notify(entry.Location, true);
        }

        private static void RemoveReceiving(PlacedChest entry)
        {
            if (!IsPlaced(entry) || !Empty(entry.Chest))
                return;
            entry.Location.Objects.Remove(entry.Tile);
            entry.Location.playSound("barrelBreak");
        }

        //----------------------------------------
        // Destination / Safe placement
        //----------------------------------------

        private static GameLocation? GetHome(string destination)
        {
            if (destination == "Valley")
                return Utility.getHomeOfFarmer(Game1.MasterPlayer);
            if (destination == "Island" && Game1.getLocationFromName("IslandWest") is IslandWest west && west.farmhouseRestored.Value)
                return Game1.getLocationFromName("IslandFarmHouse");
            return null;
        }

        private static bool InBounds(GameLocation location, Point p)
        {
            var back = location.Map?.GetLayer("Back");
            return back != null && p.X >= 0 && p.Y >= 0 && p.X < back.LayerWidth && p.Y < back.LayerHeight &&
                back.Tiles[p.X, p.Y] != null;
        }

        private static bool HasTile(GameLocation location, Point p, string layerName)
        {
            var layer = location.Map?.GetLayer(layerName);
            return layer != null && p.X >= 0 && p.Y >= 0 && p.X < layer.LayerWidth && p.Y < layer.LayerHeight && layer.Tiles[p.X, p.Y] != null;
        }

        private static bool Walkable(GameLocation location, Point p)
        {
            var tile = new Vector2(p.X, p.Y);
            return InBounds(location, p) && location.isTilePassable(tile) && !location.isWaterTile(p.X, p.Y) &&
                !location.Objects.ContainsKey(tile) && !location.terrainFeatures.ContainsKey(tile) &&
                !location.IsTileOccupiedBy(tile, CollisionMask.All & ~(CollisionMask.Farmers | CollisionMask.Characters), CollisionMask.All, false) &&
                !location.resourceClumps.Any(c => c.occupiesTile(p.X, p.Y)) &&
                !BigCraftableExtensionCollisionService.TryGetCollisionObject(location, tile, out _);
        }

        private static bool CanPlace(GameLocation location, Vector2 tile, bool receiving)
        {
            Point p = tile.ToPoint();
            if (!Walkable(location, p) || HasTile(location, p, "Buildings") ||
                HasTile(location, p, "Front") || HasTile(location, p, "AlwaysFront") ||
                location.IsTileOccupiedBy(tile, CollisionMask.All, CollisionMask.None, false) ||
                location.warps.Any(w => w.X == p.X && w.Y == p.Y))
                return false;
            if (location.farmers.Any(f => f.TilePoint == p))
                return false;
            return !receiving || location.isTilePlaceable(tile);
        }

        /// <summary>
        /// 入口から到達可能な床のうち、入口・ワープ・家具等と重ならず、他の床への通路も塞がない位置を選びます。
        /// 通れる場所がない場合は設置を行わず、標準の落とし物BOXに任せます。
        /// </summary>
        private static bool TryFindReceivingTile(GameLocation home, out Vector2 tile)
        {
            tile = default;
            Point entry;
            if (home is FarmHouse farmhouse)
                entry = farmhouse.getEntryLocation();
            else if (home.TryGetMapPropertyAs("EntryLocation", out Point mapEntry, false))
                entry = mapEntry;
            else if (Game1.getLocationFromName("IslandWest") is IslandWest west &&
                west.warps.FirstOrDefault(w => w.TargetName == home.NameOrUniqueName) is Warp incoming)
                entry = new Point(incoming.TargetX, incoming.TargetY);
            else
            {
                var warp = home.warps.FirstOrDefault(w => w.TargetName == "IslandWest");
                if (warp == null)
                    return false;
                var exit = new Point(warp.X, warp.Y);
                // 島の家では出入口のWarpに隣接する屋内床から探します。
                var candidates = Directions.Select(d => exit + d).Where(p => Walkable(home, p)).ToArray();
                if (candidates.Length == 0)
                    return false;
                entry = candidates.OrderBy(p => p.Y).First();
            }

            if (!Walkable(home, entry))
                return false;

            // 到達可能な床を先にキャッシュし、候補を塞いだ状態でも到達範囲が減らないことを検証します。
            var reachable = Flood(home, entry);
            var candidatesNearEntry = reachable
                .Where(p => p != entry && Math.Abs(p.X - entry.X) + Math.Abs(p.Y - entry.Y) <= 12)
                .OrderBy(p => Math.Abs(p.X - entry.X) + Math.Abs(p.Y - entry.Y))
                .ThenBy(p => p.Y).ThenBy(p => p.X);
            foreach (var p in candidatesNearEntry)
            {
                var position = new Vector2(p.X, p.Y);
                if (!CanPlace(home, position, receiving: true) ||
                    home.warps.Any(w => Math.Abs(w.X - p.X) + Math.Abs(w.Y - p.Y) <= 1))
                    continue;
                if (ReachableWithout(reachable, entry, p) != reachable.Count - 1)
                    continue;
                tile = position;
                return true;
            }
            return false;
        }

        private static HashSet<Point> Flood(GameLocation home, Point entry)
        {
            var result = new HashSet<Point> { entry };
            var queue = new Queue<Point>();
            queue.Enqueue(entry);
            while (queue.TryDequeue(out var p))
                foreach (var d in Directions)
                {
                    var next = p + d;
                    if (!result.Contains(next) && Walkable(home, next))
                    {
                        result.Add(next);
                        queue.Enqueue(next);
                    }
                }
            return result;
        }

        private static int ReachableWithout(HashSet<Point> reachable, Point entry, Point blocked)
        {
            var seen = new HashSet<Point> { entry };
            var queue = new Queue<Point>();
            queue.Enqueue(entry);
            while (queue.TryDequeue(out var p))
                foreach (var d in Directions)
                {
                    var next = p + d;
                    if (next != blocked && reachable.Contains(next) && seen.Add(next))
                        queue.Enqueue(next);
                }
            return seen.Count;
        }

        //----------------------------------------
        // Notification / Localization
        //----------------------------------------

        private static void Notify(GameLocation location, bool lost)
        {
            string property = lost ? LostMessageProperty : MessageProperty;
            string? key = location.Map != null && location.Map.Properties.TryGetValue(property, out var value) ? value.ToString().Trim() : null;
            var notice = new Notice { Key = key, LostAndFound = lost };
            ShowNotice(notice);
            if (Context.IsMultiplayer)
                helper.Multiplayer.SendMessage(notice, NoticeType, new[] { "Tikamin557.TsCore" });
        }

        private static void OnMessageReceived(object? sender, ModMessageReceivedEventArgs e)
        {
            if (Context.IsWorldReady && e.FromModID == "Tikamin557.TsCore" && e.Type == NoticeType &&
                e.FromPlayerID == Game1.MasterPlayer.UniqueMultiplayerID && !Context.IsMainPlayer)
                ShowNotice(e.ReadAs<Notice>());
        }

        private static void ShowNotice(Notice notice)
        {
            string? message = null;
            if (!string.IsNullOrWhiteSpace(notice.Key))
            {
                try { message = Game1.content.LoadStringReturnNullIfNotFound("Strings\\StringsFromMaps:" + notice.Key); }
                catch (Exception ex) { Warn("message:" + notice.Key, $"Could not load notification '{notice.Key}': {ex.Message}"); }
                if (string.IsNullOrWhiteSpace(message))
                    Warn("message:" + notice.Key, $"Unknown Strings/StringsFromMaps notification key '{notice.Key}'; using the default.");
            }
            if (string.IsNullOrWhiteSpace(message))
                message = helper.Translation.Get(notice.LostAndFound ? "transferChest.lostAndFound" : "transferChest.delivered").ToString();
            Game1.showGlobalMessage(message);
        }

        private static void Warn(string key, string message)
        {
            if (Warnings.Add(key))
                monitor.Log($"[TransferChest] {message}", LogLevel.Warn);
        }
    }
}
