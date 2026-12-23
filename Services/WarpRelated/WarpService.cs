using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using Ts_Core.Services.EventRelated;

namespace Ts_Core.Services.WarpRelated
{
    /// <summary>
    /// Warp時に使用する演出の種類です。
    /// </summary>
    public enum WarpEffectMode
    {
        /// <summary>
        /// 通常Warp。
        /// </summary>
        None,

        /// <summary>
        /// 通常のMagic Warp演出。
        /// </summary>
        Magic,

        /// <summary>
        /// 簡易Magic Warp演出。
        /// </summary>
        MagicSimple
    }

    /// <summary>
    /// Warp Providerや座標を使用したワープ処理を実行するサービスです。
    /// </summary>
    public static class WarpService
    {
        //----------------------------------------
        // Blackout Duration
        //----------------------------------------

        // 通常Warpで、完全に暗転してからWarpを実行するまでの時間
        private const int NormalBlackoutDuration = 0;

        // MagicWarpで、完全に暗転してからWarpを実行するまでの時間
        private const int MagicBlackoutDuration = 100;

        // Simple MagicWarpで、完全に暗転してからWarpを実行するまでの時間
        private const int SimpleMagicBlackoutDuration = 100;

        //----------------------------------------
        // Monitor
        //----------------------------------------

        private static IMonitor? Monitor;

        //----------------------------------------
        // 初期化
        //----------------------------------------

        public static void Initialize(IMonitor monitor)
        {
            Monitor = monitor;
        }

        //----------------------------------------
        // 登録済みProvider情報
        //----------------------------------------

        /// <summary>
        /// 現在登録されているWarp Provider情報を取得します。
        /// </summary>
        internal static IReadOnlyList<RegisteredWarpProviderInfo>
            GetRegisteredProviders()
        {
            return WarpProviderService
                .GetRegisteredProviders();
        }

        //----------------------------------------
        // Warp実行
        //----------------------------------------

        /// <summary>
        /// Warp ProviderからWarp先を解決します。
        /// </summary>
        internal static bool TryResolveProvider(
            string key,
            GameLocation? sourceLocation,
            out (string Location, Point Point) destination)
        {
            destination = default;

            //----------------------------------------
            // Provider確認
            //----------------------------------------

            if (!WarpProviderService.ContainsProvider(
                    key))
            {
                Monitor?.Log(
                    $"Warp Provider '{key}' was not found.",
                    LogLevel.Warn);

                return false;
            }

            try
            {
                destination =
                    WarpProviderService.Resolve(
                        key,
                        sourceLocation);

                return true;
            }
            catch (InvalidOperationException ex)
            {
                Monitor?.Log(
                    $"Warp Provider '{key}' could not be resolved. {ex.Message}",
                    LogLevel.Warn);

                return false;
            }
        }

        /// <summary>
        /// Warp Providerを使用してWarpします。
        /// </summary>
        public static bool Warp(
            string key,
            WarpEffectMode effectMode,
            int? facingDirection = null,
            string? audioCue = null,
            int audioRepeatCount = 1,
            int audioIntervalMs = 100,
            int? blackoutDurationMs = null,
            int audioStartDelayMs = 0,
            GameLocation? sourceLocation = null)
        {
            return Warp(
                key,
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                sourceLocation,
                stopMusic: false);
        }

        /// <summary>
        /// BGM停止オプションを指定してWarpします。
        /// </summary>
        internal static bool Warp(
            string key,
            WarpEffectMode effectMode,
            int? facingDirection,
            string? audioCue,
            int audioRepeatCount,
            int audioIntervalMs,
            int? blackoutDurationMs,
            int audioStartDelayMs,
            GameLocation? sourceLocation,
            bool stopMusic)
        {
            //----------------------------------------
            // Warp先解決
            //----------------------------------------

            if (!TryResolveProvider(
                    key,
                    sourceLocation,
                    out (string Location, Point Point) destination))
            {
                return false;
            }

            //----------------------------------------
            // Warp実行
            //----------------------------------------

            Warp(
                destination.Location,
                destination.Point,
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                stopMusic);

            return true;
        }

