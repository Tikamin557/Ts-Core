using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Locations;
using Ts_Core.Services.EventRelated;
using Ts_Core.Services.MapRelated.TsCoreSecretWoodsMusic;

namespace Ts_Core.Services.MapRelated.TsCoreDynamicMusic
{
    /// <summary>
    /// TsCoreDynamicMusicが有効なマップで、ゲーム内時刻の変化時に
    /// バニラの選曲条件を再評価し、選択曲が変化した場合のみ再生を要求します。
    /// </summary>
    internal static class TsCoreDynamicMusicService
    {
        private const string PropertyName = "TsCoreDynamicMusic";

        private sealed class MusicState
        {
            public GameLocation Location { get; }
            public string? Track;
            public MusicContext MusicContext;
            public bool Pending;

            public MusicState(GameLocation location, string? track, MusicContext musicContext)
            {
                Location = location;
                Track = track;
                MusicContext = musicContext;
            }
        }

        private static readonly PerScreen<MusicState?> States = new();
        private static readonly HashSet<string> Warned = new(StringComparer.Ordinal);
        private static IMonitor monitor = null!;

        //----------------------------------------
        // Initialization
        //----------------------------------------

        internal static void Initialize(IModHelper helper, IMonitor log)
        {
            monitor = log;
            helper.Events.Player.Warped += OnWarped;
            helper.Events.GameLoop.DayStarted += (_, _) => RememberCurrentMusic(Game1.currentLocation);
            helper.Events.GameLoop.TimeChanged += OnTimeChanged;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                States.Value = null;
                Warned.Clear();
            };
        }

        //----------------------------------------
        // Map Property and Music Selection
        //----------------------------------------

        private static bool IsEnabled(GameLocation location)
        {
            if (location.Map == null || !location.Map.Properties.TryGetValue(PropertyName, out var value))
                return false;

            string? text = value?.ToString()?.Trim();
            return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "T", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// バニラの選曲メソッドを利用し、Music・MusicDefault・天候や季節の除外設定を尊重します。
        /// 降雨時に指定曲がない場合は、バニラの移動時と同じ雨音を選択します。
        /// </summary>
        private static (string? Track, MusicContext Context, bool TownMusic) SelectMusic(GameLocation location)
        {
            LocationData? data = TsCoreSecretWoodsMusicService.GetMusicData(location);
            string? track = location.GetLocationSpecificMusic();
            if (track == null && location.IsRainingHere())
                return ("rain", MusicContext.Default, false);

            return (track, data?.MusicContext ?? MusicContext.Default, track != null && data?.MusicIsTownTheme == true);
        }

        //----------------------------------------
        // Location lifecycle
        //----------------------------------------

        private static void OnWarped(object? sender, WarpedEventArgs e)
        {
            if (e.IsLocalPlayer)
                RememberCurrentMusic(e.NewLocation);
        }

        /// <summary>
        /// マップ進入時の選曲を記録するだけで、バニラの進入時BGM制御には介入しません。
        /// 曲の再生終了と条件による選曲変更を区別するために使用します。
        /// </summary>
        private static void RememberCurrentMusic(GameLocation? location)
        {
            States.Value = null;
            if (!Context.IsWorldReady || location == null || !IsEnabled(location))
                return;

            try
            {
                var selection = SelectMusic(location);
                States.Value = new MusicState(location, selection.Track, selection.Context);
            }
            catch (Exception ex)
            {
                Warn(location, ex);
            }
        }

        //----------------------------------------
        // Time changed
        //----------------------------------------

        private static void OnTimeChanged(object? sender, TimeChangedEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.currentLocation is not GameLocation location || !IsEnabled(location))
            {
                States.Value = null;
                return;
            }

            try
            {
                // CPによるプロパティの追加などで進入時の記録がない場合は、現在の再生要求を基準にします。
                if (States.Value is not MusicState state || !ReferenceEquals(state.Location, location))
                {
                    MusicContext context = TsCoreSecretWoodsMusicService.GetMusicData(location)?.MusicContext ?? MusicContext.Default;
                    state = new MusicState(location, Game1.getMusicTrackName(context), context);
                    States.Value = state;
                }

                state.Pending = true;
                RefreshMusic(state);
            }
            catch (Exception ex)
            {
                Warn(location, ex);
            }
        }

