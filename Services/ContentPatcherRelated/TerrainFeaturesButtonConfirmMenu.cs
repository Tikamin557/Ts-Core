using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace Ts_Core.Services.ContentPatcherRelated
{
    /// <summary>
    /// GMCMの子メニューとして、実行内容の確認と実行結果を表示します。
    /// 対象が多い場合は確認内容をスクロールでき、GMCMの未保存設定には触れません。
    /// </summary>
    internal sealed class TerrainFeaturesButtonConfirmMenu : IClickableMenu
    {
        private readonly ITranslationHelper translation;
        private readonly IMonitor monitor;
        private readonly TerrainFeaturesButtonOperation operation;
        private readonly Func<string?> unavailableReason;
        private Rectangle bodyBounds, confirmBounds, cancelBounds, upBounds, downBounds;
        private List<string> lines = new();
        private int scroll, visibleLines;
        private bool completed;
        private string? resultText;
        private int lineHeight;

        internal TerrainFeaturesButtonConfirmMenu(ITranslationHelper translation, IMonitor monitor,
            TerrainFeaturesButtonOperation operation, Func<string?> unavailableReason)
        {
            this.translation = translation;
            this.monitor = monitor;
            this.operation = operation;
            this.unavailableReason = unavailableReason;
            RebuildLayout();
        }

        private string T(string key) => translation.Get(key);

        //----------------------------------------
        // レイアウト・スクロール
        //----------------------------------------

        private void RebuildLayout()
        {
            int w = Math.Min(900, Game1.uiViewport.Width - 24);
            int h = Math.Min(620, Game1.uiViewport.Height - 24);
            initialize((Game1.uiViewport.Width - w) / 2, (Game1.uiViewport.Height - h) / 2, w, h);
            int padding = height < 360 ? 12 : 24;
            int buttonHeight = Math.Clamp(height / 8, 40, 60);
            int titleHeight = Math.Clamp(height / 8, 36, 60);
            int buttonY = yPositionOnScreen + height - padding - buttonHeight;
            int buttonWidth = (width - padding * 2 - 12) / 2;
            confirmBounds = new Rectangle(xPositionOnScreen + padding, buttonY, buttonWidth, buttonHeight);
            cancelBounds = new Rectangle(confirmBounds.Right + 12, buttonY, buttonWidth, buttonHeight);
            int bodyTop = yPositionOnScreen + titleHeight + padding;
            bodyBounds = new Rectangle(xPositionOnScreen + padding, bodyTop,
                Math.Max(1, width - padding * 2 - 52), Math.Max(1, buttonY - bodyTop - 12));
            upBounds = new Rectangle(bodyBounds.Right + 8, bodyBounds.Top, 44, 44);
            downBounds = new Rectangle(bodyBounds.Right + 8, bodyBounds.Bottom - 44, 44, 44);
            lineHeight = Math.Max(24, Game1.smallFont.LineSpacing + 5);
            visibleLines = Math.Max(1, bodyBounds.Height / lineHeight);
            lines.Clear();
            if (completed)
                AddLines(resultText ?? "");
            else
            {
                AddLines(T("config.TerrainFeaturesButton.confirmWarning"));
                AddLines(T("config.TerrainFeaturesButton.operation") + ": " + T("terrainFeatures.operation." + operation.Operation));
                AddLines(T("config.TerrainFeaturesButton.targets") + ": " + string.Join(", ", operation.Targets.Select(target => T("terrainFeatures.target." + target))));
                AddLines(T("config.TerrainFeaturesButton.locations") + $" ({operation.Locations.Length})");
                foreach (string id in operation.Locations)
                    AddLines("  " + operation.GetLocationDisplayName(id));
            }
            scroll = Math.Clamp(scroll, 0, Math.Max(0, lines.Count - visibleLines));
        }

        /// <summary>長いロケーション表示名やIDも画面幅に収まるよう分割します。</summary>
        private void AddLines(string text)
        {
            string wrapped = Game1.parseText(text, Game1.smallFont, bodyBounds.Width);
            foreach (string line in wrapped.Split('\n'))
            {
                string rest = line;
                while (rest.Length > 0 && Game1.smallFont.MeasureString(rest).X > bodyBounds.Width)
                {
                    int length = rest.Length;
                    while (length > 1 && Game1.smallFont.MeasureString(rest[..length]).X > bodyBounds.Width)
                        length--;
                    lines.Add(rest[..length]);
                    rest = rest[length..];
                }
                lines.Add(rest);
            }
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
        {
            base.gameWindowSizeChanged(oldBounds, newBounds);
            RebuildLayout();
        }

        public override void receiveScrollWheelAction(int direction)
        {
            scroll = Math.Clamp(scroll - Math.Sign(direction), 0, Math.Max(0, lines.Count - visibleLines));
        }

        //----------------------------------------
        // 入力・実行
        //----------------------------------------

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            if (cancelBounds.Contains(x, y))
            {
                exitThisMenu();
                return;
            }
            if (lines.Count > visibleLines)
            {
                if (upBounds.Contains(x, y)) { receiveScrollWheelAction(1); return; }
                if (downBounds.Contains(x, y)) { receiveScrollWheelAction(-1); return; }
            }
            if (completed || !confirmBounds.Contains(x, y))
                return;

            // 確認画面を開いてから状態が変化した場合も、実行直前に拒否します。
            completed = true;
            try
            {
                string? reason = unavailableReason();
                if (reason != null)
                    resultText = reason;
                else
                {
                    Game1.playSound("Ship");
                    var (success, failed) = operation.Execute(monitor);
                    resultText = T("terrainFeatures.completed").Replace("{{success}}", success.ToString()).Replace("{{failed}}", failed.ToString());
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"Terrain features button execution failed: {ex}", LogLevel.Error);
                resultText = T("config.TerrainFeaturesButton.executionError");
            }
            scroll = 0;
            RebuildLayout();
        }

        public override void receiveKeyPress(Keys key)
        {
            if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
            {
                exitThisMenu();
                return;
            }
            if (key == Keys.Up) receiveScrollWheelAction(1);
            else if (key == Keys.Down) receiveScrollWheelAction(-1);
        }

        //----------------------------------------
        // 描画
        //----------------------------------------

        public override void draw(SpriteBatch b)
        {
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);
            IClickableMenu.drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);
            DrawCentered(b, T("terrainFeatures.title"), new Rectangle(xPositionOnScreen + 12, yPositionOnScreen + 8, width - 24, Math.Max(1, bodyBounds.Top - yPositionOnScreen - 16)), Game1.dialogueFont);
            for (int i = 0; i < visibleLines && scroll + i < lines.Count; i++)
                b.DrawString(Game1.smallFont, lines[scroll + i], new Vector2(bodyBounds.X, bodyBounds.Y + i * lineHeight), Game1.textColor);
            if (lines.Count > visibleLines)
            {
                DrawButton(b, upBounds, "^", scroll > 0);
                DrawButton(b, downBounds, "v", scroll < lines.Count - visibleLines);
            }
            if (!completed)
                DrawButton(b, confirmBounds, T("terrainFeatures.confirmButton"), true);
            DrawButton(b, cancelBounds, completed ? T("config.TerrainFeaturesButton.close") : T("terrainFeatures.cancel"), true);
            drawMouse(b);
        }

        private static void DrawButton(SpriteBatch b, Rectangle bounds, string text, bool enabled)
        {
            IClickableMenu.drawTextureBox(b, bounds.X, bounds.Y, bounds.Width, bounds.Height, enabled ? Color.White : Color.Gray);
            DrawCentered(b, text, bounds, Game1.smallFont);
        }

        private static void DrawCentered(SpriteBatch b, string text, Rectangle bounds, SpriteFont font)
        {
            Vector2 size = font.MeasureString(text);
            float scale = Math.Min(1f, Math.Min((bounds.Width - 8f) / Math.Max(1f, size.X), (bounds.Height - 8f) / Math.Max(1f, size.Y)));
            b.DrawString(font, text, new Vector2(bounds.Center.X - size.X * scale / 2f, bounds.Center.Y - size.Y * scale / 2f),
                Game1.textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }
}
