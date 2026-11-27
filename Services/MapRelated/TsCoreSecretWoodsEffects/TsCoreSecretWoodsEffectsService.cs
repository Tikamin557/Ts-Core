using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Locations;

namespace Ts_Core.Services.MapRelated.TsCoreSecretWoodsEffects
{
    /// <summary>
    /// TsCoreSecretWoodsEffectsが有効なLocationに、バニラのWoodsと同じ環境光と
    /// 浮遊する光の粒・葉っぱの演出を適用します。
    /// Woods固有のゲーム処理は実行せず、演出の状態は分割画面ごとに管理します。
    /// </summary>
    internal static class TsCoreSecretWoodsEffectsService
    {
        private const string MapPropertyName = "TsCoreSecretWoodsEffects";
        private static readonly Color WoodsAmbientLight = new(150, 120, 50);

        /// <summary>
        /// 現在のLocationと演出用の粒子・光源の状態を画面ごとに保持します。
        /// </summary>
        private sealed class EffectsState
        {
            public GameLocation? Location;
            public xTile.Map? Map;
            public Season Season;
            public bool IsRaining;
            public TimeSpan? LastUpdate;
            public readonly List<Vector2> Baubles = new();
            public readonly List<WeatherDebris> WeatherDebris = new();
            public readonly Dictionary<LightSource, (Color Original, Color Applied)> Lights = new();
        }

        private static readonly PerScreen<EffectsState> States =
            new(() => new EffectsState());

        //----------------------------------------
        // Map Property / Initialize
        //----------------------------------------

