using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;
using System.Reflection;
using Ts_Core.Models.Migration;

namespace Ts_Core.Services.Migration
{
    /// <summary>
    /// セーブ済みの家具を、移行先の家具定義に従って安全に置き換えます。
    /// 設置済み家具と所持品・収納内の家具を対象にします。
    /// </summary>
    internal static class FurnitureMigrationService
    {
        //----------------------------------------
        // 家具の移行
        //----------------------------------------

        /// <summary>
        /// セーブ読込時に、設置済み家具とアイテム一覧内の家具を移行します。
        /// </summary>
        internal static void ApplyMigrations(IMonitor monitor)
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer)
                return;

            IReadOnlyList<MigrationModel> migrations = MigrationService.GetFurnitureMigrations(monitor);
            if (migrations.Count == 0)
                return;

            Dictionary<string, MigrationModel> byOldId = migrations.ToDictionary(m => m.OldId, StringComparer.Ordinal);
            HashSet<string> furnitureIds = DataLoader.Furniture(Game1.content).Keys.ToHashSet(StringComparer.Ordinal);
            int migrated = 0;

            // 建物内部はGame1.locationsに直接含まれない場合があるため、
            // 各ロケーションの建物内部も再帰的に確認します。
            // 同じ場所を複数回処理しないように探索済みの場所を記録します。
            HashSet<GameLocation> visitedLocations = new();
            foreach (GameLocation location in Game1.locations)
                MigrateLocation(location);

            void MigrateLocation(GameLocation location)
            {
                if (!visitedLocations.Add(location))
                    return;

                for (int i = 0; i < location.furniture.Count; i++)
                {
                    Furniture oldFurniture = location.furniture[i];
                    if (TryMigrate(oldFurniture, byOldId, furnitureIds, monitor, out Furniture? replacement))
                    {
                        location.furniture[i] = replacement!;
                        migrated++;
                        monitor.Log($"Migrated Furniture '{oldFurniture.ItemId}' -> '{replacement!.ItemId}' at {location.NameOrUniqueName} ({oldFurniture.TileLocation.X}, {oldFurniture.TileLocation.Y}).", LogLevel.Info);
                    }
                }

                // 冷蔵庫は通常の設置オブジェクト一覧とは別に保持されるため、個別に確認します。
                if (location is FarmHouse farmHouse && farmHouse.fridge.Value != null)
                    migrated += MigrateItems(farmHouse.fridge.Value.Items, byOldId, furnitureIds, monitor);
                else if (location is IslandFarmHouse islandFarmHouse && islandFarmHouse.fridge.Value != null)
                    migrated += MigrateItems(islandFarmHouse.fridge.Value.Items, byOldId, furnitureIds, monitor);

                // 通常のチェストと、収納機能を持つ家具の内容を確認します。
                foreach (var obj in location.Objects.Values)
                {
                    if (obj is Chest chest)
                        migrated += MigrateItems(chest.Items, byOldId, furnitureIds, monitor);
                }

                // 納屋・キャビンなどの建物内部も同じ移行処理の対象にします。
                if (location.buildings != null)
                {
                    foreach (var building in location.buildings)
                    {
                        if (building.indoors.Value is GameLocation indoors)
                            MigrateLocation(indoors);
                    }
                }
            }

            // ジュニモの箱は全設置場所で共通のグローバル収納を使用します。
            // location.Objects のChest.Itemsとは別のため、一度だけ処理します。
            migrated += MigrateItems(Game1.player.team.GetOrCreateGlobalInventory(FarmerTeam.GlobalInventoryId_JunimoChest), byOldId, furnitureIds, monitor);

            foreach (Farmer farmer in Game1.getAllFarmers())
                migrated += MigrateItems(farmer.Items, byOldId, furnitureIds, monitor);

