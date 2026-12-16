using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Mods;
using StardewValley.Objects;
using Ts_Core.Models.ContentPatcherRelated;

namespace Ts_Core.Services.FurnitureRelated
{
    /// <summary>通常のワールド描画に対する仮想水槽の描画位置です。</summary>
    internal enum FishAreaDrawLayer
    {
        Default,
        BehindCharacters,
        InFrontOfCharacters
    }

    /// <summary>家具一覧に登録しない描画専用の水槽です。</summary>
    internal sealed class VirtualFishAreaTank : FishTankFurniture
    {
        private readonly Rectangle area;
        private readonly Random decorationRandom = new();
        private readonly FishAreaExclusions exclusions;
        internal bool HasExclusions => exclusions.HasAreas;

        internal bool IntersectsExcluded(Vector2 anchor, float left, float top, float right, float bottom)
            => exclusions.Intersects(anchor, left, top, right, bottom);

        /// <summary>魚の描画範囲を考慮し、侵入禁止領域と重ならない位置を探します。</summary>
        internal bool IsFishAllowed(TankFish fish)
        {
            if (!HasExclusions)
                return true;
            GetFishMargins(fish, out float halfWidth, out float top, out float bottom);
            return !IntersectsExcluded(fish.GetWorldPosition(), halfWidth, top, halfWidth, bottom);
        }

        private static void GetFishMargins(TankFish fish, out float halfWidth, out float top, out float bottom)
        {
            // バニラの24x18スプライト範囲とアニメーションの余白を考慮します。
            float scale = fish.GetScale();
            halfWidth = (fish.fishType == TankFish.FishType.Eel ? 96f : 52f) * scale;
            top = 52f * scale;
            bottom = 52f * scale;
        }

        /// <summary>初期位置が禁止領域に重なる場合、配置可能な位置に移動します。</summary>
        internal bool EnsureFishAllowed(TankFish fish)
        {
            if (IsFishAllowed(fish))
                return true;
            GetFishMargins(fish, out float halfWidth, out float top, out float bottom);
            var world = fish.GetWorldPosition();
            bool bottomFish = CustomFishAreaDrawing.IsBottomFish(fish);
            float minX = area.Left + halfWidth;
            float maxX = area.Right - halfWidth;
            float minY = area.Top + top;
            float maxY = area.Bottom - bottom;
            float oldOffset = GetFloorOffset(fish);
            float maxOffset = GetMaximumFloorOffset(fish);
            if (bottomFish)
            {
                // 底生生物のバニラ座標は維持し、分散設定時のみ海底基準位置を変更します。
                minY = maxOffset > 0f ? Math.Max(minY, world.Y + oldOffset - maxOffset) : world.Y;
                maxY = maxOffset > 0f ? Math.Min(maxY, world.Y + oldOffset) : world.Y;
            }
            if (!exclusions.TryFindAnchor(decorationRandom, minX, minY, maxX, maxY,
                halfWidth, top, halfWidth, bottom, out var next))
                return false;
            fish.position.X += next.X - world.X;
            if (bottomFish)
            {
                if (maxOffset > 0f)
                    GetPlacement(fish).FloorFraction = Math.Clamp((world.Y + oldOffset - next.Y) / maxOffset, 0f, 1f);
            }
            else
                fish.position.Y -= next.Y - world.Y;
            return IsFishAllowed(fish);
        }

        /// <summary>進入した軸を反転し、可能ならもう一方の移動を維持します。</summary>
        internal bool ResolveFishMovement(TankFish fish, Vector2 previous)
        {
            if (IsFishAllowed(fish))
                return true;
            Vector2 next = fish.position;
            fish.position = new Vector2(previous.X, next.Y);
            if (IsFishAllowed(fish))
            {
                fish.velocity.X = -fish.velocity.X;
                fish.facingLeft = fish.velocity.X < 0f;
                return true;
            }
            fish.position = new Vector2(next.X, previous.Y);
            if (IsFishAllowed(fish))
            {
                fish.velocity.Y = -fish.velocity.Y;
                return true;
            }
            fish.position = previous;
            fish.velocity = -fish.velocity;
            fish.facingLeft = fish.velocity.X < 0f;
            return EnsureFishAllowed(fish);
        }

