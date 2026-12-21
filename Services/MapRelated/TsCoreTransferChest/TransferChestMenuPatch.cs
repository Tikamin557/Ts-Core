using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using System.Reflection;

namespace Ts_Core.Services.MapRelated.TsCoreTransferChest
{
    /// <summary>転送箱の収納メニューに限り、色替えUIを無効化して案内ウインドウを表示します。</summary>
    internal static class TransferChestMenuPatch
    {
        private static FieldInfo? sourceItem;
        private static FieldInfo? storageSpaceTopBorderOffset;
        private static FieldInfo? mobileTopInventory;
        private static Action<SpriteBatch, Texture2D, Rectangle, int, int, int, int, Color, float, bool, float>? drawBoxPc;
        private static Action<SpriteBatch, Texture2D, Rectangle, int, int, int, int, Color, float, bool, float, bool>? drawBoxAndroid;

        //----------------------------------------
        // Harmony registration
        //----------------------------------------

        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            sourceItem = AccessTools.Field(typeof(ItemGrabMenu), "sourceItem");
            storageSpaceTopBorderOffset = AccessTools.Field(typeof(ItemGrabMenu), "storageSpaceTopBorderOffset");
            mobileTopInventory = AccessTools.Field(typeof(ItemGrabMenu), "topInv");
            // AndroidのdrawTextureBoxは最後にignoreBorder引数を持つため、実行環境のシグネチャを使用します。
            Type[] boxParameters = { typeof(SpriteBatch), typeof(Texture2D), typeof(Rectangle),
                typeof(int), typeof(int), typeof(int), typeof(int), typeof(Color), typeof(float), typeof(bool), typeof(float) };
            try
            {
                if (AccessTools.DeclaredMethod(typeof(IClickableMenu), "drawTextureBox", boxParameters) is MethodInfo pc)
                    drawBoxPc = pc.CreateDelegate<Action<SpriteBatch, Texture2D, Rectangle, int, int, int, int, Color, float, bool, float>>();
                else if (AccessTools.DeclaredMethod(typeof(IClickableMenu), "drawTextureBox", boxParameters.Append(typeof(bool)).ToArray()) is MethodInfo android)
                    drawBoxAndroid = android.CreateDelegate<Action<SpriteBatch, Texture2D, Rectangle, int, int, int, int, Color, float, bool, float, bool>>();
            }
            catch (Exception ex)
            {
                monitor.Log($"[TransferChest] Could not bind the menu window renderer: {ex.Message}", LogLevel.Warn);
            }

            // PCでは生成前に色替えを無効化します。Androidにはこのメソッドがないため、
            // 両環境のコンストラクタで生成後のUIも取り除きます。
            if (AccessTools.DeclaredMethod(typeof(ItemGrabMenu), "CanHaveColorPicker", Type.EmptyTypes) is MethodInfo canHaveColorPicker)
                TryPatch(harmony, monitor, canHaveColorPicker, nameof(ColorPickerPrefix), null);

            foreach (var constructor in typeof(ItemGrabMenu).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                TryPatch(harmony, monitor, constructor, null, nameof(ConstructorPostfix));

            if (AccessTools.DeclaredMethod(typeof(ItemGrabMenu), nameof(ItemGrabMenu.draw), new[] { typeof(SpriteBatch) }) is MethodInfo draw)
                TryPatch(harmony, monitor, draw, nameof(MenuDrawPrefix), nameof(MenuDrawPostfix));
        }

        private static void TryPatch(Harmony harmony, IMonitor monitor, MethodBase method, string? prefix, string? postfix)
        {
            try
            {
                harmony.Patch(method,
                    prefix: prefix == null ? null : new HarmonyMethod(typeof(TransferChestMenuPatch), prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(TransferChestMenuPatch), postfix));
            }
            catch (Exception ex)
            {
                // UIパッチが失敗しても、既存の箱の保護や転送処理を停止しません。
                monitor.Log($"[TransferChest] Could not patch menu {method.Name}: {ex.Message}", LogLevel.Warn);
            }
        }

