using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using System.Runtime.CompilerServices;
using Ts_Core.Models.MapRelated;
using xTile;
using xTile.Display;
using xTile.Tiles;

namespace Ts_Core.Services.MapRelated.MapTilesheetOverrides
{
    /// <summary>
    /// 現在地のタイルシート画像のみを差し替えます。
    /// マップのタイル番号・プロパティ・レイヤー・アニメーションは変更しません。
    /// </summary>
    internal static class MapTilesheetOverrideService
    {
        public const string AssetName = "TsCore/MapTilesheetOverrides";

        private static IModHelper Helper = null!;
        private static IMonitor Monitor = null!;
        private static int Revision;
        private static readonly PerScreen<ScreenState> Screens = new(() => new());
        private static ConditionalWeakTable<TileSheet, SheetState> Overrides = new();
        private static readonly HashSet<string> ReportedWarnings = new();

        private sealed class ScreenState
        {
            public GameLocation? Location;
            public Map? Map;
            public IDisplayDevice? Device;
            public int Revision = -1;
            public Dictionary<TileSheet, string> Applied = new();
        }

        /// <summary>
        /// 実際のTileSheetインスタンスごとに元画像を記録します。
        /// </summary>
        private sealed class SheetState
        {
            public string Original = string.Empty;
            public string Applied = string.Empty;
        }

        //----------------------------------------
        // 初期化・イベント
        //----------------------------------------

        internal static void Initialize(IModHelper helper, IMonitor monitor)
        {
            Helper = helper;
            Monitor = monitor;

            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.Content.AssetsInvalidated += OnAssetsInvalidated;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.Player.Warped += OnWarped;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.RenderingWorld += OnRenderingWorld;
            helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        }