        /// <summary>泡の描画範囲が禁止領域に触れた時点で取り除きます。</summary>
        internal void RemoveExcludedBubbles()
        {
            if (!HasExclusions)
                return;
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var bubble = bubbles[i];
                var world = new Vector2(area.Left + bubble.X, area.Bottom - 4f - bubble.Y - bubble.Z * 4f);
                float radius = 32f * Math.Abs(bubble.W);
                if (IntersectsExcluded(world, radius, radius, radius, radius))
                    bubbles.RemoveAt(i);
            }
        }

        internal FishAreaDrawLayer DrawLayer { get; }
        internal bool SpreadFloorDecorations { get; }
        internal bool SpreadBottomFish { get; }
        internal FishAreaShadowMode ShadowMode { get; }
        internal Rectangle? ShadowArea { get; }
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<TankFish, FishPlacement> placements = new();

        private sealed class FishPlacement
        {
            internal float FloorFraction;
            internal float ShadowDistance;
        }

        private FishPlacement GetPlacement(TankFish fish) => placements.GetValue(fish, _ => new FishPlacement
        {
            FloorFraction = (float)decorationRandom.NextDouble(),
            ShadowDistance = 16f + (float)decorationRandom.NextDouble() * 80f
        });

        /// <summary>底生タイプの海底基準位置を個体別に分散します。</summary>
        internal float GetFloorOffset(TankFish fish)
        {
            float maximum = GetMaximumFloorOffset(fish);
            return maximum > 0f ? GetPlacement(fish).FloorFraction * maximum : 0f;
        }

        private float GetMaximumFloorOffset(TankFish fish)
        {
            if (!SpreadBottomFish || !CustomFishAreaDrawing.BottomFishReady || !CustomFishAreaDrawing.IsBottomFish(fish))
                return 0f;
            // 上端には魚の大きさと跳ねる動作に必要な余白を確保します。
            float margin = Math.Max(64f, 96f * fish.GetScale());
            return Math.Max(0f, area.Height - margin);
        }

        internal float GetShadowDistance(TankFish fish) =>
            ShadowMode == FishAreaShadowMode.RandomFollowFish ? GetPlacement(fish).ShadowDistance : 32f;

        /// <summary>既存の個体別の乱数を、影の描画範囲内の位置に変換します。</summary>
        internal float GetShadowFraction(TankFish fish) =>
            Math.Clamp((GetPlacement(fish).ShadowDistance - 16f) / 80f, 0f, 1f);

        internal VirtualFishAreaTank(Rectangle area, GameLocation location, CustomFishAreaModel model,
            FishAreaShadowMode shadowMode, Rectangle? shadowArea, FishAreaDrawLayer drawLayer)
            : base("2414", Vector2.Zero)
        {
            this.area = area;
            exclusions = new FishAreaExclusions(area, model.ExcludedAreas);
            DrawLayer = drawLayer;
            SpreadFloorDecorations = model.SpreadFloorDecorations;
            SpreadBottomFish = model.SpreadBottomFish;
            ShadowMode = shadowMode;
            ShadowArea = shadowArea;
            boundingBox.Value = area;
            Location = location;
        }

        public override Rectangle GetTankBounds() => area;
        public override int GetCapacityForCategory(FishTankCategories category) => int.MaxValue;
        public override int getTilesWide() => Math.Max(1, (int)Math.Ceiling(area.Width / 64d));

