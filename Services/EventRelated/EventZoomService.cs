using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using System.Reflection.Emit;

namespace Ts_Core.Services.EventRelated
{
    /// <summary>
    /// イベント中のみ描画用のズーム倍率を変更します。
    /// プレイヤーの設定値は変更せず、バニラの画面更新処理で自動復元します。
    /// </summary>
    internal static class EventZoomService
    {
        private sealed record ZoomOverride(Event Event, float Scale);
        private static readonly PerScreen<ZoomOverride?> Override = new();
        private static IMonitor monitor = null!;
        private static bool patchReady;

        //----------------------------------------
        // 初期化
        //----------------------------------------

        public static void Initialize(IModHelper helper, IMonitor log, Harmony harmony)
        {
            monitor = log;
            Event.RegisterCommand("TsCoreEventZoom", SetZoom);
            harmony.Patch(AccessTools.Method(typeof(Game1), "_update"),
                transpiler: new HarmonyMethod(typeof(EventZoomService), nameof(ReplaceZoomReads)));
            helper.Events.GameLoop.UpdateTicked += (_, _) => ClearInactiveOverride();
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => Override.Value = null;
        }

        //----------------------------------------
        // イベントコマンド
        //----------------------------------------

        /// <summary>30～200%の倍率、またはResetを指定します。</summary>
        private static void SetZoom(Event evt, string[] args, EventContext context)
        {
            try
            {
                if (args.Length == 2 && string.Equals(args[1], "Reset", StringComparison.OrdinalIgnoreCase))
                    Override.Value = null;
                else if (args.Length != 2 || !int.TryParse(args[1], out int percent) || percent < 30 || percent > 200)
                    monitor.Log("TsCoreEventZoom: expected 30–200 or Reset.", LogLevel.Warn);
                else if (patchReady)
                    Override.Value = new ZoomOverride(evt, percent / 100f);
            }
            finally
            {
                evt.CurrentCommand++;
            }
        }

        //----------------------------------------
        // 描画倍率の一時変更・復元
        //----------------------------------------

        private static void ClearInactiveOverride()
        {
            if (Override.Value is ZoomOverride active
                && (!Game1.eventUp || (Game1.currentLocation?.currentEvent is Event current
                    && !ReferenceEquals(current, active.Event))))
                Override.Value = null;
        }

        private static float GetEventZoom(Options options)
        {
            ClearInactiveOverride();
            return Override.Value?.Scale ?? options.desiredBaseZoomLevel;
        }

        /// <summary>
        /// Game1._updateの描画倍率比較・代入だけを置き換えます。
        /// UI倍率の初期化や設定保存で使用する倍率はバニラのまま維持します。
        /// </summary>
        private static IEnumerable<CodeInstruction> ReplaceZoomReads(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var getter = AccessTools.PropertyGetter(typeof(Options), nameof(Options.desiredBaseZoomLevel));
            var field = AccessTools.Field(typeof(Options), "baseZoomLevel");
            var replacement = AccessTools.Method(typeof(EventZoomService), nameof(GetEventZoom));
            var matches = new List<int>();
            for (int i = 0; i < codes.Count; i++)
            {
                if (!codes[i].Calls(getter))
                    continue;
                // 比較側は直後のoptions取得とbaseZoomLevel読み取り、代入側は直後のstfld。
                if ((i + 2 < codes.Count && codes[i + 2].opcode == OpCodes.Ldfld && Equals(codes[i + 2].operand, field))
                    || (i + 1 < codes.Count && codes[i + 1].opcode == OpCodes.Stfld && Equals(codes[i + 1].operand, field)))
                    matches.Add(i);
            }
            patchReady = matches.Count == 2;
            if (!patchReady)
            {
                monitor.Log("TsCoreEventZoom: zoom update pattern not found; command disabled.", LogLevel.Warn);
                return codes;
            }
            foreach (int i in matches)
            {
                codes[i].opcode = OpCodes.Call;
                codes[i].operand = replacement;
            }
            return codes;
        }
    }
}
