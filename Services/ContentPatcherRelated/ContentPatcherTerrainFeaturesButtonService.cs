using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using System.Reflection;
using Ts_Core.Interfaces;
using Ts_Core.Models.ContentPatcherRelated;

namespace Ts_Core.Services.ContentPatcherRelated
{
    /// <summary>
    /// <c>TsCore/TerrainFeaturesButtons</c> に登録された定義を使用して、
    /// Content Patcher Content PackのGMCMへ地形要素管理の実行確認画面を開くボタンを追加します。
    /// </summary>
    internal static class ContentPatcherTerrainFeaturesButtonService
    {
        private const int ButtonWidth = 360;
        private const int ButtonHeight = 64;

        private static IModHelper? Helper;
        private static IMonitor? Monitor;
        private static IGenericModConfigMenuApi? GmcmApi;
        private static bool Initialized;

        private static IManifest? RegisteringManifest;
        private static readonly List<(string Id, TerrainFeaturesButtonModel Model)> PendingDefinitions = new();
        private static bool IsAddingOption;

        // 描画とクリックの状態は分割画面ごとに保持します。
        private sealed class DrawState
        {
            public long Tick = -1;
            public IClickableMenu? Menu;
            public List<(Rectangle Bounds, TerrainFeaturesButtonModel Model)> Buttons = new();
            public string? HoverText;
            public TerrainFeaturesButtonModel? Pending;
            public IClickableMenu? PendingMenu;
        }

        private static readonly PerScreen<DrawState> States = new(() => new DrawState());

        /// <summary>入力監視を初期化します。</summary>
        internal static void Initialize(IModHelper helper)
        {
            if (Initialized)
                return;

            Initialized = true;
            Helper = helper;
            // MonitorはGMCM登録時に取得します。

            helper.Events.Input.ButtonPressed += OnButtonPressed;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.RenderingActiveMenu += OnRenderingActiveMenu;
            helper.Events.Display.RenderedActiveMenu += OnRenderedActiveMenu;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => States.ResetAllScreens();
        }

        /// <summary>Content Patcherが対象Content PackのGMCMを登録する直前にボタン定義を準備します。</summary>
        internal static void BeginConfigMenuRegistration(
            object rawContentPack,
            IModHelper helper,
            IMonitor monitor)
        {
            ClearConfigMenuRegistration();
            Monitor = monitor;

            if (rawContentPack is not IContentPack contentPack)
                return;

            GmcmApi ??= helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(
                "spacechase0.GenericModConfigMenu");

            if (GmcmApi == null)
                return;

            Dictionary<string, TerrainFeaturesButtonModel>? definitions = LoadDefinitions(helper, monitor);
            if (definitions == null)
                return;

            foreach ((string id, TerrainFeaturesButtonModel model) in definitions)
            {
                if (model != null && string.Equals(
                    model.ContentPackId,
                    contentPack.Manifest.UniqueID,
                    StringComparison.OrdinalIgnoreCase))
                {
                    PendingDefinitions.Add((id, model));
                }
            }

            if (PendingDefinitions.Count > 0)
                RegisteringManifest = contentPack.Manifest;
        }

        /// <summary>BeforeField / AfterFieldを見つけられなかったボタンをGMCM末尾へ追加します。</summary>
        internal static void CompleteConfigMenuRegistration(IModHelper helper, IMonitor monitor)
        {
            try
            {
                foreach ((string id, TerrainFeaturesButtonModel model) in PendingDefinitions.ToArray())
                {
                    AddGmcmOption(id, model, helper);

                    string targetField = !string.IsNullOrWhiteSpace(model.BeforeField)
                        ? model.BeforeField
                        : model.AfterField;

                    if (!string.IsNullOrWhiteSpace(targetField))
                    {
                        monitor.Log(
                            $"Could not find GMCM field '{targetField}' for terrain features button '{id}'. " +
                            "The button was added at the end of the menu.",
                            LogLevel.Trace);
                    }
                }
            }
            finally
            {
                ClearConfigMenuRegistration();
            }
        }

        /// <summary>Content PatcherがConfig項目を追加する直前に、BeforeFieldで指定されたボタンを登録します。</summary>
        internal static void BeforeContentPatcherFieldAdded(string fieldName)
        {
            if (IsAddingOption
                || RegisteringManifest == null
                || PendingDefinitions.Count == 0
                || Helper == null)
            {
                return;
            }

            foreach ((string id, TerrainFeaturesButtonModel model) in PendingDefinitions.ToArray())
            {
                if (!string.Equals(model.BeforeField, fieldName, StringComparison.OrdinalIgnoreCase))
                    continue;

                AddGmcmOption(id, model, Helper);
                PendingDefinitions.Remove((id, model));
            }
        }