        /// <summary>イベントやワープのために保留した再評価だけを再試行します。</summary>
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (e.IsMultipleOf(10) && States.Value is { Pending: true } state)
                RefreshMusic(state);
        }

        /// <summary>イベント、ミニゲーム、ジュークボックス、ループBGM等の専用制御を優先します。</summary>
        private static bool IsSuspended(GameLocation location)
        {
            return EventWarpService.IsMapMusicBlocked
                || Game1.locationRequest != null
                || Game1.eventUp || Game1.eventOver || location.currentEvent != null
                || Game1.currentMinigame != null || Game1.farmEvent != null || Game1.showingEndOfNightStuff
                || location.IsMiniJukeboxPlaying()
                || (location.Map.Properties.TryGetValue("TsCoreLoopMusic", out var loop)
                    && !string.IsNullOrWhiteSpace(loop?.ToString()))
                || Game1.doesMusicContextHaveTrack(MusicContext.Event)
                || Game1.doesMusicContextHaveTrack(MusicContext.MiniGame)
                || Game1.doesMusicContextHaveTrack(MusicContext.MusicPlayer)
                || Game1.doesMusicContextHaveTrack(MusicContext.ImportantSplitScreenMusic);
        }

        private static void RefreshMusic(MusicState state)
        {
            GameLocation location = state.Location;
            if (!Context.IsWorldReady || !ReferenceEquals(Game1.currentLocation, location) || !IsEnabled(location))
            {
                States.Value = null;
                return;
            }

            try
            {
                if (IsSuspended(location))
                    return;

                // 他の処理が設定したSubLocationのBGMは上書きしません。
                // 保留中に毎回GSQを評価することも避けます。
                if (Game1.doesMusicContextHaveTrack(MusicContext.SubLocation)
                    && (state.MusicContext != MusicContext.SubLocation
                        || !string.Equals(Game1.getMusicTrackName(MusicContext.SubLocation), state.Track, StringComparison.Ordinal)))
                    return;

                state.Pending = false;
                var selection = SelectMusic(location);
                if (string.Equals(state.Track, selection.Track, StringComparison.Ordinal)
                    && state.MusicContext == selection.Context)
                    return;

                // 通常のマップBGM以外のMusicContextはバニラに任せます。
                if (selection.Context is not (MusicContext.Default or MusicContext.SubLocation)
                    || state.MusicContext is not (MusicContext.Default or MusicContext.SubLocation))
                    return;

                ApplySelection(state, selection.Track, selection.Context, selection.TownMusic);
                state.Track = selection.Track;
                state.MusicContext = selection.Context;
            }
            catch (Exception ex)
            {
                state.Pending = false;
                Warn(location, ex);
            }
        }

        /// <summary>
        /// 変更された選曲だけをバニラの再生APIへ渡します。
        /// 対応する曲がなくなった場合は、以前の曲の要求だけを解除して通常のBGM処理に戻します。
        /// </summary>
        private static void ApplySelection(MusicState state, string? track, MusicContext context, bool townMusic)
        {
            if (state.Track != null && (track == null || state.MusicContext != context)
                && Game1.doesMusicContextHaveTrack(state.MusicContext)
                && string.Equals(Game1.getMusicTrackName(state.MusicContext), state.Track, StringComparison.Ordinal))
            {
                Game1.stopMusicTrack(state.MusicContext);
            }

            if (track == null)
                return;

            if (!Game1.doesMusicContextHaveTrack(context)
                || !string.Equals(Game1.getMusicTrackName(context), track, StringComparison.Ordinal))
            {
                Game1.changeMusicTrack(track, true, context);
                if (townMusic)
                {
                    Game1.IsPlayingBackgroundMusic = true;
                    Game1.IsPlayingTownMusic = true;
                }
            }
        }

        private static void Warn(GameLocation location, Exception ex)
        {
            if (Warned.Add(location.NameOrUniqueName))
                monitor.Log($"[{PropertyName}] Could not refresh music in '{location.NameOrUniqueName}': {ex.GetBaseException().Message}", LogLevel.Warn);
        }
    }
}
