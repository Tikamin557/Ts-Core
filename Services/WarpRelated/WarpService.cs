using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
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

            void DispatchWarp(LocationRequest request)
            {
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
                    if (musicState != null)
                        EventWarpService.ReleaseWarpMusic(musicState, restoreCurrentLocation: true);
                    throw;
                }
            }

            //----------------------------------------
            // バニラのフェードによる通常Warp
            //----------------------------------------

            if (useVanillaFade)
            {
                LocationRequest request = Game1.getLocationRequest(location);
                if (eventCover)
                    request.OnWarp += WarpBlackoutOverlayService.EndEventCover;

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
                    if (eventCover)
                        WarpBlackoutOverlayService.EndEventCover();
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

                            Game1.screenGlow = false;
                            Game1.freezeControls =
                                previousFreezeControls;
                            player.CanMove = true;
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