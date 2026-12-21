using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using Ts_Core.Services.ObjectRelated;
using SObject = StardewValley.Object;

namespace Ts_Core.Patches.ObjectRelated
{
    /// <summary>生成した報酬箱に限り、鉱山専用の副作用を伴わず報酬を一度だけ受け取れるようにします。</summary>
    internal static class SpawnChestPatch
    {
        private static IMonitor monitor = null!;

        //----------------------------------------
        // Harmony registration
        //----------------------------------------

        internal static void Apply(Harmony harmony, IMonitor modMonitor)
        {
            monitor = modMonitor;
            bool ready = true;
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.checkForAction),
                new[] { typeof(Farmer), typeof(bool) }, nameof(ActionPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.fixLidFrame),
                Type.EmptyTypes, nameof(LidPostfix), true);
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.performToolAction),
                new[] { typeof(Tool) }, nameof(ToolPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.performObjectDropInAction),
                new[] { typeof(Item), typeof(bool), typeof(Farmer), typeof(bool) }, nameof(DropInPrefix));
            ready &= Patch(harmony, typeof(SObject), nameof(SObject.onExplosion),
                new[] { typeof(Farmer) }, nameof(ExplosionPrefix));
            Patch(harmony, typeof(SObject), nameof(SObject.performToolAction), new[] { typeof(Tool) }, nameof(EquipmentToolPrefix));
            // 収納箱以外にもゲーム本体の設備型が個別のツール・爆発処理を持つ場合があります。
            foreach (var type in typeof(SObject).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(SObject))))
            {
                if (type != typeof(Chest) && AccessTools.DeclaredMethod(type, nameof(SObject.performToolAction), new[] { typeof(Tool) }) != null)
                    Patch(harmony, type, nameof(SObject.performToolAction), new[] { typeof(Tool) }, nameof(EquipmentToolPrefix));
                if (AccessTools.DeclaredMethod(type, nameof(SObject.onExplosion), new[] { typeof(Farmer) }) != null)
                    Patch(harmony, type, nameof(SObject.onExplosion), new[] { typeof(Farmer) }, nameof(EquipmentToolPrefix));
            }
            SpawnChestService.TreasureReady = ready;
        }

        private static bool Patch(Harmony harmony, Type type, string methodName, Type[] parameters,
            string patchName, bool postfix = false)
        {
            try
            {
                var method = AccessTools.DeclaredMethod(type, methodName, parameters)
                    ?? throw new MissingMethodException(type.FullName, methodName);
                var patch = new HarmonyMethod(typeof(SpawnChestPatch), patchName);
                harmony.Patch(method, prefix: postfix ? null : patch, postfix: postfix ? patch : null);
                return true;
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomObjectSpawns: could not patch {type.Name}.{methodName}: {ex}", LogLevel.Warn);
                return false;
            }
        }

        //----------------------------------------
        // Reward / Opened appearance
        //----------------------------------------

        /// <summary>専用箱は通常の収納UIや鉱山の進捗処理を使わず、ロック取得後に報酬を渡します。</summary>
        private static bool ActionPrefix(Chest __instance, Farmer who, bool justCheckingForActivity, ref bool __result)
        {
            if (!SpawnChestService.IsTreasure(__instance))
                return true;

            __result = true;
            if (justCheckingForActivity || !who.IsLocalPlayer || SpawnChestService.IsEmpty(__instance))
                return false;

            var chest = __instance;
            var mutex = chest.GetMutex();
            if (!mutex.IsLocked())
                mutex.RequestLock(() =>
                {
                    try
                    {
                        if (chest.Location is not GameLocation location ||
                            who.currentLocation != location ||
                            !location.Objects.TryGetValue(chest.TileLocation, out var current) ||
                            !ReferenceEquals(current, chest))
                            return;

                        Item? reward = chest.Items.FirstOrDefault(item => item != null && item.Stack > 0);
                        // 所持品に収まらない場合は報酬を箱に残します。
                        if (reward == null || !who.couldInventoryAcceptThisItem(reward))
                            return;

                        who.addItemByMenuIfNecessaryElseHoldUp(reward, null, false);
                        chest.Items.Clear();
                        SpawnTreasureLightService.RemoveLight(location, chest.TileLocation);
                        chest.fixLidFrame();
                        location.playSound("openChest");
                    }
                    catch (Exception ex)
                    {
                        monitor.Log($"CustomObjectSpawns: treasure interaction failed: {ex}", LogLevel.Warn);
                    }
                    finally { mutex.ReleaseLock(); }
                });
            return false;
        }

        /// <summary>中身の有無から蓋の状態を復元するため、ロード後も開封済みの外見を維持します。</summary>
        private static void LidPostfix(Chest __instance, ref int ___currentLidFrame)
        {
            if (SpawnChestService.IsTreasure(__instance))
                ___currentLidFrame = SpawnChestService.IsEmpty(__instance)
                    ? __instance.getLastLidFrame() : __instance.startingLidFrame.Value;
        }

        //----------------------------------------
        // Protection / Destruction
        //----------------------------------------

        /// <summary>報酬箱の収納箱化やアイテム投入を防ぎます。</summary>
        private static bool DropInPrefix(Chest __instance, ref bool __result)
        {
            if (!SpawnChestService.IsTreasure(__instance))
                return true;
            __result = false;
            return false;
        }

        /// <summary>設定で許可された空の報酬箱だけ、ツールで破壊します。箱そのものはドロップしません。</summary>
        private static bool EquipmentToolPrefix(SObject __instance) =>
            !__instance.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey);

        private static bool ToolPrefix(Chest __instance, Tool? t, ref bool __result)
        {
            if (__instance.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
            {
                __result = false;
                return false;
            }
            if (!SpawnChestService.IsTreasure(__instance))
                return true;

            __result = false;
            if (t?.getLastFarmerToUse()?.IsLocalPlayer == true && t.isHeavyHitter())
                TryBreak(__instance);
            return false;
        }

        /// <summary>爆発も同じ破壊条件に従い、未開封・保護指定の報酬箱を残します。</summary>
        private static bool ExplosionPrefix(SObject __instance, Farmer? who, ref bool __result)
        {
            if (__instance.modData.ContainsKey(CustomObjectSpawnService.ProtectedKey))
            {
                __result = false;
                return false;
            }
            if (__instance is not Chest chest || !SpawnChestService.IsTreasure(chest))
                return true;

            __result = false;
            if (Game1.IsMasterGame || who?.IsLocalPlayer == true)
                TryBreak(chest);
            return false;
        }

        private static void TryBreak(Chest chest)
        {
            if (!SpawnChestService.CanBreak(chest) || chest.GetMutex().IsLocked() ||
                chest.Location is not GameLocation location ||
                !location.Objects.TryGetValue(chest.TileLocation, out var current) ||
                !ReferenceEquals(current, chest))
                return;

            var tile = chest.TileLocation;
            location.Objects.Remove(tile);
            location.playSound("woodWhack");
            Game1.createRadialDebris(location, 12, (int)tile.X, (int)tile.Y, 4, false);
        }
    }
}