        /// <summary>
        /// 指定座標へWarpします。
        /// </summary>
        public static void Warp(
            string location,
            Point point,
            WarpEffectMode effectMode,
            int? facingDirection = null,
            string? audioCue = null,
            int audioRepeatCount = 1,
            int audioIntervalMs = 100,
            int? blackoutDurationMs = null,
            int audioStartDelayMs = 0)
        {
            Warp(
                location,
                point,
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                stopMusic: false);
        }

        /// <summary>
        /// BGM停止オプションを指定してWarpします。
        /// </summary>
        internal static void Warp(
            string location,
            Point point,
            WarpEffectMode effectMode,
            int? facingDirection,
            string? audioCue,
            int audioRepeatCount,
            int audioIntervalMs,
            int? blackoutDurationMs,
            int audioStartDelayMs,
            bool stopMusic)
        {
            WarpInternal(
                location,
                point,
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                stopMusic);
        }

        //----------------------------------------
        // 互換用 overload
        //----------------------------------------

        /// <summary>
        /// 従来のbool指定によるWarpです。
        /// </summary>
        public static bool Warp(
            string key,
            bool magic,
            int? facingDirection = null)
        {
            return Warp(
                key,
                magic
                    ? WarpEffectMode.Magic
                    : WarpEffectMode.None,
                facingDirection);
        }

        /// <summary>
        /// 従来のbool指定によるWarpです。
        /// </summary>
        public static void Warp(
            string location,
            Point point,
            bool magic,
            int? facingDirection = null)
        {
            Warp(
                location,
                point,
                magic
                    ? WarpEffectMode.Magic
                    : WarpEffectMode.None,
                facingDirection);
        }

        //----------------------------------------
        // Map Warp
        //----------------------------------------

        public static bool WarpToMap(
            string locationName,
            WarpEffectMode effectMode,
            int? facingDirection = null,
            string? audioCue = null,
            int audioRepeatCount = 1,
            int audioIntervalMs = 100,
            int? blackoutDurationMs = null,
            int audioStartDelayMs = 0)
        {
            return WarpToMap(
                locationName,
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                stopMusic: false);
        }

        /// <summary>
        /// BGM停止オプションを指定してWarpします。
        /// </summary>
        internal static bool WarpToMap(
            string locationName,
            WarpEffectMode effectMode,
            int? facingDirection,
            string? audioCue,
            int audioRepeatCount,
            int audioIntervalMs,
            int? blackoutDurationMs,
            int audioStartDelayMs,
            bool stopMusic)
        {
            GameLocation? location =
                Game1.getLocationFromName(locationName);

            if (location == null)
                return false;

            int x = 0;
            int y = 0;

            Utility.getDefaultWarpLocation(
                locationName,
                ref x,
                ref y);

            if (x == 0 && y == 0)
            {
                Monitor?.Log(
                    $"WarpToMap failed: '{locationName}' has no default warp location.",
                    LogLevel.Warn);

                return false;
            }

            Warp(
                location.Name,
                new Point(x, y),
                effectMode,
                facingDirection,
                audioCue,
                audioRepeatCount,
                audioIntervalMs,
                blackoutDurationMs,
                audioStartDelayMs,
                stopMusic);

            return true;
        }

        //----------------------------------------
        // 互換用 overload
        //----------------------------------------

        public static bool WarpToMap(
            string locationName,
            bool magic,
            int? facingDirection = null)
        {
            return WarpToMap(
                locationName,
                magic
                    ? WarpEffectMode.Magic
                    : WarpEffectMode.None,
                facingDirection);
        }

        //----------------------------------------
        // 祭りの入場制限
        //----------------------------------------