        private static Chest? GetTransferChest(ItemGrabMenu menu)
        {
            if (menu.context is Chest contextChest && TransferChestService.IsTransferChest(contextChest))
                return contextChest;

            // 収納・取り出し後にゲームがメニューを再生成した場合も、元の箱で判定します。
            // sourceItemはPCでは公開、Androidでは非公開です。
            return sourceItem?.GetValue(menu) is Chest chest && TransferChestService.IsTransferChest(chest) ? chest : null;
        }

        private static bool ColorPickerPrefix(ItemGrabMenu __instance, ref bool __result)
        {
            if (GetTransferChest(__instance) == null)
                return true;
            __result = false;
            return false;
        }

        private static void ConstructorPostfix(ItemGrabMenu __instance)
        {
            if (GetTransferChest(__instance) != null)
                HideColorControls(__instance);
        }

        /// <summary>色バー、切替ボタン、ゲームパッド用の色選択候補を取り除きます。</summary>
        internal static void HideColorControls(ItemGrabMenu menu)
        {
            if (menu.colorPickerToggleButton == null && menu.chestColorPicker == null &&
                (menu.discreteColorPickerCC == null || menu.discreteColorPickerCC.Count == 0))
                return;

            var removed = new List<ClickableComponent>();
            if (menu.colorPickerToggleButton != null)
                removed.Add(menu.colorPickerToggleButton);
            if (menu.discreteColorPickerCC != null)
                removed.AddRange(menu.discreteColorPickerCC);

            menu.colorPickerToggleButton = null;
            menu.chestColorPicker = null;
            menu.discreteColorPickerCC?.Clear();

            var removedIds = new HashSet<int>(removed.Select(component => component.myID).Where(id => id >= 0));
            foreach (var component in removed)
                menu.allClickableComponents?.Remove(component);

            // Android等で既に生成された色選択への方向キーリンクも無効化します。
            var components = (menu.allClickableComponents ?? new List<ClickableComponent>())
                .Concat(menu.ItemsToGrabMenu?.inventory ?? new List<ClickableComponent>())
                .Concat(menu.inventory?.inventory ?? new List<ClickableComponent>());
            foreach (var component in components)
            {
                if (removedIds.Contains(component.upNeighborID)) component.upNeighborID = ClickableComponent.SNAP_AUTOMATIC;
                if (removedIds.Contains(component.downNeighborID)) component.downNeighborID = ClickableComponent.SNAP_AUTOMATIC;
                if (removedIds.Contains(component.leftNeighborID)) component.leftNeighborID = ClickableComponent.SNAP_AUTOMATIC;
                if (removedIds.Contains(component.rightNeighborID)) component.rightNeighborID = ClickableComponent.SNAP_AUTOMATIC;
            }
            if (menu.currentlySnappedComponent != null && removed.Contains(menu.currentlySnappedComponent))
                menu.currentlySnappedComponent = menu.ItemsToGrabMenu?.inventory?.FirstOrDefault();
        }

        private static void MenuDrawPrefix(ItemGrabMenu __instance)
        {
            // 他のメニュー再生成や画面サイズ変更によって追加された場合も描画前に除去します。
            if (GetTransferChest(__instance) != null)
                HideColorControls(__instance);
        }

        //----------------------------------------
        // Header rendering
        //----------------------------------------

