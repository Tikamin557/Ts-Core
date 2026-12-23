using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using Ts_Core.Services.WarpRelated;

namespace Ts_Core.Patches
{
    /// <summary>
    /// Warp暗転オーバーレイを
    /// ゲームの最終描画後に描画します。
    /// </summary>
    internal static class WarpBlackoutOverlayPatch
    {
        //----------------------------------------
        // Patch適用
        //----------------------------------------

        internal static void Apply(
            Harmony harmony)
        {
            harmony.Patch(
                original:
                AccessTools.Method(
                    typeof(Game1),
                    "Draw",
                    new[]
                    {
                        typeof(GameTime)
                    }),
                postfix:
                new HarmonyMethod(
                    typeof(WarpBlackoutOverlayPatch),
                    nameof(AfterDraw)));

            // 移動先イベントの初回更新前にWarp用フェードを解除する。
            harmony.Patch(
                original:
                AccessTools.Method(
                    typeof(Event),
                    nameof(Event.Update),
                    new[]
                    {
                        typeof(GameLocation),
                        typeof(GameTime)
                    }),
                prefix:
                new HarmonyMethod(
                    typeof(WarpBlackoutOverlayPatch),
                    nameof(BeforeEventUpdate))
                {
                    priority = Priority.First
                });
        }

        //----------------------------------------
        // イベント更新前
        //----------------------------------------

        private static void BeforeEventUpdate(Event __instance)
        {
            WarpBlackoutOverlayService.BeforeArrivalEventUpdate(__instance);
        }

        //----------------------------------------
        // Draw完了後
        //----------------------------------------

        private static void AfterDraw()
        {
            WarpBlackoutOverlayService.Draw();
        }
    }
}