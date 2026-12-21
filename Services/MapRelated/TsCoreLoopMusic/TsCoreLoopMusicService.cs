using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData;
using System.Reflection;
using Ts_Core.Services.EventRelated;

namespace Ts_Core.Services.MapRelated.TsCoreLoopMusic
{
    /// <summary>
    /// TsCoreLoopMusicを指定したマップで、BGMの再生終了後に同じCueを再要求します。
    /// 音量・フェード・イベント等の優先順位はゲーム本体の音楽制御に任せます。
    /// </summary>
    internal static class TsCoreLoopMusicService
    {
        private const string PropertyName = "TsCoreLoopMusic";
        private const MusicContext LoopContext = MusicContext.SubLocation;

        private sealed class LoopState
        {
            public GameLocation Location { get; }
            public string Cue { get; }
            public ISoundBank? Bank;
            public bool Validated;
            public bool OwnsRequest;
            public int RetryChecks;

            public LoopState(GameLocation location, string cue)
            {
                Location = location;
                Cue = cue;
            }
        }

        private static readonly PerScreen<LoopState?> States = new();
        private static readonly HashSet<string> Warned = new(StringComparer.Ordinal);
        private static IMonitor monitor = null!;

        // AndroidにはISoundBank.Existsが存在しない版があるため、足音機能と同様に
        // 実行環境のAPIを確認してからCueの存在を検証します。
        private static readonly MethodInfo? CueExists = typeof(ISoundBank).GetMethod("Exists", new[] { typeof(string) });
        private static readonly FieldInfo? InnerBank = AccessTools.Field(typeof(SoundBankWrapper), "soundBank");
        private static readonly MethodInfo? InnerExists = InnerBank?.FieldType.GetMethod("Exists", new[] { typeof(string) });
        private static readonly MethodInfo? InnerGetCue = InnerBank?.FieldType.GetMethod("GetCue", new[] { typeof(string) });
        private static readonly FieldInfo? MusicWaveBankState = AccessTools.Field(typeof(Game1), "musicWaveBankState");

        //----------------------------------------
        // Initialization
        //----------------------------------------

        internal static void Initialize(IModHelper helper, IMonitor log, Harmony harmony)
        {
            monitor = log;
            try
            {
                var target = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.HandleMusicChange),
                    new[] { typeof(GameLocation), typeof(GameLocation) });
                if (target == null)
                    throw new MissingMethodException(typeof(GameLocation).FullName, nameof(GameLocation.HandleMusicChange));