        private static void MenuDrawPostfix(ItemGrabMenu __instance, SpriteBatch __0)
        {
            if (GetTransferChest(__instance) is not Chest chest || __instance.ItemsToGrabMenu == null || !__instance.showReceivingMenu)
                return;

            string text = TransferChestService.GetMenuDescription(chest);
            if (string.IsNullOrWhiteSpace(text))
                return;

            var slots = __instance.ItemsToGrabMenu;
            if (slots.inventory == null || slots.inventory.Count == 0)
                return;

            // PC版のdrawDialogueBoxへ渡す座標と、実際に見える枠の位置は異なります。
            // Androidでは収納枠を直接保持しているので、従来どおりtopInvを使用します。
            int border = IClickableMenu.borderWidth;
            int side = IClickableMenu.spaceToClearSideBorder;
            int top = IClickableMenu.spaceToClearTopBorder;
            int offset = storageSpaceTopBorderOffset?.GetValue(__instance) is int value ? value : 0;
            Rectangle panel = mobileTopInventory?.GetValue(__instance) is Rectangle mobile && !mobile.IsEmpty
                ? mobile
                : GetPcPanelBounds(new Rectangle(slots.xPositionOnScreen - border - side,
                    slots.yPositionOnScreen - border - top + offset,
                    slots.width + 2 * (border + side),
                    slots.height + top + 2 * border - offset));

            var font = Game1.smallFont;
            Vector2 size = font.MeasureString(text);
            Rectangle bounds = GetHeaderBounds(panel,
                Game1.uiViewport.Width, Game1.uiViewport.Height, (int)Math.Ceiling(size.Y));
            if (bounds.IsEmpty)
                return;

            // UI倍率や狭いウインドウでもテキストを1行で収め、収納ウインドウ全体と重ならないようにします。
            float scale = Math.Min(1f, Math.Min((bounds.Width - 24f) / Math.Max(1f, size.X),
                (bounds.Height - 12f) / Math.Max(1f, size.Y)));
            if (scale <= 0f)
                return;

            var source = new Rectangle(0, 256, 60, 60);
            if (drawBoxPc != null)
                drawBoxPc(__0, Game1.menuTexture, source, bounds.X, bounds.Y, bounds.Width, bounds.Height, Color.White, 0.5f, false, -1f);
            else if (drawBoxAndroid != null)
                drawBoxAndroid(__0, Game1.menuTexture, source, bounds.X, bounds.Y, bounds.Width, bounds.Height, Color.White, 0.5f, false, -1f, false);
            else
                return;
            Vector2 position = new(bounds.Center.X - size.X * scale / 2f, bounds.Center.Y - size.Y * scale / 2f);
            __0.DrawString(font, text, position, Game1.textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);

            // 案内ウインドウがバニラのマウスカーソルを覆う場合だけ描き直します。
            if (bounds.Contains(Game1.getMouseX(), Game1.getMouseY()))
                __instance.drawMouse(__0);
        }

        /// <summary>PC版の通常収納メニューで実際に描画される枠の範囲に補正します。</summary>
        private static Rectangle GetPcPanelBounds(Rectangle dialogueBox)
        {
            // Game1.drawDialogueBoxは通常の収納枠の上端を64px下げて描画します。
            // さらにmenuTextureの各外縁に16pxの透明部分があります。
            const int dialogueTopOffset = 64;
            const int transparentBorder = 16;
            return new Rectangle(dialogueBox.X + transparentBorder,
                dialogueBox.Y + dialogueTopOffset + transparentBorder,
                dialogueBox.Width - 2 * transparentBorder,
                dialogueBox.Height - dialogueTopOffset - 2 * transparentBorder);
        }

        /// <summary>実際の収納枠の直上に一定の間隔で案内を配置します。</summary>
        private static Rectangle GetHeaderBounds(Rectangle panel, int viewportWidth, int viewportHeight, int textHeight)
        {
            const int margin = 4;
            const int gap = 8;
            const int minHeight = 30;
            int x = Math.Max(margin, panel.Left);
            int right = Math.Min(viewportWidth - margin, panel.Right);
            if (panel.Width <= 0 || panel.Height <= 0 || right - x < 64 || viewportHeight <= 0)
                return Rectangle.Empty;

            int upperLimit = panel.Top - gap;
            if (upperLimit > viewportHeight - margin)
                return Rectangle.Empty;

            int preferredHeight = Math.Max(minHeight, textHeight + 20);
            int height = Math.Min(preferredHeight, upperLimit - margin);
            if (height >= minHeight)
                return new Rectangle(x, upperLimit - height, right - x, height);

            // 枠の上部に収まらない場合は、収納枠に重ねたり別の位置に移動したりしません。
            return Rectangle.Empty;
        }
    }
}
