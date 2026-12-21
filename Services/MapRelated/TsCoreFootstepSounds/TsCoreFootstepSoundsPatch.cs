using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using System.Reflection;
using System.Reflection.Emit;

namespace Ts_Core.Services.MapRelated.TsCoreFootstepSounds
{
    /// <summary>
    /// タイル単位の独自足音と、屋内マップでTypeに応じた足音・固定の足音を有効にします。
    /// ロケーションの屋内外判定やタイルプロパティ自体は変更しません。
    /// </summary>
    internal static class TsCoreFootstepSoundsPatch
    {
        private const string TilePropertyName = "TsCoreUseTileFootstepSounds";
        private const string FixedPropertyName = "TsCoreFixedFootstepType";
        private const string CustomPropertyName = "TsCoreFootstepSound";
        private static readonly HashSet<string> _invalidCues = new();

        // Android版にはISoundBank.Existsがないため、公開APIを優先し、必要な場合のみ内部バンクを参照する。
        private static readonly MethodInfo? CueExistsMethod = typeof(ISoundBank).GetMethod("Exists", new[] { typeof(string) });
        private static readonly FieldInfo? InnerSoundBankField = AccessTools.Field(
            typeof(Game1).Assembly.GetType("StardewValley.SoundBankWrapper"), "soundBank");
        private static readonly MethodInfo? InnerCueExistsMethod = InnerSoundBankField?.FieldType.GetMethod("Exists", new[] { typeof(string) });
        private static readonly MethodInfo? InnerGetCueMethod = InnerSoundBankField?.FieldType.GetMethod("GetCue", new[] { typeof(string) });
        private static IMonitor? _monitor;
        private static bool _isActive;
        private static bool _propertyErrorLogged;
        private static readonly HashSet<string> _invalidValues = new();

        //----------------------------------------
        // Apply / Transpiler
        //----------------------------------------

        /// <summary>
        /// 足音判定内の屋外チェックと、足音再生箇所だけを変更します。
        /// PC版・Android版で共通の命令パターンを使用します。
        /// </summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;

            try
            {
                MethodInfo? target = AccessTools.Method(typeof(FarmerSprite), "checkForFootstep", Type.EmptyTypes);
                if (target == null || target.ReturnType != typeof(void)
                    || AccessTools.Field(typeof(FarmerSprite), "currentStep")?.FieldType != typeof(string))
                {
                    monitor.Log("TsCoreFootstepSounds was disabled: checkForFootstep was not found.", LogLevel.Warn);
                    return;
                }

                harmony.Patch(target,
                    prefix: new HarmonyMethod(typeof(TsCoreFootstepSoundsPatch), nameof(BeforeCheckForFootstep)),
                    transpiler: new HarmonyMethod(typeof(TsCoreFootstepSoundsPatch), nameof(FootstepTranspiler)));
            }
            catch (Exception ex)
            {
                _isActive = false;
                monitor.Log($"TsCoreFootstepSounds was disabled: {ex.Message}", LogLevel.Warn);
            }
        }

        /// <summary>
        /// 屋外判定の呼び出し1箇所と、通常・橋の足音の再生2箇所を置き換えます。
        /// 靴の鈴の音や歩数、装備・装身具の処理はVanillaのまま維持します。
        /// </summary>
        private static IEnumerable<CodeInstruction> FootstepTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            _isActive = false;
            List<CodeInstruction> codes = new(instructions);
            MethodInfo outdoors = AccessTools.PropertyGetter(typeof(GameLocation), nameof(GameLocation.IsOutdoors));
            MethodInfo playSound = AccessTools.Method(typeof(Game1), nameof(Game1.playSound),
                new[] { typeof(string), typeof(int?) });

            var outdoorCalls = codes.Where(code => code.Calls(outdoors)).ToList();
            var soundCalls = Enumerable.Range(0, codes.Count).Where(i => codes[i].Calls(playSound)).ToList();

