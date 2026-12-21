using StardewModdingAPI;
using System.Reflection;

namespace Ts_Core.Services.ShortcutPanelRelated
{
    /// <summary>SMAPIコンソールへ入力した場合と同じ実行キューに、登録済みのコマンドを渡します。</summary>
    internal static class ShortcutPanelConsoleCommandService
    {
        internal const string ShortcutId = "TsCore/ConsoleCommand";
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // PC・AndroidともICommandHelperは登録用APIのみで、外部からのコマンド実行APIはありません。
        // 参照DLLで確認したSMAPI内部のキューをReflectionで利用し、構造が変わった場合はこの機能だけ無効にします。
        private sealed record QueueAccess(PropertyInfo CoreInstance, FieldInfo Queue, MethodInfo Add);
        private static readonly Lazy<QueueAccess?> Access = new(ResolveAccess);

        private static QueueAccess? ResolveAccess()
        {
            try
            {
                Type? core = typeof(IModHelper).Assembly.GetType("StardewModdingAPI.Framework.SCore");
                PropertyInfo? instance = core?.GetProperty("Instance", StaticFlags);
                FieldInfo? queue = core?.GetField("RawCommandQueue", InstanceFlags);
                MethodInfo? add = queue?.FieldType.GetMethod("Add", InstanceFlags, null, new[] { typeof(string) }, null);
                return instance?.GetMethod != null && queue != null && add?.ReturnType == typeof(void)
                    ? new QueueAccess(instance, queue, add)
                    : null;
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsAvailable() => Access.Value != null;

        /// <summary>1スロットには1行のSMAPIコマンドだけを保存します。引用符や引数の大小文字は変更しません。</summary>
        internal static bool TryNormalize(string? value, out string command)
        {
            command = value?.Trim() ?? string.Empty;
            return command.Length > 0 && value != null
                && value.IndexOfAny(new[] { '\r', '\n', '\0' }) < 0;
        }

        /// <summary>通常のコンソール入力と同じ解析・画面指定・例外処理をSMAPIに任せます。</summary>
        internal static bool TryExecute(string? value, IMonitor monitor)
        {
            if (!TryNormalize(value, out string command))
                return false;

            try
            {
                QueueAccess? access = Access.Value;
                object? core = access?.CoreInstance.GetValue(null);
                object? queue = core == null ? null : access!.Queue.GetValue(core);
                if (queue == null)
                {
                    monitor.Log("Shortcut Panel: SMAPI's console command queue is unavailable.", LogLevel.Warn);
                    return false;
                }

                access!.Add.Invoke(queue, new object[] { command });
                return true;
            }
            catch (Exception ex)
            {
                monitor.Log($"Shortcut Panel: could not queue console command: {ex.GetBaseException().Message}", LogLevel.Warn);
                return false;
            }
        }
    }
}