        /// <summary>Position Pickerが監視しているContent Patcher AddField()から項目追加を通知されます。</summary>
        internal static void AfterContentPatcherFieldAdded(string fieldName)
        {
            if (IsAddingOption
                || RegisteringManifest == null
                || PendingDefinitions.Count == 0
                || Helper == null)
            {
                return;
            }

            foreach ((string id, TerrainFeaturesButtonModel model) in PendingDefinitions.ToArray())
            {
                if (!string.IsNullOrWhiteSpace(model.BeforeField)
                    || !string.Equals(model.AfterField, fieldName, StringComparison.OrdinalIgnoreCase))
                    continue;

                AddGmcmOption(id, model, Helper);
                PendingDefinitions.Remove((id, model));
            }
        }

        /// <summary>対象Content PackのGMCMへ地形要素管理ボタンを追加します。</summary>
        private static void AddGmcmOption(string id, TerrainFeaturesButtonModel model, IModHelper helper)
        {
            if (GmcmApi == null || RegisteringManifest == null)
                return;

            try
            {
                IsAddingOption = true;

                GmcmApi.AddComplexOption(
                    RegisteringManifest,
                    name: () => GetText(model.GMCM_Name, "terrainFeatures.title", helper),
                    draw: (spriteBatch, position) => DrawButton(spriteBatch, position, model),
                    tooltip: () => GetText(model.GMCM_Description, "config.TerrainFeaturesButton.description", helper),
                    height: () => ButtonHeight,
                    fieldId: $"TsCore.TerrainFeaturesButtons.{id}");
            }
            catch (Exception ex)
            {
                Monitor?.Log($"Failed to register terrain features button '{id}': {ex}", LogLevel.Error);
            }
            finally
            {
                IsAddingOption = false;
            }
        }

        //----------------------------------------
        // GMCM 描画・入力
        //----------------------------------------

        /// <summary>描画されているボタンだけを現在のクリック対象にします。</summary>
        private static void OnRenderingActiveMenu(object? sender, RenderingActiveMenuEventArgs e)
        {
            DrawState state = States.Value;
            state.Tick = Game1.ticks;
            state.Menu = GetSettingsMenu();
            state.Buttons.Clear();
            state.HoverText = null;
        }

        /// <summary>既存のGMCMボタンに合わせて描画し、スクロールによるクリップ領域も考慮します。</summary>
        private static void DrawButton(SpriteBatch spriteBatch, Vector2 position, TerrainFeaturesButtonModel model)
        {
            var bounds = new Rectangle((int)position.X, (int)position.Y, ButtonWidth, ButtonHeight);
            Rectangle visible = Rectangle.Intersect(bounds, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height));
            // GMCMのTableはUI座標系のScissorRectangleで行をクリップしています。
            visible = Rectangle.Intersect(visible, spriteBatch.GraphicsDevice.ScissorRectangle);
            DrawState state = States.Value;
            if (state.Menu != null && visible.Width > 0 && visible.Height > 0)
                state.Buttons.Add((visible, model));

            string? unavailableReason = GetUnavailableReason(model);
            bool available = unavailableReason == null;
            bool hover = state.Menu != null && visible.Contains(Game1.getMousePosition());
            float alpha = available ? (hover ? 1f : 0.9f) : 0.45f;
            IClickableMenu.drawTextureBox(spriteBatch, bounds.X, bounds.Y, bounds.Width, bounds.Height,
                available ? Color.White * alpha : Color.White);
            if (!available)
            {
                spriteBatch.Draw(Game1.fadeToBlackRect,
                    new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width - 8, bounds.Height - 8),
                    Color.White * 0.45f);
            }
            string text = Helper == null ? "Execute" : GetText(model.GMCM_Button, "config.TerrainFeaturesButton.button", Helper);
            Vector2 size = Game1.smallFont.MeasureString(text);
            float scale = Math.Min(1f, (bounds.Width - 20f) / Math.Max(1f, size.X));
            spriteBatch.DrawString(Game1.smallFont, text,
                new Vector2(bounds.Center.X - size.X * scale / 2f, bounds.Center.Y - size.Y * scale / 2f),
                Game1.textColor * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

            if (hover && Helper != null && !IsGmcmDropdownActiveOrRecentlyClosed())
                state.HoverText = unavailableReason ?? GetText(model.GMCM_Description, "config.TerrainFeaturesButton.description", Helper);
        }

