using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Delegates;
using StardewValley.Triggers;
using Ts_Core.Services.DialogueRelated;
using Ts_Core.Services.Notification;
using Ts_Core.Services.WarpRelated;

namespace Ts_Core.Actions
{
    /// <summary>
    /// Ts_Coreで使用する
    /// TouchAction・TileAction・TriggerActionを登録します。
    /// </summary>
    public static class ActionRegistry
    {
        //----------------------------------------
        // Action登録
        //----------------------------------------

        /// <summary>
        /// Ts_Coreで使用するActionを登録します。
        /// </summary>
        public static void Register()
        {
            //----------------------------------------
            // Warp Action
            //----------------------------------------

            RegisterAction(
                "TsCoreWarp",
                HandleTouchAction,
                HandleTileAction);

            RegisterAction(
                "TsCoreMagicWarp",
                HandleTouchAction,
                HandleTileAction);

            RegisterAction(
                "TsCoreMagicWarp_Simple",
                HandleTouchAction,
                HandleTileAction);

            //----------------------------------------
            // Notification Action
            //----------------------------------------

            RegisterAction(
                "TsCoreNotification",
                NotificationAction.HandleTouchAction,
                NotificationAction.HandleTileAction);

            //----------------------------------------
            // Dialogue Action
            //----------------------------------------

            RegisterAction(
                "TsCoreDialogue",
                DialogueAction.HandleTouchAction,
                DialogueAction.HandleTileAction);

            //----------------------------------------
            // Trigger Action
            //----------------------------------------

            TriggerActionManager.RegisterAction(
                "TsCoreWarp",
                RunWarpTriggerAction);

            TriggerActionManager.RegisterAction(
                "TsCoreMagicWarp",
                RunWarpTriggerAction);

            TriggerActionManager.RegisterAction(
                "TsCoreMagicWarp_Simple",
                RunWarpTriggerAction);

            TriggerActionManager.RegisterAction(
                "TsCoreNotification",
                NotificationAction.Run);

            //----------------------------------------
            // Trigger登録
            //----------------------------------------

            TriggerActionManager.RegisterTrigger(
                "TsCoreTimeChanged");
        }

        //----------------------------------------
        // TouchAction / TileAction登録
        //----------------------------------------

        /// <summary>
        /// TouchAction と TileAction を登録します。
        /// </summary>
        private static void RegisterAction(
            string name,
            Action<GameLocation, string[], Farmer, Vector2> touchHandler,
            Func<GameLocation, string[], Farmer, Point, bool> tileHandler)
        {
            GameLocation.RegisterTouchAction(
                name,
                touchHandler);

            GameLocation.RegisterTileAction(
                name,
                tileHandler);
        }

        //----------------------------------------
        // 向き変換
        //----------------------------------------

        /// <summary>
        /// 向き文字列または数値をゲーム内部の方向へ変換します。
        /// Autoまたは4の場合は現在の向きを維持します。
        /// </summary>
        private static bool TryParseFacingDirection(
            string value,
            out int? direction)
        {
            //----------------------------------------
            // 数値
            //----------------------------------------

            if (int.TryParse(
                    value,
                    out int numericDirection))
            {
                if (numericDirection >= 0
                    && numericDirection <= 3)
                {
                    direction =
                        numericDirection;

                    return true;
                }

                // 4 = Auto
                if (numericDirection == 4)
                {
                    direction = null;

                    return true;
                }

                direction = null;

                return false;
            }

            //----------------------------------------
            // 文字列
            //----------------------------------------

            switch (value.ToLowerInvariant())
            {
                case "up":

                    direction = 0;

                    return true;

                case "right":

                    direction = 1;

                    return true;

                case "down":

                    direction = 2;

                    return true;

                case "left":

                    direction = 3;

                    return true;

                case "auto":

                    direction = null;

                    return true;

                default:

                    direction = null;

                    return false;
            }
        }

        //----------------------------------------
        // Warp実行
        //----------------------------------------