        /// <summary>
        /// バニラのWoodsを除き、trueまたはTが設定されたLocationを対象とします。
        /// </summary>
        internal static bool IsEnabled(GameLocation? location)
        {
            if (location == null
                || location is Woods
                || location.Map == null
                || !location.Map.Properties.TryGetValue(MapPropertyName, out var propertyValue))
            {
                return false;
            }

            string value = propertyValue?.ToString()?.Trim() ?? string.Empty;
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "T", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// タイトル画面へ戻った際に、各画面の演出状態を解放します。
        /// </summary>
        internal static void Initialize(IModHelper helper)
        {
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => States.ResetAllScreens();
        }

        //----------------------------------------
        // Location State
        //----------------------------------------

        /// <summary>
        /// 入室時に粒子を生成し、マップに配置された光源を含めて環境光を更新します。
        /// </summary>
        internal static void Reset(GameLocation location)
        {
            if (!ReferenceEquals(location, Game1.currentLocation))
                return;

            EffectsState state = States.Value;
            Clear(state);

            if (IsEnabled(location))
            {
                InitializeParticles(state, location);
                UpdateLighting(state, location);
            }
        }

        /// <summary>
        /// 退出時に、変更した光源の色を復元して演出状態を破棄します。
        /// </summary>
        internal static void Leave(GameLocation location)
        {
            EffectsState state = States.Value;
            if (ReferenceEquals(state.Location, location))
                Clear(state);
        }

        private static void Clear(EffectsState state)
        {
            foreach (var pair in state.Lights)
            {
                // 他の処理が色を変更していた場合は、その変更を上書きしません。
                if (pair.Key.color.Value == pair.Value.Applied)
                    pair.Key.color.Value = pair.Value.Original;
            }

            state.Lights.Clear();
            state.Baubles.Clear();
            state.WeatherDebris.Clear();
            state.Location = null;
            state.Map = null;
            state.LastUpdate = null;
        }

        /// <summary>
        /// Woods.resetLocalStateと同じ日付依存の個数・季節・天候で粒子を生成します。
        /// </summary>
        private static void InitializeParticles(EffectsState state, GameLocation location)
        {
            state.Location = location;
            state.Map = location.Map;
            state.Season = location.GetSeason();
            state.IsRaining = location.IsRainingHere();
            state.LastUpdate = null;
            state.Baubles.Clear();
            state.WeatherDebris.Clear();

            if (state.IsRaining || state.Map == null)
                return;

            int width = state.Map.DisplayWidth;
            int height = state.Map.DisplayHeight;
            if (width <= 0 || height <= 0)
                return;

            int count = 25 + Utility.CreateDaySaveRandom().Next(0, 75);
            Random random = Game1.random;
            for (int i = 0; i < count; i++)
                state.Baubles.Add(new Vector2(random.Next(0, width), random.Next(0, height)));

            if (state.Season == Season.Winter)
                return;

            Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
            if (viewport.Width <= 0 || viewport.Height <= 0)
                return;

            const int spacing = 192;
            int debrisType = state.Season == Season.Fall ? WeatherDebris.fallLeaves : WeatherDebris.greenLeaves;

            for (int i = 0; i < count; i++)
            {
                Vector2 position = new(
                    i * spacing % viewport.Width + random.Next(spacing),
                    i * spacing / viewport.Width * spacing % viewport.Height + random.Next(spacing));

                state.WeatherDebris.Add(new WeatherDebris(
                    position, debrisType,
                    random.Next(15) / 500f,
                    random.Next(-10, 0) / 50f,
                    random.Next(10) / 50f));
            }
        }

        //----------------------------------------
        // Ambient Lighting
        //----------------------------------------

        /// <summary>
        /// Woods._updateWoodsLightingと同じ補間式で環境光とMapLightを更新します。
        /// </summary>
        private static void UpdateLighting(EffectsState state, GameLocation location)
        {
            int start = Utility.ConvertTimeToMinutes(Game1.getStartingToGetDarkTime(location));
            int moderate = Utility.ConvertTimeToMinutes(Game1.getModeratelyDarkTime(location));
            int dark = Utility.ConvertTimeToMinutes(Game1.getTrulyDarkTime(location));
            float time = Utility.ConvertTimeToMinutes(Game1.timeOfDay)
                + (float)Game1.gameTimeInterval / Game1.realMilliSecondsPerGameMinute;

            float ambientLerp = Utility.Clamp((time - start) / Math.Max(1, moderate - start), 0f, 1f);
            float mapLightLerp = Utility.Clamp((time - moderate) / Math.Max(1, dark - moderate), 0f, 1f);

            Color outdoor = Game1.isRaining ? Game1.ambientLight : Game1.outdoorLight;
            Color woods = WoodsAmbientLight;
            Game1.ambientLight = new Color(
                (byte)Utility.Lerp(woods.R, Math.Max(woods.R, outdoor.R), ambientLerp),
                (byte)Utility.Lerp(woods.G, Math.Max(woods.G, outdoor.G), ambientLerp),
                (byte)Utility.Lerp(woods.B, Math.Max(woods.B, outdoor.B), ambientLerp),
                (byte)Utility.Lerp(woods.A, Math.Max(woods.A, outdoor.A), ambientLerp));

            Color mapLight = Color.Black;
            mapLight.A = (byte)Utility.Lerp(255f, 0f, mapLightLerp);

            // マップ由来の光源だけを対象とし、家具・プレイヤー等の光源は変更しません。
            foreach (LightSource light in Game1.currentLightSources.Values)
            {
                if (light.lightContext.Value != LightSource.LightContext.MapLight)
                    continue;

                Color original = light.color.Value;
                if (state.Lights.TryGetValue(light, out var previous) && original == previous.Applied)
                    original = previous.Original;

                state.Lights[light] = (original, mapLight);
                if (light.color.Value != mapLight)
                    light.color.Value = mapLight;
            }
        }

        //----------------------------------------
        // Update / Draw
        //----------------------------------------

        /// <summary>
        /// 現在のLocationだけを更新します。マップや天候の変更時も状態を作り直します。
        /// </summary>
        internal static void Update(GameLocation location, GameTime time)
        {
            if (!ReferenceEquals(location, Game1.currentLocation))
                return;

            EffectsState state = States.Value;
            if (!IsEnabled(location))
            {
                if (state.Location != null)
                    Clear(state);
                return;
            }

            if (!ReferenceEquals(state.Location, location) || !ReferenceEquals(state.Map, location.Map))
            {
                Clear(state);
                InitializeParticles(state, location);
            }
            else if (state.Season != location.GetSeason() || state.IsRaining != location.IsRainingHere())
            {
                InitializeParticles(state, location);
            }

            UpdateLighting(state, location);

            // 同じ画面で同一フレームの更新が重複した場合は、粒子の移動を一度に制限します。
            if (state.LastUpdate == time.TotalGameTime || state.Map == null)
                return;
            state.LastUpdate = time.TotalGameTime;

            for (int i = 0; i < state.Baubles.Count; i++)
            {
                Vector2 position = state.Baubles[i];
                position.X -= Math.Max(0.4f, Math.Min(1f, i * 0.01f))
                    + (float)(i * 0.01f * Math.Sin(Math.PI * 2 * time.TotalGameTime.Milliseconds / 8000.0));
                position.Y += Math.Max(0.5f, Math.Min(1.2f, i * 0.02f));

                if (position.Y > state.Map.DisplayHeight || position.X < 0f)
                {
                    position.X = Game1.random.Next(0, state.Map.DisplayWidth);
                    position.Y = -64f;
                }

                state.Baubles[i] = position;
            }

            // WeatherDebris.updateは画面の高さから64を引いた範囲を乱数に使います。
            if (state.WeatherDebris.Count > 0 && Game1.viewport.Width > 0 && Game1.viewport.Height > 64)
            {
                foreach (WeatherDebris debris in state.WeatherDebris)
                    debris.update();

                Game1.updateDebrisWeatherForMovement(state.WeatherDebris);
            }
        }

        /// <summary>
        /// Woods.drawAboveAlwaysFrontLayerと同じテクスチャ・描画順で粒子を描画します。
        /// </summary>
        internal static void Draw(GameLocation location, SpriteBatch b)
        {
            if (!ReferenceEquals(location, Game1.currentLocation) || !IsEnabled(location))
                return;

            EffectsState state = States.Value;
            if (!ReferenceEquals(state.Location, location) || !ReferenceEquals(state.Map, location.Map))
                return;

            for (int i = 0; i < state.Baubles.Count; i++)
            {
                int frame = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds + i * 25) % 600) / 150;
                b.Draw(Game1.mouseCursors,
                    Game1.GlobalToLocal(Game1.viewport, state.Baubles[i]),
                    new Rectangle(346 + frame * 5, 1971, 5, 5),
                    Color.White, i * 0.3926991f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
            }

            if (location.currentEvent == null)
            {
                foreach (WeatherDebris debris in state.WeatherDebris)
                    debris.draw(b);
            }
        }
    }
}
