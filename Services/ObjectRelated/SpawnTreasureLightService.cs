using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using System.Globalization;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>未開封の生成報酬箱にバニラのマップライトを表示します。種類だけを箱に保存し、各画面の光源は実体と同期します。</summary>
    internal static class SpawnTreasureLightService
    {
        private const string LightKey = "Tikamin557.TsCore/TreasureChestLight";
        private const string LightPrefix = "Tikamin557.TsCore/TreasureChestLight/";
        private static IMonitor monitor = null!;
        private static readonly HashSet<int> warnedTypes = new();
        private static bool warnedRefresh;

        //----------------------------------------
        // Initialization / Configuration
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
            helper.Events.World.ObjectListChanged += (_, e) =>
            {
                if (e.Location == Game1.currentLocation)
                    Refresh();
            };
            helper.Events.GameLoop.SaveLoaded += (_, _) => Refresh();
            helper.Events.GameLoop.DayStarted += (_, _) => Refresh();
            helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
            {
                ClearUnusedLights(null);
                if (Context.ScreenId == 0)
                {
                    warnedTypes.Clear();
                    warnedRefresh = false;
                }
            };
        }

        /// <summary>PC・AndroidのLightSourceでテクスチャが定義されている種類だけを許可します。</summary>
        private static bool IsValidType(int type) => type is 1 or 2 or >= 4 and <= 10;

        /// <summary>箱の生成時・設定更新時に種類を保存します。未指定・0・不正値はライトなしとして扱います。</summary>
        internal static void SetLight(Chest chest, int? type)
        {
            if (type is int value && IsValidType(value))
            {
                string setting = value.ToString(CultureInfo.InvariantCulture);
                if (!chest.modData.TryGetValue(LightKey, out string? previous) || setting != previous)
                    chest.modData[LightKey] = setting;
            }
            else
            {
                chest.modData.Remove(LightKey);
                if (type is int invalid && invalid != 0 && warnedTypes.Add(invalid))
                    monitor.Log($"CustomObjectSpawns: invalid TreasureChest LightUntilOpened type '{invalid}'. Use 0, 1, 2, or 4-10. The chest will spawn without a light.", LogLevel.Warn);
            }
        }

        //----------------------------------------
        // Local light lifecycle
        //----------------------------------------

        /// <summary>内容物やmodDataの変化（他プレイヤーによる開封も含む）を各画面で反映します。</summary>
        [EventPriority(EventPriority.Low)]
        private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
        {
            if (e.IsMultipleOf(10))
                Refresh();
        }

        private static string GetLightId(GameLocation location, Vector2 tile) =>
            FormattableString.Invariant($"{LightPrefix}{location.NameOrUniqueName}/{(int)tile.X}/{(int)tile.Y}");

        /// <summary>現在のロケーションにある対象だけを同期し、削除された箱や移動元の光源を取り除きます。</summary>
        private static void Refresh()
        {
            if (!Context.IsWorldReady || Game1.currentLocation is not GameLocation location ||
                Game1.currentLightSources == null)
                return;

            try
            {
                var active = new HashSet<string>(StringComparer.Ordinal);
                foreach (var pair in location.Objects.Pairs)
                {
                    if (pair.Value is not Chest chest || !SpawnChestService.IsTreasure(chest) ||
                        SpawnChestService.IsEmpty(chest) ||
                        !chest.modData.TryGetValue(LightKey, out string? setting) ||
                        !int.TryParse(setting, NumberStyles.Integer, CultureInfo.InvariantCulture, out int type) ||
                        !IsValidType(type))
                        continue;

                    string id = GetLightId(location, pair.Key);
                    Vector2 position = pair.Key * 64f + new Vector2(32f, 32f);
                    // マッププロパティLightと同じタイル中心、半径、色、コンテキストを使用します。
                    if (!Game1.currentLightSources.TryGetValue(id, out LightSource? light) ||
                        light.textureIndex.Value != type || light.position.Value != position)
                    {
                        Game1.currentLightSources[id] = new LightSource(id, type, position, 1f,
                            LightSource.LightContext.MapLight, 0L, location.NameOrUniqueName);
                    }
                    active.Add(id);
                }
                ClearUnusedLights(active);
            }
            catch (Exception ex)
            {
                // 光源の問題で報酬の受け取りや他の生成機能を停止させないようにします。
                WarnRefresh(ex);
            }
        }

        /// <summary>報酬を受け取った画面では同じ処理中に消灯します。他画面は内容物の同期後に消灯します。</summary>
        internal static void RemoveLight(GameLocation location, Vector2 tile)
        {
            try
            {
                if (Game1.currentLocation == location)
                    Game1.currentLightSources?.Remove(GetLightId(location, tile));
            }
            catch (Exception ex)
            {
                WarnRefresh(ex);
            }
        }

        /// <summary>専用IDの不要になった光源だけを削除し、ゲーム本体や他Modのライトは維持します。</summary>
        private static void ClearUnusedLights(HashSet<string>? active)
        {
            try
            {
                if (Game1.currentLightSources == null)
                    return;

                foreach (string id in Game1.currentLightSources.Keys.Where(id =>
                    id.StartsWith(LightPrefix, StringComparison.Ordinal) && (active == null || !active.Contains(id))).ToArray())
                    Game1.currentLightSources.Remove(id);
            }
            catch (Exception ex)
            {
                WarnRefresh(ex);
            }
        }

        private static void WarnRefresh(Exception ex)
        {
            if (warnedRefresh)
                return;

            warnedRefresh = true;
            monitor.Log($"CustomObjectSpawns: could not update treasure lights: {ex}", LogLevel.Warn);
        }
    }
}
