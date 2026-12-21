using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData;
using Ts_Core.Actions;
using Ts_Core.Services.WarpRelated;

namespace Ts_Core.Services.EventRelated
{
    /// <summary>
    /// end TsCoreWarp系のイベント終了コマンドを処理します。
    /// バニラの終了処理とフェードが完了してから既存のWarpActionを実行します。
    /// </summary>
    internal static class EventWarpService
    {
        private sealed record PendingWarp(Event Event, GameLocation Source, string[] Action);
        private static readonly PerScreen<PendingWarp?> Pending = new();
        private static readonly PerScreen<Event?> Skipping = new();
        private static readonly PerScreen<bool> SuppressMapMusic = new();
        private static readonly PerScreen<string?> MusicDestination = new();
        private static IMonitor monitor = null!;

        /// <summary>
        /// StopMusicを指定した通常WarpのBGM停止状態です。
        /// 古いWarpの完了通知が新しいWarpのBGM制御を解除しないよう、個別に保持します。
        /// </summary>
        internal sealed class WarpMusicState
        {
            public GameLocation Source { get; }
            public long RemainingTicks;
            public bool Dispatched;

            public WarpMusicState(GameLocation source, long remainingTicks)
            {
                Source = source;
                RemainingTicks = remainingTicks;
            }
        }

        private static readonly PerScreen<WarpMusicState?> WarpMusic = new();

        //----------------------------------------
        // 初期化
        //----------------------------------------

        public static void Initialize(IModHelper helper, IMonitor log, Harmony harmony)
        {
            monitor = log;
            harmony.Patch(
                AccessTools.Method(typeof(Event), nameof(Event.endBehaviors), new[] { typeof(string[]), typeof(GameLocation) }),
                prefix: new HarmonyMethod(typeof(EventWarpService), nameof(BeforeEnd)));
            harmony.Patch(
                AccessTools.Method(typeof(Event), nameof(Event.skipEvent)),
                prefix: new HarmonyMethod(typeof(EventWarpService), nameof(BeforeSkip)),
                finalizer: new HarmonyMethod(typeof(EventWarpService), nameof(AfterSkip)));
            harmony.Patch(
                AccessTools.Method(typeof(Game1), nameof(Game1.changeMusicTrack), new[] { typeof(string), typeof(bool), typeof(MusicContext) }),
                prefix: new HarmonyMethod(typeof(EventWarpService), nameof(BeforeMusicChange)));
            harmony.Patch(
                AccessTools.Method(typeof(GameLocation), nameof(GameLocation.HandleMusicChange)),
                prefix: new HarmonyMethod(typeof(EventWarpService), nameof(BeforeLocationMusicChange)));
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                Pending.Value = null;
                Skipping.Value = null;
                SuppressMapMusic.Value = false;
                MusicDestination.Value = null;
                WarpMusic.Value = null;
                WarpBlackoutOverlayService.EndEventCover();
            };
        }

        //----------------------------------------
        // イベント終了・スキップ
        //----------------------------------------

        private static bool IsWarpEnd(string[]? args)
        {
            return args is { Length: >= 2 }
                && string.Equals(args[0], "end", StringComparison.OrdinalIgnoreCase)
                && args[1] is "TsCoreWarp" or "TsCoreMagicWarp" or "TsCoreMagicWarp_Simple";
        }

        private static void BeforeSkip(Event __instance)
        {
            Skipping.Value = __instance;
        }

        private static void AfterSkip()
        {
            Skipping.Value = null;
        }

