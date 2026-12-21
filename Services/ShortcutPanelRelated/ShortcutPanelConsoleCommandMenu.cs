using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using System.Reflection;

namespace Ts_Core.Services.ShortcutPanelRelated
{
    /// <summary>1つのショートカットへ保存するSMAPIコマンドを入力します。登録時には実行しません。</summary>
    internal sealed class ShortcutPanelConsoleCommandMenu : IClickableMenu
    {
        private readonly ITranslationHelper translation;
        private readonly Action<string> onSelected;
        private readonly bool isAndroid;
        private readonly TextBox textBox;
        private Rectangle titleBounds, exampleBounds, inputBounds, statusBounds, registerBounds, cancelBounds;
        private int layoutWidth, layoutHeight;
        private string? errorKey;

        // Android版はTextBoxのコンストラクタにbool引数2つが追加されています。
        // 直接newするとAndroidの互換性チェックで拒否されるため、両参照DLLのシグネチャに対応します。
        private static readonly Lazy<ConstructorInfo?> TextBoxConstructor = new(FindTextBoxConstructor);

        private static ConstructorInfo? FindTextBoxConstructor()
        {
            Type[] parameters = { typeof(Texture2D), typeof(Texture2D), typeof(SpriteFont), typeof(Color) };
            try
            {
                return typeof(TextBox).GetConstructor(parameters)
                    ?? typeof(TextBox).GetConstructor(parameters.Concat(new[] { typeof(bool), typeof(bool) }).ToArray());
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsInputAvailable() => TextBoxConstructor.Value != null;

        private static TextBox CreateTextBox()
        {
            ConstructorInfo constructor = TextBoxConstructor.Value
                ?? throw new NotSupportedException("The TextBox constructor is unavailable.");
            object?[] args = constructor.GetParameters().Length == 4
                ? new object?[] { null, null, Game1.smallFont, Game1.textColor }
                : new object?[] { null, null, Game1.smallFont, Game1.textColor, true, false };
            return (TextBox)constructor.Invoke(args);
        }

        internal ShortcutPanelConsoleCommandMenu(
            ITranslationHelper translation, Action<string> onSelected, bool isAndroid)
        {
            this.translation = translation;
            this.onSelected = onSelected;
            this.isAndroid = isAndroid;

            // バニラのKeyboardDispatcherを利用し、通常の文字入力・ペースト・Androidのキーボードに対応します。
            // 描画は独自に行い、表示幅を超えた文字列も保存内容から切り捨てないようにします。
            textBox = CreateTextBox();
            textBox.limitWidth = false;
            textBox.textLimit = -1;
            textBox.TitleText = translation.Get("shortcutPanel.ConsoleCommand.title");
            RebuildLayout();
            if (!isAndroid)
            {
                textBox.OnEnterPressed += _ => Register();
                textBox.Selected = true;
            }
        }

        //----------------------------------------
        // Layout
        //----------------------------------------

        /// <summary>UIのViewportに合わせて入力欄・確認ボタン・キャンセルを再配置します。</summary>
        private void RebuildLayout()
        {
            layoutWidth = Game1.uiViewport.Width;
            layoutHeight = Game1.uiViewport.Height;
            int menuWidth = Math.Max(1, Math.Min(1000, layoutWidth - 32));
            int menuHeight = Math.Max(1, Math.Min(320, layoutHeight - 32));
            initialize((layoutWidth - menuWidth) / 2, (layoutHeight - menuHeight) / 2, menuWidth, menuHeight);

            int padding = Math.Min(24, width / 10);
            int contentWidth = Math.Max(1, width - 2 * padding);
            int innerX = xPositionOnScreen + padding;
            int availableHeight = Math.Max(1, height - padding * 2);
            int line = Math.Max(1, availableHeight / 5);
            int top = yPositionOnScreen + padding;
            titleBounds = new Rectangle(innerX, top, contentWidth, line);
            exampleBounds = new Rectangle(innerX, top + line, contentWidth, line);
            inputBounds = new Rectangle(innerX, top + line * 2, contentWidth, line);
            statusBounds = new Rectangle(innerX, top + line * 3, contentWidth, line);
            int gap = Math.Min(12, contentWidth / 8);
            int buttonWidth = Math.Max(1, (contentWidth - gap) / 2);
            registerBounds = new Rectangle(innerX, top + line * 4, buttonWidth, line);
            cancelBounds = new Rectangle(innerX + buttonWidth + gap, top + line * 4, buttonWidth, line);

            textBox.X = inputBounds.X;
            textBox.Y = inputBounds.Y;
            textBox.Width = inputBounds.Width;
            textBox.Height = inputBounds.Height;
        }

        private void EnsureLayout()
        {
            if (layoutWidth != Game1.uiViewport.Width || layoutHeight != Game1.uiViewport.Height)
                RebuildLayout();
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => RebuildLayout();

        //----------------------------------------
        // Input / Save
        //----------------------------------------

        public override void receiveLeftClick(int x, int y, bool playSound = true)
        {
            EnsureLayout();
            if (registerBounds.Contains(x, y))
            {
                Register();
                return;
            }

            if (cancelBounds.Contains(x, y))
            {
                exitThisMenu();
                return;
            }

            if (inputBounds.Contains(x, y))
            {
                errorKey = null;
                if (isAndroid)
                {
                    // 入力欄の再タップでもAndroidの標準キーボードを開きます。
                    textBox.Selected = false;
                    textBox.Update();
                }
                else
                    textBox.Selected = true;
            }
        }

        public override void receiveKeyPress(Keys key)
        {
            if (key == Keys.Escape)
                exitThisMenu();
            // 文字入力はKeyboardDispatcherに任せ、入力中にゲームメニュー用のキーを消費しないようにします。
        }

        /// <summary>空欄は登録せず、明示的な登録操作でのみスロットを書き換えます。</summary>
        private void Register()
        {
            if (!ReferenceEquals(Game1.activeClickableMenu, this))
                return;

            if (!ShortcutPanelConsoleCommandService.TryNormalize(textBox.Text, out string command))
            {
                errorKey = "shortcutPanel.ConsoleCommand.invalid";
                Game1.playSound("cancel");
                return;
            }

            try
            {
                onSelected(command);
                Game1.playSound("smallSelect");
                exitThisMenu(false);
            }
            catch
            {
                errorKey = "shortcutPanel.ConsoleCommand.saveError";
                Game1.playSound("cancel");
            }
        }

        /// <summary>閉じた入力欄がキーボード入力を受け続けないようにします。</summary>
        internal void ReleaseInput()
        {
            textBox.Selected = false;
            if (ReferenceEquals(Game1.keyboardDispatcher.Subscriber, textBox))
                Game1.keyboardDispatcher.Subscriber = null;
        }

        protected override void cleanupBeforeExit()
        {
            ReleaseInput();
            base.cleanupBeforeExit();
        }

        //----------------------------------------
        // Draw
        //----------------------------------------

        public override void draw(SpriteBatch b)
        {
            EnsureLayout();
            b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, layoutWidth, layoutHeight), Color.Black * 0.65f);
            DrawBox(b, new Rectangle(xPositionOnScreen, yPositionOnScreen, width, height), Color.White);
            DrawCenteredText(b, titleBounds, translation.Get("shortcutPanel.ConsoleCommand.title"), Game1.dialogueFont, Game1.textColor);
            DrawCenteredText(b, exampleBounds, translation.Get("shortcutPanel.ConsoleCommand.example"), Game1.smallFont, Game1.textColor);

            DrawBox(b, inputBounds, textBox.Selected ? Color.Wheat : Color.White);
            string text = textBox.Text;
            float scale = Math.Min(1f, Math.Max(0.1f, (inputBounds.Height - 16f) / Game1.smallFont.LineSpacing));
            float maxWidth = Math.Max(1, (inputBounds.Width - 32f) / scale);
            // バニラTextBoxと同じように長い入力は末尾を表示します。保存する完全な文字列は変更しません。
            string visible = FitText(text, Game1.smallFont, maxWidth, showEnd: true);
            Vector2 size = Game1.smallFont.MeasureString(visible) * scale;
            Vector2 position = new(inputBounds.X + 12, inputBounds.Center.Y - size.Y / 2f);
            b.DrawString(Game1.smallFont, visible, position, Game1.textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            if (textBox.Selected && Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000 < 500)
            {
                b.Draw(Game1.staminaRect, new Rectangle((int)(position.X + size.X + 2), (int)position.Y,
                    2, Math.Max(1, (int)(Game1.smallFont.LineSpacing * scale))), Game1.textColor);
            }

            if (errorKey != null)
                DrawCenteredText(b, statusBounds, translation.Get(errorKey), Game1.smallFont, Color.DarkRed);
            else
                DrawCenteredText(b, statusBounds, translation.Get("shortcutPanel.ConsoleCommand.hint"), Game1.smallFont, Game1.textColor);

            DrawBox(b, registerBounds, Color.White);
            DrawCenteredText(b, registerBounds, translation.Get("shortcutPanel.ConsoleCommand.register"), Game1.smallFont, Game1.textColor);
            DrawBox(b, cancelBounds, Color.White);
            DrawCenteredText(b, cancelBounds, translation.Get("shortcutPanel.cancel"), Game1.smallFont, Game1.textColor);
            drawMouse(b);
        }

        private static void DrawBox(SpriteBatch b, Rectangle bounds, Color color)
        {
            float scale = Math.Min(1f, Math.Min(bounds.Width, bounds.Height) / 64f);
            drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                bounds.X, bounds.Y, bounds.Width, bounds.Height, color, scale, drawShadow: false);
        }

        private static void DrawCenteredText(SpriteBatch b, Rectangle bounds, string text, SpriteFont font, Color color)
        {
            Vector2 size = font.MeasureString(text);
            float scale = Math.Min(1f, Math.Min(Math.Max(1, bounds.Width - 16) / Math.Max(1f, size.X),
                Math.Max(1, bounds.Height - 8) / Math.Max(1f, size.Y)));
            b.DrawString(font, text, new Vector2(bounds.Center.X, bounds.Center.Y) - size * scale / 2f,
                color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        /// <summary>画面内に収まる表示用の文字列を返します。元のコマンドは変更しません。</summary>
        internal static string FitText(string text, SpriteFont font, float maxWidth, bool showEnd = false)
        {
            if (font.MeasureString(text).X <= maxWidth)
                return text;
            const string dots = "...";
            if (font.MeasureString(dots).X > maxWidth)
                return string.Empty;

            int low = 0, high = text.Length;
            while (low < high)
            {
                int mid = low + (high - low + 1) / 2;
                string sample = showEnd ? dots + text.Substring(text.Length - mid) : text.Substring(0, mid) + dots;
                if (font.MeasureString(sample).X <= maxWidth)
                    low = mid;
                else
                    high = mid - 1;
            }
            return showEnd ? dots + text.Substring(text.Length - low) : text.Substring(0, low) + dots;
        }
    }
}