        /// <summary>
        /// SDVのwarpFarmerと同じ祭りの入場開始時刻を、Warp演出の前に確認します。
        /// 開始時刻は当日の祭りデータから取得し、特別な移動処理はバニラに任せます。
        /// </summary>
        private static bool IsFestivalEntryTooEarly(string location)
        {
            // 強制イベントの移動は制限しない。
            // Hospitalからの移動は、バニラがBusStopへ変更するため対象外とする。
            if (Game1.warpingForForcedRemoteEvent
                || Game1.currentLocation?.Name == "Hospital"
                || !Utility.isFestivalDay())
            {
                return false;
            }

            // whereIsTodaysFestは日付更新時にnullになり、最初の10分経過時に設定される。
            // weatherIconも更新前の場合があるため、当日の祭りデータから会場と時刻を直接取得する。
            // Content Patcher等による会場・開始時刻の変更にも対応する。
            string festival = $"{Game1.currentSeason}{Game1.dayOfMonth}";
            if (!Event.tryToLoadFestivalData(
                    festival,
                    out _,
                    out _,
                    out string festivalLocation,
                    out int startTime,
                    out int endTime))
            {
                return false;
            }

            return string.Equals(location, festivalLocation, StringComparison.Ordinal)
                && Game1.timeOfDay < startTime
                && Game1.timeOfDay <= endTime;
        }

        //----------------------------------------
        // 内部Warp
        //----------------------------------------