        /// <summary>
        /// 独自の終了引数を保存し、通常のendとしてバニラに処理させます。
        /// スキップ時は通常終了へ進む場合に限り末尾の独自endを取得します。
        /// </summary>
        private static void BeforeEnd(Event __instance, ref string[] args, GameLocation location)
        {
            string[]? command = args;
            if (!IsWarpEnd(command) && ReferenceEquals(Skipping.Value, __instance)
                && (args == null || args.Length <= 1))
            {
                if (AccessTools.Field(typeof(Event), "eventCommands")?.GetValue(__instance) is string[] commands
                    && commands.Length > 0)
                {
                    command = ArgUtility.SplitBySpace(commands[^1]);
                }
            }

            if (!IsWarpEnd(command))
                return;

            if (command!.Length < 3)
                monitor.Log($"Event warp: '{command[1]}' requires a destination.", LogLevel.Warn);
            else
            {
                Pending.Value = new PendingWarp(__instance, location, command.Skip(1).ToArray());
                WarpBlackoutOverlayService.BeginEventCover();
                // イベント用BGMの終了後に元のマップ用BGMが復帰しないようにする。
                Game1.stopMusicTrack(MusicContext.Default);
                Game1.stopMusicTrack(MusicContext.SubLocation);
                MusicDestination.Value = null;
                SuppressMapMusic.Value = true;
            }

            args = new[] { "end" };
        }

        //----------------------------------------
        // BGMの引き継ぎ
        //----------------------------------------

        private static bool IsMusicSuppressed => SuppressMapMusic.Value
            && WarpBlackoutOverlayService.HasEventCover;

        /// <summary>マップのBGM再生を許可できないWarp状態を他の機能から確認します。</summary>
        internal static bool IsMapMusicBlocked => IsMusicSuppressed || WarpMusic.Value != null;

