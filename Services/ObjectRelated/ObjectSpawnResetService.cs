using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;
using StardewValley.TerrainFeatures;
using System.Globalization;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>
    /// リセット時期を指定して生成した実体だけを、指定日の前夜に削除します。
    /// 生成元の位置と実体を照合し、回収後に設置された別のObjectは削除しません。
    /// </summary>
    internal static class ObjectSpawnResetService
    {
        private const string ResetKey = "Tikamin557.TsCore/ObjectSpawnReset";
        private const string LegacyResetKey = "Tikamin557.TsCore/DailyObjectSpawnReset";

        internal enum Timing { None, Daily, Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday, Seasonal }
        private static IMonitor monitor = null!;
        private static bool loaded;

        private sealed record ResetEntry(GameLocation Location, Vector2 Tile, int DueDay, string Marker);
        private static readonly Dictionary<SObject, ResetEntry> objects = new(ReferenceEqualityComparer.Instance);
        private static readonly Dictionary<ResourceClump, ResetEntry> clumps = new(ReferenceEqualityComparer.Instance);

        //----------------------------------------
        // Initialization / Save restoration
        //----------------------------------------

        /// <summary>途中保存からの読込と、回収・再配置時のマーカー解除を登録します。</summary>
        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.World.ObjectListChanged += OnObjectListChanged;
            helper.Events.Player.InventoryChanged += OnInventoryChanged;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                if (Context.ScreenId != 0)
                    return;
                loaded = false;
                objects.Clear();
                clumps.Clear();
            };
        }

        /// <summary>途中保存された対象の生成元を復元します。未記録の既存Objectは取り込みません。</summary>
        private static void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            objects.Clear();
            clumps.Clear();
            Utility.ForEachLocation(location =>
            {
                foreach (var pair in location.Objects.Pairs)
                {
                    if (TryRestore(location, pair.Key, pair.Value.modData, out var entry))
                        objects[pair.Value] = entry!;
                }

                foreach (ResourceClump clump in location.resourceClumps)
                {
                    if (TryRestore(location, clump.Tile, clump.modData, out var entry))
                        clumps[clump] = entry!;
                }
                return true;
            }, true, false);
            loaded = true;
        }

        /// <summary>日付・元位置が一致する保存済みマーカーだけを採用し、beta.2のマーカーはDailyとして移行します。</summary>
        private static bool TryRestore(GameLocation location, Vector2 tile, ModDataDictionary data, out ResetEntry? entry)
        {
            entry = null;
            bool legacy = !data.TryGetValue(ResetKey, out string? marker);
            if (legacy && !data.TryGetValue(LegacyResetKey, out marker))
                return false;

            if (marker != null)
            {
                string[] parts = marker.Split(':', legacy ? 4 : 5);
                if (parts.Length == (legacy ? 4 : 5) &&
                    int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day) &&
                    day >= 0 && day <= Game1.Date.TotalDays && day < int.MaxValue &&
                    int.TryParse(parts[legacy ? 1 : 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x) &&
                    int.TryParse(parts[legacy ? 2 : 3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) &&
                    tile == new Vector2(x, y) && parts[^1] == location.NameOrUniqueName)
                {
                    int due = day + 1;
                    if ((legacy || int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out due)) &&
                        due > day && (long)due - day <= 28)
                    {
                        // 旧マーカーの日付は生成日であり、翌朝が期限です。
                        if (legacy)
                            data[ResetKey] = marker = FormatMarker(day, due, tile, location);
                        data.Remove(LegacyResetKey);
                        entry = new ResetEntry(location, tile, due, marker);
                        return true;
                    }
                }
            }

            ClearMarkers(data);
            return false;
        }

        //----------------------------------------
        // Schedule
        //----------------------------------------

        /// <summary>文字列の設定値を解析します。未指定はNone、WeeklyはMonday、MonthlyはSeasonalと同義です。</summary>
        internal static bool TryParseTiming(string? value, out Timing timing)
        {
            timing = value?.Trim().ToUpperInvariant() switch
            {
                null or "NONE" => Timing.None,
                "DAILY" => Timing.Daily,
                "WEEKLY" or "MONDAY" => Timing.Monday,
                "TUESDAY" => Timing.Tuesday,
                "WEDNESDAY" => Timing.Wednesday,
                "THURSDAY" => Timing.Thursday,
                "FRIDAY" => Timing.Friday,
                "SATURDAY" => Timing.Saturday,
                "SUNDAY" => Timing.Sunday,
                "MONTHLY" or "SEASONAL" => Timing.Seasonal,
                _ => (Timing)(-1)
            };
            if (timing != (Timing)(-1))
                return true;
            timing = Timing.None;
            return false;
        }

        /// <summary>生成日より後の最初のリセット日を求めます。TotalDaysは春1日を0とする28日制です。</summary>
        internal static int GetNextResetDay(int day, Timing timing)
        {
            if (timing == Timing.Daily)
                return checked(day + 1);
            if (timing == Timing.Seasonal)
                return checked(day + 28 - day % 28);

            // 毎週月曜日=0、日曜日=6。指定曜日当日の生成物は次週まで保持します。
            int target = timing switch
            {
                Timing.Monday => 0,
                Timing.Tuesday => 1,
                Timing.Wednesday => 2,
                Timing.Thursday => 3,
                Timing.Friday => 4,
                Timing.Saturday => 5,
                Timing.Sunday => 6,
                _ => throw new ArgumentOutOfRangeException(nameof(timing))
            };
            int delta = (target - day % 7 + 7) % 7;
            return checked(day + (delta == 0 ? 7 : delta));
        }

        private static string FormatMarker(int day, int due, Vector2 tile, GameLocation location)
            => FormattableString.Invariant($"{day}:{due}:{(int)tile.X}:{(int)tile.Y}:{location.NameOrUniqueName}");

        private static bool HasAnyMarker(ModDataDictionary data)
            => data.ContainsKey(ResetKey) || data.ContainsKey(LegacyResetKey);

        private static void ClearMarkers(ModDataDictionary data)
        {
            data.Remove(ResetKey);
            data.Remove(LegacyResetKey);
        }

        //----------------------------------------
        // Spawn ownership
        //----------------------------------------

        private static ResetEntry CreateEntry(GameLocation location, Vector2 tile, ModDataDictionary data, Timing timing)
        {
            int day = Game1.Date.TotalDays;
            int due = GetNextResetDay(day, timing);
            string marker = FormatMarker(day, due, tile, location);
            data[ResetKey] = marker;
            return new ResetEntry(location, tile, due, marker);
        }

        /// <summary>配置成功後の通常Objectを記録します。</summary>
        internal static void Track(GameLocation location, Vector2 tile, SObject obj, Timing timing)
            => objects[obj] = CreateEntry(location, tile, obj.modData, timing);

        /// <summary>配置成功後の大型資源を記録します。</summary>
        internal static void Track(GameLocation location, ResourceClump clump, Timing timing)
            => clumps[clump] = CreateEntry(location, clump.Tile, clump.modData, timing);

        /// <summary>回収・移動で元の配置を離れた実体や、新たに配置されたコピーを対象外にします。</summary>
        private static void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
        {
            if (!loaded || !Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            foreach (var pair in e.Removed)
            {
                if (objects.TryGetValue(pair.Value, out var entry) &&
                    ReferenceEquals(entry.Location, e.Location) && entry.Tile == pair.Key &&
                    !IsOriginalObject(pair.Value, entry))
                {
                    objects.Remove(pair.Value);
                    ClearMarkers(pair.Value.modData);
                }
            }

            foreach (var pair in e.Added)
            {
                if (!HasAnyMarker(pair.Value.modData))
                    continue;
                if (objects.TryGetValue(pair.Value, out var entry) &&
                    ReferenceEquals(entry.Location, e.Location) && entry.Tile == pair.Key)
                    continue;

                objects.Remove(pair.Value);
                ClearMarkers(pair.Value.modData);
            }
        }

        /// <summary>拾ったアイテムのコピーにマーカーが引き継がれた場合も、所持品から取り除きます。</summary>
        private static void OnInventoryChanged(object? sender, InventoryChangedEventArgs e)
        {
            if (!e.IsLocalPlayer)
                return;
            foreach (Item item in e.Added)
                if (HasAnyMarker(item.modData))
                    ClearMarkers(item.modData);
        }

        private static bool IsOriginalObject(SObject obj, ResetEntry entry)
            => entry.Location.Objects.TryGetValue(entry.Tile, out var current) && ReferenceEquals(current, obj);

        private static bool HasMarker(ModDataDictionary data, ResetEntry entry)
            => data.TryGetValue(ResetKey, out string? marker) && marker == entry.Marker;

        //----------------------------------------
        // Scheduled cleanup
        //----------------------------------------

        /// <summary>破壊・ドロップ処理を呼ばずに期限切れの生成物を取り除きます。</summary>
        internal static void RemoveExpired(bool dayEnding)
        {
            if (!Context.IsMainPlayer || Context.ScreenId != 0)
                return;

            long cutoff = (long)Game1.Date.TotalDays + (dayEnding ? 1 : 0);
            foreach (var pair in objects.ToArray())
            {
                SObject obj = pair.Key;
                ResetEntry entry = pair.Value;
                try
                {
                    if (HasMarker(obj.modData, entry) && IsOriginalObject(obj, entry))
                    {
                        if (entry.DueDay > cutoff)
                            continue;

                        // performRemoveActionは一部の設備でアイテムを放出するため呼ばず、光源だけを整理します。
                        if (obj.lightSource is { } light)
                            entry.Location.removeLightSource(light.Id);
                        entry.Location.Objects.Remove(entry.Tile);
                    }

                    ClearMarkers(obj.modData);
                    objects.Remove(obj);
                }
                catch (Exception ex)
                {
                    monitor.Log($"CustomObjectSpawns: scheduled reset failed in '{entry.Location.NameOrUniqueName}' at {entry.Tile}: {ex}", LogLevel.Warn);
                }
            }

            foreach (var pair in clumps.ToArray())
            {
                ResourceClump clump = pair.Key;
                ResetEntry entry = pair.Value;
                try
                {
                    if (HasMarker(clump.modData, entry) && clump.Tile == entry.Tile &&
                        entry.Location.resourceClumps.Any(current => ReferenceEquals(current, clump)))
                    {
                        if (entry.DueDay > cutoff)
                            continue;
                        entry.Location.resourceClumps.Remove(clump);
                    }

                    ClearMarkers(clump.modData);
                    clumps.Remove(clump);
                }
                catch (Exception ex)
                {
                    monitor.Log($"CustomObjectSpawns: scheduled resource clump reset failed in '{entry.Location.NameOrUniqueName}' at {entry.Tile}: {ex}", LogLevel.Warn);
                }
            }
        }
    }
}
