using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using System.Reflection;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.MapRelated.TsCoreTransferChest
{
    /// <summary>専用箱だけを保護し、バニラの収納メニュー・蓋のアニメーションに専用の外見と受取制限を適用します。</summary>
    internal static class TransferChestPatch
    {
        private static IMonitor monitor = null!;
        private static FieldInfo? depositBehavior;

        internal static void Apply(Harmony harmony, IMonitor modMonitor)
        {
            monitor = modMonitor;
            bool ready = true;
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.performToolAction), new[] { typeof(Tool) }, nameof(ToolPrefix));
            ready &= Patch(harmony, typeof(SObject), nameof(SObject.onExplosion), new[] { typeof(Farmer) }, nameof(ExplosionPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.HandleChestHit), new[] { typeof(StardewValley.Network.ChestHit.ChestHitArgs) }, nameof(ProtectionPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.TryMoveToSafePosition), new[] { typeof(int?) }, nameof(MovePrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.destroyAndDropContents), new[] { typeof(Vector2) }, nameof(ProtectionPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.dumpContents), Type.EmptyTypes, nameof(ProtectionPrefix));
            // NPCの障害物破壊はツールの戻り値を無視してObjects.Removeを実行するため、入口で保護します。
            ready &= Patch(harmony, typeof(GameLocation), "checkDestroyItem", new[] { typeof(SObject), typeof(Vector2), typeof(bool) }, nameof(NpcDestroyPrefix));
            ready &= Patch(harmony, typeof(GameLocation), nameof(GameLocation.destroyObject), new[] { typeof(Vector2), typeof(bool), typeof(Farmer) }, nameof(DestroyAtPrefix));
            ready &= Patch(harmony, typeof(GameLocation), nameof(GameLocation.removeObject), new[] { typeof(Vector2), typeof(bool) }, nameof(RemoveAtPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.performObjectDropInAction), new[] { typeof(Item), typeof(bool), typeof(Farmer), typeof(bool) }, nameof(DropInPrefix), nameof(InventoryPostfix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.addItem), new[] { typeof(Item) }, nameof(AddItemPrefix), nameof(InventoryPostfix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.grabItemFromInventory), new[] { typeof(Item), typeof(Farmer) }, nameof(DepositPrefix), nameof(InventoryPostfix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.grabItemFromChest), new[] { typeof(Item), typeof(Farmer) }, null, nameof(InventoryPostfix));
            // Androidでは同フィールドが非公開なので、参照先を実行環境に合わせて取得します。
            depositBehavior = AccessTools.Field(typeof(ItemGrabMenu), "behaviorFunction");
            ready &= depositBehavior != null;
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.checkForAction), new[] { typeof(Farmer), typeof(bool) }, nameof(ActionPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.ShowMenu), Type.EmptyTypes, null, nameof(MenuPostfix));
            ready &= Patch(harmony, typeof(ItemGrabMenu), "FillOutStacks", Type.EmptyTypes, nameof(FillStacksPrefix));
            ready &= Patch(harmony, typeof(ItemGrabMenu), nameof(ItemGrabMenu.gameWindowSizeChanged),
                new[] { typeof(Rectangle), typeof(Rectangle) }, null, nameof(ResizePostfix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }, nameof(DrawPrefix));
            ready &= Patch(harmony, typeof(Chest), nameof(Chest.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float), typeof(bool) }, nameof(DrawLocalPrefix));
            TransferChestMenuPatch.Apply(harmony, monitor);
            TransferChestService.Ready = ready;
            if (!ready)
                monitor.Log("[TransferChest] Required patches were not available. New transfer chests and deliveries are disabled.", LogLevel.Warn);
        }

        private static bool Patch(Harmony harmony, Type type, string method, Type[] args, string? prefix, string? postfix = null)
        {
            try
            {
                var original = AccessTools.DeclaredMethod(type, method, args) ?? throw new MissingMethodException(type.FullName, method);
                harmony.Patch(original,
                    prefix: prefix == null ? null : new HarmonyMethod(typeof(TransferChestPatch), prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(TransferChestPatch), postfix));
                return true;
            }
            catch (Exception ex)
            {
                monitor.Log($"[TransferChest] Could not patch {type.Name}.{method}: {ex.Message}", LogLevel.Warn);
                return false;
            }
        }

        //----------------------------------------
        // Protection / Withdrawal only
        //----------------------------------------

        private static bool ToolPrefix(Chest __instance, ref bool __result)
        {
            if (!TransferChestService.IsTransferChest(__instance))
                return true;
            __result = false;
            return false;
        }

        private static bool ExplosionPrefix(SObject __instance) =>
            __instance is not Chest chest || !TransferChestService.IsTransferChest(chest);

        private static bool ProtectionPrefix(Chest __instance) => !TransferChestService.IsTransferChest(__instance);
        private static bool MovePrefix(Chest __instance, ref bool __result) => ToolPrefix(__instance, ref __result);

        private static bool NpcDestroyPrefix(SObject __0, ref bool __result)
        {
            if (__0 is not Chest chest || !TransferChestService.IsTransferChest(chest))
                return true;
            __result = false;
            return false;
        }

        private static bool DestroyAtPrefix(GameLocation __instance, Vector2 __0) =>
            !__instance.Objects.TryGetValue(__0, out var obj) || obj is not Chest chest || !TransferChestService.IsTransferChest(chest);

        private static bool RemoveAtPrefix(GameLocation __instance, Vector2 __0, ref SObject? __result)
        {
            if (DestroyAtPrefix(__instance, __0))
                return true;
            __result = null;
            return false;
        }

        private static bool DropInPrefix(Chest __instance, ref bool __result)
        {
            if (!TransferChestService.IsReceiving(__instance))
                return true;
            __result = false;
            return false;
        }

        private static bool AddItemPrefix(Chest __instance, Item __0, ref Item __result)
        {
            if (!TransferChestService.IsReceiving(__instance))
                return true;
            // バニラaddItemの戻り値は収納されずに残ったアイテムです。
            __result = __0;
            return false;
        }

        // 必須パッチが一部取得できなかった場合、保存済み受取箱を通常の投入可能な箱に戻さないようにします。
        private static bool ActionPrefix(Chest __instance, ref bool __result)
        {
            if (TransferChestService.Ready || !TransferChestService.IsReceiving(__instance))
                return true;
            __result = false;
            return false;
        }

        private static bool DepositPrefix(Chest __instance) => !TransferChestService.IsReceiving(__instance);
        private static void InventoryPostfix(Chest __instance) => TransferChestService.ObserveInventory(__instance);

        /// <summary>通常のチェストメニューを維持しつつ、受取箱では投入操作と一括補充を無効化します。</summary>
        private static void MenuPostfix(Chest __instance)
        {
            if (!TransferChestService.IsTransferChest(__instance) || Game1.activeClickableMenu is not ItemGrabMenu menu ||
                !ReferenceEquals(menu.context, __instance))
                return;
            ConfigureMenu(menu, __instance);
        }

        private static bool FillStacksPrefix(ItemGrabMenu __instance) =>
            __instance.context is not Chest chest || !TransferChestService.IsReceiving(chest);

        private static void ResizePostfix(ItemGrabMenu __instance)
        {
            if (__instance.context is Chest chest && TransferChestService.IsTransferChest(chest))
                ConfigureMenu(__instance, chest);
        }

        private static void ConfigureMenu(ItemGrabMenu menu, Chest chest)
        {
            TransferChestMenuPatch.HideColorControls(menu);
            if (!TransferChestService.IsReceiving(chest))
                return;
            depositBehavior?.SetValue(menu, null);
            menu.reverseGrab = false;
            if (menu.fillStacksButton != null)
                menu.allClickableComponents?.Remove(menu.fillStacksButton);
            menu.fillStacksButton = null;
            // 自分の持ち物を投入するために選択できないようにし、受取側の選択は変更しません。
            menu.inventory.highlightMethod = _ => false;
        }

        //----------------------------------------
        // Base and animated lid rendering
        //----------------------------------------

        private static bool DrawPrefix(Chest __instance, SpriteBatch spriteBatch, int x, int y, float alpha, int ___currentLidFrame) =>
            !Draw(__instance, spriteBatch, x, y, alpha, false, ___currentLidFrame);

        private static bool DrawLocalPrefix(Chest __instance, SpriteBatch spriteBatch, int x, int y, float alpha, bool local, int ___currentLidFrame) =>
            !Draw(__instance, spriteBatch, x, y, alpha, local, ___currentLidFrame);

        /// <summary>96x32の通常の箱形式（本体16x32、蓋5コマ）を、バニラの蓋フレームに合わせて重ね描きします。</summary>
        private static bool Draw(Chest chest, SpriteBatch batch, int x, int y, float alpha, bool local, int currentFrame)
        {
            if (!TransferChestService.IsTransferChest(chest) || TransferChestService.GetTexture() is not Texture2D texture)
                return false;
            var position = local ? new Vector2(x, y - 64) : Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, (y - 1) * 64));
            float depth = local ? 0.89f : Math.Max(0f, ((y + 1) * 64 - 24) / 10000f) + x * 0.00001f;
            int frame = 1 + Math.Clamp(currentFrame - chest.startingLidFrame.Value, 0, 4);
            var color = Color.White * alpha;
            batch.Draw(texture, position, new Rectangle(0, 0, 16, 32), color, 0, Vector2.Zero, 4, SpriteEffects.None, depth);
            batch.Draw(texture, position, new Rectangle(frame * 16, 0, 16, 32), color, 0, Vector2.Zero, 4, SpriteEffects.None, depth + 0.00001f);
            return true;
        }
    }
}