        private static bool BeforeMusicChange(string newTrackName, MusicContext music_context)
        {
            if (IsMusicSuppressed && IsMusicDestination(Game1.currentLocation))
                ReleaseMapMusic();

            if (WarpMusic.Value is WarpMusicState state
                && state.Dispatched
                && Game1.currentLocation is GameLocation current
                && !ReferenceEquals(current, state.Source))
            {
                ReleaseWarpMusic(state);
            }

            return (!IsMusicSuppressed && WarpMusic.Value == null)
                || music_context is not (MusicContext.Default or MusicContext.SubLocation)
                || string.Equals(newTrackName, "none", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMusicDestination(GameLocation? location)
        {
            return MusicDestination.Value is string destination
                && location != null
                && string.Equals(location.NameOrUniqueName, destination, StringComparison.OrdinalIgnoreCase);
        }

        private static bool BeforeLocationMusicChange(GameLocation newLocation)
        {
            if (IsMusicSuppressed && IsMusicDestination(newLocation))
                ReleaseMapMusic();

            // 実際の移動先で解除するため、バニラによる移動先の変更にも対応します。
            if (WarpMusic.Value is WarpMusicState state
                && state.Dispatched
                && !ReferenceEquals(newLocation, state.Source))
            {
                ReleaseWarpMusic(state);
            }

            return !IsMusicSuppressed && WarpMusic.Value == null;
        }

        /// <summary>
        /// 最終Warpの移動先を登録し、移動先のBGM処理まで制限を維持します。
        /// </summary>
        internal static void PrepareDestinationMusic(LocationRequest request)
        {
            if (!IsMusicSuppressed)
                return;

            MusicDestination.Value = request.Name;
            request.OnWarp += () => ReleaseMapMusic(restoreCurrentLocation: true);
        }

        /// <summary>
        /// 最終Warpの移動先でBGM制限を解除し、移動先の通常のBGM処理に引き継ぎます。
        /// </summary>
        internal static void ReleaseMapMusic(bool restoreCurrentLocation = false)
        {
            if (!SuppressMapMusic.Value)
                return;

            SuppressMapMusic.Value = false;
            MusicDestination.Value = null;
            if (restoreCurrentLocation && Context.IsWorldReady && Game1.currentLocation is GameLocation location)
                GameLocation.HandleMusicChange(location, location);
        }

        //----------------------------------------
        // 通常WarpのBGM停止オプション
        //----------------------------------------

        /// <summary>
        /// マップBGMを停止し、移動元のBGMが再開されないようにします。
        /// 効果音やイベントなど、別のMusicContextは制御しません。
        /// </summary>
        internal static WarpMusicState BeginWarpMusic(int blackoutDurationMs)
        {
            // 演出時間や通信待ちを考慮し、指定暗転時間に30秒の余裕を加えます。
            var state = new WarpMusicState(
                Game1.currentLocation,
                1800L + Math.Max(0, blackoutDurationMs) * 60L / 1000L);

            WarpMusic.Value = state;
            Game1.stopMusicTrack(MusicContext.Default);
            Game1.stopMusicTrack(MusicContext.SubLocation);
            return state;
        }

        /// <summary>
        /// Warp要求を登録し、移動完了時にBGM制限を解除します。
        /// 同じマップへのWarpなど、通常のBGM切替が行われない場合も引き継ぎます。
        /// </summary>
        internal static void PrepareWarpMusic(WarpMusicState state, LocationRequest request)
        {
            if (!ReferenceEquals(WarpMusic.Value, state))
                return;

            state.Dispatched = true;
            request.OnWarp += () => ReleaseWarpMusic(state, restoreCurrentLocation: true);
        }

        /// <summary>
        /// 対象WarpのBGM制限だけを解除し、必要に応じて現在地のBGMを再判定します。
        /// </summary>
        internal static void ReleaseWarpMusic(WarpMusicState state, bool restoreCurrentLocation = false)
        {
            if (!ReferenceEquals(WarpMusic.Value, state))
                return;

            WarpMusic.Value = null;
            if (restoreCurrentLocation && Context.IsWorldReady && Game1.currentLocation is GameLocation location)
                GameLocation.HandleMusicChange(location, location);
        }

        //----------------------------------------
        // Warp実行
        //----------------------------------------

        /// <summary>
        /// 終了時の座標・向きの復元やフェードと競合しないよう、
        /// 通常操作へ戻った後に一度だけWarpActionを実行します。
        /// </summary>
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (SuppressMapMusic.Value && !WarpBlackoutOverlayService.HasEventCover)
                ReleaseMapMusic(restoreCurrentLocation: true);

            if (WarpMusic.Value is WarpMusicState state)
            {
                if (!Context.IsWorldReady)
                    WarpMusic.Value = null;
                else if (--state.RemainingTicks <= 0
                    || (state.Dispatched && Game1.currentLocation is GameLocation currentLocation
                        && !ReferenceEquals(currentLocation, state.Source)))
                    ReleaseWarpMusic(state, restoreCurrentLocation: true);
            }

            var pending = Pending.Value;
            if (pending == null || !Context.IsWorldReady)
                return;

            if (!WarpBlackoutOverlayService.HasEventCover)
            {
                Pending.Value = null;
                monitor.Log("Event warp timed out before event cleanup completed.", LogLevel.Warn);
                return;
            }

            // 別のイベントが開始された場合は古いWarp要求を持ち越さない。
            if (Game1.currentLocation?.currentEvent is Event current
                && !ReferenceEquals(current, pending.Event))
            {
                Pending.Value = null;
                WarpBlackoutOverlayService.EndEventCover();
                ReleaseMapMusic(restoreCurrentLocation: true);
                return;
            }

            if (Game1.eventUp || Game1.eventOver || Game1.currentLocation?.currentEvent != null
                || Game1.locationRequest != null || Game1.fadeToBlackAlpha > 0f
                || !Game1.player.CanMove)
                return;

            Pending.Value = null;
            try
            {
                WarpBlackoutOverlayService.IsEventWarpDispatch = true;
                if (!ActionRegistry.ExecuteWarp(pending.Source, pending.Action))
                {
                    WarpBlackoutOverlayService.EndEventCover();
                    ReleaseMapMusic(restoreCurrentLocation: true);
                    monitor.Log($"Event warp failed: {string.Join(" ", pending.Action)}", LogLevel.Warn);
                }
            }
            catch (Exception ex)
            {
                WarpBlackoutOverlayService.EndEventCover();
                ReleaseMapMusic(restoreCurrentLocation: true);
                monitor.Log($"Event warp failed: {ex}", LogLevel.Error);
            }
            finally
            {
                WarpBlackoutOverlayService.IsEventWarpDispatch = false;
            }
        }
    }
}