            // 既知の2版では通常足音、靴の鈴、橋の足音の順に呼び出す。
            // 順序だけでなく音名と引数の命令も確認し、変更済みILを誤ってパッチしない。
            if (outdoorCalls.Count != 1 || soundCalls.Count != 3
                || !HasSoundArguments(codes, soundCalls[0], null)
                || !HasSoundArguments(codes, soundCalls[1], "jingleBell")
                || !HasSoundArguments(codes, soundCalls[2], "thudStep"))
            {
                _monitor?.Log("TsCoreFootstepSounds was disabled: unexpected checkForFootstep IL.", LogLevel.Warn);
                return codes;
            }

            MethodInfo outdoorHelper = AccessTools.Method(typeof(TsCoreFootstepSoundsPatch), nameof(IsOutdoorsForFootstep));
            MethodInfo soundHelper = AccessTools.Method(typeof(TsCoreFootstepSoundsPatch), nameof(PlayFootstep));

            // 引数・戻り値の型と既存のラベル・例外ブロックを維持する。
            outdoorCalls[0].opcode = OpCodes.Call;
            outdoorCalls[0].operand = outdoorHelper;

            // Vanillaが取得した歩行者自身のタイル座標を使う（マルチプレイでもGame1.playerで代用しない）。
            // PC・Androidとも屋外判定の直前にCharacter.Tileをローカル0へ保存する。
            int outdoorIndex = codes.IndexOf(outdoorCalls[0]);
            MethodInfo tileGetter = AccessTools.PropertyGetter(typeof(Character), nameof(Character.Tile));
            bool hasTileLocal = outdoorIndex >= 3
                && codes[outdoorIndex - 3].Calls(tileGetter)
                && codes[outdoorIndex - 2].opcode == OpCodes.Stloc_0
                && codes[soundCalls[0]].blocks.Count == 0 && codes[soundCalls[2]].blocks.Count == 0;

            if (hasTileLocal)
            {
                MethodInfo customHelper = AccessTools.Method(typeof(TsCoreFootstepSoundsPatch), nameof(PlayTileFootstep));
                // 呼び出しのラベルを座標ロードに残し、元の呼び出し位置から必ず座標を渡す。
                // 後ろから挿入して、先の命令インデックスを維持する。
                foreach (int index in new[] { soundCalls[2], soundCalls[0] })
                {
                    codes[index].opcode = OpCodes.Ldloc_0;
                    codes[index].operand = null;
                    codes.Insert(index + 1, new CodeInstruction(OpCodes.Call, customHelper));
                }
            }
            else
            {
                // 座標パターンが変わった場合も、従来の屋内足音制御を維持する。
                _monitor?.Log("TsCoreFootstepSound was disabled: unexpected footstep tile IL.", LogLevel.Warn);
                codes[soundCalls[0]].opcode = OpCodes.Call;
                codes[soundCalls[0]].operand = soundHelper;
                codes[soundCalls[2]].opcode = OpCodes.Call;
                codes[soundCalls[2]].operand = soundHelper;
            }