            if (migrated > 0)
                monitor.Log($"Furniture Migration completed. Migrated Furniture: {migrated}", LogLevel.Info);
        }

        /// <summary>
        /// インベントリまたは収納の各スロットを確認します。
        /// </summary>
        private static int MigrateItems(IList<Item> items, Dictionary<string, MigrationModel> byOldId,
            HashSet<string> furnitureIds, IMonitor monitor)
        {
            int migrated = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is not Furniture oldFurniture ||
                    !TryMigrate(oldFurniture, byOldId, furnitureIds, monitor, out Furniture? replacement))
                    continue;

                replacement!.Stack = oldFurniture.Stack;
                items[i] = replacement;
                migrated++;
                monitor.Log($"Migrated Furniture '{oldFurniture.ItemId}' -> '{replacement.ItemId}' in an inventory.", LogLevel.Info);
            }
            return migrated;
        }

        /// <summary>
        /// 水槽の保存アイテム一覧を取得します。内容を確実に読み取れない場合は移行しません。
        /// </summary>
        private static bool TryGetFishTankItems(Furniture furniture, IMonitor monitor, out IList<Item>? items)
        {
            items = null;
            if (furniture is not FishTankFurniture)
            {
                monitor.Log($"Furniture Migration skipped '{furniture.ItemId}': source is not a fish tank.", LogLevel.Warn);
                return false;
            }

            FieldInfo? field = typeof(FishTankFurniture).GetField("heldItems", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            PropertyInfo? property = typeof(FishTankFurniture).GetProperty("heldItems", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object? contents = field?.GetValue(furniture) ?? property?.GetValue(furniture);
            if (contents is not IList<Item> list)
            {
                monitor.Log($"Furniture Migration skipped '{furniture.ItemId}': fish tank contents could not be safely accessed.", LogLevel.Warn);
                return false;
            }
            items = list;
            return true;
        }

        /// <summary>
        /// 新しい家具の生成と状態の引き継ぎに成功した場合だけ置き換えを許可します。
        /// </summary>
        private static bool TryMigrate(Furniture oldFurniture, Dictionary<string, MigrationModel> byOldId,
            HashSet<string> furnitureIds,
            IMonitor monitor, out Furniture? replacement)
        {
            replacement = null;
            if (!byOldId.TryGetValue(oldFurniture.ItemId, out MigrationModel? migration))
                return false;
            // 水槽の中身を移行する場合は明示的な設定が必要です。
            // EmptyFishTankOnlyと同時指定された場合は、空限定を優先します。
            bool allowFishTank = migration.EmptyFishTankOnly || migration.PreserveFishTankContents;
            IList<Item>? sourceTankItems = null;
            if (allowFishTank)
            {
                if (!TryGetFishTankItems(oldFurniture, monitor, out sourceTankItems))
                    return false;
                if (migration.EmptyFishTankOnly && sourceTankItems!.Any(item => item != null))
                {
                    monitor.Log($"Furniture Migration skipped '{migration.OldId}': fish tank is not empty.", LogLevel.Info);
                    return false;
                }
            }
            if (!furnitureIds.Contains(migration.NewId))
            {
                monitor.Log($"Furniture Migration target '{migration.NewId}' was not found in Data/Furniture.", LogLevel.Warn);
                return false;
            }
            try
            {
                Furniture candidate = Furniture.GetFurnitureInstance(migration.NewId, oldFurniture.TileLocation);
                if (allowFishTank && candidate is not FishTankFurniture)
                {
                    monitor.Log($"Furniture Migration skipped '{migration.OldId}': target is not a fish tank.", LogLevel.Warn);
                    return false;
                }
                if (candidate == null || (candidate.GetType() != oldFurniture.GetType() &&
                    oldFurniture.GetType() != typeof(Furniture)))
                {
                    monitor.Log($"Furniture Migration skipped '{migration.OldId}': incompatible furniture class.", LogLevel.Warn);
                    return false;
                }
                // 収納家具は原則移行しません。ただし空と検証済みの水槽同士に限り、
                // 専用の保存内容を引き継ぐ必要がないため移行を許可します。
                if (oldFurniture is StorageFurniture &&
                    !(allowFishTank && oldFurniture is FishTankFurniture && candidate is FishTankFurniture))
                {
                    monitor.Log($"Furniture Migration skipped '{migration.OldId}': storage furniture is not supported.", LogLevel.Warn);
                    return false;
                }

                StardewValley.Object? heldObject = oldFurniture.heldObject.Value;
                if (heldObject != null)
                {
                    // 外部Modが家具のheldObjectにダミーの空Chestを保持させる場合があります。
                    // 同一クラスかつ空のChest (O)-1 に限り、移行を許可します。
                    // ダミーを新家具へ引き継ぐと、家具の上にエラーアイテムとして描画されるため、
                    // 内容がないことを確認して移行先には設定しません。
                    if (oldFurniture.GetType() != candidate.GetType() ||
                        heldObject is not Chest heldChest ||
                        heldChest.ItemId != "-1" ||
                        heldChest.Items.Any(item => item != null) ||
                        heldChest.modData.Count() != 0 ||
                        candidate.heldObject.Value != null)
                    {
                        monitor.Log($"Furniture Migration skipped '{migration.OldId}': held object or storage state cannot be safely transferred. " +
                            $"FurnitureClass={oldFurniture.GetType().FullName}; HeldObject={heldObject.GetType().FullName} " +
                            $"(ItemId={heldObject.ItemId}); TargetClass={candidate.GetType().FullName}.", LogLevel.Warn);
                        return false;
                    }

                    // 空のダミーChestは新家具に引き継ぎません。
                    // 移行先のheldObjectはnullのままにし、エラーアイテムの描画を防ぎます。
                }

                // 魚・装飾品は元のItemインスタンスを移行先の保存一覧へ移します。
                // 元の一覧は変更せず、置き換えが成功した時点で旧家具を破棄します。
                if (allowFishTank)
                {
                    if (!TryGetFishTankItems(candidate, monitor, out IList<Item>? targetTankItems) ||
                        targetTankItems!.Count != 0)
                    {
                        monitor.Log($"Furniture Migration skipped '{migration.OldId}': target fish tank contents are not empty or accessible.", LogLevel.Warn);
                        return false;
                    }
                    if (migration.PreserveFishTankContents && !migration.EmptyFishTankOnly)
                    {
                        foreach (Item item in sourceTankItems!)
                            targetTankItems.Add(item);
                    }
                }

                // currentRotationだけを変更すると、描画・当たり判定が更新されません。
                // 家具本来の回転処理を使い、移行元と同じ回転状態まで進めます。
                int desiredRotation = oldFurniture.currentRotation.Value;
                int rotationCount = Math.Max(1, candidate.rotations.Value);
                if (desiredRotation < 0 || desiredRotation >= rotationCount)
                {
                    monitor.Log($"Furniture Migration skipped '{migration.OldId}': target doesn't support rotation {desiredRotation}.", LogLevel.Warn);
                    return false;
                }
                for (int rotation = 0; rotation < desiredRotation; rotation++)
                    candidate.rotate();

                candidate.modData.CopyFrom(oldFurniture.modData);
                replacement = candidate;
                return true;
            }
            catch (Exception ex)
            {
                monitor.Log($"Furniture Migration failed for '{migration.OldId}': {ex.Message}", LogLevel.Warn);
                return false;
            }
        }
    }
}
