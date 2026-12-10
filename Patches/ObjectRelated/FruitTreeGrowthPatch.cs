using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;
using System.Reflection;

namespace Ts_Core.Patches.ObjectRelated
{
    /// <summary>対象マップの果樹の成長判定だけで、周囲の石・雑草・木片を無視します。</summary>
    internal static class FruitTreeGrowthPatch
    {
        internal static void Apply(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(FruitTree), nameof(FruitTree.IsGrowthBlocked)),
                transpiler: new HarmonyMethod(typeof(FruitTreeGrowthPatch), nameof(Transpile)));
        }

        /// <summary>元の占有判定を呼び出すラッパーへ差し替え、他の障害物のバニラ判定を維持します。</summary>
        private static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo original = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.IsTileOccupiedBy),
                new[] { typeof(Vector2), typeof(CollisionMask), typeof(CollisionMask), typeof(bool) });
            return instructions.MethodReplacer(original, AccessTools.Method(typeof(FruitTreeGrowthPatch), nameof(IsOccupied)));
        }

        private static bool IsOccupied(GameLocation location, Vector2 tile, CollisionMask mask, CollisionMask ignore, bool useCache)
        {
            if (mask == CollisionMask.Objects && location.Map?.Properties.TryGetValue("TsCoreFruitTreeIgnoreDebris", out var flag) == true &&
                string.Equals(flag.ToString(), "T", StringComparison.OrdinalIgnoreCase) &&
                location.Objects.TryGetValue(tile, out var obj) && (obj.IsWeeds() || obj.IsBreakableStone() || obj.IsTwig()))
                return false;

            return location.IsTileOccupiedBy(tile, mask, ignore, useCache);
        }
    }
}