        private static void WarpInternal(
            string location,
            Point point,
            WarpEffectMode effectMode,
            int? facingDirection,
            string? audioCue,
            int audioRepeatCount,
            int audioIntervalMs,
            int? blackoutDurationMs,
            int audioStartDelayMs,
            bool stopMusic)
        {
            Farmer player =
                Game1.player;

            int direction =
                facingDirection
                ?? player.FacingDirection;

            //----------------------------------------
            // デフォルト暗転時間
            //----------------------------------------

            int defaultBlackoutDuration;

            switch (effectMode)
            {
                case WarpEffectMode.Magic:

                    defaultBlackoutDuration =
                        MagicBlackoutDuration;

                    break;

                case WarpEffectMode.MagicSimple:

                    defaultBlackoutDuration =
                        SimpleMagicBlackoutDuration;

                    break;

                default:

                    defaultBlackoutDuration =
                        NormalBlackoutDuration;

                    break;
            }

            int blackoutDuration =
                blackoutDurationMs
                ?? defaultBlackoutDuration;

            // イベント終了専用の暗転は、指定された暗転時間も含めて維持する。
            bool eventCover = WarpBlackoutOverlayService.IsEventWarpDispatch
                && WarpBlackoutOverlayService.HasEventCover;
            // 入場できない場合は、BGM停止・SE・魔法演出・暗転を開始しない。
            // 既にイベント終了時の暗転がある場合のみ解除してから案内を表示する。
            if (IsFestivalEntryTooEarly(location))
            {
                if (eventCover)
                {
                    WarpBlackoutOverlayService.EndEventCover();
                    EventWarpService.ReleaseMapMusic(restoreCurrentLocation: true);
                }

                // バニラの入場拒否と同じ位置復元・ローカライズ済みメッセージを使用する。
                player.Position = player.lastPosition;
                Game1.drawObjectDialogue(
                    Game1.content.LoadString("Strings\\StringsFromCSFiles:Game1.cs.2973"));
                return;
            }

            if (eventCover)
                WarpBlackoutOverlayService.ExtendEventCover(blackoutDuration);

            // 通常Warpで暗転時間が0の場合は、バニラのフェードのみを使用する。
            // 独自の暗転を重ねると、バニラのフェード中も画面が完全に暗転してしまう。
            bool useVanillaFade =
                effectMode == WarpEffectMode.None
                && blackoutDuration <= 0;

            // イベント終了Warpは既存のBGM制御をそのまま使用する。
            // 通常Warpでは明示指定時のみ、演出や効果音の前にBGMを停止する。
            EventWarpService.WarpMusicState? musicState =
                stopMusic && !eventCover
                    ? EventWarpService.BeginWarpMusic(blackoutDuration)
                    : null;

            //----------------------------------------
            // プレイヤー操作停止
            //----------------------------------------

            // CanMoveだけではツール使用などの入力を完全には停止できないため、
            // Warp中はGame1側の操作入力も停止する。
            bool previousFreezeControls =
                Game1.freezeControls;

            // Warpが開始されなかった場合に、独自演出による変更だけを元に戻す。
            bool previousCanMove = player.CanMove;
            bool previousDisplayFarmer = Game1.displayFarmer;
            bool transitionReleased = false;

            // バニラのフェードを使用する場合は、操作停止・再開もゲーム側に任せる。
            if (!useVanillaFade)
            {
                Game1.freezeControls = true;
                player.CanMove = false;
            }

            //----------------------------------------
            // Warp演出開始
            //----------------------------------------

            switch (effectMode)
            {
                case WarpEffectMode.Magic:

                    WarpEffectService.StartMagicWarpEffect(
                        simple: false);

                    break;

                case WarpEffectMode.MagicSimple:

                    WarpEffectService.StartMagicWarpEffect(
                        simple: true);

                    break;
            }

            //----------------------------------------
            // Audio Cue
            //----------------------------------------

            string? warpSound =
                effectMode == WarpEffectMode.None
                    ? audioCue
                    : string.IsNullOrWhiteSpace(audioCue)
                        ? "wand"
                        : audioCue;

            if (!string.IsNullOrWhiteSpace(
                    warpSound))
            {
                WarpAudioService.PlayAudioCue(
                    warpSound,
                    audioRepeatCount,
                    audioIntervalMs,
                    audioStartDelayMs);
            }

            //----------------------------------------
            // Warp要求とBGM制御の引き継ぎ
            //----------------------------------------

            // 祭りの入場制限等でWarp要求が登録されなかった場合は、
            // 完了通知を待たずに暗転を解除し、バニラの案内や確認画面を表示する。
            void ReleaseUnstartedWarp(LocationRequest request, bool deferred)
            {
                if (transitionReleased)
                    return;

                transitionReleased = true;

                if (!deferred)
                    WarpBlackoutOverlayService.CancelArrivalTracking(request);

                if (!useVanillaFade)
                {
                    WarpBlackoutOverlayService.ClearWarpOverlay();
                    Game1.freezeControls = previousFreezeControls;

                    if (!Game1.eventUp)
                    {
                        Game1.displayFarmer = previousDisplayFarmer;

                        // メッセージ表示中の操作停止はゲーム側に任せる。
                        // ReadyCheckDialogは移動を保留するだけなので、独自の操作停止は解除する。
                        if (!Game1.dialogueUp
                            && (Game1.activeClickableMenu == null || deferred))
                        {
                            player.CanMove = previousCanMove;
                        }
                    }
                }

                if (eventCover)
                {
                    WarpBlackoutOverlayService.EndEventCover();
                    EventWarpService.ReleaseMapMusic(restoreCurrentLocation: true);
                }

                if (musicState != null)
                    EventWarpService.ReleaseWarpMusic(musicState, restoreCurrentLocation: true);
            }

            void DispatchWarp(LocationRequest request)
            {
                bool warpCompleted = false;
                request.OnWarp += () => warpCompleted = true;

                // 移動先で新しいイベントが始まる場合は、Warpの暗転をイベントに引き継がない。
                WarpBlackoutOverlayService.TrackArrivalEvent(request);

                if (eventCover)
                    EventWarpService.PrepareDestinationMusic(request);

                if (musicState != null)
                    EventWarpService.PrepareWarpMusic(musicState, request);

                try
                {
                    Game1.warpFarmer(
                        request,
                        point.X,
                        point.Y,
                        direction);
                }
                catch
                {
                    if (!warpCompleted)
                        ReleaseUnstartedWarp(request, deferred: false);
                    else if (musicState != null)
                        EventWarpService.ReleaseWarpMusic(musicState, restoreCurrentLocation: true);
                    throw;
                }

                // SDVは祭りの開始前に入場を拒否した場合、locationRequestを設定せずに戻る。
                // マルチプレイでは祭りの参加確認を表示してからWarpを開始する場合もある。
                // 同期的に完了したWarpは、完了通知で正常処理済みなので対象外とする。
                if (!warpCompleted && Game1.locationRequest == null)
                {
                    ReleaseUnstartedWarp(
                        request,
                        deferred: Game1.activeClickableMenu is ReadyCheckDialog);
                }
            }

            //----------------------------------------
            // バニラのフェードによる通常Warp
            //----------------------------------------

            if (useVanillaFade)
            {
                LocationRequest request = Game1.getLocationRequest(location);
                if (eventCover)
                    request.OnWarp += () =>
                    {
                        if (!transitionReleased)
                            WarpBlackoutOverlayService.EndEventCover();
                    };

                DispatchWarp(request);

                return;
            }

            //----------------------------------------
            // Warp実行処理
            //----------------------------------------

            void CompleteWarp()
            {
                //----------------------------------------
                // Location Request取得
                //----------------------------------------

                LocationRequest locationRequest =
                    Game1.getLocationRequest(
                        location);

                //----------------------------------------
                // Warp完了時
                //----------------------------------------

                locationRequest.OnWarp += () =>
                {
                    // 参加確認後のWarpはバニラのフェードに任せる。
                    // 既に終了した独自暗転や操作状態を再び変更しない。
                    if (transitionReleased)
                        return;

                    if (eventCover)
                        WarpBlackoutOverlayService.EndEventCover();

                    // 移動先の初期化中にイベントが始まることがある。
                    // Warpの独自暗転と操作停止だけを終了し、イベント側の表示・操作状態を維持する。
                    if (Game1.eventUp && Game1.CurrentEvent != null)
                    {
                        WarpBlackoutOverlayService.ClearWarpOverlay();
                        Game1.freezeControls = previousFreezeControls;
                        return;
                    }

                    //----------------------------------------
                    // プレイヤー再表示
                    //----------------------------------------

                    Game1.displayFarmer = true;

                    //----------------------------------------
                    // 暗転解除
                    //----------------------------------------

                    WarpBlackoutOverlayService.Hide(
                        () =>
                        {
                            //----------------------------------------
                            // 操作再開
                            //----------------------------------------

                            Game1.freezeControls =
                                previousFreezeControls;

                            // 暗転解除中に別のイベントが開始された場合も、
                            // イベントの操作制限や画面演出を上書きしない。
                            if (!Game1.eventUp)
                            {
                                Game1.screenGlow = false;
                                player.CanMove = true;
                            }
                        });
                };

                //----------------------------------------
                // Warp要求
                //----------------------------------------

                DispatchWarp(locationRequest);

            }

            //----------------------------------------
            // 暗転開始処理
            //----------------------------------------

            void StartBlackout()
            {
                Action onShown =
                    () =>
                    {
                        //----------------------------------------
                        // 完全暗転
                        //----------------------------------------

                        if (blackoutDuration <= 0)
                        {
                            CompleteWarp();

                            return;
                        }

                        //----------------------------------------
                        // 指定時間だけ完全暗転を維持
                        //----------------------------------------

                        DelayedAction.functionAfterDelay(
                            CompleteWarp,
                            blackoutDuration);
                    };

                //----------------------------------------
                // Magic Warp
                //----------------------------------------

                if (effectMode == WarpEffectMode.Magic)
                {
                    WarpBlackoutOverlayService.Show(
                        onShown,
                        WarpEffectService.MagicFadeDuration,
                        WarpEffectService.MagicFadeOutDuration);

                    return;
                }

                //----------------------------------------
                // Simple Magic Warp
                //----------------------------------------

                if (effectMode == WarpEffectMode.MagicSimple)
                {
                    WarpBlackoutOverlayService.Show(
                        onShown,
                        WarpEffectService.SimpleMagicFadeDuration,
                        WarpEffectService.MagicFadeOutDuration);

                    return;
                }

                //----------------------------------------
                // 通常Warp
                //----------------------------------------

                WarpBlackoutOverlayService.Show(
                    onShown,
                    fadeInDurationMs: 90,
                    fadeOutDurationMs: 90);
            }

            //----------------------------------------
            // Magic演出時間
            //----------------------------------------

            int effectDuration;

            switch (effectMode)
            {
                case WarpEffectMode.Magic:

                    effectDuration =
                        WarpEffectService.MagicEffectDuration;

                    break;

                case WarpEffectMode.MagicSimple:

                    effectDuration =
                        WarpEffectService.SimpleMagicEffectDuration;

                    break;

                default:

                    effectDuration = 0;

                    break;
            }

            //----------------------------------------
            // 暗転開始
            //----------------------------------------

            if (effectDuration <= 0)
            {
                StartBlackout();

                return;
            }

            DelayedAction.functionAfterDelay(
                StartBlackout,
                effectDuration);
        }
    }
}