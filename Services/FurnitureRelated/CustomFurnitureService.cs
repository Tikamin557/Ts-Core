using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Ts_Core.Models.ContentPatcherRelated;
using Ts_Core.Services.ContentPatcherRelated;
using Ts_Core.Services.Migration;

namespace Ts_Core.Services.FurnitureRelated
{
    /// <summary>
    /// 登録された家具をバニラTVとして生成し、番組とオーバーレイの描画だけを拡張します。
    /// 独自の家具クラスやセーブ形式は使用しません。
    /// </summary>
    internal static class CustomFurnitureService
    {
        private static IModHelper helper = null!;
        private static IMonitor monitor = null!;
        private static Dictionary<string, CustomFurnitureModel>? definitions;
        private static readonly HashSet<string> warnings = new(StringComparer.Ordinal);
        private static bool drawPatched;
        private static bool initialized;
        private static bool virtualTankGlassPatched;
        private static bool virtualTankBodyPatched;
        internal static bool VirtualTankDrawingReady => virtualTankGlassPatched && virtualTankBodyPatched;
        private static string? variantNotificationText;
        private static int variantNotificationTicks;
        private const int VariantNotificationDuration = 120;
        private const string RotationVariantKey = "Tikamin557.TsCore/RotationVariant";
        private const string TextureVariantKey = "Tikamin557.TsCore/TextureVariant";
        // 家具の複製中に呼ばれる内部回転と、プレイヤーの回転操作を区別します。
        [ThreadStatic]
        private static Furniture? copyingFurniture;
        [ThreadStatic]
        private static Furniture? placementPreviewFurniture;
        private static readonly ConditionalWeakTable<Furniture, DrawState> drawStates = new();
        private static readonly ConditionalWeakTable<FishTankFurniture, TankDrawState> tankDrawStates = new();

        /// <summary>水槽描画中のバニラ家具画像を抑制し、描画後に参照領域を復元します。</summary>
        private sealed class TankDrawState
        {
            internal bool Active;
            internal Rectangle? OriginalRect;
        }

        /// <summary>TV.drawからFurniture.drawが呼ばれる場合の二重オフセットを防ぎます。</summary>
        private sealed class DrawState
        {
            internal int Depth;
        }

        //----------------------------------------
        // 初期化・データ取得
        //----------------------------------------

