using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Logging;
using System.Reflection.Emit;
using Ts_Core.Services.LocationFixes;

namespace Ts_Core.Patches
{
    /// <summary>
    /// セーブ読み込み時に見つからなかった廃止済みロケーションの警告だけをTRACEに変更します。
    /// ロケーションの読み込み・移行・スキップ処理自体は変更しません。
    /// </summary>
    internal static class MissingLocationWarningPatch
    {
        private const string WarningPrefix = "Ignored unknown location '";
        private const string TracePrefix = "Ignored retired location '";
        private const string WarningSuffix = "' in save data";

        private static IModHelper helper = null!;
        private static IMonitor monitor = null!;

        //----------------------------------------
        // Harmony registration
        //----------------------------------------

        /// <summary>セーブ内ロケーションの読み込みメソッドに限定してパッチを適用します。</summary>
        internal static void Apply(Harmony harmony, IModHelper modHelper, IMonitor modMonitor)
        {
            helper = modHelper;
            monitor = modMonitor;

            try
            {
                var target = AccessTools.DeclaredMethod(typeof(SaveGame), "loadDataToLocations");
                if (target == null)
                    throw new MissingMethodException(typeof(SaveGame).FullName, "loadDataToLocations");

                harmony.Patch(target, transpiler: new HarmonyMethod(
                    typeof(MissingLocationWarningPatch), nameof(Transpiler)));
            }
            catch (Exception ex)
            {
                monitor.Log($"IgnoreMissingLocationWarnings: could not apply patch: {ex}", LogLevel.Warn);
            }
        }

        /// <summary>
        /// 対象警告の文字列・ロケーション名の取得・Warn呼び出しを照合し、
        /// 一意に特定できる場合だけログ出力を差し替えます。
        /// </summary>
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var getter = AccessTools.PropertyGetter(typeof(GameLocation), nameof(GameLocation.NameOrUniqueName));
            var warn = AccessTools.Method(typeof(IGameLogger), nameof(IGameLogger.Warn), new[] { typeof(string) });
            var filter = AccessTools.Method(typeof(MissingLocationWarningPatch), nameof(LogMissingLocation));

            if (getter != null && warn != null && filter != null)
            {
                var starts = Enumerable.Range(0, codes.Count)
                    .Where(i => codes[i].opcode == OpCodes.Ldstr && Equals(codes[i].operand, WarningPrefix))
                    .ToList();
                var warnings = Enumerable.Range(0, codes.Count)
                    .Where(i => codes[i].opcode == OpCodes.Callvirt && Equals(codes[i].operand, warn))
                    .ToList();

                // 1.6.15のILでは警告の組み立て直後にNameOrUniqueNameを取得します。
                // ローカル変数番号を固定せず、その読み込み命令を再利用します。
                if (starts.Count == 1 && warnings.Count == 1)
                {
                    int start = starts[0];
                    int end = warnings[0];
                    if (start + 7 < end
                        && codes[start + 3].IsLdloc()
                        && codes[start + 4].opcode == OpCodes.Callvirt
                        && Equals(codes[start + 4].operand, getter)
                        && codes[start + 7].opcode == OpCodes.Ldstr
                        && Equals(codes[start + 7].operand, WarningSuffix)
                        && codes[end].labels.Count == 0 && codes[end].blocks.Count == 0)
                    {
                        var locationLoad = codes[start + 3];
                        codes[end] = new CodeInstruction(OpCodes.Call, filter);
                        codes.Insert(end, new CodeInstruction(OpCodes.Callvirt, getter));
                        codes.Insert(end, new CodeInstruction(locationLoad.opcode, locationLoad.operand));
                        return codes;
                    }
                }
            }

            monitor.Log("IgnoreMissingLocationWarnings: could not identify the original warning IL; leaving vanilla behavior unchanged.", LogLevel.Warn);
            return codes;
        }

        //----------------------------------------
        // Log filter
        //----------------------------------------

        /// <summary>
        /// 明示的に登録されたロケーション名だけを完全一致で判定します。
        /// データ取得に失敗した場合はバニラの警告をそのまま出力します。
        /// </summary>
        private static void LogMissingLocation(IGameLogger logger, string message, string locationName)
        {
            try
            {
                if (message.StartsWith(WarningPrefix + locationName + WarningSuffix, StringComparison.Ordinal))
                {
                    var data = helper.GameContent.Load<Dictionary<string, bool>>(MissingLocationWarningDataService.AssetName);
                    if (data.Any(entry => entry.Value && string.Equals(entry.Key, locationName, StringComparison.Ordinal)))
                    {
                        // NPC名などの追加情報がある場合も、元のメッセージの残りを維持します。
                        monitor.Log(TracePrefix + message.Substring(WarningPrefix.Length), LogLevel.Trace);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"IgnoreMissingLocationWarnings: could not read suppression settings: {ex}", LogLevel.Trace);
            }

            logger.Warn(message);
        }
    }
}