        /// <summary>現在のGMCM設定画面を取得します。子画面やキーバインド編集中は操作を受け付けません。</summary>
        private static IClickableMenu? GetSettingsMenu()
        {
            IClickableMenu? menu = Game1.activeClickableMenu is TitleMenu
                ? TitleMenu.subMenu
                : Game1.activeClickableMenu;
            while (menu?.GetChildMenu() is IClickableMenu child)
                menu = child;
            if (menu?.GetType().FullName != "GenericModConfigMenu.Framework.SpecificModConfigMenu")
                return null;
            try
            {
                if (menu.GetType().GetProperty("IsBindingKey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(menu) is true)
                    return null;
            }
            catch (Exception)
            {
                return null;
            }
            return menu;
        }

        private static bool IsCurrentContentPack(TerrainFeaturesButtonModel model)
        {
            return GmcmApi != null && GmcmApi.TryGetCurrentMenu(out IManifest currentMod, out _)
                && string.Equals(currentMod.UniqueID, model.ContentPackId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>クリックした定義を保持し、左ボタンを離した後に確認画面を開きます。</summary>
        private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
        {
            DrawState state = States.Value;
            if (e.Button != SButton.MouseLeft || state.Menu == null
                || Game1.ticks > state.Tick + 1 || !ReferenceEquals(GetSettingsMenu(), state.Menu)
                || IsGmcmDropdownActiveOrRecentlyClosed())
                return;

            Point cursor = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels).ToPoint();
            foreach (var button in state.Buttons.AsEnumerable().Reverse())
            {
                if (!button.Bounds.Contains(cursor) || !IsCurrentContentPack(button.Model))
                    continue;
                if (GetUnavailableReason(button.Model) != null)
                    return;
                state.Pending = button.Model;
                state.PendingMenu = state.Menu;
                Helper?.Input.Suppress(e.Button);
                Game1.playSound("smallSelect");
                return;
            }
        }

        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            DrawState state = States.Value;
            if (state.Pending == null || Mouse.GetState().LeftButton != ButtonState.Released)
                return;

            TerrainFeaturesButtonModel model = state.Pending;
            IClickableMenu? menu = state.PendingMenu;
            state.Pending = null;
            state.PendingMenu = null;
            if (menu == null || !ReferenceEquals(menu, GetSettingsMenu()) || !IsCurrentContentPack(model)
                || IsGmcmDropdownActiveOrRecentlyClosed() || GetUnavailableReason(model) != null
                || Helper == null || Monitor == null || !TerrainFeaturesButtonOperation.TryParse(model, out var operation) || operation == null)
                return;

            // GMCMの設定を暗黙に保存せず、確認画面だけを子メニューとして表示します。
            menu.SetChildMenu(new TerrainFeaturesButtonConfirmMenu(Helper.Translation, Monitor, operation,
                () => GetUnavailableReason(model)));
        }

        /// <summary>通常のGMCM Tooltipより後で利用不可理由を描画します。</summary>
        private static void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
        {
            DrawState state = States.Value;
            if (state.Tick != Game1.ticks || string.IsNullOrWhiteSpace(state.HoverText)
                || state.Menu == null || !ReferenceEquals(state.Menu, GetSettingsMenu())
                || IsGmcmDropdownActiveOrRecentlyClosed())
                return;
            DrawButtonHoverText(e.SpriteBatch, state.HoverText);
        }

        /// <summary>タイトル画面、ゲスト、不正な定義、存在しないロケーションでは実行できません。</summary>
        private static string? GetUnavailableReason(TerrainFeaturesButtonModel model)
        {
            if (Helper == null)
                return "Unavailable";
            if (!Context.IsWorldReady || Game1.currentLocation == null || Game1.eventUp
                || Game1.farmEvent != null || Game1.currentMinigame != null)
                return GetText(model.GMCM_WorldRequired, "config.TerrainFeaturesButton.worldRequired", Helper);
            if (!Context.IsMainPlayer)
                return GetText(model.GMCM_HostRequired, "terrainFeatures.hostOnly", Helper);
            if (!TerrainFeaturesButtonOperation.TryParse(model, out var operation) || operation == null)
                return Helper.Translation.Get("config.TerrainFeaturesButton.invalid");
            if (!operation.TryResolveLocations(out _))
                return GetText(model.GMCM_LocationRequired, "config.TerrainFeaturesButton.locationRequired", Helper);
            return null;
        }

        /// <summary>
        /// GMCMのドロップダウンが開いている間と閉じた直後は、背後のボタンへの操作を防ぎます。
        /// GMCMの内部構造が変更された場合は、通常のボタン処理を維持します。
        /// </summary>
        private static bool IsGmcmDropdownActiveOrRecentlyClosed()
        {
            try
            {
                Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(item => item.GetName().Name == "GenericModConfigMenu");
                Type? dropdownType = assembly?.GetType("SpaceShared.UI.Dropdown");
                if (dropdownType == null)
                    return false;

                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                object? active = dropdownType.GetField("ActiveDropdown", flags)?.GetValue(null);
                object? recent = dropdownType.GetField("SinceDropdownWasActive", flags)?.GetValue(null);

                return active != null || (recent is int ticks && ticks > 0);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>地形要素管理ボタン用Hover Textを画面内に収まる位置へ描画します。</summary>
        private static void DrawButtonHoverText(SpriteBatch spriteBatch, string text)
        {
            const int padding = 16;
            const int screenMargin = 8;
            const int cursorOffset = 32;
            int maxTextWidth = Math.Max(1, Math.Min(520, Game1.uiViewport.Width - screenMargin * 2 - padding * 2));

            string wrappedText = Game1.parseText(text, Game1.smallFont, maxTextWidth);
            Vector2 textSize = Game1.smallFont.MeasureString(wrappedText);
            int boxWidth = (int)MathF.Ceiling(textSize.X) + padding * 2;
            int boxHeight = (int)MathF.Ceiling(textSize.Y) + padding * 2;
            Point mousePosition = Game1.getMousePosition();

            int hoverX = mousePosition.X - boxWidth - cursorOffset;
            int hoverY = mousePosition.Y + cursorOffset;

            if (hoverX < screenMargin)
                hoverX = mousePosition.X + cursorOffset;

            hoverX = Math.Max(screenMargin, hoverX);
            hoverY = Math.Max(screenMargin, hoverY);

            if (hoverX + boxWidth > Game1.uiViewport.Width - screenMargin)
                hoverX = Game1.uiViewport.Width - screenMargin - boxWidth;

            if (hoverY + boxHeight > Game1.uiViewport.Height - screenMargin)
                hoverY = mousePosition.Y - cursorOffset - boxHeight;

            hoverX = Math.Max(screenMargin, hoverX);
            hoverY = Math.Max(screenMargin, hoverY);

            IClickableMenu.drawTextureBox(
                spriteBatch,
                Game1.menuTexture,
                new Rectangle(0, 256, 60, 60),
                hoverX,
                hoverY,
                boxWidth,
                boxHeight,
                Color.White,
                1f,
                drawShadow: true);

            spriteBatch.DrawString(
                Game1.smallFont,
                wrappedText,
                new Vector2(hoverX + padding, hoverY + padding),
                Game1.textColor);
        }

        /// <summary>指定Content Pack用の地形要素管理ボタン定義が存在するか確認します。</summary>
        internal static bool HasDefinitionsForContentPack(string contentPackId, IModHelper helper, IMonitor monitor)
        {
            if (!helper.ModRegistry.IsLoaded("spacechase0.GenericModConfigMenu"))
                return false;

            Dictionary<string, TerrainFeaturesButtonModel>? definitions = LoadDefinitions(helper, monitor);
            if (definitions == null)
                return false;

            return definitions.Values.Any(model =>
                model != null && string.Equals(
                    model.ContentPackId,
                    contentPackId,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static Dictionary<string, TerrainFeaturesButtonModel>? LoadDefinitions(IModHelper helper, IMonitor monitor)
        {
            try
            {
                return helper.GameContent.Load<Dictionary<string, TerrainFeaturesButtonModel>>(
                    TerrainFeaturesButtonDataService.AssetName);
            }
            catch (Exception ex)
            {
                monitor.Log(
                    $"Failed to load '{TerrainFeaturesButtonDataService.AssetName}'.\n{ex}",
                    LogLevel.Error);
                return null;
            }
        }

        private static string GetText(string customText, string fallbackKey, IModHelper helper)
        {
            return !string.IsNullOrWhiteSpace(customText)
                ? customText
                : helper.Translation.Get(fallbackKey);
        }

        private static void ClearConfigMenuRegistration()
        {
            RegisteringManifest = null;
            PendingDefinitions.Clear();
            IsAddingOption = false;
        }
    }
}
