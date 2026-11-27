using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using System.Reflection;
using System.Reflection.Emit;

namespace Ts_Core.Services.MapRelated.TsCoreSecretWoodsMusic
{
    /// <summary>
    /// BGM関連メソッドのLocationData取得箇所のみを差し替えます。
    /// 季節・時刻・天候・マップ移動によるBGMの制御はVanillaの処理を使用します。
    /// </summary>
    internal static class TsCoreSecretWoodsMusicPatch
    {
        private static IMonitor? _monitor;
        private static bool _patchFailed;
        internal static bool IsActive { get; private set; }

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// BGM取得・切り替え・朝の選曲に必要なパッチを適用します。
        /// 対象メソッドやILが変更された場合は、この機能のみ無効化します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;
            IsActive = false;
            _patchFailed = false;

            MethodInfo[] targets =
            {
                AccessTools.Method(typeof(GameLocation), nameof(GameLocation.GetLocationSpecificMusic), Type.EmptyTypes),
                AccessTools.Method(typeof(GameLocation), nameof(GameLocation.HandleMusicChange), new[] { typeof(GameLocation), typeof(GameLocation) }),
                AccessTools.Method(typeof(GameLocation), nameof(GameLocation.checkForMusic), new[] { typeof(GameTime) }),
                AccessTools.Method(typeof(Game1), nameof(Game1.playMorningSong), new[] { typeof(bool) })
            };

            try
            {
                foreach (MethodInfo target in targets)
                {
                    if (target == null)
                    {
                        Disable("A target music method was not found.");
                        return;
                    }

                    harmony.Patch(
                        original: target,
                        transpiler: new HarmonyMethod(typeof(TsCoreSecretWoodsMusicPatch), nameof(MusicDataTranspiler)));
                }

                IsActive = !_patchFailed;
            }
            catch (Exception ex)
            {
                Disable(ex.Message);
            }
        }

        private static void Disable(string reason)
        {
            _patchFailed = true;
            IsActive = false;
            _monitor?.Log($"TsCoreSecretWoodsMusic was disabled: {reason}", LogLevel.Warn);
        }

        //----------------------------------------
        // Music Data Transpiler
        //----------------------------------------

        /// <summary>
        /// 各メソッドで1箇所だけ存在するGetData呼び出しを置き換えます。
        /// 選曲メソッドでは旧Musicプロパティの取得箇所も置き換えます。
        /// 命令の数や対象が想定と異なる場合は元のILをそのまま返します。
        /// </summary>
        private static IEnumerable<CodeInstruction> MusicDataTranspiler(
            IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            List<CodeInstruction> codes = new(instructions);
            MethodInfo getData = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.GetData), Type.EmptyTypes);
            MethodInfo getMapProperty = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.GetMapPropertySplitBySpaces), new[] { typeof(string) });
            MethodInfo getMusicData = AccessTools.Method(typeof(TsCoreSecretWoodsMusicService), nameof(TsCoreSecretWoodsMusicService.GetMusicData));
            MethodInfo getMusicProperty = AccessTools.Method(typeof(TsCoreSecretWoodsMusicService), nameof(TsCoreSecretWoodsMusicService.GetMusicMapProperty));

            bool isMusicGetter = __originalMethod.DeclaringType == typeof(GameLocation)
                && __originalMethod.Name == nameof(GameLocation.GetLocationSpecificMusic);
            List<CodeInstruction> dataCalls = codes.Where(code => code.Calls(getData)).ToList();
            List<CodeInstruction> mapCalls = isMusicGetter
                ? codes.Where(code => code.Calls(getMapProperty)).ToList()
                : new();

            if (dataCalls.Count != 1 || (isMusicGetter && mapCalls.Count != 1))
            {
                Disable($"Unexpected IL in {__originalMethod.DeclaringType?.Name}.{__originalMethod.Name}.");
                return codes;
            }

            // 呼び出し時の引数・戻り値の型を維持し、ラベルや例外ブロックもそのまま残します。
            dataCalls[0].opcode = OpCodes.Call;
            dataCalls[0].operand = getMusicData;

            if (isMusicGetter)
            {
                mapCalls[0].opcode = OpCodes.Call;
                mapCalls[0].operand = getMusicProperty;
            }

            return codes;
        }
    }
}
