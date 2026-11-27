using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace Ts_Core.Services.MapRelated.TsCoreSecretWoodsEffects
{
    /// <summary>
    /// GameLocationの入退室・更新・描画処理に、秘密の森の視覚効果を追加します。
    /// バニラのWoodsの処理やLocationの型は変更しません。
    /// </summary>
    internal static class TsCoreSecretWoodsEffectsPatch
    {
        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// TsCoreSecretWoodsEffects用のHarmonyパッチを適用します。
        /// </summary>
        internal static void Apply(Harmony harmony, IModHelper helper)
        {
            TsCoreSecretWoodsEffectsService.Initialize(helper);

            harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), "resetLocalState"),
                postfix: new HarmonyMethod(typeof(TsCoreSecretWoodsEffectsPatch), nameof(AfterResetLocalState)));

            harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.UpdateWhenCurrentLocation)),
                postfix: new HarmonyMethod(typeof(TsCoreSecretWoodsEffectsPatch), nameof(AfterUpdateWhenCurrentLocation))
                { priority = Priority.Last });

            harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.drawAboveAlwaysFrontLayer)),
                postfix: new HarmonyMethod(typeof(TsCoreSecretWoodsEffectsPatch), nameof(AfterDrawAboveAlwaysFrontLayer)));

            harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.cleanupBeforePlayerExit)),
                prefix: new HarmonyMethod(typeof(TsCoreSecretWoodsEffectsPatch), nameof(BeforeCleanupBeforePlayerExit)));
        }

        //----------------------------------------
        // GameLocation
        //----------------------------------------

        private static void AfterResetLocalState(GameLocation __instance)
        {
            TsCoreSecretWoodsEffectsService.Reset(__instance);
        }

        private static void AfterUpdateWhenCurrentLocation(GameLocation __instance, GameTime __0)
        {
            TsCoreSecretWoodsEffectsService.Update(__instance, __0);
        }

        private static void AfterDrawAboveAlwaysFrontLayer(GameLocation __instance, SpriteBatch __0)
        {
            TsCoreSecretWoodsEffectsService.Draw(__instance, __0);
        }

        private static void BeforeCleanupBeforePlayerExit(GameLocation __instance)
        {
            TsCoreSecretWoodsEffectsService.Leave(__instance);
        }
    }
}
