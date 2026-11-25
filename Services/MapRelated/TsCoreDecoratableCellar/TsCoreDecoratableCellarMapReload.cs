using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using xTile;

namespace Ts_Core.Services.MapRelated.TsCoreDecoratableCellar
{
    /// <summary>
    /// Content Patcherなどが現在のCellarマップを再読み込みした際、
    /// 保存済みの壁紙・床材を新しいマップへ再適用します。
    /// </summary>
    internal static class TsCoreDecoratableCellarMapReload
    {
        private sealed class ObservationState
        {
            public GameLocation? ObservedLocation;
            public Map? ObservedMap;
            public int PendingTicks;
            public bool RestoreAfterLoad;
        }

        private static readonly PerScreen<ObservationState> States =
            new(() => new ObservationState());

        /// <summary>
        /// セーブロード直後の現在地に対する復元を予約します。
        /// </summary>
        internal static void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            States.Value = new ObservationState { RestoreAfterLoad = true };
        }

        /// <summary>
        /// タイトルへ戻った際に画面ごとの監視状態を初期化します。
        /// </summary>
        internal static void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
        {
            States.Value = new ObservationState();
        }

        //----------------------------------------
        // Map Asset Reload
        //----------------------------------------

        /// <summary>
        /// Cellarのマップアセットが再読み込みされたら、マップ反映後の復元を予約します。
        /// </summary>
        internal static void OnAssetReady(object? sender, AssetReadyEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            // 画面分割の参加・マップ読み込み中は現在地が未設定の場合があります。
            // 現在地を一度だけ取得し、nullや未設定のマップパスを参照しないようにします。
            GameLocation? location = Game1.currentLocation;
            if (location == null || !TsCoreDecoratableCellarService.IsEnabled(location))
                return;

            string? mapPath = location.mapPath?.Value;
            if (e.NameWithoutLocale.IsEquivalentTo("Maps/Cellar")
                || (!string.IsNullOrEmpty(mapPath) && e.NameWithoutLocale.IsEquivalentTo(mapPath)))
            {
                States.Value.PendingTicks = 2;
            }
        }

        //----------------------------------------
        // Active Map Observation
        //----------------------------------------

        /// <summary>
        /// アセットの再読み込み後、または現在のマップ参照が変わった後に一度だけ復元します。
        /// 通常のフレームではタイルの走査を行いません。
        /// </summary>
        internal static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.currentLocation?.Map == null)
                return;

            ObservationState state = States.Value;
            GameLocation location = Game1.currentLocation;
            Map? currentMap = location.Map;

            if (!TsCoreDecoratableCellarService.IsEnabled(location))
            {
                state.ObservedLocation = null;
                state.ObservedMap = null;
                state.PendingTicks = 0;
                state.RestoreAfterLoad = false;
                return;
            }

            if (!ReferenceEquals(location, state.ObservedLocation))
            {
                state.ObservedLocation = location;
                state.ObservedMap = currentMap;
                // ロード直後のみ復元を予約し、通常のワープ時は従来の復元処理に任せます。
                state.PendingTicks = state.RestoreAfterLoad ? 2 : 0;
                state.RestoreAfterLoad = false;
                return;
            }

            if (!ReferenceEquals(currentMap, state.ObservedMap))
            {
                state.ObservedMap = currentMap;
                state.PendingTicks = 2;
            }

            if (state.PendingTicks <= 0)
                return;

            state.PendingTicks--;
            if (state.PendingTicks == 0)
                TsCoreDecoratableCellarRestore.RestoreSavedWallpaper(location);
        }
    }
}