        internal static void Initialize(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
        {
            helper = modHelper;
            monitor = modMonitor;
            helper.Events.Content.AssetRequested += CustomFurnitureDataService.OnAssetRequested;
            helper.Events.Content.AssetsInvalidated += (_, e) =>
            {
                if (e.NamesWithoutLocale.Any(n => n.IsEquivalentTo(CustomFurnitureDataService.AssetName) || n.IsEquivalentTo("Data/Furniture")))
                {
                    definitions = null;
                    warnings.Clear();
                }
            };
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => { definitions = null; warnings.Clear(); variantNotificationText = null; variantNotificationTicks = 0; };
            helper.Events.Input.ButtonsChanged += OnVariantsResetPressed;
            helper.Events.GameLoop.UpdateTicked += OnVariantNotificationTicked;
            helper.Events.Display.RenderedHud += OnVariantNotificationRendered;

            try
            {
                harmony.Patch(AccessTools.Method(typeof(TV), nameof(TV.draw), new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
                    transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceScreenDrawCalls)));
                harmony.Patch(AccessTools.Method(typeof(Furniture), nameof(Furniture.GetFurnitureInstance)),
                    postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterCreateFurniture)) { priority = Priority.Last });
                // 家具の説明文を定義から上書きします。未指定の家具はバニラのままです。
                var descriptionMethod = AccessTools.Method(typeof(Furniture), nameof(Furniture.getDescription));
                if (descriptionMethod != null)
                    harmony.Patch(descriptionMethod,
                        postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterGetDescription)));
                else
                    monitor.Log("CustomFurniture: Furniture.getDescription was not found; description overrides are unavailable.", LogLevel.Warn);
                // 家具の衝突タイルに指定されたActionを、マップの操作処理から実行します。
                var locationAction = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.checkAction),
                    new[] { typeof(xTile.Dimensions.Location), typeof(xTile.Dimensions.Rectangle), typeof(Farmer) });
                if (locationAction != null)
                    harmony.Patch(locationAction,
                        prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeLocationCheckAction))
                        {
                            // Weapons on Displayは元のcheckActionを置き換えるため、家具Actionを先に判定します。
                            before = new[] { "com.anthonyhilyard.WeaponsOnDisplay" }
                        });
                else
                    monitor.Log("CustomFurniture: GameLocation.checkAction was not found; TileProperties actions are unavailable.", LogLevel.Warn);
                var actionableTile = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.isActionableTile),
                    new[] { typeof(int), typeof(int), typeof(Farmer) });
                if (actionableTile != null)
                    harmony.Patch(actionableTile,
                        postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterIsActionableTile)));
                // TVの一部タイルをテーブルとして使用します。保持はバニラのheldObjectを使用します。
                var isTable = AccessTools.Method(typeof(Furniture), nameof(Furniture.IsTable));
                if (isTable != null)
                    harmony.Patch(isTable, postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterIsTable)));
                // PublicAccessTVはEntryで番組選択ダイアログにパッチを適用します。
                // TV操作のパッチだけを後から適用し、先にバニラ呼び出しがコンパイルされることによる競合を回避します。
                if (helper.ModRegistry.IsLoaded("JohnPeters.PublicAccessTV"))
                    helper.Events.GameLoop.GameLaunched += OnGameLaunched;
                else
                    PatchTvAction(harmony);

                void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
                {
                    helper.Events.GameLoop.GameLaunched -= OnGameLaunched;
                    try
                    {
                        PatchTvAction(harmony);
                    }
                    catch (Exception ex)
                    {
                        monitor.Log($"CustomFurniture: TV interaction patch failed: {ex}", LogLevel.Error);
                    }
                }
                // 家具のheldObject描画座標を指定タイルの中央へ移動します。
                var furnitureDraw = AccessTools.Method(typeof(Furniture), nameof(Furniture.draw),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) });
                if (furnitureDraw != null)
                    harmony.Patch(furnitureDraw, transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceHeldObjectCenter)));
                // Weapons on Displayの独自描画にも保持アイテムの座標補正を適用します。
                if (furnitureDraw != null && helper.ModRegistry.IsLoaded("com.anthonyhilyard.WeaponsOnDisplay"))
                    helper.Events.GameLoop.GameLaunched += (_, _) => PatchWeaponsOnDisplayDraw(harmony, furnitureDraw);
                // バニラの複製処理が内部でrotateを呼ぶ間は、Variantを変更しません。
                var copyMethod = AccessTools.DeclaredMethod(typeof(Furniture), "GetOneCopyFrom", new[] { typeof(Item) });
                if (copyMethod != null)
                    harmony.Patch(copyMethod,
                        prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeCopyFurniture)),
                        finalizer: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterCopyFurniture)));
                else
                    monitor.Log("CustomFurniture: Furniture.GetOneCopyFrom was not found; variant copy protection is unavailable.", LogLevel.Warn);
                // バニラの回転処理を実行せず、表示バリエーションのみを切り替えます。
                harmony.Patch(AccessTools.Method(typeof(Furniture), nameof(Furniture.rotate)),
                    prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeRotate)));
                var tvRotate = AccessTools.Method(typeof(TV), nameof(Furniture.rotate));
                if (tvRotate != null && tvRotate.DeclaringType == typeof(TV))
                    harmony.Patch(tvRotate, prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeRotate)));

                // 家具本体の描画中だけスプライトの参照領域を変更します。
                harmony.Patch(AccessTools.Method(typeof(Furniture), nameof(Furniture.draw),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
                    prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeDraw)),
                    postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterDraw)));
                harmony.Patch(AccessTools.Method(typeof(TV), nameof(TV.draw),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
                    prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeDraw)),
                    postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterDraw)));
                // 設置済み家具と設置プレビューの基本画像だけを切り替えます。
                // インベントリは明示的なプレビュー画像がある場合だけ変更します。
                // ParsedItemData.GetTexture の最初の呼び出しだけを対象にし、保持アイテム等の画像は変更しません。
                foreach (var method in new[]
                {
                    AccessTools.Method(typeof(Furniture), nameof(Furniture.draw),
                        new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) }),
                    AccessTools.Method(typeof(Furniture), nameof(Furniture.drawAtNonTileSpot))
                })
                {
                    if (method != null)
                        harmony.Patch(method, transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceFurnitureTextureLoad)));
                }
                var menuDraw = AccessTools.Method(typeof(Furniture), nameof(Furniture.drawInMenu),
                    new[] { typeof(SpriteBatch), typeof(Vector2), typeof(float), typeof(float), typeof(float),
                        typeof(StackDrawType), typeof(Color), typeof(bool) });
                if (menuDraw != null)
                    harmony.Patch(menuDraw,
                        transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceMenuTextureLoad)),
                        postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterMenuDraw)));
                var placementDraw = AccessTools.Method(typeof(StardewValley.Object), nameof(StardewValley.Object.drawPlacementBounds),
                    new[] { typeof(SpriteBatch), typeof(GameLocation) });
                if (placementDraw != null)
                    harmony.Patch(placementDraw,
                        prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforePlacementPreview)),
                        finalizer: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterPlacementPreview)));
                // バニラ水槽の魚・装飾品の描画位置だけを変更します。TV描画パッチとは独立です。
                var tankBounds = AccessTools.Method(typeof(FishTankFurniture), nameof(FishTankFurniture.GetTankBounds));
                if (tankBounds != null)
                    // PreciseFurnitureはGetTankBoundsの戻り値を再計算するため、その後にFishAreaを適用します。
                    // FishAreaの座標は移動後のboundingBoxを基準にするので、ピクセル単位の移動にも追従します。
                    harmony.Patch(tankBounds,
                        postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterGetTankBounds))
                        {
                            after = new[] { "Espy.PreciseFurniture" }
                        });
                else
                    monitor.Log("CustomFurniture: FishTankFurniture.GetTankBounds was not found; FishArea is unavailable.", LogLevel.Warn);
                // 水槽の魚・装飾品の描画はバニラに任せ、ガラスと家具画像だけを独自の上下2レイヤーにします。
                var fishTankDraw = AccessTools.Method(typeof(FishTankFurniture), nameof(FishTankFurniture.draw),
                    new[] { typeof(SpriteBatch), typeof(int), typeof(int), typeof(float) });
                if (fishTankDraw != null)
                {
                    harmony.Patch(fishTankDraw,
                        prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeTankDraw)),
                        postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterTankDraw)),
                        transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceTankGlassDraw)));
                    // 水槽はFurniture.drawとは別に基本画像を取得するため、追加画像を反映します。
                    harmony.Patch(fishTankDraw,
                        transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceFurnitureTextureLoad)));
                }
                else
                    monitor.Log("CustomFurniture: FishTankFurniture.draw was not found; FishTankLayers is unavailable.", LogLevel.Warn);
                if (furnitureDraw != null)
                {
                    harmony.Patch(furnitureDraw,
                        prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeTankFurnitureDraw)) { priority = Priority.First });
                    virtualTankBodyPatched = true;
                }
                // バニラの水槽ライト生成だけを抑制し、魚・装飾品の収容数は分類ごとに変更します。
                var addLights = AccessTools.Method(typeof(Furniture), "addLights");
                if (addLights != null)
                    harmony.Patch(addLights, prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeAddFishTankLights)));
                else
                    monitor.Log("CustomFurniture: Furniture.addLights was not found; FishTankLight is unavailable.", LogLevel.Warn);
                var tankCapacity = AccessTools.Method(typeof(FishTankFurniture), nameof(FishTankFurniture.GetCapacityForCategory));
                if (tankCapacity != null)
                    harmony.Patch(tankCapacity, postfix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(AfterGetFishTankCapacity)));
                else
                    monitor.Log("CustomFurniture: FishTankFurniture.GetCapacityForCategory was not found; FishTankCapacity is unavailable.", LogLevel.Warn);
                initialized = true;
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomFurniture initialization failed: {ex}", LogLevel.Error);
            }
        }

        /// <summary>カスタムTVのテーブル操作に必要なパッチを適用します。</summary>
        private static void PatchTvAction(Harmony harmony)
        {
            var tvAction = AccessTools.Method(typeof(TV), nameof(TV.checkForAction));
            if (tvAction != null)
                harmony.Patch(tvAction, prefix: new HarmonyMethod(typeof(CustomFurnitureService), nameof(BeforeTvAction)));
        }

        private static void Warn(string id, string message)
        {
            if (warnings.Add(id + ":" + message))
                monitor.Log($"CustomFurniture '{id}': {message}", LogLevel.Warn);
        }

        private static bool TryGetDefinition(string id, out CustomFurnitureModel model)
        {
            model = null!;
            if (!initialized)
                return false;
            try
            {
                definitions ??= helper.GameContent.Load<Dictionary<string, CustomFurnitureModel>>(CustomFurnitureDataService.AssetName);
                if (!definitions.TryGetValue(id, out var value) || value == null)
                    return false;
                var area = value.ScreenArea;
                bool isTv = string.Equals(value.Type, "TV", StringComparison.OrdinalIgnoreCase);
                bool isFurniture = string.Equals(value.Type, "Furniture", StringComparison.OrdinalIgnoreCase);
                bool isFishTank = string.Equals(value.Type, "FishTank", StringComparison.OrdinalIgnoreCase);
                if ((!isTv && !isFurniture && !isFishTank) ||
                    (isFishTank && (value.FishArea == null || value.FishArea.X < 0 || value.FishArea.Y < 0 ||
                                    value.FishArea.Width <= 0 || value.FishArea.Height <= 0)) ||
                    (isTv && (area == null ||
                    area.X < 0 || area.Y < 0 || area.Width <= 0 || area.Height <= 0 ||
                    !(string.Equals(value.ScreenFit, "Stretch", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(value.ScreenFit, "Contain", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(value.ScreenFit, "Cover", StringComparison.OrdinalIgnoreCase)))))
                {
                    Warn(id, "Invalid Type, ScreenArea, ScreenFit or FishArea.");
                    return false;
                }
                if (isFishTank && value.FishTankCapacity is { } capacity &&
                    (capacity.Swim < 0 || capacity.Ground < 0 || capacity.Decoration < 0))
                {
                    Warn(id, "FishTankCapacity values must be zero or greater.");
                    return false;
                }
                if (isFishTank && value.FishTankLayers is { Enabled: true } && value.FishArea == null)
                {
                    Warn(id, "FishTankLayers requires FishArea.");
                    return false;
                }
                if (value.RotationVariants is { Enabled: true } variants && (variants.Count < 2 || variants.Count > 64))
                {
                    Warn(id, "RotationVariants.Count must be between 2 and 64.");
                    return false;
                }
                if (value.RotationVariants is { Enabled: true, Columns: { } columns } columnVariants &&
                    (columns < 1 || columns > columnVariants.Count))
                {
                    Warn(id, "RotationVariants.Columns must be between 1 and Count.");
                    return false;
                }
                if (value.RotationVariants is { Enabled: true, ScreenAreas: { } screenAreas } screenVariants)
                {
                    foreach (var entry in screenAreas)
                    {
                        if (!int.TryParse(entry.Key, System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out int number) ||
                            number < 1 || number > screenVariants.Count ||
                            entry.Value == null || entry.Value.X < 0 || entry.Value.Y < 0 ||
                            entry.Value.Width <= 0 || entry.Value.Height <= 0)
                        {
                            Warn(id, "RotationVariants.ScreenAreas contains an invalid number or screen area.");
                            return false;
                        }
                    }
                }
                if (value.RotationVariants is { Enabled: true, FishAreas: { } fishAreas } fishVariants)
                {
                    if (!isFishTank)
                    {
                        Warn(id, "RotationVariants.FishAreas requires Type FishTank.");
                        return false;
                    }
                    foreach (var entry in fishAreas)
                    {
                        if (!int.TryParse(entry.Key, System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out int number) ||
                            number < 1 || number > fishVariants.Count ||
                            entry.Value == null || entry.Value.X < 0 || entry.Value.Y < 0 ||
                            entry.Value.Width <= 0 || entry.Value.Height <= 0)
                        {
                            Warn(id, "RotationVariants.FishAreas contains an invalid number or fish area.");
                            return false;
                        }
                    }
                }
                if (value.TextureVariants is { Enabled: true } textureVariants)
                {
                    if (textureVariants.Textures == null || textureVariants.Textures.Count == 0 ||
                        textureVariants.Textures.Count > 63 ||
                        textureVariants.Textures.Any(string.IsNullOrWhiteSpace) ||
                        textureVariants.Textures.Distinct(StringComparer.OrdinalIgnoreCase).Count() != textureVariants.Textures.Count)
                    {
                        Warn(id, "TextureVariants.Textures must contain 1 to 63 unique, nonempty asset names.");
                        return false;
                    }
                }
                if (value.RotationVariants is { Enabled: true, Notifications: { } rotationNotifications } rotationForNotifications &&
                    !ValidateNotifications(rotationNotifications, rotationForNotifications.Count))
                {
                    Warn(id, "RotationVariants.Notifications contains an invalid number or notification.");
                    return false;
                }
                if (value.TextureVariants is { Enabled: true, Notifications: { } textureNotifications } textureForNotifications &&
                    !ValidateNotifications(textureNotifications, textureForNotifications.Textures.Count + 1))
                {
                    Warn(id, "TextureVariants.Notifications contains an invalid number or notification.");
                    return false;
                }
                model = value;
                return true;
            }
            catch (Exception ex)
            {
                Warn(id, $"Could not load definitions: {ex.Message}");
                return false;
            }
        }

        /// <summary>通知番号と表示テキストを検証します。番号は1始まりです。</summary>
        private static bool ValidateNotifications(Dictionary<string, CustomFurnitureVariantNotification> notifications, int count)
        {
            return notifications.All(entry =>
                int.TryParse(entry.Key, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int number) &&
                number >= 1 && number <= count && entry.Value != null &&
                (!entry.Value.Show || !string.IsNullOrWhiteSpace(entry.Value.Text)));
        }

        //----------------------------------------
        // 水槽の魚表示領域
        //----------------------------------------

        /// <summary>
        /// バニラの魚描画・装飾品描画は維持し、領域の位置と大きさだけを置き換えます。
        /// 設定座標は家具画像の左上を原点とする16px基準で、ゲーム内では4倍に拡大します。
        /// </summary>
        private static void AfterGetTankBounds(FishTankFurniture __instance, ref Rectangle __result)
        {
            CustomFurnitureModel? model = null;
            if (TryGetDefinition(__instance.ItemId, out var currentModel) &&
                string.Equals(currentModel.Type, "FishTank", StringComparison.OrdinalIgnoreCase))
            {
                model = currentModel;
            }
            else
            {
                // セーブ読込中はSaveLoadedの移行処理より先に旧水槽の魚が初期化されます。
                // 中身を引き継ぐ移行対象に限り、移行先のFishAreaを一時的に適用します。
                // 旧家具のデータは変更せず、移行後は通常の定義を使用します。
                try
                {
                    var migration = MigrationService.GetFurnitureMigrations()
                        .FirstOrDefault(entry => entry.PreserveFishTankContents &&
                            !entry.EmptyFishTankOnly &&
                            string.Equals(entry.OldId, __instance.ItemId, StringComparison.Ordinal));
                    if (migration != null &&
                        TryGetDefinition(migration.NewId, out var targetModel) &&
                        string.Equals(targetModel.Type, "FishTank", StringComparison.OrdinalIgnoreCase))
                    {
                        model = targetModel;
                    }
                }
                catch (Exception ex)
                {
                    Warn(__instance.ItemId, $"Could not resolve fish tank migration bounds: {ex.Message}");
                }
            }

            if (model?.FishArea is not { } area)
                return;

            // 個別指定があれば現在のバリエーションを優先し、未指定なら共通領域を使用します。
            if (model.RotationVariants is { Enabled: true, FishAreas: { } fishAreas } variants)
            {
                string number = (GetVariant(__instance, variants.Count) + 1)
                    .ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (fishAreas.TryGetValue(number, out var variantArea) && variantArea != null)
                    area = variantArea;
            }

            var bounds = __instance.boundingBox.Value;
            var image = __instance.sourceRect.Value;
            __result = new Rectangle(
                bounds.Left + area.X * 4,
                bounds.Bottom - image.Height * 4 + area.Y * 4,
                area.Width * 4,
                area.Height * 4);
        }

        //----------------------------------------
        // 水槽ライト・分類別収容数
        //----------------------------------------

        /// <summary>FishTankLightがfalseのカスタム水槽だけ、バニラのライト生成を抑制します。</summary>
        private static bool BeforeAddFishTankLights(Furniture __instance)
        {
            return __instance is not FishTankFurniture ||
                   !TryGetDefinition(__instance.ItemId, out var model) ||
                   !string.Equals(model.Type, "FishTank", StringComparison.OrdinalIgnoreCase) ||
                   model.FishTankLight;
        }

        /// <summary>未指定の分類はバニラの上限を維持し、指定された分類だけ収容数を変更します。</summary>
        private static void AfterGetFishTankCapacity(FishTankFurniture __instance, FishTankFurniture.FishTankCategories category, ref int __result)
        {
            if (!TryGetDefinition(__instance.ItemId, out var model) ||
                !string.Equals(model.Type, "FishTank", StringComparison.OrdinalIgnoreCase) ||
                model.FishTankCapacity is not { } capacity)
                return;

            int? limit = category switch
            {
                FishTankFurniture.FishTankCategories.Swim => capacity.Swim,
                FishTankFurniture.FishTankCategories.Ground => capacity.Ground,
                FishTankFurniture.FishTankCategories.Decoration => capacity.Decoration,
                _ => null
            };
            if (limit.HasValue)
                __result = limit.Value;
        }

        /// <summary>選択中の追加画像を取得します。基本画像または読込失敗時はnullです。</summary>
        private static Texture2D? GetSelectedTexture(Furniture furniture)
        {
            if (!TryGetDefinition(furniture.ItemId, out var model) ||
                model.TextureVariants is not { Enabled: true } variants || variants.Textures.Count == 0)
                return null;

            int index = GetTextureVariant(furniture, variants.Textures.Count + 1);
            if (index == 0)
                return null;

            string asset = variants.Textures[index - 1];
            try
            {
                return helper.GameContent.Load<Texture2D>(asset);
            }
            catch (Exception ex)
            {
                Warn(furniture.ItemId, $"TextureVariants could not load '{asset}': {ex.Message}");
                return null;
            }
        }

        /// <summary>家具自身のParsedItemDataから取得する画像のみ、選択中の追加画像に置き換えます。</summary>
        private static Texture2D GetFurnitureTexture(StardewValley.ItemTypeDefinitions.ParsedItemData data, Furniture furniture)
        {
            return (ReferenceEquals(placementPreviewFurniture, furniture) ? GetPreviewTexture(furniture, false) : null)
                ?? GetSelectedTexture(furniture) ?? data.GetTexture();
        }

        //----------------------------------------
        // インベントリ・設置プレビュー専用画像
        //----------------------------------------

        /// <summary>設置範囲描画中の家具だけをプレビュー対象として記録します。</summary>
        private static void BeforePlacementPreview(StardewValley.Object __instance, out Furniture? __state)
        {
            __state = placementPreviewFurniture;
            placementPreviewFurniture = __instance as Furniture;
        }

        /// <summary>例外発生時も描画対象を元に戻します。</summary>
        private static Exception? AfterPlacementPreview(Furniture? __state, Exception? __exception)
        {
            placementPreviewFurniture = __state;
            return __exception;
        }

        /// <summary>番号別画像を優先し、未指定時は共通画像を使用します。</summary>
        private static Texture2D? GetPreviewTexture(Furniture furniture, bool menu)
        {
            if (!TryGetDefinition(furniture.ItemId, out var model))
                return null;
            string? asset = model.PreviewTexture;
            if (model.TextureVariants is { Enabled: true, PreviewTextures: { } previews } variants)
            {
                // インベントリは従来どおり基本バリエーションの画像を使用します。
                int number = menu ? 1 : GetTextureVariant(furniture, variants.Textures.Count + 1) + 1;
                if (previews.TryGetValue(number.ToString(System.Globalization.CultureInfo.InvariantCulture), out var specific) &&
                    !string.IsNullOrWhiteSpace(specific))
                    asset = specific;
            }
            if (string.IsNullOrWhiteSpace(asset))
                return null;
            try
            {
                return helper.GameContent.Load<Texture2D>(asset);
            }
            catch (Exception ex)
            {
                Warn(furniture.ItemId, $"PreviewTexture could not load '{asset}': {ex.Message}");
                return null;
            }
        }

        private static Texture2D GetMenuTexture(StardewValley.ItemTypeDefinitions.ParsedItemData data, Furniture furniture)
        {
            return GetPreviewTexture(furniture, true) ?? data.GetTexture();
        }

        /// <summary>メニューの家具画像だけを縮小し、バニラの描画位置やアイコン描画は維持します。</summary>
        private static float FitMenuScale(float vanillaScale, Furniture furniture, float scaleSize)
        {
            if (!TryGetDefinition(furniture.ItemId, out var model) || !model.FitInMenu || scaleSize <= 0f)
                return vanillaScale;

            // drawInMenu と同じ基本画像の参照領域を使用します（画像全体の寸法ではありません）。
            Rectangle source = ItemRegistry.GetDataOrErrorItem(furniture.QualifiedItemId).GetSourceRect();
            int longest = Math.Max(source.Width, source.Height);
            if (longest <= 0)
                return vanillaScale;

            // 64pxのスロットに左右・上下4pxずつの余白を確保します。
            // 小さいメニュー倍率は維持し、ホバー拡大時も上限を超えないようにします。
            const float maxMenuSize = 56f;
            return Math.Min(vanillaScale, maxMenuSize / longest / Math.Max(1f, scaleSize));
        }

        /// <summary>家具の描画後に、スロット左下へ縁取り付きラベルを描画します。</summary>
        private static void AfterMenuDraw(Furniture __instance, SpriteBatch __0, Vector2 __1, float __2, float __3, float __4, Color __6)
        {
            if (!TryGetDefinition(__instance.ItemId, out var model) || model.MenuLabel is not { } label ||
                string.IsNullOrWhiteSpace(label.Text) || !float.IsFinite(label.Scale) || label.Scale <= 0f ||
                !float.IsFinite(label.Opacity) || label.Opacity <= 0f || __2 <= 0f || __3 <= 0f)
                return;

            // 家具画像の倍率ではなく、呼び出し元のメニュー倍率を使用します。
            var font = Game1.smallFont;
            if (font == null)
                return;
            string text = label.Text.Replace('\r', ' ').Replace('\n', ' ');
            // フォントに存在しない文字は代替文字に置き換え、描画例外を防ぎます。
            var characters = font.Characters;
            text = new string(text.Select(c => characters.Contains(c) ? c : '?').ToArray());
            if (!characters.Contains('?') && text.Contains('?'))
                return;
            float scale = 0.75f * label.Scale * Math.Min(1f, __2);
            Vector2 size = font.MeasureString(text);
            // 長いラベルや大きな倍率でも隣のスロットにはみ出さないようにします。
            scale = Math.Min(scale, 56f / Math.Max(1f, Math.Max(size.X, size.Y)));
            float menuOpacity = Math.Clamp(__3, 0f, 1f) * (__6.A / 255f);
            float opacity = Math.Clamp(label.Opacity, 0f, 1f) * menuOpacity;
            if (opacity <= 0f)
                return;
            // 半透明時は8方向の縁取りが重なって濃くなるため、各描画の透明度を補正します。
            // 通常時の縁取りとラベル独自のOpacity設定は従来どおり維持します。
            float outlineOpacity = Math.Clamp(label.Opacity, 0f, 1f) * (1f - MathF.Pow(1f - menuOpacity, 1f / 8f));
            Color color = ParseMenuLabelColor(label.Color, Color.White) * opacity;
            Color outline = ParseMenuLabelColor(label.OutlineColor, Color.Black) * outlineOpacity;
            // スロット中央または調整済みの左下を基準にラベルを配置します。
            Vector2 position = __1 + (string.Equals(label.Position?.Trim(), "Center", StringComparison.OrdinalIgnoreCase)
                ? new Vector2(32f, 36f) - size * scale / 2f
                : new Vector2(4f, 73f - size.Y * scale));
            float depth = Math.Min(1f, __4 + 0.0002f);
            // 8方向に縁取りを描画し、その上に文字を重ねます。
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    if (x != 0 || y != 0)
                        __0.DrawString(font, text, position + new Vector2(x, y) * 2f, outline,
                            0f, Vector2.Zero, scale, SpriteEffects.None, depth);
            __0.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, Math.Min(1f, depth + 0.0001f));
        }

        // MonoGameの標準色を初回のみ取得し、描画ごとのReflectionを避けます。
        private static readonly Dictionary<string, Color> menuLabelNamedColors = typeof(Color)
            .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(p => p.PropertyType == typeof(Color) && p.GetMethod != null && p.GetIndexParameters().Length == 0)
            .ToDictionary(p => p.Name, p => (Color)p.GetValue(null)!, StringComparer.OrdinalIgnoreCase);

        /// <summary>色名またはRGBの16進数表記を読み取り、不正な指定は既定色に戻します。</summary>
        private static Color ParseMenuLabelColor(string? value, Color fallback)
        {
            value = value?.Trim();
            if (value != null && menuLabelNamedColors.TryGetValue(value, out Color named))
                return named;
            if (value == null || value.Length != 7 || value[0] != '#' ||
                !int.TryParse(value.Substring(1), System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out int rgb))
                return fallback;
            return new Color((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        private static IEnumerable<CodeInstruction> ReplaceMenuTextureLoad(IEnumerable<CodeInstruction> instructions)
        {
            var codes = ReplaceTextureLoad(instructions, nameof(GetMenuTexture)).ToList();
            // PC版とAndroid版では倍率取得メソッドの名前と宣言型が異なります。
            // Android版のdrawInMenuはItem.getScaleSizeForMenuを仮想呼び出しします。
            var desktopGetter = AccessTools.Method(typeof(Furniture), "getScaleSize", Type.EmptyTypes);
            var mobileGetter = AccessTools.Method(typeof(Item), "getScaleSizeForMenu", Type.EmptyTypes);
            var fit = AccessTools.Method(typeof(CustomFurnitureService), nameof(FitMenuScale));
            int index = codes.FindIndex(c =>
                (desktopGetter != null && c.Calls(desktopGetter)) ||
                (mobileGetter != null && c.Calls(mobileGetter)));
            if (index < 0 || fit == null)
            {
                monitor.Log("CustomFurniture: menu scale call was not found; FitInMenu is unavailable.", LogLevel.Warn);
                return codes;
            }

            // 倍率取得メソッドの戻り値のみ補正し、scaleSize 引数や DrawMenuIcons は変更しません。
            codes.InsertRange(index + 1, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_3),
                new CodeInstruction(OpCodes.Call, fit)
            });
            return codes;
        }

        /// <summary>家具描画の最初のGetTexture呼び出しだけを置換します。</summary>
        private static IEnumerable<CodeInstruction> ReplaceFurnitureTextureLoad(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceTextureLoad(instructions, nameof(GetFurnitureTexture));
        }

        private static IEnumerable<CodeInstruction> ReplaceTextureLoad(IEnumerable<CodeInstruction> instructions, string replacementName)
        {
            var codes = instructions.ToList();
            var getter = AccessTools.Method(typeof(StardewValley.ItemTypeDefinitions.ParsedItemData),
                nameof(StardewValley.ItemTypeDefinitions.ParsedItemData.GetTexture));
            var replacement = AccessTools.Method(typeof(CustomFurnitureService), replacementName);
            int index = getter == null ? -1 : codes.FindIndex(c => c.Calls(getter));
            if (index < 0 || replacement == null)
                return codes;

            var original = codes[index];
            var loadFurniture = new CodeInstruction(OpCodes.Ldarg_0);
            loadFurniture.labels.AddRange(original.labels);
            loadFurniture.blocks.AddRange(original.blocks);
            original.labels.Clear();
            original.blocks.Clear();
            codes.Insert(index, loadFurniture);
            codes[index + 1] = new CodeInstruction(OpCodes.Call, replacement);
            return codes;
        }

        //----------------------------------------
        // 水槽の背景・前面ガラス（上下2レイヤー）
        //----------------------------------------

        /// <summary>水槽の描画開始時に、選択中のRotationVariantの背景領域へ一時的に切り替えます。</summary>
        private static void BeforeTankDraw(FishTankFurniture __instance)
        {
            if (!TryGetDefinition(__instance.ItemId, out var model) ||
                !string.Equals(model.Type, "FishTank", StringComparison.OrdinalIgnoreCase) ||
                model.FishTankLayers is not { Enabled: true })
                return;

            var state = tankDrawStates.GetValue(__instance, _ => new TankDrawState());
            if (state.Active)
                return;
            state.Active = true;
            state.OriginalRect = null;
            if (model.RotationVariants is not { Enabled: true } variants)
                return;

            int index = GetVariant(__instance, variants.Count);
            if (index == 0)
                return;
            var rect = __instance.sourceRect.Value;
            state.OriginalRect = rect;
            int columns = variants.Columns ?? variants.Count;
            rect.X += rect.Width * (index % columns);
            rect.Y += rect.Height * 2 * (index / columns);
            __instance.sourceRect.Value = rect;
        }

        /// <summary>描画後に元の家具画像参照領域を戻します。</summary>
        private static void AfterTankDraw(FishTankFurniture __instance)
        {
            if (!tankDrawStates.TryGetValue(__instance, out var state) || !state.Active)
                return;
            if (state.OriginalRect.HasValue)
                __instance.sourceRect.Value = state.OriginalRect.Value;
            state.OriginalRect = null;
            state.Active = false;
        }

        /// <summary>カスタム水槽の内部描画中だけ、バニラの家具本体画像の重複描画を防ぎます。</summary>
        private static bool BeforeTankFurnitureDraw(Furniture __instance)
        {
            if (__instance is VirtualFishAreaTank)
                return false;
            return __instance is not FishTankFurniture tank ||
                   !tankDrawStates.TryGetValue(tank, out var state) || !state.Active;
        }

        /// <summary>
        /// バニラ水槽の最初のガラスDraw呼び出しのみを置き換えます。
        /// 魚・装飾品の描画ILには変更を加えません。
        /// </summary>
        private static IEnumerable<CodeInstruction> ReplaceTankGlassDraw(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var draw = AccessTools.Method(typeof(SpriteBatch), nameof(SpriteBatch.Draw),
                new[] { typeof(Texture2D), typeof(Vector2), typeof(Rectangle?), typeof(Color),
                    typeof(float), typeof(Vector2), typeof(float), typeof(SpriteEffects), typeof(float) });
            var replacement = AccessTools.Method(typeof(CustomFurnitureService), nameof(DrawTankLayers));
            int index = draw == null ? -1 : codes.FindIndex(c => c.Calls(draw));
            virtualTankGlassPatched = index >= 0 && replacement != null;
            if (index < 0 || replacement == null)
            {
                monitor.Log("CustomFurniture: FishTank glass draw call was not found; FishTankLayers is unavailable.", LogLevel.Warn);
                return codes;
            }
            var original = codes[index];
            var loadTank = new CodeInstruction(OpCodes.Ldarg_0);
            loadTank.labels.AddRange(original.labels);
            loadTank.blocks.AddRange(original.blocks);
            original.labels.Clear();
            original.blocks.Clear();
            codes.Insert(index, loadTank);
            codes[index + 1] = new CodeInstruction(OpCodes.Call, replacement);
            return codes;
        }

        /// <summary>
        /// 背景を家具基準深度、前面ガラスをバニラのガラス深度に描きます。
        /// 画像は上段が背景、直下が前面ガラスで、どちらも同じ表示位置です。
        /// </summary>
        private static void DrawTankLayers(SpriteBatch batch, Texture2D texture, Vector2 position,
            Rectangle? glassSource, Color color, float rotation, Vector2 origin, float scale,
            SpriteEffects effects, float glassDepth, FishTankFurniture tank)
        {
            if (tank is VirtualFishAreaTank)
                return;
            if (!tankDrawStates.TryGetValue(tank, out var state) || !state.Active)
            {
                batch.Draw(texture, position, glassSource, color, rotation, origin, scale, effects, glassDepth);
                return;
            }
            texture = (ReferenceEquals(placementPreviewFurniture, tank) ? GetPreviewTexture(tank, false) : null)
                ?? GetSelectedTexture(tank) ?? texture;
            var background = tank.sourceRect.Value;
            var foreground = new Rectangle(background.X, background.Y + background.Height,
                background.Width, background.Height);
            if (background.X < 0 || background.Y < 0 || foreground.Right > texture.Width ||
                foreground.Bottom > texture.Height)
            {
                Warn(tank.ItemId, "FishTankLayers sprite exceeds the texture bounds.");
                return;
            }
            batch.Draw(texture, position, background, color, rotation, origin, scale, effects,
                glassDepth - 0.0001f);
            batch.Draw(texture, position, foreground, color, rotation, origin, scale, effects, glassDepth);
        }

        /// <summary>定義がある場合に限り、家具のツールチップ説明文をバニラの文字幅処理で折り返します。</summary>
        private static void AfterGetDescription(Furniture __instance, ref string __result)
        {
            if (TryGetDefinition(__instance.ItemId, out var model) && model.Description != null)
                __result = Game1.parseText(model.Description, Game1.smallFont, 480);
        }

        //----------------------------------------
        // 衝突タイルのAction
        //----------------------------------------

        /// <summary>移動後の衝突矩形を基準に、操作位置を家具内の相対タイル座標に変換します。</summary>
        private static bool TryGetRelativeFurnitureTile(Furniture furniture, int tileX, int tileY,
            out int relativeX, out int relativeY)
        {
            var bounds = furniture.boundingBox.Value;
            int pixelX = tileX * 64 + 32;
            int pixelY = tileY * 64 + 32;

            // PreciseFurniture等でタイル境界から移動した家具は、カーソルがあるタイルに限り実際のピクセル位置を使います。
            // 通常の家具やカーソル以外のタイルの操作判定では、従来どおりタイル中央を使います。
            if (bounds.X % 64 != 0 || bounds.Y % 64 != 0)
            {
                var cursor = helper.Input.GetCursorPosition().AbsolutePixels;
                if (cursor.X >= tileX * 64 && cursor.X < (tileX + 1) * 64 &&
                    cursor.Y >= tileY * 64 && cursor.Y < (tileY + 1) * 64)
                {
                    pixelX = (int)cursor.X;
                    pixelY = (int)cursor.Y;
                }
            }

            relativeX = relativeY = 0;
            if (!bounds.Contains(pixelX, pixelY))
                return false;

            // 矩形の原点を先に引くことで、上・左への微小移動でも相対座標がずれません。
            relativeX = (pixelX - bounds.Left) / 64;
            relativeY = (pixelY - bounds.Top) / 64;
            return true;
        }

        /// <summary>タイルごとの操作設定を取得します。</summary>
        private static bool TryGetInteraction(Furniture furniture, int tileX, int tileY, out string interaction)
        {
            interaction = string.Empty;
            if (!TryGetDefinition(furniture.ItemId, out var model) || model.TileProperties == null)
                return false;
            if (!TryGetRelativeFurnitureTile(furniture, tileX, tileY, out int relativeX, out int relativeY))
                return false;
            if (!model.TileProperties.TryGetValue($"{relativeX}, {relativeY}", out var property) &&
                !model.TileProperties.TryGetValue($"{relativeX},{relativeY}", out property))
                return false;
            interaction = property?.Interaction ?? string.Empty;
            return interaction.Equals("Table", StringComparison.OrdinalIgnoreCase) ||
                interaction.Equals("TV", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>テーブルとして設定されたTVだけに、バニラのアイテム保持機能を許可します。</summary>
        private static void AfterIsTable(Furniture __instance, ref bool __result)
        {
            if (__result || __instance is not TV || !TryGetDefinition(__instance.ItemId, out var model) || model.TileProperties == null)
                return;
            __result = model.TileProperties.Values.Any(p => string.Equals(p?.Interaction, "Table", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>左タイルではTVメニューを開かず、設置済みアイテムを回収します。</summary>
        private static bool BeforeTvAction(TV __instance, Farmer who, bool justCheckingForActivity, ref bool __result)
        {
            var tile = Game1.currentCursorTile;
            if (!TryGetInteraction(__instance, (int)tile.X, (int)tile.Y, out string interaction) ||
                !interaction.Equals("Table", StringComparison.OrdinalIgnoreCase))
                return true;
            __result = justCheckingForActivity || (__instance.heldObject.Value != null && __instance.clicked(who));
            return false;
        }

        /// <summary>バニラのheldObject描画だけを左側のテーブルタイルに合わせます。</summary>
        private static IEnumerable<CodeInstruction> ReplaceHeldObjectCenter(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var center = AccessTools.PropertyGetter(typeof(NetRectangle), nameof(NetRectangle.Center));
            var replacement = AccessTools.Method(typeof(CustomFurnitureService), nameof(GetHeldObjectCenter));
            var heldField = AccessTools.Field(typeof(StardewValley.Object), nameof(StardewValley.Object.heldObject));
            int firstHeld = heldField == null ? -1 : codes.FindIndex(c => c.LoadsField(heldField));
            if (firstHeld < 0 || center == null || replacement == null)
                return codes;
            var result = new List<CodeInstruction>(codes.Count);
            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];
                if (i > firstHeld && code.Calls(center))
                {
                    result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                    result.Add(new CodeInstruction(OpCodes.Call, replacement) { labels = code.labels, blocks = code.blocks });
                }
                else
                    result.Add(code);
            }
            return result;
        }

        //----------------------------------------
        // Weapons on Displayとの描画互換性
        //----------------------------------------

        /// <summary>他ModのEntry完了後、実際に登録された家具描画Prefixを取得して補正します。</summary>
        private static void PatchWeaponsOnDisplayDraw(Harmony harmony, System.Reflection.MethodBase furnitureDraw)
        {
            try
            {
                var patches = Harmony.GetPatchInfo(furnitureDraw);
                var target = patches?.Prefixes.FirstOrDefault(p =>
                    p.owner == "com.anthonyhilyard.WeaponsOnDisplay" &&
                    p.PatchMethod.DeclaringType?.FullName == "WeaponsOnDisplay.FurniturePatches" &&
                    p.PatchMethod.Name == "draw_Prefix")?.PatchMethod;
                if (target == null || !target.IsStatic || target.ReturnType != typeof(bool) ||
                    target.GetParameters().FirstOrDefault()?.ParameterType != typeof(Furniture).MakeByRefType())
                {
                    monitor.Log("CustomFurniture: Weapons on Display draw prefix was not found or has an unsupported signature; compatibility patch skipped.", LogLevel.Warn);
                    return;
                }

                harmony.Patch(target, transpiler: new HarmonyMethod(typeof(CustomFurnitureService), nameof(ReplaceWeaponsOnDisplayHeldObjectCenter)));
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomFurniture: Weapons on Display draw compatibility patch failed: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>
        /// Weapons on Display 1.0.5の保持アイテム描画ブロック内にある8個の中央座標取得だけを置き換えます。
        /// 家具本体・照明などの描画は変更しません。ILが一致しない場合は元の命令列を返します。
        /// </summary>
        private static IEnumerable<CodeInstruction> ReplaceWeaponsOnDisplayHeldObjectCenter(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var center = AccessTools.PropertyGetter(typeof(NetRectangle), nameof(NetRectangle.Center));
            var replacement = AccessTools.Method(typeof(CustomFurnitureService), nameof(GetHeldObjectCenter));
            var heldField = AccessTools.Field(typeof(StardewValley.Object), nameof(StardewValley.Object.heldObject));
            var boundsField = AccessTools.Field(typeof(StardewValley.Object), nameof(StardewValley.Object.boundingBox));
            var isOn = AccessTools.PropertyGetter(typeof(StardewValley.Object), "IsOn");
            var pointX = AccessTools.Field(typeof(Point), nameof(Point.X));
            var pointY = AccessTools.Field(typeof(Point), nameof(Point.Y));
            int start = heldField == null ? -1 : codes.FindIndex(c => c.LoadsField(heldField));
            int end = start < 0 || isOn == null ? -1 : codes.FindIndex(start + 1, c => c.Calls(isOn));
            var matches = new List<int>();
            if (start >= 0 && end > start && center != null && replacement != null)
            {
                for (int i = start + 1; i < end; i++)
                {
                    if (codes[i].Calls(center))
                        matches.Add(i);
                }
            }

            // ref FurnitureのboundingBox.Center.X/Yを取得する4組に限定します。
            bool valid = boundsField != null && pointX != null && pointY != null &&
                matches.Count == 8 && matches.Select((i, index) =>
                i >= 3 && i + 1 < end &&
                codes[i - 3].opcode == OpCodes.Ldarg_0 &&
                codes[i - 2].opcode == OpCodes.Ldind_Ref &&
                codes[i - 1].LoadsField(boundsField) &&
                codes[i + 1].LoadsField(index % 2 == 0 ? pointX : pointY)).All(x => x);
            if (!valid)
            {
                monitor.Log("CustomFurniture: Weapons on Display held-object draw IL did not match; compatibility patch skipped.", LogLevel.Warn);
                return codes;
            }

            var result = new List<CodeInstruction>(codes.Count + matches.Count * 2);
            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];
                if (!matches.Contains(i))
                {
                    result.Add(code);
                    continue;
                }

                // Prefixの第1引数はref Furnitureなので、参照を解除して既存の座標補正に渡します。
                result.Add(new CodeInstruction(OpCodes.Ldarg_0) { labels = code.labels, blocks = code.blocks });
                result.Add(new CodeInstruction(OpCodes.Ldind_Ref));
                result.Add(new CodeInstruction(OpCodes.Call, replacement));
            }
            monitor.Log("CustomFurniture: Weapons on Display held-object draw compatibility applied (8 coordinate lookups).", LogLevel.Debug);
            return result;
        }

        private static Point GetHeldObjectCenter(NetRectangle bounds, Furniture furniture)
        {
            var center = bounds.Center;
            if (furniture is not TV || !TryGetDefinition(furniture.ItemId, out var model) || model.TileProperties == null)
                return center;
            foreach (var entry in model.TileProperties)
            {
                if (!string.Equals(entry.Value?.Interaction, "Table", StringComparison.OrdinalIgnoreCase))
                    continue;
                var parts = entry.Key.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out int x) && int.TryParse(parts[1].Trim(), out int y))
                {
                    int offsetX = 0;
                    int offsetY = 0;
                    string? itemOffset = entry.Value?.ItemOffset;
                    if (!string.IsNullOrWhiteSpace(itemOffset))
                    {
                        var offsetParts = itemOffset.Split(',');
                        if (offsetParts.Length == 2 &&
                            int.TryParse(offsetParts[0].Trim(), out int parsedX) &&
                            int.TryParse(offsetParts[1].Trim(), out int parsedY))
                        {
                            offsetX = parsedX;
                            offsetY = parsedY;
                        }
                    }
                    return new Point(bounds.X + x * 64 + 32 + offsetX * 4, bounds.Y + y * 64 + 32 + offsetY * 4);
                }
            }
            return center;
        }

        /// <summary>クリックしたタイルに対応する家具のActionを取得します。</summary>
        private static bool TryGetTileAction(GameLocation location, int tileX, int tileY, out string action)
        {
            action = string.Empty;
            foreach (Furniture furniture in location.furniture)
            {
                if (!TryGetDefinition(furniture.ItemId, out var model) || model.TileProperties == null)
                    continue;
                if (!TryGetRelativeFurnitureTile(furniture, tileX, tileY, out int relativeX, out int relativeY))
                    continue;
                string key = $"{relativeX}, {relativeY}";
                if (model.TileProperties.TryGetValue(key, out var property) &&
                    !string.IsNullOrWhiteSpace(property?.Action))
                {
                    action = property.Action;
                    return true;
                }
                // スペースを省いた座標表記も受け付けます。
                key = $"{relativeX},{relativeY}";
                if (model.TileProperties.TryGetValue(key, out property) &&
                    !string.IsNullOrWhiteSpace(property?.Action))
                {
                    action = property.Action;
                    return true;
                }
            }
            return false;
        }

        /// <summary>明示されたActionが成功した場合のみ、通常の家具操作を置き換えます。</summary>
        private static bool BeforeLocationCheckAction(GameLocation __instance,
            xTile.Dimensions.Location tileLocation, Farmer who, ref bool __result)
        {
            // TVの左側にアイテムを置く場合、右側のTV動作と分離します。
            foreach (Furniture furniture in __instance.furniture)
            {
                if (furniture is not TV || !TryGetInteraction(furniture, tileLocation.X, tileLocation.Y, out string interaction) ||
                    !interaction.Equals("Table", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (who.CurrentItem != null && furniture.performObjectDropInAction(who.CurrentItem, false, who))
                {
                    __result = true;
                    return false;
                }
                if (furniture.heldObject.Value != null)
                {
                    __result = furniture.clicked(who);
                    return false;
                }
                __result = false;
                return false;
            }
            if (!TryGetTileAction(__instance, tileLocation.X, tileLocation.Y, out string action))
                return true;
            if (!__instance.performAction(action, who, tileLocation))
                return true;
            __result = true;
            return false;
        }

        /// <summary>Actionが設定された家具の衝突タイルを操作可能として扱います。</summary>
        private static void AfterIsActionableTile(GameLocation __instance, int xTile, int yTile,
            Farmer who, ref bool __result)
        {
            if (!__result && (TryGetTileAction(__instance, xTile, yTile, out _) ||
                __instance.furniture.Any(f => f is TV && TryGetInteraction(f, xTile, yTile, out _))))
                __result = true;
        }

        private static bool FitsFurniture(Furniture furniture, CustomFurnitureModel model)
        {
            if (model.ScreenArea == null)
                return true;
            var rect = furniture.sourceRect.Value;
            if (!IsScreenAreaInside(model.ScreenArea, rect))
            {
                Warn(furniture.ItemId, "ScreenArea is outside the furniture sprite.");
                return false;
            }
            if (model.RotationVariants is { Enabled: true, ScreenAreas: { } screenAreas })
            {
                foreach (var area in screenAreas.Values)
                {
                    if (!IsScreenAreaInside(area, rect))
                    {
                        Warn(furniture.ItemId, "RotationVariants.ScreenAreas contains an area outside the furniture sprite.");
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>各バリエーションの画面領域を共通スプライトの寸法内に制限します。</summary>
        private static bool IsScreenAreaInside(CustomFurnitureScreenArea area, Rectangle rect)
        {
            return area.X >= 0 && area.Y >= 0 && area.Width > 0 && area.Height > 0 &&
                (long)area.X + area.Width <= rect.Width && (long)area.Y + area.Height <= rect.Height;
        }

        /// <summary>選択中の番号に専用画面領域があれば優先し、なければ共通設定を使用します。</summary>
        private static CustomFurnitureScreenArea GetScreenArea(TV tv, CustomFurnitureModel model)
        {
            if (model.RotationVariants is { Enabled: true, ScreenAreas: { } screenAreas } variants)
            {
                string number = (GetVariant(tv, variants.Count) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (screenAreas.TryGetValue(number, out var area) && area != null)
                    return area;
            }
            return model.ScreenArea!;
        }

        //----------------------------------------
        // 家具生成
        //----------------------------------------

        /// <summary>通常家具として生成された対象だけをTVへ置き換えます。</summary>
        private static void AfterCreateFurniture(string itemId, Vector2? position, ref Furniture __result)
        {
            if (__result == null || __result.GetType() != typeof(Furniture) || !TryGetDefinition(itemId, out var model) ||
                !string.Equals(model.Type, "TV", StringComparison.OrdinalIgnoreCase) || !FitsFurniture(__result, model))
                return;
            try
            {
                // TVの通常回転は利用しないため、基準スプライトは回転数1の家具に限定します。
                if (__result.rotations.Value != 1)
                {
                    Warn(itemId, "Only furniture with one rotation is supported.");
                    return;
                }
                __result = new TV(itemId, position ?? Vector2.Zero);
            }
            catch (Exception ex)
            {
                Warn(itemId, $"Could not create TV: {ex.Message}");
            }
        }

        //----------------------------------------
        // 回転操作によるスプライト切り替え
        //----------------------------------------

        /// <summary>複製先の家具を記録し、内部回転によるVariantの変更を防ぎます。</summary>
        private static void BeforeCopyFurniture(Furniture __instance, out Furniture? __state)
        {
            __state = copyingFurniture;
            copyingFurniture = __instance;
        }

        /// <summary>複製終了時に状態を復元します。例外発生時も回転操作への影響を残しません。</summary>
        private static void AfterCopyFurniture(Furniture? __state)
        {
            copyingFurniture = __state;
        }

        /// <summary>対象家具の回転を表示バリエーションの変更に置き換えます。</summary>
        private static bool BeforeRotate(Furniture __instance)
        {
            // GetOneCopyFromはmodDataをコピー済みなので、ここでVariantを進めないようにします。
            if (ReferenceEquals(copyingFurniture, __instance))
                return true;
            if (!TryGetDefinition(__instance.ItemId, out var model))
                return true;
            if (model.TextureVariants is { Enabled: true } textureVariants &&
                ModEntry.Config.TextureVariantsModifierKey.IsDown())
            {
                int count = textureVariants.Textures.Count + 1;
                int currentTexture = GetTextureVariant(__instance, count);
                int nextTexture = (currentTexture + 1) % count;
                __instance.modData[TextureVariantKey] = nextTexture.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (helper.Input.IsDown(SButton.MouseRight))
                    ShowVariantNotification(textureVariants.Notifications, nextTexture + 1);
                return false;
            }
            if (model.RotationVariants is not { Enabled: true } variants)
                return true;
            int current = GetVariant(__instance, variants.Count);
            int next = (current + 1) % variants.Count;
            __instance.modData[RotationVariantKey] = next.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (helper.Input.IsDown(SButton.MouseRight))
                ShowVariantNotification(variants.Notifications, next + 1);
            return false;
        }

        /// <summary>リセットキーを押した瞬間に、手持ちまたはカーソル位置の家具を初期状態に戻します。</summary>
        private static void OnVariantsResetPressed(object? sender, ButtonsChangedEventArgs e)
        {
            if (!Context.IsPlayerFree || !ModEntry.Config.VariantsResetModifierKey.JustPressed())
                return;

            // 設置プレビュー中は手持ち家具を優先し、背後の設置済み家具には作用させません。
            Furniture? furniture = Game1.player.CurrentItem as Furniture;
            if (furniture == null)
            {
                Vector2 cursor = e.Cursor.AbsolutePixels;
                furniture = Game1.currentLocation.furniture.FirstOrDefault(item =>
                    item.boundingBox.Value.Contains((int)cursor.X, (int)cursor.Y));
            }
            if (furniture == null || !TryGetDefinition(furniture.ItemId, out var model) ||
                (model.RotationVariants is not { Enabled: true } && model.TextureVariants is not { Enabled: true }))
                return;

            helper.Input.SuppressActiveKeybinds(ModEntry.Config.VariantsResetModifierKey);
            ResetVariants(furniture, model);
        }

        /// <summary>有効なVariantを初期状態に戻します。家具本体や内容物は変更しません。</summary>
        private static void ResetVariants(Furniture furniture, CustomFurnitureModel model)
        {
            if (model.RotationVariants is { Enabled: true } rotation && GetVariant(furniture, rotation.Count) != 0)
                furniture.modData[RotationVariantKey] = "0";
            if (model.TextureVariants is { Enabled: true } texture && GetTextureVariant(furniture, texture.Textures.Count + 1) != 0)
                furniture.modData[TextureVariantKey] = "0";
            // リセット時は個別の切り替え通知を表示しません。
            variantNotificationText = null;
            variantNotificationTicks = 0;
        }

        /// <summary>CPで指定された番号の通知だけを表示します。TextはCP側でi18nトークンを使用できます。</summary>
        private static void ShowVariantNotification(Dictionary<string, CustomFurnitureVariantNotification>? notifications, int number)
        {
            // 通知しないバリエーションへの切り替えでも、前の表示は残しません。
            variantNotificationText = null;
            variantNotificationTicks = 0;
            if (notifications == null || !notifications.TryGetValue(number.ToString(System.Globalization.CultureInfo.InvariantCulture), out var notification) ||
                notification is not { Show: true } || string.IsNullOrWhiteSpace(notification.Text))
                return;
            variantNotificationText = notification.Text;
            variantNotificationTicks = VariantNotificationDuration;
        }

        //----------------------------------------
        // バリエーション通知の独立HUD描画
        //----------------------------------------

        /// <summary>新しい通知が来たら前の表示を置き換え、一定時間後に消します。</summary>
        private static void OnVariantNotificationTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (variantNotificationTicks <= 0)
                return;
            if (--variantNotificationTicks == 0)
                variantNotificationText = null;
        }

        /// <summary>アイテム取得HUDとは独立して、ツールバーの上に文字だけの通知枠を描画します。</summary>
        private static void OnVariantNotificationRendered(object? sender, RenderedHudEventArgs e)
        {
            if (variantNotificationTicks <= 0 || string.IsNullOrWhiteSpace(variantNotificationText) ||
                !Context.IsWorldReady || Game1.activeClickableMenu != null)
                return;

            const int horizontalPadding = 24;
            const int verticalPadding = 16;
            const int toolbarGap = 32;
            Vector2 textSize = Game1.smallFont.MeasureString(variantNotificationText);
            int width = (int)Math.Ceiling(textSize.X) + horizontalPadding * 2;
            int height = (int)Math.Ceiling(textSize.Y) + verticalPadding * 2;
            int screenWidth = Game1.uiViewport.Width;
            int screenHeight = Game1.uiViewport.Height;
            int x = (screenWidth - width) / 2;

            // ツールバーが画面下にある場合は、その上端を基準に配置します。
            int toolbarTop = screenHeight;
            Toolbar? toolbar = Game1.onScreenMenus.OfType<Toolbar>().FirstOrDefault();
            if (toolbar != null && toolbar.buttons.Count > 0)
            {
                int top = toolbar.buttons.Min(button => button.bounds.Top);
                if (top > screenHeight / 2)
                    toolbarTop = top;
            }
            int y = Math.Max(8, toolbarTop - height - toolbarGap);
            IClickableMenu.drawTextureBox(e.SpriteBatch, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
                x, y, width, height, Color.White, 1f, drawShadow: false);
            e.SpriteBatch.DrawString(Game1.smallFont, variantNotificationText,
                new Vector2(x + horizontalPadding, y + verticalPadding), Game1.textColor);
        }

        private static int GetVariant(Furniture furniture, int count)
        {
            if (furniture.modData.TryGetValue(RotationVariantKey, out string? stored) &&
                int.TryParse(stored, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int index) &&
                index >= 0 && index < count)
                return index;
            return 0;
        }

        /// <summary>保存されたテクスチャ番号を取得します。0はData/Furnitureの基本画像です。</summary>
        private static int GetTextureVariant(Furniture furniture, int count)
        {
            if (furniture.modData.TryGetValue(TextureVariantKey, out string? stored) &&
                int.TryParse(stored, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int index) &&
                index >= 0 && index < count)
                return index;
            return 0;
        }

        /// <summary>描画中のみ、Columnsで指定された列数に従って参照領域を選択します。</summary>
        private static void BeforeDraw(Furniture __instance, out Rectangle? __state)
        {
            __state = null;
            if (__instance is FishTankFurniture tank && tankDrawStates.TryGetValue(tank, out var tankState) && tankState.Active)
                return;
            if (!TryGetDefinition(__instance.ItemId, out var model) || model.RotationVariants is not { Enabled: true } variants)
                return;

            DrawState state = drawStates.GetValue(__instance, _ => new DrawState());
            // TV.drawとFurniture.drawが入れ子になっても、画像の移動は最外層の1回だけ行います。
            if (state.Depth++ > 0)
                return;

            int index = GetVariant(__instance, variants.Count);
            if (index == 0)
                return;
            var rect = __instance.sourceRect.Value;
            __state = rect;
            int columns = variants.Columns ?? variants.Count;
            rect.X += rect.Width * (index % columns);
            rect.Y += rect.Height * (index / columns);
            __instance.sourceRect.Value = rect;
        }

        /// <summary>描画が終了したら元の参照領域に戻し、入れ子の深さを復元します。</summary>
        private static void AfterDraw(Furniture __instance, Rectangle? __state)
        {
            if (__state.HasValue)
                __instance.sourceRect.Value = __state.Value;
            if (drawStates.TryGetValue(__instance, out DrawState? state) && state.Depth > 0)
                state.Depth--;
        }

        //----------------------------------------
        // 番組描画
        //----------------------------------------

        /// <summary>TV.draw内の2つのアニメーション描画呼び出しだけを置き換えます。</summary>
        private static IEnumerable<CodeInstruction> ReplaceScreenDrawCalls(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var original = AccessTools.Method(typeof(TemporaryAnimatedSprite), nameof(TemporaryAnimatedSprite.draw),
                new[] { typeof(SpriteBatch), typeof(bool), typeof(int), typeof(int), typeof(float) });
            var replacement = AccessTools.Method(typeof(CustomFurnitureService), nameof(DrawScreenSprite));
            drawPatched = original != null && replacement != null && codes.Count(c => c.Calls(original)) == 2;
            if (!drawPatched)
            {
                monitor.Log("CustomFurniture: TV.draw screen calls could not be identified; patch skipped.", LogLevel.Warn);
                return codes;
            }
            var result = new List<CodeInstruction>();
            foreach (var code in codes)
            {
                if (original != null && code.Calls(original))
                {
                    var loadTv = new CodeInstruction(OpCodes.Ldarg_0);
                    loadTv.labels.AddRange(code.labels);
                    loadTv.blocks.AddRange(code.blocks);
                    result.Add(loadTv);
                    result.Add(new CodeInstruction(OpCodes.Call, replacement));
                }
                else
                    result.Add(code);
            }
            return result;
        }

        /// <summary>
        /// 番組の基準座標（42x28）から画面領域へ変換します。
        /// バニラによるフレーム更新、番組進行、描画深度は維持します。
        /// </summary>
        private static void DrawScreenSprite(TemporaryAnimatedSprite sprite, SpriteBatch batch, bool localPosition,
            int xOffset, int yOffset, float extraAlpha, TV tv)
        {
            if (!TryGetDefinition(tv.ItemId, out var model) ||
                !string.Equals(model.Type, "TV", StringComparison.OrdinalIgnoreCase) || !FitsFurniture(tv, model))
            {
                sprite.draw(batch, localPosition, xOffset, yOffset, extraAlpha);
                return;
            }
            if (tv.isTemporarilyInvisible || sprite.alpha <= 0.000001f || sprite.currentParentTileIndex < 0 ||
                sprite.delayBeforeAnimationStart > 0 || sprite.ticksBeforeAnimationStart > 0 || sprite.Texture == null)
                return;

            var source = sprite.sourceRect;
            if (source.Width <= 0 || source.Height <= 0 || !float.IsFinite(sprite.scale) || sprite.scale <= 0)
                return;
            var area = GetScreenArea(tv, model);
            var box = tv.boundingBox.Value;
            var furnitureRect = tv.sourceRect.Value;
            var target = new Vector2(box.X + area.X * 4, box.Bottom - furnitureRect.Height * 4 + area.Y * 4);
            var size = new Vector2(area.Width * 4, area.Height * 4);
            float sx = size.X / 42f;
            float sy = size.Y / 28f;
            if (string.Equals(model.ScreenFit, "Contain", StringComparison.OrdinalIgnoreCase))
                sx = sy = Math.Min(sx, sy);
            else if (string.Equals(model.ScreenFit, "Cover", StringComparison.OrdinalIgnoreCase))
                sx = sy = Math.Max(sx, sy);
            var origin = target + (size - new Vector2(42 * sx, 28 * sy)) / 2;
            float vanillaScale = tv.getScreenSizeModifier();
            if (!float.IsFinite(vanillaScale) || vanillaScale <= 0)
                return;
            var offset = (sprite.Position - tv.getScreenPosition() + new Vector2(xOffset, yOffset)) / vanillaScale;
            var scale = new Vector2(sx, sy) * (sprite.scale / vanillaScale);
            var start = origin + offset * new Vector2(sx, sy);
            var end = start + new Vector2(source.Width * scale.X, source.Height * scale.Y);
            var clipMin = Vector2.Max(target, origin);
            var clipMax = Vector2.Min(target + size, origin + new Vector2(42 * sx, 28 * sy));
            var min = Vector2.Max(start, clipMin);
            var max = Vector2.Min(end, clipMax);
            if (max.X <= min.X || max.Y <= min.Y)
                return;

            // 端の部分ピクセルも切り取るため、各軸を最大3区間に分割します。
            // SpriteBatchの再開やScissorRectangleの変更は行いません。
            var xs = ClipAxis((min.X - start.X) / scale.X, (max.X - start.X) / scale.X, source.Width);
            var ys = ClipAxis((min.Y - start.Y) / scale.Y, (max.Y - start.Y) / scale.Y, source.Height);
            var effects = sprite.flipped ? SpriteEffects.FlipHorizontally : sprite.verticalFlipped ? SpriteEffects.FlipVertically : SpriteEffects.None;
            foreach (var x in xs)
            foreach (var y in ys)
            {
                int ix = sprite.flipped ? source.Width - x.Index - x.Count : x.Index;
                int iy = !sprite.flipped && sprite.verticalFlipped ? source.Height - y.Index - y.Count : y.Index;
                var clipped = new Rectangle(source.X + ix, source.Y + iy, x.Count, y.Count);
                var pos = Vector2.Max(min, start + new Vector2(x.Start * scale.X, y.Start * scale.Y));
                var finish = Vector2.Min(max, start + new Vector2(x.End * scale.X, y.End * scale.Y));
                var drawScale = (finish - pos) / new Vector2(x.Count, y.Count);
                if (drawScale.X <= 0 || drawScale.Y <= 0)
                    continue;
                batch.Draw(sprite.Texture, Game1.GlobalToLocal(Game1.viewport, pos), clipped,
                    sprite.color * sprite.alpha * extraAlpha, 0f, Vector2.Zero, drawScale, effects,
                    sprite.layerDepth + sprite.layerDepthOffset);
            }
        }

        private readonly record struct ClipSpan(int Index, int Count, float Start, float End);

        /// <summary>切り取り後の範囲を先頭・中央・末尾の描画区間へ変換します。</summary>
        private static List<ClipSpan> ClipAxis(float start, float end, int length)
        {
            start = Math.Clamp(start, 0, length);
            end = Math.Clamp(end, 0, length);
            var result = new List<ClipSpan>(3);
            if (end <= start)
                return result;
            int first = (int)Math.Floor(start);
            int last = (int)Math.Ceiling(end) - 1;
            if (first == last)
            {
                result.Add(new(first, 1, start, end));
                return result;
            }
            int middleStart = (int)Math.Ceiling(start);
            int middleEnd = (int)Math.Floor(end);
            if (middleStart > start)
                result.Add(new(first, 1, start, middleStart));
            if (middleEnd > middleStart)
                result.Add(new(middleStart, middleEnd - middleStart, middleStart, middleEnd));
            if (end > middleEnd)
                result.Add(new(middleEnd, 1, middleEnd, end));
            return result;
        }
    }
}
