using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.TerrainFeatures;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace Ts_Core.Services.MapRelated.TsCoreSeasonalTerrainFeatures
{
    /// <summary>
    /// 温室などの栽培機能を維持したまま、地形要素の見た目を
    /// ロケーションの実際の季節に合わせます。
    /// </summary>
    internal static class TsCoreSeasonalTerrainFeaturesPatch
    {
        private const string MapPropertyName = "TsCoreSeasonalTerrainFeatures";
        private static IMonitor? _monitor;
        private static bool _hoeDirtDrawPatched;
        private static readonly ConditionalWeakTable<HoeDirt, SoilTextureState> _soilTextures = new();

        private sealed class SoilTextureState
        {
            internal GameLocation? Location;
            internal Season Season;
        }

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// 見た目に関係するメソッドだけを対象にします。
        /// 各パッチは独立して適用し、対象変更時はVanillaの処理を維持します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;
            ApplyPatch(harmony, typeof(Bush), nameof(Bush.draw), new[] { typeof(SpriteBatch) },
                transpiler: nameof(BushDrawTranspiler));
            ApplyPatch(harmony, typeof(Tree), "ChooseTexture", Type.EmptyTypes,
                transpiler: nameof(TreeTextureTranspiler));
            ApplyPatch(harmony, typeof(FruitTree), nameof(FruitTree.GetCosmeticSeason), Type.EmptyTypes,
                postfix: nameof(AfterFruitTreeCosmeticSeason));
            ApplyPatch(harmony, typeof(HoeDirt), nameof(HoeDirt.DrawOptimized),
                new[] { typeof(SpriteBatch), typeof(SpriteBatch), typeof(SpriteBatch) },
                prefix: nameof(BeforeHoeDirtDraw), transpiler: nameof(HoeDirtDrawTranspiler));
        }

        private static void ApplyPatch(Harmony harmony, Type type, string name, Type[] args,
            string? prefix = null, string? postfix = null, string? transpiler = null)
        {
            try
            {
                MethodInfo? target = AccessTools.Method(type, name, args);
                if (target == null)
                    throw new MissingMethodException(type.FullName, name);

                HarmonyMethod? MakeMethod(string? method) => method == null ? null :
                    new HarmonyMethod(typeof(TsCoreSeasonalTerrainFeaturesPatch), method);

                harmony.Patch(target, prefix: MakeMethod(prefix), postfix: MakeMethod(postfix),
                    transpiler: MakeMethod(transpiler));
            }
            catch (Exception ex)
            {
                _monitor?.Log($"{MapPropertyName}: {type.Name}.{name} was not patched: {ex.Message}", LogLevel.Warn);
            }
        }

        /// <summary>
        /// true / T の場合のみ有効にします。マップの再読み込みや設定変更にも対応します。
        /// </summary>
        private static bool IsEnabled(GameLocation? location)
        {
            var map = location?.map;
            if (map == null || !map.Properties.TryGetValue(MapPropertyName, out var property))
                return false;

            string? value = property?.ToString()?.Trim();
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "T", StringComparison.OrdinalIgnoreCase);
        }

        //----------------------------------------
        // Bush / FruitTree
        //----------------------------------------

        /// <summary>
        /// 同期されるsourceRectは変更せず、描画時に使用する矩形だけを差し替えます。
        /// サイズ別の座標はVanillaのBush.setUpSourceRectに準拠します。
        /// </summary>
        private static Rectangle GetBushDrawRect(Rectangle original, Bush bush)
        {
            GameLocation? location = bush.Location;
            if (location == null || !IsEnabled(location))
                return original;

            Season season = location.GetSeason();
            int offset = bush.tileSheetOffset.Value;
            switch (bush.size.Value)
            {
                case 0:
                    return new Rectangle((int)season * 32 + offset * 16, 224, 16, 32);
                case 2:
                    if (season == Season.Spring || season == Season.Summer)
                        return bush.townBush.Value ? new Rectangle(48, 176, 48, 48) : new Rectangle(0, 128, 48, 48);
                    if (season == Season.Fall)
                        return new Rectangle(48, 128, 48, 48);
                    if (season == Season.Winter)
                        return new Rectangle(0, 176, 48, 48);
                    break;
                case 3:
                    // 茶の木もVanillaの成長段階・葉の状態を維持します。
                    int x = Math.Min(2, bush.getAge() / 10) * 16 + offset * 16;
                    if (season == Season.Summer || season == Season.Winter)
                        x += 64;
                    int y = season == Season.Spring || season == Season.Summer ? 256 : 288;
                    return new Rectangle(x, y, 16, 32);
            }

            // 中サイズは元から季節対応、特別なブッシュは固有の描画を維持します。
            return original;
        }

        private static IEnumerable<CodeInstruction> BushDrawTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new(instructions);
            var reads = FindFieldValueReads(codes, typeof(Bush), "sourceRect");
            if (reads.Count != 1)
                return Unmatched(codes, "Bush.draw");

            InsertDrawValueHelper(codes, reads[0], nameof(GetBushDrawRect));
            return codes;
        }

        /// <summary>
        /// 果樹の見た目だけを変更し、果実生成に使うIgnoresSeasonsHereは変更しません。
        /// </summary>
        private static void AfterFruitTreeCosmeticSeason(FruitTree __instance, ref Season __result)
        {
            GameLocation? location = __instance.Location;
            if (location != null && IsEnabled(location))
                __result = location.GetSeason();
        }

        //----------------------------------------
        // Tree
        //----------------------------------------

        /// <summary>
        /// テクスチャ選択内の温室判定だけを変更します。
        /// Data/WildTreesのテクスチャ定義や条件はVanillaに任せます。
        /// </summary>
        private static IEnumerable<CodeInstruction> TreeTextureTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new(instructions);
            MethodInfo getter = AccessTools.PropertyGetter(typeof(GameLocation), nameof(GameLocation.IsGreenhouse));
            var matches = codes.Where(code => code.Calls(getter)).ToList();
            if (matches.Count != 1)
                return Unmatched(codes, "Tree.ChooseTexture");

            matches[0].opcode = OpCodes.Call;
            matches[0].operand = AccessTools.Method(typeof(TsCoreSeasonalTerrainFeaturesPatch), nameof(IsGreenhouseForTexture));
            return codes;
        }

        private static bool IsGreenhouseForTexture(GameLocation location)
        {
            return !IsEnabled(location) && location.IsGreenhouse;
        }

        //----------------------------------------
        // HoeDirt
        //----------------------------------------

        /// <summary>
        /// 季節や対象マップが変わった際に描画用テクスチャのキャッシュを解除します。
        /// 無効化時にも再選択させ、冬用テクスチャが残るのを防ぎます。
        /// </summary>
        private static void BeforeHoeDirtDraw(HoeDirt __instance, SpriteBatch? __0, ref Texture2D? ___texture)
        {
            if (!_hoeDirtDrawPatched || __0 == null)
                return;

            GameLocation? location = __instance.Location ?? Game1.currentLocation;
            if (location == null || !IsEnabled(location))
            {
                if (_soilTextures.Remove(__instance))
                    ___texture = null;
                return;
            }

            Season season = location.GetSeason();
            var state = _soilTextures.GetValue(__instance, static _ => new SoilTextureState());
            if (!ReferenceEquals(state.Location, location) || state.Season != season)
            {
                ___texture = null;
                state.Location = location;
                state.Season = season;
            }
        }

        /// <summary>
        /// 冬用の土テクスチャ選択と、通常の土・水やり済みの土の描画色だけを変更します。
        /// Cropや肥料の描画、同期されるNetColorには触れません。
        /// </summary>
        private static IEnumerable<CodeInstruction> HoeDirtDrawTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            _hoeDirtDrawPatched = false;
            List<CodeInstruction> codes = new(instructions);
            MethodInfo getter = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.SeedsIgnoreSeasonsHere));
            var matches = codes.Where(code => code.Calls(getter)).ToList();
            var reads = FindFieldValueReads(codes, typeof(HoeDirt), "c");
            if (matches.Count != 1 || reads.Count != 2)
                return Unmatched(codes, "HoeDirt.DrawOptimized");

            matches[0].opcode = OpCodes.Call;
            matches[0].operand = AccessTools.Method(typeof(TsCoreSeasonalTerrainFeaturesPatch), nameof(IgnoresSeasonsForSoilTexture));
            foreach (int index in reads.OrderByDescending(i => i))
                InsertDrawValueHelper(codes, index, nameof(GetSoilDrawColor));

            _hoeDirtDrawPatched = true;
            return codes;
        }

        private static bool IgnoresSeasonsForSoilTexture(GameLocation location)
        {
            return !IsEnabled(location) && location.SeedsIgnoreSeasonsHere();
        }

        private static Color GetSoilDrawColor(Color original, HoeDirt dirt)
        {
            GameLocation? location = dirt.Location ?? Game1.currentLocation;
            if (location == null || !IsEnabled(location)
                || location is MineShaft || location is VolcanoDungeon)
                return original;

            // 通常の屋外の秋色を再現し、特殊な地形の着色は維持します。
            if (location is Beach)
                return original;

            return location.GetSeason() == Season.Fall ? new Color(250, 210, 240) : Color.White;
        }

        //----------------------------------------
        // IL Helpers
        //----------------------------------------

        /// <summary>
        /// 指定NetFieldの値読み込みを探し、描画用の値だけを変更する位置を取得します。
        /// </summary>
        private static List<int> FindFieldValueReads(List<CodeInstruction> codes, Type type, string fieldName)
        {
            var result = new List<int>();
            FieldInfo? field = AccessTools.Field(type, fieldName);
            if (field == null)
                return result;

            for (int i = 0; i + 1 < codes.Count; i++)
            {
                if (codes[i].opcode == OpCodes.Ldfld && Equals(codes[i].operand, field)
                    && (codes[i + 1].opcode == OpCodes.Callvirt || codes[i + 1].opcode == OpCodes.Call)
                    && codes[i + 1].operand is MethodInfo method && method.Name == "get_Value"
                    && method.GetParameters().Length == 0)
                    result.Add(i + 1);
            }
            return result;
        }

        private static void InsertDrawValueHelper(List<CodeInstruction> codes, int index, string name)
        {
            // NetFieldから取得済みの値と地形要素自身をヘルパーに渡します。
            codes.Insert(index + 1, new CodeInstruction(OpCodes.Ldarg_0));
            codes.Insert(index + 2, new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(TsCoreSeasonalTerrainFeaturesPatch), name)));
        }

        private static IEnumerable<CodeInstruction> Unmatched(List<CodeInstruction> codes, string method)
        {
            _monitor?.Log($"{MapPropertyName}: unexpected IL in {method}; vanilla rendering was retained.", LogLevel.Warn);
            return codes;
        }
    }
}
