using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace Ts_Core.Services.WarpRelated
{
    /// <summary>
    /// Warp中の暗転オーバーレイを管理します。
    /// </summary>
    internal static class WarpBlackoutOverlayService
    {
        //----------------------------------------
        // Fade Duration
        //----------------------------------------

        // フェード時間が個別指定されていない場合に使用するデフォルトのフェード時間
        private const int DefaultFadeDurationMs = 150;

        //----------------------------------------
        // 状態
        //----------------------------------------

        /// <summary>
        /// 分割画面ごとに保持する暗転状態です。
        /// 一方の画面の完了コールバックが他方の画面で実行されることを防ぎます。
        /// </summary>
        private sealed class OverlayState
        {
            public long EventCoverTicks;
            public bool IsEventWarpDispatch;
            public float Alpha;
            public float TargetAlpha;
            public bool IsActive;
            public int FadeInDurationMs = DefaultFadeDurationMs;
            public int FadeOutDurationMs = DefaultFadeDurationMs;
            public Action? OnShown;
            public Action? OnHidden;
            public LocationRequest? ArrivalRequest;
            public Event? ArrivalEvent;
        }

        private static readonly PerScreen<OverlayState> States =
            new(() => new OverlayState());

        //----------------------------------------
        // 初期化
        //----------------------------------------

        /// <summary>
        /// 暗転オーバーレイを初期化します。
        /// </summary>
        internal static void Initialize(
            IModHelper helper)
        {
            helper.Events.GameLoop.UpdateTicked +=
                OnUpdateTicked;
            helper.Events.GameLoop.ReturnedToTitle +=
                (_, _) => States.ResetAllScreens();
        }

        /// <summary>
        /// イベント終了からWarp完了まで、元のマップを表示しないための暗転です。
        /// 通常のWarp暗転とは独立して管理します。
        /// </summary>
        internal static void BeginEventCover() => States.Value.EventCoverTicks = 1800;

        internal static bool IsEventWarpDispatch
        {
            get => States.Value.IsEventWarpDispatch;
            set => States.Value.IsEventWarpDispatch = value;
        }

        internal static bool HasEventCover => States.Value.EventCoverTicks > 0;

        internal static void ExtendEventCover(int blackoutDurationMs)
        {
            if (HasEventCover)
                States.Value.EventCoverTicks = 1800L + Math.Max(0, blackoutDurationMs) * 60L / 1000L;
        }

        internal static void EndEventCover() => States.Value.EventCoverTicks = 0;

        //----------------------------------------
        // 移動先イベントへの暗転の引き継ぎ
        //----------------------------------------

        /// <summary>
        /// TsCoreのWarp要求と、その移動先で新たに開始されたイベントを記録します。
        /// バニラWarpや既に実行中のイベントには適用しません。
        /// </summary>
        internal static void TrackArrivalEvent(LocationRequest request)
        {
            OverlayState state = States.Value;
            Event? previousEvent = Game1.eventUp ? Game1.CurrentEvent : null;
            state.ArrivalRequest = request;
            state.ArrivalEvent = null;

            request.OnWarp += () =>
            {
                if (!ReferenceEquals(state.ArrivalRequest, request))
                    return;

                state.ArrivalRequest = null;

                // resetForPlayerEntry内のcheckForEventsはOnWarpより先に実行される。
                if (Game1.eventUp && Game1.CurrentEvent is Event arrivalEvent
                    && !ReferenceEquals(previousEvent, arrivalEvent))
                {
                    state.ArrivalEvent = arrivalEvent;
                }
            };
        }

        /// <summary>
        /// Warpが開始されなかった場合に、対象の移動先イベント記録を解除します。
        /// </summary>
        internal static void CancelArrivalTracking(LocationRequest request)
        {
            OverlayState state = States.Value;
            if (!ReferenceEquals(state.ArrivalRequest, request))
                return;

            state.ArrivalRequest = null;
            state.ArrivalEvent = null;
        }

        /// <summary>
        /// 移動先イベントの初回更新直前に、Warp用のバニラ暗転だけを解除します。
        /// OnWarpではまだScreenFade.UpdateFadeの途中である場合があるため、
        /// Warp要求が完了してから解除し、イベント独自のFadeは変更しません。
        /// </summary>
        internal static void BeforeArrivalEventUpdate(Event currentEvent)
        {
            OverlayState state = States.Value;
            if (!ReferenceEquals(state.ArrivalEvent, currentEvent))
                return;

            if (Game1.locationRequest != null)
                return;

            // 同じイベントへの処理は一度限りとし、後続のFadeコマンドに干渉しない。
            state.ArrivalEvent = null;

            if (!Game1.eventUp || !ReferenceEquals(Game1.CurrentEvent, currentEvent)
                || currentEvent.CurrentCommand != 0
                || Game1.eventOver || Game1.newDay || Game1.killScreen
                || Game1.globalFade || Game1.nonWarpFade || !Game1.fadeToBlack)
            {
                return;
            }

            Game1.fadeToBlackAlpha = 0f;
            Game1.fadeIn = false;
            Game1.fadeToBlack = false;
        }

        /// <summary>
        /// 移動先イベントへ制御を引き継ぐ際、TsCore独自のWarp暗転だけを直ちに終了します。
        /// 通常のペアになっている操作再開コールバックは実行しません。
        /// </summary>
        internal static void ClearWarpOverlay()
        {
            OverlayState state = States.Value;
            state.Alpha = 0f;
            state.TargetAlpha = 0f;
            state.IsActive = false;
            state.OnShown = null;
            state.OnHidden = null;
        }

        //----------------------------------------
        // 表示
        //----------------------------------------

        /// <summary>
        /// 暗転オーバーレイをフェードイン表示します。
        /// 完全に暗転した後、指定された処理を実行します。
        /// </summary>
        internal static void Show(
            Action? onShown = null,
            int fadeInDurationMs = DefaultFadeDurationMs,
            int fadeOutDurationMs = DefaultFadeDurationMs)
        {
            OverlayState state = States.Value;

            state.IsActive = true;
            state.TargetAlpha = 1f;

            state.FadeInDurationMs =
                Math.Max(
                    1,
                    fadeInDurationMs);

            state.FadeOutDurationMs =
                Math.Max(
                    1,
                    fadeOutDurationMs);

            state.OnShown =
                onShown;
        }

        //----------------------------------------
        // 非表示
        //----------------------------------------

        /// <summary>
        /// 暗転オーバーレイをフェードアウトします。
        /// 完全に透明になった後、指定された処理を実行します。
        /// </summary>
        internal static void Hide(
            Action? onHidden = null)
        {
            OverlayState state = States.Value;

            state.TargetAlpha = 0f;

            state.OnHidden =
                onHidden;
        }

        //----------------------------------------
        // 更新
        //----------------------------------------

        /// <summary>
        /// 暗転オーバーレイのAlphaを更新します。
        /// </summary>
        private static void OnUpdateTicked(
            object? sender,
            UpdateTickedEventArgs e)
        {
            OverlayState state = States.Value;

            // 異常終了時に暗転が残り続けないようにする。
            if (state.EventCoverTicks > 0)
                state.EventCoverTicks--;

            if (!state.IsActive)
                return;

            //----------------------------------------
            // 1フレームあたりの基準時間
            //----------------------------------------

            const float millisecondsPerFrame =
                1000f / 60f;

            //----------------------------------------
            // フェードイン
            //----------------------------------------

            if (state.Alpha < state.TargetAlpha)
            {
                float alphaStep =
                    millisecondsPerFrame
                    / state.FadeInDurationMs;

                state.Alpha =
                    Math.Min(
                        state.TargetAlpha,
                        state.Alpha + alphaStep);

                //----------------------------------------
                // 完全暗転
                //----------------------------------------

                if (state.Alpha >= 1f)
                {
                    state.Alpha = 1f;

                    Action? callback =
                        state.OnShown;

                    state.OnShown = null;

                    callback?.Invoke();
                }

                return;
            }

            //----------------------------------------
            // フェードアウト
            //----------------------------------------

            if (state.Alpha > state.TargetAlpha)
            {
                float alphaStep =
                    millisecondsPerFrame
                    / state.FadeOutDurationMs;

                state.Alpha =
                    Math.Max(
                        state.TargetAlpha,
                        state.Alpha - alphaStep);

                //----------------------------------------
                // 完全透明
                //----------------------------------------

                if (state.Alpha <= 0f)
                {
                    state.Alpha = 0f;
                    state.IsActive = false;

                    Action? callback =
                        state.OnHidden;

                    state.OnHidden = null;

                    callback?.Invoke();
                }
            }
        }

        //----------------------------------------
        // 描画
        //----------------------------------------

        /// <summary>
        /// 画面全体へ黒いオーバーレイを描画します。
        /// </summary>
        internal static void Draw()
        {
            OverlayState state = States.Value;

            if (!HasEventCover && (!state.IsActive
                || state.Alpha <= 0f))
            {
                return;
            }

            GraphicsDevice graphicsDevice =
                Game1.graphics.GraphicsDevice;

            Viewport viewport =
                graphicsDevice.Viewport;

            SpriteBatch spriteBatch =
                Game1.spriteBatch;

            spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp);

            spriteBatch.Draw(
                Game1.staminaRect,
                new Rectangle(
                    0,
                    0,
                    viewport.Width,
                    viewport.Height),
                Color.Black * (HasEventCover ? 1f : state.Alpha));

            spriteBatch.End();
        }
    }
}