                harmony.Patch(target, prefix: new HarmonyMethod(typeof(TsCoreLoopMusicService),
                    nameof(BeforeLocationMusicChange)) { priority = Priority.First });
            }
            catch (Exception ex)
            {
                // 退出時の安全なBGM引き継ぎを保証できない環境では、この機能だけ無効にします。
                monitor.Log($"[{PropertyName}] Could not initialize: {ex.Message}", LogLevel.Warn);
                return;
            }

            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.GameLoop.UpdateTicked += OnSplitScreenUpdateTicked;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                States.Value = null;
                Warned.Clear();
            };
        }

        //----------------------------------------
        // Map music lifecycle
        //----------------------------------------

        /// <summary>移動先の通常の選曲処理より先に、移動元のループ要求だけを解除します。</summary>
        private static void BeforeLocationMusicChange(GameLocation newLocation)
        {
            if (States.Value is LoopState state && !ReferenceEquals(state.Location, newLocation))
            {
                try
                {
                    Release(state);
                }
                catch (Exception ex)
                {
                    Warn(state.Location, state.Cue, ex.GetBaseException().Message);
                }
                finally
                {
                    States.Value = null;
                }
            }
        }

        private static string? GetCueName(GameLocation location)
        {
            if (location.Map == null || !location.Map.Properties.TryGetValue(PropertyName, out var value))
                return null;

            string? cue = value?.ToString()?.Trim();
            if (string.IsNullOrEmpty(cue))
                return null;

            // 書式: AudioCue [MusicIgnoredInRain]
            // 末尾のtrue/falseだけをオプションとして解釈し、従来のCue名指定も維持します。
            int separator = cue.Length - 1;
            while (separator >= 0 && !char.IsWhiteSpace(cue[separator]))
                separator--;

            if (separator >= 0 && bool.TryParse(cue.AsSpan(separator + 1), out bool ignoredInRain))
            {
                cue = cue[..separator].TrimEnd();
                // バニラのLocationData.MusicIgnoredInRainと同じ現在地の天候判定を使います。
                // 雨天時は未指定と同様に通常のBGM制御へ戻します。
                if (ignoredInRain && location.IsRainingHere())
                    return null;
            }

            return cue;
        }

        /// <summary>イベント、ミニゲーム、日終了、音楽停止付きWarp中は通常の制御に譲ります。</summary>
        private static bool IsSuspended(GameLocation location)
        {
            return EventWarpService.IsMapMusicBlocked
                || Game1.eventUp || Game1.eventOver || location.currentEvent != null
                || Game1.currentMinigame != null || Game1.farmEvent != null || Game1.showingEndOfNightStuff;
        }

        /// <summary>自分が要求したCueが残っている場合だけSubLocationから解除します。</summary>
        private static bool Release(LoopState state)
        {
            if (!state.OwnsRequest)
                return false;

            state.OwnsRequest = false;
            if (!string.Equals(Game1.getMusicTrackName(LoopContext), state.Cue, StringComparison.Ordinal))
                return false;

            Game1.stopMusicTrack(LoopContext);
            return true;
        }

        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            // 10tickごとの確認で、毎フレームのCue取得や再生要求を避けます。
            if (!e.IsMultipleOf(10) || !Context.IsWorldReady || Game1.currentLocation is not GameLocation location)
                return;

            LoopState? state = States.Value;
            try
            {
                string? cue = GetCueName(location);

                // CPリロードで設定が変わった場合や、通常の移動BGM処理を経由しない移動にも対応します。
                if (state != null && (!ReferenceEquals(state.Location, location)
                    || !string.Equals(state.Cue, cue, StringComparison.Ordinal)))
                {
                    bool released = Release(state);
                    States.Value = state = null;
                    if (released && !IsSuspended(location) && Game1.locationRequest == null)
                        GameLocation.HandleMusicChange(location, location);
                }

                if (cue == null)
                    return;

                if (IsSuspended(location))
                {
                    if (state != null)
                        Release(state);
                    return;
                }

                // 通常Warpの処理中は新たな再生を要求しません（既存の再生は維持）。
                if (Game1.locationRequest != null)
                    return;

                state ??= States.Value = new LoopState(location, cue);
                if (!Validate(state))
                    return;

                // イベント・ミニゲーム・MusicPlayer・分割画面側の優先BGMを再始動しない。
                if (HasHigherPriorityTrack())
                    return;

                if (!state.OwnsRequest || !string.Equals(Game1.getMusicTrackName(LoopContext), cue, StringComparison.Ordinal))
                {
                    // false: ミニジュークボックスなどでマップの指定曲が上書きされないようにします。
                    Game1.changeMusicTrack(cue, false, LoopContext);
                    state.OwnsRequest = string.Equals(Game1.getMusicTrackName(LoopContext), cue, StringComparison.Ordinal);
                }

                if (state.OwnsRequest)
                    RestartIfFinished(cue);
            }
            catch (Exception ex)
            {
                // 不明な音源や他ModのAudio実装でエラーになっても、通常のゲームBGMに戻します。
                if (state != null)
                {
                    try
                    {
                        Release(state);
                    }
                    catch (Exception releaseError)
                    {
                        Warn(location, state.Cue, releaseError.GetBaseException().Message);
                    }
                    state.Validated = false;
                    state.RetryChecks = 30;
                    Warn(location, state.Cue, ex.GetBaseException().Message);
                }
            }
        }

        /// <summary>
        /// 分割画面ではゲームが副画面のBGMをメイン画面に転送します。
        /// 実際に選ばれた曲が副画面のループ指定曲である場合に限り再要求します。
        /// </summary>
        private static void OnSplitScreenUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!e.IsMultipleOf(10) || !Context.IsWorldReady || !Game1.game1.IsMainInstance
                || Game1.currentLocation is not GameLocation location || IsSuspended(location)
                || Game1.locationRequest != null
                || !Game1.doesMusicContextHaveTrack(MusicContext.ImportantSplitScreenMusic)
                || Game1.doesMusicContextHaveTrack(MusicContext.Event)
                || Game1.doesMusicContextHaveTrack(MusicContext.MiniGame)
                || Game1.doesMusicContextHaveTrack(MusicContext.MusicPlayer))
                return;

            string cue = Game1.getMusicTrackName(MusicContext.ImportantSplitScreenMusic);
            if (States.GetActiveValues().Any(pair => pair.Key != Context.ScreenId
                && pair.Value is { OwnsRequest: true, Validated: true } state
                && string.Equals(state.Cue, cue, StringComparison.Ordinal)))
            {
                try
                {
                    RestartIfFinished(cue);
                }
                catch (Exception ex)
                {
                    Warn(location, cue, ex.GetBaseException().Message);
                }
            }
        }

        /// <summary>終了済みの曲をバニラの音量・フェード処理によって再生します。</summary>
        private static void RestartIfFinished(string cue)
        {
            // 同じ曲をchangeMusicTrackへ再指定しても、曲名が同じなら再生要求は更新されません。
            // 実際に音を再生するメイン画面だけでdirtyフラグを立てます。
            if (!Game1.game1.IsMainInstance || Game1.requestedMusicDirty
                || !string.Equals(Game1.requestedMusicTrack, cue, StringComparison.Ordinal)
                || Game1.options.musicVolumeLevel <= 0f)
                return;

            ICue? song = Game1.currentSong;
            if (song == null || !string.Equals(song.Name, cue, StringComparison.OrdinalIgnoreCase)
                || (!song.IsPaused && (song.IsStopped || (!song.IsPlaying && !song.IsStopping))))
                Game1.requestedMusicDirty = true;
        }

        private static bool HasHigherPriorityTrack()
        {
            return Game1.doesMusicContextHaveTrack(MusicContext.MusicPlayer)
                || Game1.doesMusicContextHaveTrack(MusicContext.Event)
                || Game1.doesMusicContextHaveTrack(MusicContext.MiniGame)
                || Game1.doesMusicContextHaveTrack(MusicContext.ImportantSplitScreenMusic);
        }

        //----------------------------------------
        // Audio Cue validation
        //----------------------------------------

        /// <summary>無効なCueは再生せず、音源が後から登録された場合は間隔を空けて再確認します。</summary>
        private static bool Validate(LoopState state)
        {
            ISoundBank? bank = Game1.soundBank;
            if (!ReferenceEquals(bank, state.Bank))
            {
                Release(state);
                state.Bank = bank;
                state.Validated = false;
                state.RetryChecks = 0;
            }

            if (bank == null || bank.IsDisposed || bank is DummySoundBank)
                return false;

            // Androidは音楽用WaveBankの作成前にchangeMusicTrackを呼ぶと保留されるため待機します。
            if (MusicWaveBankState != null && MusicWaveBankState.GetValue(null)?.ToString() != "Created")
                return false;

            if (state.Validated)
                return true;
            if (state.RetryChecks > 0)
            {
                state.RetryChecks--;
                return false;
            }

            bool exists = false;
            string? reason = null;
            try
            {
                if (!string.Equals(state.Cue, "none", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(state.Cue, "silence", StringComparison.OrdinalIgnoreCase))
                {
                    if (CueExists != null)
                        exists = CueExists.Invoke(bank, new object[] { state.Cue }) is true;
                    else if (InnerBank?.DeclaringType?.IsInstanceOfType(bank) == true
                        && InnerBank.GetValue(bank) is object inner)
                    {
                        if (InnerExists != null)
                            exists = InnerExists.Invoke(inner, new object[] { state.Cue }) is true;
                        else if (InnerGetCue != null)
                        {
                            // Wrapper.GetCueの未知のCueへの代替音を避けるため、内部バンクで直接検証します。
                            if (InnerGetCue.Invoke(inner, new object[] { state.Cue }) is IDisposable probe)
                            {
                                probe.Dispose();
                                exists = true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reason = ex.GetBaseException().Message;
            }

            state.Validated = exists;
            if (!exists)
            {
                state.RetryChecks = 30;
                Warn(state.Location, state.Cue, reason);
            }
            return exists;
        }

        private static void Warn(GameLocation location, string cue, string? reason)
        {
            if (Warned.Add(location.NameOrUniqueName + "\n" + cue))
                monitor.Log($"[{PropertyName}] Invalid or unavailable cue '{cue}' in '{location.NameOrUniqueName}'. Using normal music. {reason}", LogLevel.Warn);
        }
    }
}