        /// <summary>バニラが選択した装飾スプライトを個数分配置します。
        /// 通常水槽の装飾スロット上限を使用せず、重なりは許容します。</summary>
        public override void AddFloorDecoration(Rectangle sourceRect)
        {
            string? itemId = sourceRect.Y switch
            {
                256 => "393",
                272 => "390",
                288 => (sourceRect.X / 16) switch
                {
                    0 or 1 or 2 => "152", 3 => "117", 4 => "166", 5 => "797",
                    6 => "832", 7 => "109", 8 => "709", 9 => "392",
                    10 => "394", 11 => "167", 12 => "789", 13 => "330", _ => null
                },
                _ => null
            };
            int count = itemId == null ? 1 : GetItemCount(itemId);
            float halfWidth = sourceRect.Width / 2f;
            float available = Math.Max(0, area.Width / 4f - sourceRect.Width);
            for (int i = 0; i < count; i++)
            {
                float x = Math.Min(area.Width / 8f, halfWidth) + (float)decorationRandom.NextDouble() * available;
                float y = 4f + (float)decorationRandom.NextDouble() * 6f;
                if (SpreadFloorDecorations && CustomFishAreaDrawing.DecorationReady)
                {
                    // 下端を原点とした4倍描画用の座標です。
                    float minY = 3f;
                    float maxY = Math.Max(minY, area.Height / 4f - sourceRect.Height + 3f);
                    y = minY + (float)decorationRandom.NextDouble() * (maxY - minY);
                }
                if (HasExclusions)
                {
                    float minX = area.Left + sourceRect.Width * 2f;
                    float maxX = area.Right - sourceRect.Width * 2f;
                    bool spread = SpreadFloorDecorations && CustomFishAreaDrawing.DecorationReady;
                    float minY = spread ? area.Top + (sourceRect.Height - 4) * 4f : area.Bottom - 44f;
                    float maxY = spread ? area.Bottom - 16f : area.Bottom - 20f;
                    var anchor = new Vector2(area.Left + x * 4f, area.Bottom - 4f - y * 4f);
                    float top = Math.Max(0f, (sourceRect.Height - 4) * 4f);
                    float side = sourceRect.Width * 2f;
                    if (IntersectsExcluded(anchor, side, top, side, 16f))
                    {
                        if (!exclusions.TryFindAnchor(decorationRandom, minX, minY, maxX, maxY,
                            side, top, side, 16f, out anchor))
                            continue;
                        x = (anchor.X - area.Left) / 4f;
                        y = (area.Bottom - 4f - anchor.Y) / 4f;
                    }
                }
                floorDecorations.Add(new KeyValuePair<Rectangle, Vector2>(sourceRect, new Vector2(x, y)));
            }
        }

