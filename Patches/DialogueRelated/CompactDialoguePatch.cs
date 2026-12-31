using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Ts_Core.Patches.DialogueRelated
{
    /// <summary>
    /// %TsCoreCompactDialogue% を指定したNPC会話を、
    /// バニラのMessageと同じサイズ計算・文字送りなしで表示します。
    /// NPCの会話本体や終了処理は変更しません。
    /// </summary>
    internal static class CompactDialoguePatch
    {
        private const string Tag = "%TsCoreCompactDialogue%";

        // バニラの解析後のDialogueLineを識別し、ページごとに指定を保持します。
        // インデックスではなくLineを保持するため、バニラが行を削除してもずれません。
        private static readonly ConditionalWeakTable<Dialogue, HashSet<DialogueLine>> Dialogues = new();
        private sealed class BoxState
        {
            public string Text { get; }

            public Rectangle NormalLayout { get; set; }
            public bool NormalShowTyping { get; }

            public BoxState(string text, Rectangle normalLayout, bool normalShowTyping)
            {
                Text = text;
                NormalLayout = normalLayout;
                NormalShowTyping = normalShowTyping;
            }
        }

        private static readonly ConditionalWeakTable<DialogueBox, BoxState> Boxes = new();

        private static MethodInfo? setUpIcons;
        private static FieldInfo dialogueLines = null!;
        private static FieldInfo dialogueIndex = null!;
        private static IMonitor monitor = null!;
        private static bool warned;

        //----------------------------------------
        // Patch registration
        //----------------------------------------

        /// <summary>
        /// PC版の会話初期化・表示処理だけを対象とし、
        /// APIが異なる環境では通常のNPC会話を維持します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor log)
        {
            monitor = log;
            var patched = new List<(MethodBase Target, MethodInfo Patch)>();
            try
            {
                MethodInfo parse = AccessTools.DeclaredMethod(typeof(Dialogue), "parseDialogueString",
                    new[] { typeof(string), typeof(string) })
                    ?? throw new MissingMethodException("Dialogue.parseDialogueString");

                // タグの除去はAndroidでも利用可能な場合に適用し、
                // ウィンドウのサイズ調整はPC版のレイアウトに限定します。
                Patch(parse, nameof(AfterParse), false);
                if (AccessTools.Property(typeof(Game1), "DateTimeScale") != null
                    || AccessTools.Field(typeof(Game1), "DateTimeScale") != null)
                    return;

                ConstructorInfo copy = AccessTools.Constructor(typeof(Dialogue), new[] { typeof(Dialogue) })
                    ?? throw new MissingMethodException("Dialogue(Dialogue)");
                dialogueLines = AccessTools.Field(typeof(Dialogue), "dialogues")
                    ?? throw new MissingFieldException("Dialogue.dialogues");
                dialogueIndex = AccessTools.Field(typeof(Dialogue), "currentDialogueIndex")
                    ?? throw new MissingFieldException("Dialogue.currentDialogueIndex");
                MethodInfo check = AccessTools.DeclaredMethod(typeof(DialogueBox), "checkDialogue", new[] { typeof(Dialogue) })
                    ?? throw new MissingMethodException("DialogueBox.checkDialogue");
                MethodInfo resize = AccessTools.DeclaredMethod(typeof(DialogueBox), nameof(DialogueBox.gameWindowSizeChanged),
                    new[] { typeof(Rectangle), typeof(Rectangle) })
                    ?? throw new MissingMethodException("DialogueBox.gameWindowSizeChanged");
                MethodInfo currentString = AccessTools.DeclaredMethod(typeof(DialogueBox), nameof(DialogueBox.getCurrentString))
                    ?? throw new MissingMethodException("DialogueBox.getCurrentString");
                setUpIcons = AccessTools.DeclaredMethod(typeof(DialogueBox), "setUpIcons", Type.EmptyTypes)
                    ?? throw new MissingMethodException("DialogueBox.setUpIcons");

                Patch(copy, nameof(AfterCopy), false);
                Patch(check, nameof(BeforeCheckDialogue), true);
                Patch(check, nameof(AfterCheckDialogue), false);
                Patch(resize, nameof(AfterResize), false);
                Patch(currentString, nameof(AfterGetCurrentString), false);
            }
            catch (Exception ex)
            {
                // タグ除去だけ残し、非対応環境では顔グラフィックなしの通常会話に戻します。
                foreach (var entry in patched.Skip(1).Reverse())
                {
                    try
                    {
                        harmony.Unpatch(entry.Target, entry.Patch);
                    }
                    catch (Exception unpatchError)
                    {
                        log.Log($"[TsCoreCompactDialogue] Could not remove patch: {unpatchError.GetBaseException().Message}", LogLevel.Warn);
                    }
                }

                log.Log($"[TsCoreCompactDialogue] Could not apply compatibility patch: {ex.GetBaseException().Message}", LogLevel.Warn);
            }

            void Patch(MethodBase target, string name, bool prefix)
            {
                var method = new HarmonyMethod(typeof(CompactDialoguePatch), name);
                harmony.Patch(target, prefix: prefix ? method : null, postfix: prefix ? null : method);
                patched.Add((target, method.method));
            }
        }

        //----------------------------------------
        // Dialogue tag
        //----------------------------------------

        /// <summary>
        /// バニラの解析済みの行からタグを除去し、指定されたページを記録します。
        /// $b/$e、条件分岐、置換文字などの解析順序は変更しません。
        /// </summary>
        private static void AfterParse(Dialogue __instance, List<DialogueLine> ___dialogues)
        {
            foreach (DialogueLine line in ___dialogues)
            {
                string text = line.Text.TrimStart();
                if (!text.StartsWith(Tag, StringComparison.Ordinal))
                    continue;

                Dialogues.GetOrCreateValue(__instance).Add(line);
                line.Text = "%" + text[Tag.Length..];
            }
        }

        /// <summary>
        /// バニラのコピーコンストラクタは新しいDialogueLineを作成するので、
        /// 対応する行にコンパクト表示の指定を引き継ぎます。
        /// </summary>
        private static void AfterCopy(Dialogue __instance, Dialogue __0, List<DialogueLine> ___dialogues)
        {
            if (!Dialogues.TryGetValue(__0, out var marked)
                || dialogueLines.GetValue(__0) is not List<DialogueLine> source)
                return;

            for (int i = 0; i < Math.Min(source.Count, ___dialogues.Count); i++)
            {
                if (marked.Contains(source[i]))
                    Dialogues.GetOrCreateValue(__instance).Add(___dialogues[i]);
            }
        }

        private static bool IsCompactPage(Dialogue dialogue)
        {
            if (!Dialogues.TryGetValue(dialogue, out var marked)
                || dialogueLines.GetValue(dialogue) is not List<DialogueLine> lines
                || dialogueIndex.GetValue(dialogue) is not int index)
                return false;

            return index >= 0 && index < lines.Count && marked.Contains(lines[index]);
        }

        //----------------------------------------
        // Message layout
        //----------------------------------------

        /// <summary>
        /// 次のページをバニラが分割・準備する前に通常のサイズに戻します。
        /// 閉じるアニメーション中は直前のコンパクトサイズを維持します。
        /// </summary>
        private static void BeforeCheckDialogue(
            DialogueBox __instance,
            bool ___transitioning,
            bool ___transitioningBigger,
            ref int ___x,
            ref int ___y,
            ref bool ___transitionInitialized,
            ref int ___transitionX,
            ref int ___transitionY,
            ref int ___transitionWidth,
            ref int ___transitionHeight)
        {
            if ((___transitioning && !___transitioningBigger)
                || !Boxes.TryGetValue(__instance, out BoxState? state))
                return;

            Boxes.Remove(__instance);
            __instance.width = state.NormalLayout.Width;
            __instance.height = state.NormalLayout.Height;
            ___x = state.NormalLayout.X;
            ___y = state.NormalLayout.Y;
            __instance.showTyping = state.NormalShowTyping;
            SyncTransition(__instance, ___x, ___y, ___transitioning, ___transitioningBigger,
                ref ___transitionInitialized, ref ___transitionX, ref ___transitionY,
                ref ___transitionWidth, ref ___transitionHeight);
        }

        /// <summary>
        /// バニラのページ準備後、指定されたページのみMessageサイズにします。
        /// 自動分割された長文や選択肢には通常レイアウトを使用します。
        /// </summary>
        private static void AfterCheckDialogue(
            DialogueBox __instance,
            Dialogue __0,
            Stack<string> ___characterDialoguesBrokenUp,
            bool ___isQuestion,
            bool ___dialogueFinished,
            bool ___transitioning,
            bool ___transitioningBigger,
            ref int ___x,
            ref int ___y,
            ref bool ___transitionInitialized,
            ref int ___transitionX,
            ref int ___transitionY,
            ref int ___transitionWidth,
            ref int ___transitionHeight)
        {
            if ((___transitioning && !___transitioningBigger)
                || ___dialogueFinished || ___isQuestion
                || __0.showPortrait || ___characterDialoguesBrokenUp.Count != 1)
                return;

            int oldWidth = __instance.width;
            int oldHeight = __instance.height;
            int oldX = ___x;
            int oldY = ___y;
            bool oldShowTyping = __instance.showTyping;
            try
            {
                if (!IsCompactPage(__0))
                    return;

                string text = GetMessageText(___characterDialoguesBrokenUp);
                // 自動分割された最後の断片だけが縮小されることも防ぎます。
                if (text != __0.getCurrentDialogue().Trim().Replace(Environment.NewLine, "")
                    || !TryGetLayout(text, out Rectangle layout))
                    return;

                Boxes.Add(__instance, new BoxState(text,
                    new Rectangle(oldX, oldY, oldWidth, oldHeight), oldShowTyping));
                __instance.width = layout.Width;
                __instance.height = layout.Height;
                ___x = layout.X;
                ___y = layout.Y;
                __instance.showTyping = false;
                __instance.finishTyping();
                SyncTransition(__instance, ___x, ___y, ___transitioning, ___transitioningBigger,
                    ref ___transitionInitialized, ref ___transitionX, ref ___transitionY,
                    ref ___transitionWidth, ref ___transitionHeight);
                // コンストラクタの開く処理、またはページ送りの処理でバニラがアイコンを再初期化します。
            }
            catch (Exception ex)
            {
                Boxes.Remove(__instance);
                __instance.width = oldWidth;
                __instance.height = oldHeight;
                ___x = oldX;
                ___y = oldY;
                __instance.showTyping = oldShowTyping;
                Warn(ex);
            }
        }

        /// <summary>
        /// ページ切り替え時に開閉アニメーション用の境界も合わせます。
        /// </summary>
        private static void SyncTransition(
            DialogueBox box, int x, int y, bool transitioning, bool transitioningBigger,
            ref bool initialized, ref int transitionX, ref int transitionY,
            ref int transitionWidth, ref int transitionHeight)
        {
            if (transitioning && transitioningBigger)
                initialized = false;
            else
            {
                transitionX = x;
                transitionY = y;
                transitionWidth = box.width;
                transitionHeight = box.height;
            }
        }

        /// <summary>
        /// 顔グラフィック非表示設定のときでも、Messageと同じようにNPC名は表示しません。
        /// 終了した会話の文字列や通常会話には干渉しません。
        /// </summary>
        private static void AfterGetCurrentString(
            DialogueBox __instance,
            Stack<string> ___characterDialoguesBrokenUp,
            ref string __result)
        {
            if (Boxes.TryGetValue(__instance, out _) && ___characterDialoguesBrokenUp.Count == 1)
                __result = GetMessageText(___characterDialoguesBrokenUp);
        }

        private static string GetMessageText(Stack<string> pages)
        {
            return pages.Peek().Trim().Replace(Environment.NewLine, "");
        }

        /// <summary>
        /// DialogueBox(string) のサイズ計算を使用します。
        /// 小さなウィンドウ・分割画面では外枠の余白を確保した上で幅を制限します。
        /// </summary>
        private static bool TryGetLayout(string text, out Rectangle layout)
        {
            layout = Rectangle.Empty;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            int maxWidth = Math.Min(1240, Game1.uiViewport.Width - 88);
            if (maxWidth < 96)
                return false;

            int width = Math.Min(maxWidth, SpriteText.getWidthOfString(text, 999999) + 64);
            int height = SpriteText.getHeightOfString(text, width - 20) + 4;
            if (height < 32 || height > Game1.uiViewport.Height - 88)
                return false;

            int x = (int)Utility.getTopLeftPositionForCenteringOnScreen(width, height).X;
            int y = Game1.uiViewport.Height - height - 64;
            layout = new Rectangle(x, y, width, height);
            return true;
        }

        //----------------------------------------
        // Resize
        //----------------------------------------

        /// <summary>
        /// バニラが画面変更時に1200×384へ戻すため、対象メニューだけレイアウトを再計算します。
        /// 開閉アニメーションと終了アイコンも新しい座標へ合わせます。
        /// </summary>
        private static void AfterResize(
            DialogueBox __instance,
            ref int ___x,
            ref int ___y,
            bool ___transitioning,
            bool ___transitioningBigger,
            ref bool ___transitionInitialized,
            ref int ___transitionX,
            ref int ___transitionY,
            ref int ___transitionWidth,
            ref int ___transitionHeight,
            ref int ___safetyTimer)
        {
            if (!Boxes.TryGetValue(__instance, out BoxState? state))
                return;

            try
            {
                // バニラが再計算した通常サイズを保存し、次の通常ページで復元します。
                state.NormalLayout = new Rectangle(___x, ___y, __instance.width, __instance.height);

                // 閉じる途中でページが消費されていても、同じサイズでアニメーションを継続します。
                if (TryGetLayout(state.Text, out Rectangle layout))
                {
                    __instance.width = layout.Width;
                    __instance.height = layout.Height;
                    ___x = layout.X;
                    ___y = layout.Y;
                }

                if (___transitioning && ___transitioningBigger)
                    ___transitionInitialized = false;
                else
                {
                    ___transitionX = ___x;
                    ___transitionY = ___y;
                    ___transitionWidth = __instance.width;
                    ___transitionHeight = __instance.height;
                }

                // setUpIconsはsafetyTimerも変更するので、画面変更前の値を維持します。
                int timer = ___safetyTimer;
                try
                {
                    setUpIcons?.Invoke(__instance, null);
                }
                finally
                {
                    ___safetyTimer = timer;
                }
            }
            catch (Exception ex)
            {
                Warn(ex);
            }
        }

        private static void Warn(Exception ex)
        {
            if (warned)
                return;
            warned = true;
            monitor.Log($"[TsCoreCompactDialogue] Could not resize message: {ex.GetBaseException().Message}", LogLevel.Warn);
        }
    }
}