        /// <summary>
        /// Ts_CoreのWarpActionを実行します。
        /// </summary>
        internal static bool ExecuteWarp(
            GameLocation sourceLocation,
            string[] action)
        {
            if (action.Length < 1)
                return false;

            //----------------------------------------
            // Warp演出
            //----------------------------------------

            WarpEffectMode effectMode;

            switch (action[0])
            {
                case "TsCoreWarp":

                    effectMode =
                        WarpEffectMode.None;

                    break;

                case "TsCoreMagicWarp":

                    effectMode =
                        WarpEffectMode.Magic;

                    break;

                case "TsCoreMagicWarp_Simple":

                    effectMode =
                        WarpEffectMode.MagicSimple;

                    break;

                default:

                    return false;
            }

            // 効果音名などの既存引数と衝突しないよう、
            // StopMusicは各形式の従来の最終引数の後ろにのみ追加できます。
            bool hasStopMusicSuffix = string.Equals(
                action[^1],
                "StopMusic",
                StringComparison.OrdinalIgnoreCase);

            //----------------------------------------
            // Warp形式
            //----------------------------------------

            //----------------------------------------
            // 座標Warp
            //----------------------------------------
            // <Action> <Location> <X> <Y>
            // <Action> <Location> <X> <Y> <Facing>
            // <Action> <Location> <X> <Y> <Facing> <AudioCue>
            // <Action> <Location> <X> <Y> <Facing> <AudioCue> <RepeatCount>
            // <Action> <Location> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs>
            // <Action> <Location> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs>
            // <Action> <Location> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs> <AudioStartDelayMs> [StopMusic]
            //----------------------------------------

            if (action.Length >= 4
                && (!WarpProviderService.ContainsProvider(action[1])
                    || WarpProviderService.HasLocationNameConflict(action[1]))
                && int.TryParse(action[2], out int x)
                && int.TryParse(action[3], out int y))
            {
                bool stopMusic = action.Length == 11 && hasStopMusicSuffix;

                if (action.Length > 10 && !stopMusic)
                    return false;

                int? facingDirection = null;
                string? audioCue = null;

                int audioRepeatCount = 1;
                int audioIntervalMs = 100;
                int? blackoutDurationMs = null;
                int audioStartDelayMs = 0;

                //----------------------------------------
                // Facing
                //----------------------------------------

                if (action.Length >= 5)
                {
                    if (!TryParseFacingDirection(
                            action[4],
                            out facingDirection))
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Cue
                //----------------------------------------

                if (action.Length >= 6)
                {
                    audioCue =
                        action[5];
                }

                //----------------------------------------
                // Audio Repeat Count
                //----------------------------------------

                if (action.Length >= 7)
                {
                    if (!int.TryParse(
                            action[6],
                            out audioRepeatCount)
                        || audioRepeatCount < 1)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Interval
                //----------------------------------------

                if (action.Length >= 8)
                {
                    if (!int.TryParse(
                            action[7],
                            out audioIntervalMs)
                        || audioIntervalMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Blackout Duration
                //----------------------------------------

                if (action.Length >= 9)
                {
                    if (!int.TryParse(
                            action[8],
                            out int parsedBlackoutDuration)
                        || parsedBlackoutDuration < 0)
                    {
                        return false;
                    }

                    blackoutDurationMs =
                        parsedBlackoutDuration;
                }

                //----------------------------------------
                // Audio Start Delay
                //----------------------------------------

                if (action.Length >= 10)
                {
                    if (!int.TryParse(
                            action[9],
                            out audioStartDelayMs)
                        || audioStartDelayMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Warp実行
                //----------------------------------------

                WarpService.Warp(
                    action[1],
                    new Point(
                        x,
                        y),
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
            // Tile Property Warp
            //----------------------------------------
            // <Action> <Location> <UniqueKey>
            // <Action> <Location> <UniqueKey> <Facing>
            // <Action> <Location> <UniqueKey> <Facing> <AudioCue>
            // <Action> <Location> <UniqueKey> <Facing> <AudioCue> <RepeatCount>
            // <Action> <Location> <UniqueKey> <Facing> <AudioCue> <RepeatCount> <IntervalMs>
            // <Action> <Location> <UniqueKey> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs>
            // <Action> <Location> <UniqueKey> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs> <AudioStartDelayMs> [StopMusic]
            //----------------------------------------

            if (action.Length >= 3
                && (action.Length <= 9
                    || action.Length == 10 && hasStopMusicSuffix)
                && TilePropertyWarpService.TryResolve(
                    action[1],
                    action[2],
                    out Point tilePropertyPoint))
            {
                bool stopMusic = action.Length == 10 && hasStopMusicSuffix;

                int? facingDirection = null;
                string? audioCue = null;

                int audioRepeatCount = 1;
                int audioIntervalMs = 100;
                int? blackoutDurationMs = null;
                int audioStartDelayMs = 0;

                //----------------------------------------
                // Facing
                //----------------------------------------

                if (action.Length >= 4)
                {
                    if (!TryParseFacingDirection(
                            action[3],
                            out facingDirection))
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Cue
                //----------------------------------------

                if (action.Length >= 5)
                {
                    audioCue =
                        action[4];
                }

                //----------------------------------------
                // Audio Repeat Count
                //----------------------------------------

                if (action.Length >= 6)
                {
                    if (!int.TryParse(
                            action[5],
                            out audioRepeatCount)
                        || audioRepeatCount < 1)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Interval
                //----------------------------------------

                if (action.Length >= 7)
                {
                    if (!int.TryParse(
                            action[6],
                            out audioIntervalMs)
                        || audioIntervalMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Blackout Duration
                //----------------------------------------

                if (action.Length >= 8)
                {
                    if (!int.TryParse(
                            action[7],
                            out int parsedBlackoutDuration)
                        || parsedBlackoutDuration < 0)
                    {
                        return false;
                    }

                    blackoutDurationMs =
                        parsedBlackoutDuration;
                }

                //----------------------------------------
                // Audio Start Delay
                //----------------------------------------

                if (action.Length >= 9)
                {
                    if (!int.TryParse(
                            action[8],
                            out audioStartDelayMs)
                        || audioStartDelayMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Warp実行
                //----------------------------------------

                WarpService.Warp(
                    action[1],
                    tilePropertyPoint,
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
            // Provider + 座標Warp
            //----------------------------------------
            // <Action> <Provider> <X> <Y>
            // <Action> <Provider> <X> <Y> <Facing>
            // <Action> <Provider> <X> <Y> <Facing> <AudioCue>
            // <Action> <Provider> <X> <Y> <Facing> <AudioCue> <RepeatCount>
            // <Action> <Provider> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs>
            // <Action> <Provider> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs>
            // <Action> <Provider> <X> <Y> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs> <AudioStartDelayMs> [StopMusic]
            //----------------------------------------

            if (action.Length >= 4
                && WarpProviderService.ContainsProvider(action[1])
                && !WarpProviderService.HasLocationNameConflict(action[1])
                && int.TryParse(action[2], out int providerX)
                && int.TryParse(action[3], out int providerY))
            {
                bool stopMusic = action.Length == 11 && hasStopMusicSuffix;

                if (action.Length > 10 && !stopMusic)
                    return false;

                int? facingDirection = null;
                string? audioCue = null;

                int audioRepeatCount = 1;
                int audioIntervalMs = 100;
                int? blackoutDurationMs = null;
                int audioStartDelayMs = 0;

                //----------------------------------------
                // Facing
                //----------------------------------------

                if (action.Length >= 5)
                {
                    if (!TryParseFacingDirection(
                            action[4],
                            out facingDirection))
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Cue
                //----------------------------------------

                if (action.Length >= 6)
                {
                    audioCue =
                        action[5];
                }

                //----------------------------------------
                // Audio Repeat Count
                //----------------------------------------

                if (action.Length >= 7)
                {
                    if (!int.TryParse(
                            action[6],
                            out audioRepeatCount)
                        || audioRepeatCount < 1)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Audio Interval
                //----------------------------------------

                if (action.Length >= 8)
                {
                    if (!int.TryParse(
                            action[7],
                            out audioIntervalMs)
                        || audioIntervalMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // Blackout Duration
                //----------------------------------------

                if (action.Length >= 9)
                {
                    if (!int.TryParse(
                            action[8],
                            out int parsedBlackoutDuration)
                        || parsedBlackoutDuration < 0)
                    {
                        return false;
                    }

                    blackoutDurationMs =
                        parsedBlackoutDuration;
                }

                //----------------------------------------
                // Audio Start Delay
                //----------------------------------------

                if (action.Length >= 10)
                {
                    if (!int.TryParse(
                            action[9],
                            out audioStartDelayMs)
                        || audioStartDelayMs < 0)
                    {
                        return false;
                    }
                }

                //----------------------------------------
                // ProviderからLocationを取得
                //----------------------------------------

                if (!WarpService.TryResolveProvider(
                        action[1],
                        sourceLocation,
                        out (string Location, Point Point) destination))
                {
                    return false;
                }

                //----------------------------------------
                // Warp実行
                //----------------------------------------

                WarpService.Warp(
                    destination.Location,
                    new Point(
                        providerX,
                        providerY),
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
            // Provider / Map Warp
            //----------------------------------------
            // <Action> <Provider>
            // <Action> <Provider> <Facing>
            // <Action> <Provider> <Facing> <AudioCue>
            // <Action> <Provider> <Facing> <AudioCue> <RepeatCount>
            // <Action> <Provider> <Facing> <AudioCue> <RepeatCount> <IntervalMs>
            // <Action> <Provider> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs>
            // <Action> <Provider> <Facing> <AudioCue> <RepeatCount> <IntervalMs> <BlackoutDurationMs> <AudioStartDelayMs> [StopMusic]
            //----------------------------------------

            bool providerStopMusic = action.Length == 9 && hasStopMusicSuffix;

            if (action.Length < 2
                || action.Length > 8 && !providerStopMusic)
            {
                return false;
            }

            int? providerFacingDirection = null;
            string? providerAudioCue = null;

            int providerAudioRepeatCount = 1;
            int providerAudioIntervalMs = 100;
            int? providerBlackoutDurationMs = null;
            int providerAudioStartDelayMs = 0;

            //----------------------------------------
            // Facing
            //----------------------------------------

            if (action.Length >= 3)
            {
                if (!TryParseFacingDirection(
                        action[2],
                        out providerFacingDirection))
                {
                    return false;
                }
            }

            //----------------------------------------
            // Audio Cue
            //----------------------------------------

            if (action.Length >= 4)
            {
                providerAudioCue =
                    action[3];
            }

            //----------------------------------------
            // Audio Repeat Count
            //----------------------------------------

            if (action.Length >= 5)
            {
                if (!int.TryParse(
                        action[4],
                        out providerAudioRepeatCount)
                    || providerAudioRepeatCount < 1)
                {
                    return false;
                }
            }

            //----------------------------------------
            // Audio Interval
            //----------------------------------------

            if (action.Length >= 6)
            {
                if (!int.TryParse(
                        action[5],
                        out providerAudioIntervalMs)
                    || providerAudioIntervalMs < 0)
                {
                    return false;
                }
            }

            //----------------------------------------
            // Blackout Duration
            //----------------------------------------

            if (action.Length >= 7)
            {
                if (!int.TryParse(
                        action[6],
                        out int parsedBlackoutDuration)
                    || parsedBlackoutDuration < 0)
                {
                    return false;
                }

                providerBlackoutDurationMs =
                    parsedBlackoutDuration;
            }

            //----------------------------------------
            // Audio Start Delay
            //----------------------------------------

            if (action.Length >= 8)
            {
                if (!int.TryParse(
                        action[7],
                        out providerAudioStartDelayMs)
                    || providerAudioStartDelayMs < 0)
                {
                    return false;
                }
            }

            //----------------------------------------
            // Provider Warp
            //----------------------------------------

            if (!WarpProviderService.HasLocationNameConflict(
                    action[1])
                && WarpProviderService.ContainsProvider(
                    action[1]))
            {
                return WarpService.Warp(
                    action[1],
                    effectMode,
                    providerFacingDirection,
                    providerAudioCue,
                    providerAudioRepeatCount,
                    providerAudioIntervalMs,
                    providerBlackoutDurationMs,
                    providerAudioStartDelayMs,
                    sourceLocation,
                    providerStopMusic);
            }

            //----------------------------------------
            // Map Warp
            //----------------------------------------

            return WarpService.WarpToMap(
                action[1],
                effectMode,
                providerFacingDirection,
                providerAudioCue,
                providerAudioRepeatCount,
                providerAudioIntervalMs,
                providerBlackoutDurationMs,
                providerAudioStartDelayMs,
                providerStopMusic);
        }

        //----------------------------------------
        // TouchAction
        //----------------------------------------

        /// <summary>
        /// TouchActionからWarpを実行します。
        /// </summary>
        private static void HandleTouchAction(
            GameLocation location,
            string[] action,
            Farmer who,
            Vector2 playerStandingPosition)
        {
            // 分割画面で別プレイヤーのTouchActionを実行しない。
            if (who != Game1.player)
                return;

            ExecuteWarp(
                location,
                action);
        }

        //----------------------------------------
        // TileAction
        //----------------------------------------

        /// <summary>
        /// TileActionからWarpを実行します。
        /// </summary>
        private static bool HandleTileAction(
            GameLocation location,
            string[] action,
            Farmer who,
            Point tile)
        {
            // 操作したプレイヤーの画面でのみWarpを実行する。
            if (who != Game1.player)
                return false;

            return ExecuteWarp(
                location,
                action);
        }

        //----------------------------------------
        // Trigger Action
        //----------------------------------------

        /// <summary>
        /// Trigger ActionからWarpを実行します。
        /// </summary>
        internal static bool RunWarpTriggerAction(
            string[] args,
            TriggerActionContext context,
            out string error)
        {
            //----------------------------------------
            // Warp実行
            //----------------------------------------

            bool success =
                ExecuteWarp(
                    Game1.currentLocation,
                    args);

            if (success)
            {
                error = null!;

                return true;
            }

            //----------------------------------------
            // 実行失敗
            //----------------------------------------

            error =
                "Failed to execute the T's Core Warp action.";

            return false;
        }
    }
}