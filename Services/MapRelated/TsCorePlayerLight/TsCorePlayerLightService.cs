using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using System.Globalization;

namespace Ts_Core.Services.MapRelated.TsCorePlayerLight
{
    /// <summary>
    /// マッププロパティに従って、現在の画面にいる各プレイヤーを追従する光源を表示します。
    /// バニラのリングと同じ光源を使い、装備・環境光・共有光源・セーブデータは変更しません。
    /// </summary>
    internal static class TsCorePlayerLightService
    {
        private const string MapPropertyName = "TsCorePlayerLight";
        private const string LightPrefix = "Tikamin557.TsCore/PlayerLight/";
        private const float MaxRadius = 32f;
        private const float MaxBrightness = 10f;
        private static IMonitor monitor = null!;

        private readonly record struct LightSettings(float Radius, float Brightness)
        {
            internal bool Enabled => Radius > 0f && Brightness > 0f;
            internal int LayerCount => (int)MathF.Ceiling(Brightness);
        }

        /// <summary>各画面で所有する光源だけを管理し、別画面の光源には触れません。</summary>
        private sealed class ScreenState
        {
            public GameLocation? Location;
            public string? Raw;
            public LightSettings Settings;
            public Dictionary<string, LightSource>? Sources;
            public readonly Dictionary<(long PlayerId, int Layer), LightSource> Owned = new();
            public readonly HashSet<long> Seen = new();
            public readonly List<(long PlayerId, int Layer)> Removed = new();
            public bool WarnedError;
        }

        private static readonly PerScreen<ScreenState> States = new(() => new ScreenState());

        //----------------------------------------
        // Initialization / Map property
        //----------------------------------------

        internal static void Initialize(IModHelper helper, IMonitor modMonitor)
        {
            monitor = modMonitor;
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Player.Warped += (_, e) =>
            {
                if (e.IsLocalPlayer)
                    Refresh();
            };
            helper.Events.GameLoop.SaveLoaded += (_, _) => Refresh();
            helper.Events.GameLoop.DayStarted += (_, _) => Refresh();
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                foreach (var pair in States.GetActiveValues())
                    Clear(pair.Value);
                States.ResetAllScreens();
            };
        }