        /// <summary>バニラの内部描画を使用し、家具描画フラグは必ず元に戻します。</summary>
        internal void DrawContents(SpriteBatch batch)
        {
            bool previous = Furniture.isDrawingLocationFurniture;
            try
            {
                Furniture.isDrawingLocationFurniture = true;
                draw(batch, 0, 0, 1f);
            }
            finally
            {
                Furniture.isDrawingLocationFurniture = previous;
            }
        }
    }

    /// <summary>現在のマップに対応する仮想水槽を画面ごとに生成・更新します。</summary>
    internal static class CustomFishAreaService
    {
        internal const string AssetName = "TsCore/CustomFishAreas";
        private static IModHelper helper = null!;
        private static IMonitor monitor = null!;
        private static int revision;
        private static readonly PerScreen<State> States = new(() => new State());

        private sealed class State
        {
            internal GameLocation? Location;
            internal string LocationName = string.Empty;
            internal int Revision = -1;
            internal List<TankState> Tanks = new();
            internal int ConditionDay;
            internal int ConditionTime;
        }

        /// <summary>条件の評価結果と仮想水槽を保持し、結果が変化した場合だけ再生成します。</summary>
        private sealed class TankState
        {
            internal readonly string Key;
            internal readonly CustomFishAreaModel Model;
            internal readonly bool HasConditions;
            internal List<CustomFishAreaItem> ActiveItems;
            internal VirtualFishAreaTank Tank;
            internal readonly HashSet<CustomFishAreaItem> WarnedConditions;

            internal TankState(string key, CustomFishAreaModel model, List<CustomFishAreaItem> activeItems,
                VirtualFishAreaTank tank, HashSet<CustomFishAreaItem> warnedConditions)
            {
                Key = key;
                Model = model;
                HasConditions = (model.Items ?? new()).Any(entry => IsValidItem(entry) && !string.IsNullOrWhiteSpace(entry.Condition));
                ActiveItems = activeItems;
                Tank = tank;
                WarnedConditions = warnedConditions;
            }
        }

        //----------------------------------------
        // 初期化・データ更新
        //----------------------------------------

        internal static void Initialize(IModHelper modHelper, IMonitor modMonitor, Harmony harmony)
        {
            helper = modHelper;
            monitor = modMonitor;
            CustomFishAreaDrawing.Initialize(harmony, monitor);
            if (!CustomFurnitureService.VirtualTankDrawingReady)
                monitor.Log("CustomFishAreas: furniture drawing hooks are unavailable; virtual tank drawing is disabled.", LogLevel.Warn);
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.Content.AssetsInvalidated += (_, e) =>
            {
                if (e.NamesWithoutLocale.Any(n => n.IsEquivalentTo(AssetName) || n.IsEquivalentTo("Data/AquariumFish") || n.IsEquivalentTo("Data/Furniture")))
                    revision++;
            };
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => States.ResetAllScreens();
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            helper.Events.Display.RenderingStep += OnRenderingStep;
            helper.Events.Display.RenderedStep += OnRenderedStep;
        }

        private static void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(AssetName))
                e.LoadFrom(() => new Dictionary<string, CustomFishAreaModel>(StringComparer.Ordinal), AssetLoadPriority.Exclusive);
        }

        /// <summary>イベントの一時ロケーションは内部名がTempになるため、実際のマップ名を取得します。</summary>
        private static string GetLocationName(GameLocation location)
        {
            if (location.currentEvent != null &&
                string.Equals(location.Name, "Temp", StringComparison.OrdinalIgnoreCase))
            {
                string path = location.mapPath.Value?.Replace('\\', '/') ?? string.Empty;
                const string prefix = "Maps/";
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && path.Length > prefix.Length)
                    return path.Substring(prefix.Length);
            }
            return location.NameOrUniqueName;
        }

        /// <summary>マップ移動、一時マップの切り替え、またはCPによるデータ変更時に水槽を再構築します。</summary>
        private static void Refresh(State state, GameLocation location, string locationName)
        {
            state.Tanks.Clear();
            state.Location = location;
            state.LocationName = locationName;
            state.Revision = revision;
            state.ConditionDay = Game1.Date.TotalDays;
            state.ConditionTime = Game1.timeOfDay;
            try
            {
                var definitions = helper.GameContent.Load<Dictionary<string, CustomFishAreaModel>>(AssetName);
                foreach (var pair in definitions)
                {
                    var model = pair.Value;
                    if (model == null || !string.Equals(model.LocationName, locationName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    try
                    {
                        var warnedConditions = new HashSet<CustomFishAreaItem>();
                        var activeItems = GetActiveItems(pair.Key, model, location, warnedConditions);
                        var tank = CreateTank(pair.Key, model, location, activeItems);
                        state.Tanks.Add(new TankState(pair.Key, model, activeItems, tank, warnedConditions));
                    }
                    catch (Exception ex)
                    {
                        monitor.Log($"CustomFishAreas '{pair.Key}': {ex.Message}", LogLevel.Warn);
                    }
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"CustomFishAreas: {ex.Message}", LogLevel.Warn);
            }
        }

        //----------------------------------------
        // アイテムの生成条件
        //----------------------------------------

        private static bool IsValidItem(CustomFishAreaItem? entry) =>
            entry != null && entry.Count > 0 && !string.IsNullOrWhiteSpace(entry.ItemId);

        /// <summary>魚・底生生物・装飾品の共通の生成条件を評価します。</summary>
        private static List<CustomFishAreaItem> GetActiveItems(string key, CustomFishAreaModel model,
            GameLocation location, HashSet<CustomFishAreaItem> warnedConditions)
        {
            var items = new List<CustomFishAreaItem>();
            foreach (var entry in model.Items ?? new())
            {
                if (!IsValidItem(entry))
                    continue;
                try
                {
                    // 一時マップの場合も、実際の描画対象ロケーションをHereの評価対象にします。
                    if (string.IsNullOrWhiteSpace(entry.Condition) ||
                        GameStateQuery.CheckConditions(entry.Condition, location, Game1.player))
                        items.Add(entry);
                }
                catch (Exception ex)
                {
                    if (warnedConditions.Add(entry))
                        monitor.Log($"CustomFishAreas '{key}': condition for '{entry.ItemId}' failed: {ex.Message}", LogLevel.Warn);
                }
            }
            return items;
        }

        /// <summary>条件を満たすアイテムだけで仮想水槽を構築します。</summary>
        private static VirtualFishAreaTank CreateTank(string key, CustomFishAreaModel model,
            GameLocation location, List<CustomFishAreaItem> activeItems)
        {
            var a = model.FishArea;
            if (a == null || a.Width <= 0 || a.Height <= 0)
                throw new ArgumentException("FishArea must have positive dimensions.");
            // TMXのタイル座標をゲーム内ピクセル座標へ変換します。
            var bounds = new Rectangle(
                checked(a.X * 64), checked(a.Y * 64),
                checked(a.Width * 64), checked(a.Height * 64));
            if (!Enum.TryParse<FishAreaShadowMode>(model.FishShadowMode, true, out var shadowMode) ||
                !Enum.IsDefined(typeof(FishAreaShadowMode), shadowMode))
            {
                monitor.Log($"CustomFishAreas '{key}': unknown FishShadowMode '{model.FishShadowMode}'; using Bottom.", LogLevel.Warn);
                shadowMode = FishAreaShadowMode.Bottom;
            }
            Rectangle? shadowArea = null;
            if (shadowMode == FishAreaShadowMode.RandomFollowFish && model.FishShadowArea is { } shadow)
            {
                // 不正な領域の場合も水槽の生成を中止せず、従来の影の描画に戻します。
                try
                {
                    if (shadow.Width <= 0 || shadow.Height <= 0)
                        throw new ArgumentException("FishShadowArea must have positive dimensions.");
                    int x = checked(shadow.X * 64);
                    int y = checked(shadow.Y * 64);
                    int width = checked(shadow.Width * 64);
                    int height = checked(shadow.Height * 64);
                    // Rectangle.Right/Bottomの計算でもオーバーフローしないことを確認します。
                    _ = checked(x + width);
                    _ = checked(y + height);
                    shadowArea = new Rectangle(x, y, width, height);
                }
                catch (Exception ex) when (ex is ArgumentException or OverflowException)
                {
                    monitor.Log($"CustomFishAreas '{key}': invalid FishShadowArea; using the default RandomFollowFish behavior. {ex.Message}", LogLevel.Warn);
                }
            }
            if (!Enum.TryParse<FishAreaDrawLayer>(model.DrawLayer, true, out var drawLayer) ||
                !Enum.IsDefined(typeof(FishAreaDrawLayer), drawLayer))
            {
                monitor.Log($"CustomFishAreas '{key}': unknown DrawLayer '{model.DrawLayer}'; using Default.", LogLevel.Warn);
                drawLayer = FishAreaDrawLayer.Default;
            }
            var tank = new VirtualFishAreaTank(bounds, location, model, shadowMode, shadowArea, drawLayer);
            foreach (var entry in activeItems)
            {
                var item = ItemRegistry.Create(entry.ItemId, allowNull: true);
                if (item == null || !tank.CanBeDeposited(item))
                {
                    monitor.Log($"CustomFishAreas '{key}': unsupported item '{entry.ItemId}'.", LogLevel.Warn);
                    continue;
                }
                // 魚はスタックではなく個別のItemとして保持します。
                for (int i = 0; i < entry.Count; i++)
                    tank.heldItems.Add(ItemRegistry.Create(entry.ItemId));
            }
            tank.UpdateDecorAndFish();
            return tank;
        }

        /// <summary>日付・時刻が変化した時だけ条件を再評価し、変更があった水槽だけ更新します。</summary>
        private static void RefreshConditions(State state, GameLocation location)
        {
            if (!state.Tanks.Any(t => t.HasConditions))
                return;
            int day = Game1.Date.TotalDays;
            int time = Game1.timeOfDay;
            if (state.ConditionDay == day && state.ConditionTime == time)
                return;
            state.ConditionDay = day;
            state.ConditionTime = time;
            for (int i = state.Tanks.Count - 1; i >= 0; i--)
            {
                var current = state.Tanks[i];
                if (!current.HasConditions)
                    continue;
                try
                {
                    var activeItems = GetActiveItems(current.Key, current.Model, location, current.WarnedConditions);
                    if (current.ActiveItems.SequenceEqual(activeItems))
                        continue;
                    current.Tank = CreateTank(current.Key, current.Model, location, activeItems);
                    current.ActiveItems = activeItems;
                }
                catch (Exception ex)
                {
                    monitor.Log($"CustomFishAreas '{current.Key}' condition refresh failed: {ex.Message}", LogLevel.Warn);
                    state.Tanks.RemoveAt(i);
                }
            }
        }

        //----------------------------------------
        // アニメーション・描画
        //----------------------------------------

        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady || Game1.currentLocation is not { } location)
                return;
            var state = States.Value;
            string locationName = GetLocationName(location);
            if (!ReferenceEquals(state.Location, location) || state.Revision != revision ||
                !string.Equals(state.LocationName, locationName, StringComparison.OrdinalIgnoreCase))
                Refresh(state, location, locationName);
            else
                RefreshConditions(state, location);
            for (int i = state.Tanks.Count - 1; i >= 0; i--)
            {
                try
                {
                    state.Tanks[i].Tank.RemoveExcludedBubbles();
                    state.Tanks[i].Tank.updateWhenCurrentLocation(Game1.currentGameTime);
                    state.Tanks[i].Tank.RemoveExcludedBubbles();
                }
                catch (Exception ex)
                {
                    monitor.Log($"CustomFishAreas update failed: {ex.Message}", LogLevel.Warn);
                    state.Tanks.RemoveAt(i);
                }
            }
        }

        /// <summary>World_Sorted開始時に背面指定を描画し、Defaultは従来どおり通常の深度ソートに参加させます。</summary>
        private static void OnRenderingStep(object? sender, RenderingStepEventArgs e)
        {
            if (e.Step != RenderSteps.World_Sorted || !TryGetDrawingState(out var state))
                return;

            DrawSeparateLayer(state, e.SpriteBatch, FishAreaDrawLayer.BehindCharacters);
            DrawTanks(state, e.SpriteBatch, FishAreaDrawLayer.Default);
        }

        /// <summary>キャラクターと通常Frontの描画後、TsCoreAlwaysFrontやAlwaysFrontより前に前面指定を描画します。</summary>
        [EventPriority(EventPriority.High)]
        private static void OnRenderedStep(object? sender, RenderedStepEventArgs e)
        {
            if (e.Step != RenderSteps.World_Sorted || !TryGetDrawingState(out var state))
                return;

            DrawSeparateLayer(state, e.SpriteBatch, FishAreaDrawLayer.InFrontOfCharacters);
        }

        /// <summary>通常マップ・イベントマップとも、現在のLocationに対応する描画状態だけを使用します。</summary>
        private static bool TryGetDrawingState(out State state)
        {
            state = null!;
            if (!Context.IsWorldReady || !CustomFurnitureService.VirtualTankDrawingReady)
                return false;

            state = States.Value;
            return Game1.currentLocation is { } location &&
                ReferenceEquals(state.Location, location) && state.Revision == revision &&
                string.Equals(state.LocationName, GetLocationName(location), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 通常の深度ソートから独立した描画パスにすることで、魚・底生生物・装飾品・泡・影を
        /// まとめてキャラクターの背面または前面に配置します。
        /// パス内部では従来と同じ深度ソートを使用し、終了後は必ずWorld_Sortedの描画設定に戻します。
        /// </summary>
        private static void DrawSeparateLayer(State state, SpriteBatch batch, FishAreaDrawLayer layer)
        {
            // 指定された仮想水槽がない場合はバッチに一切触れません。
            if (!state.Tanks.Any(t => t.Tank.DrawLayer == layer))
                return;

            // SDV 1.6のWorld_Sortedは前後のイベントともFrontToBack / AlphaBlend / PointClampです。
            batch.End();
            try
            {
                batch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.PointClamp);
                try
                {
                    DrawTanks(state, batch, layer);
                }
                finally
                {
                    batch.End();
                }
            }
            finally
            {
                batch.Begin(SpriteSortMode.FrontToBack, BlendState.AlphaBlend, SamplerState.PointClamp);
            }
        }

        /// <summary>指定された描画位置の仮想水槽だけを、通常の水槽の内部描画処理で描画します。</summary>
        private static void DrawTanks(State state, SpriteBatch batch, FishAreaDrawLayer layer)
        {
            for (int i = state.Tanks.Count - 1; i >= 0; i--)
            {
                var current = state.Tanks[i];
                if (current.Tank.DrawLayer != layer)
                    continue;

                try { current.Tank.DrawContents(batch); }
                catch (Exception ex)
                {
                    monitor.Log($"CustomFishAreas '{current.Key}' draw failed: {ex.Message}", LogLevel.Warn);
                    state.Tanks.RemoveAt(i);
                }
            }
        }
    }
}
