using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace Ts_Core.Services.VanillaFixes
{
    /// <summary>
    /// ズーム倍率が100%未満の状態でセーブを読み込んだ際に、
    /// バニラのチャット欄が画面上方へずれる不具合を修正します。
    /// </summary>
    internal static class ChatBoxPositionFixService
    {
        //----------------------------------------
        // 状態
        //----------------------------------------

        private static IMonitor? Monitor;

        private static readonly PerScreen<bool> Pending =
            new(() => false);

        //----------------------------------------
        // 初期化
        //----------------------------------------

        internal static void Initialize(
            IModHelper helper,
            IMonitor monitor)
        {
            Monitor = monitor;

            helper.Events.GameLoop.SaveLoaded
                += OnSaveLoaded;

            helper.Events.Display.RenderingHud
                += OnRenderingHud;

            helper.Events.GameLoop.ReturnedToTitle
                += OnReturnedToTitle;
        }

        //----------------------------------------
        // セーブ読み込み
        //----------------------------------------

        private static void OnSaveLoaded(
            object? sender,
            SaveLoadedEventArgs e)
        {
            Pending.Value = true;
        }

        private static void OnReturnedToTitle(
            object? sender,
            ReturnedToTitleEventArgs e)
        {
            Pending.Value = false;
        }

        //----------------------------------------
        // チャット欄の再配置
        //----------------------------------------

        /// <summary>
        /// UI描画モードへ切り替わった後、正しいUI Viewportを使用して
        /// チャット欄の位置を1回だけ確認します。
        /// </summary>
        private static void OnRenderingHud(
            object? sender,
            RenderingHudEventArgs e)
        {
            if (!Pending.Value
                || !Context.IsWorldReady
                || !Game1.uiMode
                || Game1.uiViewport.Width <= 0
                || Game1.uiViewport.Height <= 0
                || Game1.chatBox is not ChatBox chatBox)
            {
                return;
            }

            Pending.Value = false;

            // 今回確認されたズームアウト時の位置ずれのみ対象とします。
            if (Game1.options.zoomLevel >= 1f)
                return;

            // チャット欄を独自実装へ置き換える他Modには介入しません。
            if (chatBox.GetType() != typeof(ChatBox)
                && chatBox.GetType().FullName != "StardewModdingAPI.Framework.SChatBox")
            {
                return;
            }

            if (chatBox.width != 896 || chatBox.height != 56)
                return;

            try
            {
                // バニラのChatBox.updatePositionと同じ座標・SafeArea計算。
                int expectedX = 0;
                int expectedY = Game1.uiViewport.Height - chatBox.height;

                Utility.makeSafe(
                    ref expectedX,
                    ref expectedY,
                    chatBox.width,
                    chatBox.height);

                if (chatBox.xPositionOnScreen != expectedX
                    || chatBox.yPositionOnScreen >= expectedY)
                {
                    return;
                }

                int previousY = chatBox.yPositionOnScreen;

                // ゲーム標準の位置再計算で、描画と入力判定の両方を更新します。
                // ウィンドウサイズそのものは変更しません。
                Rectangle bounds =
                    new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);

                chatBox.gameWindowSizeChanged(bounds, bounds);

                Monitor?.Log(
                    $"Corrected chat box position after loading: Y={previousY} -> {chatBox.yPositionOnScreen}.",
                    LogLevel.Trace);
            }
            catch (Exception ex)
            {
                Monitor?.Log(
                    $"Could not correct chat box position after loading: {ex}",
                    LogLevel.Trace);
            }
        }
    }
}