        private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(AssetName))
            {
                e.LoadFrom(
                    () => new Dictionary<string, MapTilesheetOverrideModel>(StringComparer.OrdinalIgnoreCase),
                    AssetLoadPriority.Exclusive);
            }
        }

        private static void OnAssetsInvalidated(object? sender, AssetsInvalidatedEventArgs e)
        {
            // Data Assetの変更だけでなく画像・マップの再読み込みにも追従する。
            // アセット無効化の途中では読み込まず、次のUpdateTickedで更新する。
            Revision++;
        }

        [EventPriority(EventPriority.Low)]
        private static void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            Screens.Value.Revision = -1;
            RefreshCurrentLocation();
        }

        [EventPriority(EventPriority.Low)]
        private static void OnWarped(object? sender, WarpedEventArgs e)
        {
            if (!e.IsLocalPlayer)
                return;

            Screens.Value.Revision = -1;
            RefreshCurrentLocation();
        }

        [EventPriority(EventPriority.Low)]
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            RefreshCurrentLocation();
        }

        private static void OnRenderingWorld(object? sender, RenderingWorldEventArgs e)
        {
            // 画面分割で同じMapインスタンスを別ロケーションが共有している場合も、
            // 各画面の描画直前にその画面の設定を反映する。
            if (Context.IsSplitScreen)
                RefreshCurrentLocation();
        }

        private static void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
        {
            // 描画デバイスは破棄されるため画像を再ロードせず、Mapの画像参照だけ元に戻す。
            foreach ((TileSheet sheet, SheetState saved) in Overrides)
            {
                if (sheet.ImageSource == saved.Applied)
                    sheet.ImageSource = saved.Original;
            }
            Screens.ResetAllScreens();
            Overrides = new();
            ReportedWarnings.Clear();
            Revision = 0;
        }

        //----------------------------------------
        // 現在地の更新
        //----------------------------------------

        private static void RefreshCurrentLocation()
        {
            if (!Context.IsWorldReady || Game1.currentLocation == null || Game1.mapDisplayDevice == null)
                return;

            ScreenState screen = Screens.Value;

            try
            {
                GameLocation location = Game1.currentLocation;
                Map? map = location.Map;
                IDisplayDevice device = Game1.mapDisplayDevice;

                if (map == null)
                    return;

                bool changed = !ReferenceEquals(screen.Location, location)
                    || !ReferenceEquals(screen.Map, map)
                    || !ReferenceEquals(screen.Device, device);

                // 通常のtickではData Assetの再読み込みや画像の再転送を行わない。
                if (!changed && screen.Revision == Revision
                    && screen.Applied.All(pair =>
                        map.TileSheets.Contains(pair.Key)
                        && pair.Key.ImageSource == pair.Value)
                    && (!Context.IsSplitScreen || !map.TileSheets.Any(sheet =>
                        Overrides.TryGetValue(sheet, out _) && !screen.Applied.ContainsKey(sheet))))
                {
                    return;
                }

                screen.Revision = Revision;

                if (changed)
                {
                    // 別ロケーションが同じMap Assetを利用する場合も元画像へ戻す。
                    foreach (TileSheet sheet in screen.Applied.Keys)
                    {
                        // 同じマップを使用中の他のローカル画面があれば保持する。
                        if (!Screens.GetActiveValues().Any(pair =>
                            pair.Key != Context.ScreenId && pair.Value.Applied.ContainsKey(sheet)))
                        {
                            RestoreSheet(sheet, device);
                        }
                    }

                    screen.Applied.Clear();
                    screen.Location = location;
                    screen.Map = map;
                    screen.Device = device;
                }

                Dictionary<string, MapTilesheetOverrideModel> definitions;
                try
                {
                    definitions = Helper.GameContent.Load<Dictionary<string, MapTilesheetOverrideModel>>(AssetName);
                }
                catch (Exception ex)
                {
                    foreach (TileSheet sheet in map.TileSheets)
                        RestoreSheet(sheet, device);

                    screen.Applied.Clear();
                    Warn($"Failed loading '{AssetName}': {ex.Message}");
                    return;
                }

                // 同じタイルシートへの複数定義は最後の定義を優先する。
                Dictionary<TileSheet, (string Id, string Texture)> targets = new();

                foreach ((string id, MapTilesheetOverrideModel definition) in definitions)
                {
                    if (definition == null
                        || !string.Equals(definition.Location?.Trim(), location.NameOrUniqueName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    TileSheet? sheet = map.TileSheets.FirstOrDefault(candidate =>
                        string.Equals(candidate.Id, definition.TilesheetId?.Trim(), StringComparison.OrdinalIgnoreCase));

                    if (sheet == null)
                    {
                        Warn($"'{id}': tilesheet '{definition.TilesheetId}' not found in '{location.NameOrUniqueName}'.");
                        continue;
                    }

                    targets[sheet] = (id, definition.Texture?.Trim() ?? string.Empty);
                }

                // CPのWhen等で定義が無効になったシートは元の画像へ戻す。
                foreach (TileSheet sheet in map.TileSheets)
                {
                    if (!targets.ContainsKey(sheet))
                        RestoreSheet(sheet, device);
                }

                screen.Applied.Clear();
                foreach ((TileSheet sheet, (string id, string texture)) in targets)
                {
                    if (ApplySheet(map, sheet, texture, id, device))
                        screen.Applied.Add(sheet, sheet.ImageSource);
                }
            }
            catch (Exception ex)
            {
                Warn($"Failed updating tilesheets for '{Game1.currentLocation.NameOrUniqueName}': {ex.Message}");
            }
        }

        //----------------------------------------
        // タイルシート画像の差し替え・復元
        //----------------------------------------

        private static bool ApplySheet(Map map, TileSheet sheet, string texture, string id, IDisplayDevice device)
        {
            // 外部Modや季節更新で元のImageSourceが変わった場合は新しい元画像を尊重する。
            if (Overrides.TryGetValue(sheet, out SheetState? saved) && sheet.ImageSource != saved.Applied)
            {
                Overrides.Remove(sheet);
                saved = null;
            }

            string original = saved?.Original ?? sheet.ImageSource;

            if (string.IsNullOrWhiteSpace(texture))
            {
                Warn($"'{id}': Texture is empty.");
                RestoreSheet(sheet, device);
                return false;
            }

            try
            {
                string asset = Helper.GameContent.ParseAssetName(texture).Name;
                Texture2D image = Helper.GameContent.Load<Texture2D>(asset);

                // TileSheetの列数は維持し、現在のマップで使用する全タイルを描画可能か確認する。
                if (!IsCompatibleSize(map, sheet, image.Width, image.Height))
                {
                    Warn($"'{id}': texture '{asset}' ({image.Width}x{image.Height}) is incompatible with tilesheet '{sheet.Id}' ({sheet.SheetSize.Width}x{sheet.SheetSize.Height} tiles): the width or a used tile's image bounds do not fit. The original image will be used.");
                    RestoreSheet(sheet, device);
                    return false;
                }

                // ImageSourceのみ差し替え、既存の描画デバイスに画像を再登録する。
                // LoadTileSheetは同じTileSheetのキャッシュを上書きするためDisposeは不要。
                sheet.ImageSource = asset;
                device.LoadTileSheet(sheet);

                Overrides.Remove(sheet);
                Overrides.Add(sheet, new SheetState { Original = original, Applied = asset });
                return true;
            }
            catch (Exception ex)
            {
                // 読み込みに失敗した場合、直前の設定と元画像の両方を失わないようにする。
                sheet.ImageSource = saved?.Applied ?? original;
                RestoreSheet(sheet, device);
                Warn($"'{id}': failed loading texture '{texture}': {ex.Message}. The original image will be used.");
                return false;
            }
        }

        private static void RestoreSheet(TileSheet sheet, IDisplayDevice device)
        {
            if (!Overrides.TryGetValue(sheet, out SheetState? saved))
                return;

            // 他のModがImageSourceを書き換えていたら、その変更を上書きしない。
            if (sheet.ImageSource != saved.Applied)
            {
                Overrides.Remove(sheet);
                return;
            }

            try
            {
                sheet.ImageSource = saved.Original;
                device.LoadTileSheet(sheet);
                Overrides.Remove(sheet);
            }
            catch (Exception ex)
            {
                sheet.ImageSource = saved.Applied;
                Warn($"Failed restoring tilesheet '{sheet.Id}' to '{saved.Original}': {ex.Message}");
            }
        }

        /// <summary>
        /// 元のタイル列数を維持し、全レイヤーで実際に使用するタイルの
        /// 画像領域が差し替え先に収まることを確認します。
        /// アニメーションは現在表示中のフレームだけでなく全フレームを検査します。
        /// </summary>
        internal static bool IsCompatibleSize(Map map, TileSheet sheet, int width, int height)
        {
            if (sheet.SheetSize.Width <= 0 || sheet.TileCount <= 0 || width <= 0 || height <= 0)
                return false;

            var lastColumn = sheet.GetTileImageBounds(sheet.SheetSize.Width - 1);

            if (width != lastColumn.X + lastColumn.Width)
                return false;

            // 同じタイル番号の画像領域は一度だけ確認する。
            HashSet<int> checkedIndices = new();

            bool FitsTile(Tile tile)
            {
                if (!ReferenceEquals(tile.TileSheet, sheet))
                    return true;

                int index = tile.TileIndex;

                if (index < 0 || index >= sheet.TileCount)
                    return false;

                if (!checkedIndices.Add(index))
                    return true;

                var bounds = sheet.GetTileImageBounds(index);

                return bounds.X >= 0 && bounds.Y >= 0
                    && bounds.Width > 0 && bounds.Height > 0
                    && (long)bounds.X + bounds.Width <= width
                    && (long)bounds.Y + bounds.Height <= height;
            }

            foreach (var layer in map.Layers)
            {
                for (int y = 0; y < layer.LayerHeight; y++)
                {
                    for (int x = 0; x < layer.LayerWidth; x++)
                    {
                        Tile? tile = layer.Tiles[x, y];

                        if (tile is AnimatedTile animated)
                        {
                            foreach (StaticTile frame in animated.TileFrames)
                            {
                                if (!FitsTile(frame))
                                    return false;
                            }
                        }
                        else if (tile != null && !FitsTile(tile))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static void Warn(string message)
        {
            if (ReportedWarnings.Add(message))
                Monitor.Log($"[MapTilesheetOverrides] {message}", LogLevel.Warn);
        }
    }
}
