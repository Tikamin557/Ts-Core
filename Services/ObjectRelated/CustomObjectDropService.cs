using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Ts_Core.Models.ObjectRelated;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>破壊されたObjectに一致する定義を取得し、通常のドロップに追加します。</summary>
    internal static class CustomObjectDropService
    {
        private static IMonitor monitor = null!;
        private static readonly HashSet<string> warnings = new(StringComparer.Ordinal);

        //----------------------------------------
        // Initialization / Asset
        //----------------------------------------

        /// <summary>ログと定義の再読み込み時の警告管理を初期化します。</summary>
        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.Content.AssetsInvalidated += OnAssetsInvalidated;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => warnings.Clear();
        }

        private static void OnAssetsInvalidated(object? sender, AssetsInvalidatedEventArgs e)
        {
            if (e.NamesWithoutLocale.Any(p => p.IsEquivalentTo(CustomObjectDropDataService.AssetName)))
                warnings.Clear();
        }

        //----------------------------------------
        // Definition / Matching
        //----------------------------------------

        /// <summary>現在のAssetを取得し、対象に一致する各定義を独立して抽選します。</summary>
        internal static void OnObjectDestroyed(GameLocation location, Vector2 tile, string objectId)
        {
            if (!Context.IsWorldReady || !objectId.StartsWith("(O)", StringComparison.Ordinal))
                return;

            try
            {
                var definitions = Game1.content.Load<Dictionary<string, CustomObjectDropModel>>(
                    CustomObjectDropDataService.AssetName);
                foreach (var pair in definitions)
                {
                    try
                    {
                        if (Matches(pair.Key, pair.Value, location, tile, objectId))
                            Drop(pair.Key, pair.Value, location, tile);
                    }
                    catch (Exception ex)
                    {
                        Warn(pair.Key, ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Warn(CustomObjectDropDataService.AssetName, ex.Message);
            }
        }

        private static bool Matches(string id, CustomObjectDropModel? definition,
            GameLocation location, Vector2 tile, string objectId)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Object))
            {
                Warn(id, "Object is required. Use a supported Object name.");
                return false;
            }

            var sourceIds = CustomObjectNameService.Resolve(definition.Object);
            if (sourceIds.Count == 0)
            {
                Warn(id, $"Unknown source Object '{definition.Object}'.");
                return false;
            }
            // グループ指定は全IDが対象です。破壊1回に対する抽選は1回だけ行います。
            if (!sourceIds.Contains(objectId, StringComparer.Ordinal))
                return false;
            if (!CustomObjectNameService.IsSupportedId(objectId))
            {
                Warn(id, $"Unsupported source Object '{definition.Object}' ({objectId}).");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(definition.Location) &&
                !string.Equals(definition.Location, location.NameOrUniqueName, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(definition.Location, location.Name, StringComparison.OrdinalIgnoreCase))
                return false;

            if (definition.Areas == null)
                return true;

            // 重複する範囲があっても、同じ定義の抽選は1回だけです。
            bool matches = false;
            foreach (var area in definition.Areas)
            {
                if (area == null || area.StartX == null || area.StartY == null ||
                    area.EndX == null || area.EndY == null ||
                    area.StartX > area.EndX || area.StartY > area.EndY)
                {
                    Warn(id, "Invalid Areas coordinates.");
                    continue;
                }
                if (tile.X >= area.StartX && tile.X <= area.EndX &&
                    tile.Y >= area.StartY && tile.Y <= area.EndY)
                    matches = true;
            }
            return matches;
        }

        //----------------------------------------
        // Weighted selection / Debris
        //----------------------------------------

        /// <summary>無効な候補を除外し、相対ウェイトにより1つの候補を選択します。</summary>
        private static void Drop(string id, CustomObjectDropModel definition,
            GameLocation location, Vector2 tile)
        {
            if (definition.DropOptions == null || definition.DropOptions.Count == 0)
            {
                Warn(id, "DropOptions is required.");
                return;
            }

            var options = new List<CustomObjectDropOptionModel>();
            foreach (var option in definition.DropOptions)
            {
                if (option == null || option.Amount < 0 || !double.IsFinite(option.Weight) || option.Weight < 0)
                {
                    Warn(id, "Invalid DropOptions Amount or Weight.");
                    continue;
                }
                if (option.Weight == 0)
                    continue;
                if (option.Amount > 0 && (string.IsNullOrWhiteSpace(option.ItemId) ||
                    ItemRegistry.GetData(option.ItemId) is not { IsErrorItem: false }))
                {
                    Warn(id, $"Invalid drop ItemId '{option.ItemId}'.");
                    continue;
                }
                options.Add(option);
            }
            if (options.Count == 0)
                return;

            // 最大ウェイトで正規化し、ウェイトの合計が100以外でも抽選できます。
            double max = options.Max(p => p.Weight);
            double roll = Random.Shared.NextDouble() * options.Sum(p => p.Weight / max);
            var selected = options[^1];
            foreach (var option in options)
            {
                roll -= option.Weight / max;
                if (roll < 0)
                {
                    selected = option;
                    break;
                }
            }
            if (selected.Amount == 0)
                return;

            // バニラのDebrisを使い、アイテムの最大スタック数に合わせて分割します。
            // ロケーションを明示するため、爆弾の設置者がゲストでも正しい場所に出現します。
            Vector2 position = tile * Game1.tileSize + new Vector2(Game1.tileSize / 2f);
            int remaining = selected.Amount;
            while (remaining > 0)
            {
                Item? item = ItemRegistry.Create(selected.ItemId!, allowNull: true);
                if (item == null)
                {
                    Warn(id, $"Could not create drop ItemId '{selected.ItemId}'.");
                    return;
                }
                int amount = Math.Min(remaining, Math.Max(1, item.maximumStackSize()));
                item.Stack = amount;
                Game1.createItemDebris(item, position, -1, location);
                remaining -= amount;
            }
        }

        private static void Warn(string id, string message)
        {
            string text = $"CustomObjectDrops '{id}': {message}";
            if (warnings.Add(text))
                monitor.Log(text, LogLevel.Warn);
        }
    }
}