        /// <summary>半径はバニラのLightSource.radius、明るさは0～10の光源強度として扱います。</summary>
        private static bool TryParse(string raw, out LightSettings settings)
        {
            settings = default;
            string[] parts = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2
                || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float radius)
                || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float brightness)
                || !float.IsFinite(radius) || !float.IsFinite(brightness)
                || radius < 0f || radius > MaxRadius || brightness < 0f || brightness > MaxBrightness)
                return false;

            settings = new LightSettings(radius, brightness);
            return true;
        }

        //----------------------------------------
        // Local light lifecycle
        //----------------------------------------

        [EventPriority(EventPriority.Low)]
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e) => Refresh();

        /// <summary>位置は毎tick追従し、プロパティの解析は値やロケーションが変化した時だけ行います。</summary>
        private static void Refresh()
        {
            var state = States.Value;
            try
            {
                if (!Context.IsWorldReady || Game1.currentLocation is not GameLocation location
                    || Game1.currentLightSources is not { } sources)
                {
                    Clear(state);
                    return;
                }

                string? raw = location.Map?.Properties.TryGetValue(MapPropertyName, out var value) == true
                    ? value?.ToString() ?? "" : null;

                if (!ReferenceEquals(state.Location, location) || !ReferenceEquals(state.Sources, sources))
                {
                    Clear(state);
                    state.Location = location;
                    state.Sources = sources;
                }

                if (!string.Equals(state.Raw, raw, StringComparison.Ordinal))
                {
                    state.Raw = raw;
                    state.Settings = default;
                    if (raw != null && !TryParse(raw, out state.Settings))
                        monitor.Log($"Invalid {MapPropertyName} in '{location.NameOrUniqueName}': '{raw}'. Expected radius (0-32) and brightness (0-10).", LogLevel.Warn);
                }

                if (!state.Settings.Enabled)
                {
                    RemoveLights(state);
                    return;
                }

                state.Seen.Clear();

                // ローカルプレイヤーは明示的に更新し、同じLocationの他プレイヤーも個別に照らします。
                if (Game1.player is Farmer local)
                    UpdateLight(state, location, local);
                foreach (Farmer farmer in location.farmers)
                    UpdateLight(state, location, farmer);

                state.Removed.Clear();
                foreach (var key in state.Owned.Keys)
                    if (!state.Seen.Contains(key.PlayerId) || key.Layer >= state.Settings.LayerCount)
                        state.Removed.Add(key);
                foreach (var key in state.Removed)
                {
                    RemoveOwned(state, state.Owned[key]);
                    state.Owned.Remove(key);
                }
            }
            catch (Exception ex)
            {
                Clear(state);
                if (!state.WarnedError)
                {
                    state.WarnedError = true;
                    monitor.Log($"Could not update {MapPropertyName}: {ex.Message}", LogLevel.Warn);
                }
            }
        }

        /// <summary>リングの更新と同じ位置・影オフセットで、既存光源を再利用します。</summary>
        private static void UpdateLight(ScreenState state, GameLocation location, Farmer farmer)
        {
            if (!ReferenceEquals(farmer.currentLocation, location) || farmer.hidden.Value
                || !state.Seen.Add(farmer.UniqueMultiplayerID))
                return;

            long id = farmer.UniqueMultiplayerID;
            Vector2 position = farmer.Position + new Vector2(21f, 0f);
            if (farmer.shouldShadowBeOffset)
                position += farmer.drawOffset;

            // 1を超える強度は、同じ位置・半径に複数の光源を重ねて実現します。
            // 1以下は従来と同じ1光源、端数は最後の光源の不透明度に反映します。
            for (int layer = 0; layer < state.Settings.LayerCount; layer++)
                UpdateLightLayer(state, location, id, position, layer);
        }

        /// <summary>強度ごとの光源を再利用し、既存の照明描画のまま明るさを増やします。</summary>
        private static void UpdateLightLayer(ScreenState state, GameLocation location, long id, Vector2 position, int layer)
        {
            Color color = Color.Black * Math.Min(1f, state.Settings.Brightness - layer);
            string lightId = LightPrefix + id.ToString(CultureInfo.InvariantCulture);
            if (layer > 0)
                lightId += "/" + layer.ToString(CultureInfo.InvariantCulture);

            var key = (id, layer);
            if (!state.Owned.TryGetValue(key, out LightSource? light))
            {
                light = new LightSource(lightId, LightSource.lantern, position, state.Settings.Radius, color,
                    LightSource.LightContext.None, id, location.NameOrUniqueName);
                state.Owned.Add(key, light);
            }
            else
            {
                light.position.Value = position;
                if (light.radius.Value != state.Settings.Radius)
                    light.radius.Value = state.Settings.Radius;
                if (light.color.Value != color)
                    light.color.Value = color;
            }

            // マップ再読み込みなどでゲーム側が辞書を消去した場合も、次のtickで復元します。
            var sources = state.Sources!;
            if (!sources.TryGetValue(lightId, out LightSource? existing) || !ReferenceEquals(existing, light))
                sources[lightId] = light;
        }

        private static void RemoveOwned(ScreenState state, LightSource light)
        {
            if (state.Sources != null && state.Sources.TryGetValue(light.Id, out LightSource? current)
                && ReferenceEquals(current, light))
                state.Sources.Remove(light.Id);
        }

        private static void RemoveLights(ScreenState state)
        {
            foreach (LightSource light in state.Owned.Values)
                RemoveOwned(state, light);
            state.Owned.Clear();
            state.Seen.Clear();
            state.Removed.Clear();
        }

        private static void Clear(ScreenState state)
        {
            RemoveLights(state);
            state.Sources = null;
            state.Location = null;
            state.Raw = null;
            state.Settings = default;
        }
    }
}