            _isActive = true;
            return codes;
        }

        private static bool HasSoundArguments(List<CodeInstruction> codes, int callIndex, string? literal)
        {
            if (callIndex < 4)
                return false;

            CodeInstruction cue = codes[callIndex - 4];
            CodeInstruction address = codes[callIndex - 3];
            CodeInstruction init = codes[callIndex - 2];
            CodeInstruction pitch = codes[callIndex - 1];

            return (literal == null ? IsLocalLoad(cue) : cue.opcode == OpCodes.Ldstr && Equals(cue.operand, literal))
                && (address.opcode == OpCodes.Ldloca || address.opcode == OpCodes.Ldloca_S)
                && init.opcode == OpCodes.Initobj && Equals(init.operand, typeof(int?))
                && IsLocalLoad(pitch);
        }

        private static bool IsLocalLoad(CodeInstruction code)
        {
            return code.opcode == OpCodes.Ldloc || code.opcode == OpCodes.Ldloc_S
                || code.opcode == OpCodes.Ldloc_0 || code.opcode == OpCodes.Ldloc_1
                || code.opcode == OpCodes.Ldloc_2 || code.opcode == OpCodes.Ldloc_3;
        }

        //----------------------------------------
        // 足音判定・再生
        //----------------------------------------

        /// <summary>
        /// Type未設定のタイルで直前の足音が残ることを防ぎます。
        /// 新機能が有効な屋内に限り変更します。
        /// </summary>
        private static void BeforeCheckForFootstep(ref string ___currentStep)
        {
            if (_isActive && (GetFixedCue(Game1.currentLocation) != null || UsesTileType(Game1.currentLocation)))
                ___currentStep = "thudStep";
        }

        /// <summary>
        /// 足音メソッド内のみ屋外と同じType判定を有効にします。
        /// Buildings、Back、季節、敷設床などの判定はVanillaを再利用します。
        /// </summary>
        private static bool IsOutdoorsForFootstep(GameLocation location)
        {
            return location.IsOutdoors || UsesTileType(location);
        }

        /// <summary>
        /// 固定タイプ指定の場合のみ再生する音を置き換えます。
        /// 再生タイミング、音量、ピッチ、砂煙等の描画は変更しません。
        /// </summary>
        private static bool PlayFootstep(string cue, int? pitch)
        {
            return Game1.playSound(GetFixedCue(Game1.currentLocation) ?? cue, pitch);
        }

        //----------------------------------------
        // タイル指定のカスタム足音
        //----------------------------------------

        /// <summary>
        /// 有効なタイル指定は固定タイプより優先します。描画用のcueやcurrentStepは書き換えません。
        /// </summary>
        private static bool PlayTileFootstep(string cue, int? pitch, Vector2 tile)
        {
            string? customCue = GetTileCue(Game1.currentLocation, tile);
            if (customCue != null)
            {
                try
                {
                    if (Game1.playSound(customCue, pitch))
                        return true;
                }
                catch (Exception ex)
                {
                    WarnInvalidCue(Game1.currentLocation, customCue, ex.Message);
                }
            }

            return PlayFootstep(cue, pitch);
        }

        /// <summary>
        /// Buildings、Backの順に有効なAudioCueを検索します。屋外でも使用できます。
        /// CPリロードに対応するため、タイルやCueの検索結果はキャッシュしません。
        /// </summary>
        private static string? GetTileCue(GameLocation? location, Vector2 tile)
        {
            if (location?.map == null)
                return null;

            try
            {
                string? buildings = ReadTileProperty(location, tile, "Buildings");
                if (IsValidCue(location, buildings))
                    return buildings;

                string? back = ReadTileProperty(location, tile, "Back");
                if (IsValidCue(location, back))
                    return back;
            }
            catch (Exception ex)
            {
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreFootstepSounds could not read a tile property: {ex.Message}", LogLevel.Warn);
                }
            }

            return null;
        }

        /// <summary>
        /// マップ上のタイル個別設定を優先し、なければタイルシート側の設定を読み取ります。
        /// 家具・建物の追加プロパティを混ぜず、指定したレイヤーだけを参照します。
        /// </summary>
        private static string? ReadTileProperty(GameLocation location, Vector2 position, string layerName)
        {
            var layer = location.map?.GetLayer(layerName);
            int x = (int)position.X;
            int y = (int)position.Y;
            if (layer == null || x < 0 || y < 0 || x >= layer.LayerWidth || y >= layer.LayerHeight)
                return null;

            var tile = layer.Tiles[x, y];
            if (tile == null)
                return null;

            if (tile.Properties.TryGetValue(CustomPropertyName, out var value))
                return value?.ToString()?.Trim();
            if (tile.TileIndexProperties.TryGetValue(CustomPropertyName, out value))
                return value?.ToString()?.Trim();

            return null;
        }

        private static bool IsValidCue(GameLocation location, string? cue)
        {
            if (string.IsNullOrEmpty(cue))
                return false;

            try
            {
                var bank = Game1.soundBank;
                if (bank == null || bank.IsDisposed || bank is DummySoundBank)
                    return false;

                if (CueExistsMethod != null)
                {
                    if (CueExistsMethod.Invoke(bank, new object[] { cue }) is true)
                        return true;
                }
                else if (InnerSoundBankField?.DeclaringType?.IsInstanceOfType(bank) == true)
                {
                    object? inner = InnerSoundBankField.GetValue(bank);
                    if (inner != null)
                    {
                        if (InnerCueExistsMethod != null)
                        {
                            if (InnerCueExistsMethod.Invoke(inner, new object[] { cue }) is true)
                                return true;
                        }
                        else if (InnerGetCueMethod != null)
                        {
                            // 古いAndroidのAudio実装にはExistsがない場合がある。
                            // Wrapper.GetCueは未知のCueを既定音に置き換えるため、内部GetCueで確認する。
                            // ここでは再生せず、取得した確認用Cueを破棄する。
                            object? probe = InnerGetCueMethod.Invoke(inner, new object[] { cue });
                            if (probe is IDisposable disposable)
                            {
                                disposable.Dispose();
                                return true;
                            }
                        }
                    }
                }

                WarnInvalidCue(location, cue);
            }
            catch (Exception ex)
            {
                WarnInvalidCue(location, cue, ex.GetBaseException().Message);
            }

            return false;
        }

        private static void WarnInvalidCue(GameLocation? location, string cue, string? reason = null)
        {
            string name = location?.NameOrUniqueName ?? "(unknown)";
            if (_invalidCues.Add(name + "\n" + cue))
                _monitor?.Log($"Invalid or unavailable {CustomPropertyName} in '{name}': '{cue}'. Trying the next footstep option. {reason}", LogLevel.Warn);
        }

        private static bool UsesTileType(GameLocation? location)
        {
            if (location == null || location.IsOutdoors)
                return false;

            // 固定タイプ指定が有効なら、タイルに応じた音への切り替えは不要。
            if (GetFixedCue(location) != null)
                return false;

            string? value = ReadProperty(location, TilePropertyName);
            return string.Equals(value, "T", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static string? GetFixedCue(GameLocation? location)
        {
            if (location == null || location.IsOutdoors)
                return null;

            string? value = ReadProperty(location, FixedPropertyName);
            if (value == null)
                return null;

            string? cue = ParseFixedType(value);
            if (cue == null && _invalidValues.Add(location.NameOrUniqueName + "\n" + value))
            {
                _monitor?.Log($"Invalid {FixedPropertyName} in '{location.NameOrUniqueName}': '{value}'. Expected Stone, Grass, Dirt, Wood, Snow or Indoor.", LogLevel.Warn);
            }

            return cue;
        }

        /// <summary>
        /// 固定タイプは季節によって変化させず、指定された音を返します。
        /// 未知の値はVanillaまたはタイルタイプ設定へフォールバックします。
        /// </summary>
        internal static string? ParseFixedType(string value)
        {
            return value.Trim().ToUpperInvariant() switch
            {
                "STONE" => "stoneStep",
                "GRASS" => "grassyStep",
                "DIRT" => "sandyStep",
                "WOOD" => "woodyStep",
                "SNOW" => "snowyStep",
                "INDOOR" => "thudStep",
                _ => null
            };
        }

        private static string? ReadProperty(GameLocation location, string key)
        {
            try
            {
                var map = location.map;
                if (map != null && map.Properties.TryGetValue(key, out var value))
                    return value?.ToString()?.Trim();
            }
            catch (Exception ex)
            {
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreFootstepSounds could not read a map property: {ex.Message}", LogLevel.Warn);
                }
            }

            return null;
        }
    }
}
