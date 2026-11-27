using StardewModdingAPI;
using StardewValley;
using Ts_Core.Models.ContentPatcherRelated;
using Ts_Core.Services.TerrainFeaturesRelated;

namespace Ts_Core.Services.ContentPatcherRelated
{
    /// <summary>
    /// Data Assetの実行定義を検証し、既存の地形要素管理Serviceへ渡します。
    /// 不正な要素が1つでもある場合、部分的に実行することはありません。
    /// </summary>
    internal sealed class TerrainFeaturesButtonOperation
    {
        internal enum OperationKind { Reset, Clear, Generate }
        internal string[] Locations { get; }
        internal TerrainFeaturesSelectionFactory.Target[] Targets { get; }
        internal OperationKind Operation { get; }
        private readonly Dictionary<string, string> locationDisplayNames = new(StringComparer.OrdinalIgnoreCase);

        private TerrainFeaturesButtonOperation(string[] locations, TerrainFeaturesSelectionFactory.Target[] targets, OperationKind operation, Dictionary<string, string>? displayNames)
        {
            Locations = locations;
            Targets = targets;
            Operation = operation;

            // 表示名は確認画面でのみ使用し、処理対象のIDには影響させません。
            if (displayNames != null)
            {
                foreach (var pair in displayNames)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value))
                        locationDisplayNames.TryAdd(pair.Key.Trim(), pair.Value);
                }
            }
        }

        /// <summary>表示名が未指定または空白の場合は、従来どおりロケーションIDを返します。</summary>
        internal string GetLocationDisplayName(string id) =>
            locationDisplayNames.TryGetValue(id, out string? name) ? name : id;

        /// <summary>カンマ区切りのIDと対象名を解析し、重複を除外します。数値のenum指定は受け付けません。</summary>
        internal static bool TryParse(TerrainFeaturesButtonModel model, out TerrainFeaturesButtonOperation? result)
        {
            result = null;
            string[] locations = Split(model.Locations);
            string[] targetNames = Split(model.Targets);
            if (locations.Length == 0 || targetNames.Length == 0
                || !TryNamedEnum(model.Operation, out OperationKind operation))
                return false;

            var targets = new List<TerrainFeaturesSelectionFactory.Target>();
            foreach (string name in targetNames)
            {
                if (!TryNamedEnum(name, out TerrainFeaturesSelectionFactory.Target target))
                    return false;
                targets.Add(target);
            }
            result = new TerrainFeaturesButtonOperation(locations, targets.Distinct().ToArray(), operation, model.LocationDisplayNames);
            return true;
        }

        private static string[] Split(string? value) => (value ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        private static bool TryNamedEnum<T>(string? value, out T result) where T : struct, Enum
        {
            string? name = value?.Trim();
            result = default;
            return !string.IsNullOrEmpty(name)
                && Enum.GetNames<T>().Any(p => string.Equals(p, name, StringComparison.OrdinalIgnoreCase))
                && Enum.TryParse(name, true, out result);
        }

        /// <summary>
        /// セーブに存在するロケーションのみを正確なIDで解決します。
        /// getLocationFromNameは未生成の鉱山等を生成するため使用しません。
        /// </summary>
        internal bool TryResolveLocations(out List<GameLocation> locations)
        {
            var found = new Dictionary<string, GameLocation>(StringComparer.OrdinalIgnoreCase);
            var requested = new HashSet<string>(Locations, StringComparer.OrdinalIgnoreCase);
            locations = new List<GameLocation>();
            if (!Context.IsWorldReady)
                return false;

            Utility.ForEachLocation(location =>
            {
                if (requested.Contains(location.NameOrUniqueName))
                    found.TryAdd(location.NameOrUniqueName, location);
                return found.Count < requested.Count;
            }, true, false);

            foreach (string id in Locations)
            {
                if (!found.TryGetValue(id, out GameLocation? location))
                    return false;
                locations.Add(location);
            }
            return true;
        }

        /// <summary>確認確定時にホスト権限と全ロケーションを再検証し、各ロケーションを1度だけ処理します。</summary>
        internal (int Success, int Failed) Execute(IMonitor monitor)
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || Game1.currentLocation == null
                || Game1.eventUp || Game1.farmEvent != null || Game1.currentMinigame != null
                || !TryResolveLocations(out var locations))
                return (0, Locations.Length);

            var selection = TerrainFeaturesSelectionFactory.Create(Targets);
            int success = 0;
            int failed = 0;
            foreach (GameLocation location in locations.Distinct())
            {
                try
                {
                    bool ok;
                    switch (Operation)
                    {
                        case OperationKind.Clear:
                            TerrainFeaturesClearService.Clear(location, selection);
                            ok = true;
                            break;
                        case OperationKind.Generate:
                            ok = TerrainFeaturesGenerateService.TryGenerate(location, selection);
                            break;
                        default:
                            ok = TerrainFeaturesResetService.TryReset(location, selection, monitor);
                            break;
                    }
                    if (ok) success++; else failed++;
                    if (!ok)
                        monitor.Log($"Terrain Features {Operation} could not be completed in '{location.NameOrUniqueName}'.", LogLevel.Warn);
                }
                catch (Exception ex)
                {
                    failed++;
                    monitor.Log($"Terrain Features {Operation} failed in '{location.NameOrUniqueName}': {ex}", LogLevel.Error);
                }
            }
            return (success, failed);
        }
    }
}
