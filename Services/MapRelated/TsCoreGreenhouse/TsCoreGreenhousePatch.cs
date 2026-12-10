using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;
using System.Reflection;
using System.Reflection.Emit;
using xTile.Tiles;

namespace Ts_Core.Services.MapRelated.TsCoreGreenhouse
{
    /// <summary>
    /// TsCoreGreenhouse Map Propertyを
    /// Stardew Valley本体の温室処理へ適用します。
    /// </summary>
    internal static class TsCoreGreenhousePatch
    {
        //----------------------------------------
        // Patch State
        //----------------------------------------

        private sealed class PlacementState
        {
            internal Tile? Tile;
            internal bool AddedDiggable;
            internal bool RestrictFruitTreeType;
        }

        private static int fruitTreePlacementDepth;

        private static IMonitor? monitor;

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>
        /// TsCoreGreenhouseに必要なHarmonyパッチを適用します。
        /// </summary>
        internal static void Apply(
            Harmony harmony,
            IMonitor monitor)
        {
            TsCoreGreenhousePatch.monitor = monitor;
            TsCoreGreenhouseService.Initialize(monitor);

            // Map読み込み時にIsGreenhouseを有効化
            harmony.Patch(
                original:
                    AccessTools.Method(
                        typeof(GameLocation),
                        nameof(GameLocation.loadMap),
                        new[]
                        {
                            typeof(string),
                            typeof(bool)
                        }),
                postfix:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(AfterLoadMap)));

            // Fruit TreeのLocation側植え付け判定を制限
            harmony.Patch(
                original:
                    AccessTools.Method(
                        typeof(GameLocation),
                        nameof(GameLocation.CanPlantTreesHere),
                        new[]
                        {
                            typeof(string),
                            typeof(int),
                            typeof(int),
                            typeof(string).MakeByRefType()
                        }),
                postfix:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(AfterCanPlantTreesHere)));

            // Fruit Treeの設置前に
            // Vanillaの設置判定へ進めるためDiggableを一時付与
            harmony.Patch(
                original:
                    AccessTools.Method(
                        typeof(StardewValley.Object),
                        nameof(StardewValley.Object.placementAction),
                        new[]
                        {
                            typeof(GameLocation),
                            typeof(int),
                            typeof(int),
                            typeof(Farmer)
                        }),
                prefix:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(BeforePlacementAction)),
                postfix:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(AfterPlacementAction)),
                finalizer:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(FinalizePlacementAction)));

            // FruitTree.drawの温室用地面描画条件とTextureを差し替えます。
            // 指定プロパティがないマップではVanillaの結果を維持します。
            harmony.Patch(
                original:
                    AccessTools.Method(
                        typeof(FruitTree),
                        nameof(FruitTree.draw),
                        new[]
                        {
                            typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch)
                        }),
                transpiler:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(FruitTreeDrawTranspiler)));

            // TsCoreGreenhouseでは各足音判定前に
            // Default Footstepへ戻してTypeなしで前回音が残るのを防止
            harmony.Patch(
                original:
                    AccessTools.Method(
                        typeof(FarmerSprite),
                        "checkForFootstep"),
                prefix:
                    new HarmonyMethod(
                        typeof(TsCoreGreenhousePatch),
                        nameof(BeforeCheckForFootstep)));
        }

        //----------------------------------------
        // FruitTree.draw
        //----------------------------------------

        /// <summary>
        /// VanillaのgreenHouseTileTree判定と根元の地面描画だけを差し替えます。
        /// 対象のILを特定できない場合は元の描画を維持します。
        /// </summary>
        private static IEnumerable<CodeInstruction> FruitTreeDrawTranspiler(
            IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new(instructions);

            FieldInfo? groundFlag = AccessTools.Field(
                typeof(FruitTree),
                "greenHouseTileTree");
            MethodInfo helper = AccessTools.Method(
                typeof(TsCoreGreenhousePatch),
                nameof(ShouldDrawFruitTreeGround));

            if (groundFlag == null || helper == null)
                return codes;

            int targetIndex = -1;
            for (int i = 1; i < codes.Count; i++)
            {
                // get_ValueはNetBool自身ではなく基底クラスで宣言される場合があります。
                // FruitTree.greenHouseTileTree直後のbool getterだけを対象にします。
                if (codes[i - 1].opcode == OpCodes.Ldfld
                    && Equals(codes[i - 1].operand, groundFlag)
                    && (codes[i].opcode == OpCodes.Callvirt || codes[i].opcode == OpCodes.Call)
                    && codes[i].operand is MethodInfo getter
                    && getter.Name == "get_Value"
                    && getter.ReturnType == typeof(bool)
                    && getter.DeclaringType != null
                    && getter.DeclaringType.IsAssignableFrom(typeof(NetBool)))
                {
                    if (targetIndex >= 0)
                        return codes;

                    targetIndex = i;
                }
            }

            if (targetIndex < 0)
                return codes;

            // 根元のDrawだけを差し替えます。描画条件のパッチは独立して維持します。
            if (!TryPatchFruitTreeGroundDraw(codes, targetIndex))
            {
                monitor?.Log(
                    "TsCoreFruitTreeGroundTexture: the vanilla ground draw could not be identified. "
                    + "The vanilla texture will be used instead.",
                    LogLevel.Warn);
            }

            // 元のNetBoolインスタンスを保持したままFruitTreeを渡します。
            codes.Insert(targetIndex, new CodeInstruction(OpCodes.Ldarg_0));
            codes[targetIndex + 1].opcode = OpCodes.Call;
            codes[targetIndex + 1].operand = helper;

            return codes;
        }

        /// <summary>
        /// greenHouseTileTreeの条件分岐内にある、Vanillaの16×16地面描画のみを特定します。
        /// 条件分岐外の果樹本体や果実、影などのDrawには触れません。
        /// </summary>
        private static bool TryPatchFruitTreeGroundDraw(
            List<CodeInstruction> codes,
            int groundGetterIndex)
        {
            int branchIndex = groundGetterIndex + 1;
            if (branchIndex >= codes.Count
                || (codes[branchIndex].opcode != OpCodes.Brfalse
                    && codes[branchIndex].opcode != OpCodes.Brfalse_S)
                || codes[branchIndex].operand is not Label branchTarget)
            {
                return false;
            }

            int endIndex = codes.FindIndex(
                branchIndex + 1,
                code => code.labels.Contains(branchTarget));

            if (endIndex < 0)
                return false;

            FieldInfo? cursorField = AccessTools.Field(
                typeof(Game1),
                nameof(Game1.mouseCursors));

            MethodInfo? drawMethod = AccessTools.Method(
                typeof(SpriteBatch),
                nameof(SpriteBatch.Draw),
                new[]
                {
                    typeof(Texture2D),
                    typeof(Vector2),
                    typeof(Rectangle?),
                    typeof(Color),
                    typeof(float),
                    typeof(Vector2),
                    typeof(float),
                    typeof(SpriteEffects),
                    typeof(float)
                });

            MethodInfo? helper = AccessTools.Method(
                typeof(TsCoreGreenhousePatch),
                nameof(DrawFruitTreeGround));

            if (cursorField == null || drawMethod == null || helper == null)
                return false;

            int textureIndex = -1;
            int rectangleIndex = -1;
            int drawIndex = -1;

            for (int i = branchIndex + 1; i < endIndex; i++)
            {
                CodeInstruction code = codes[i];

                if (code.opcode == OpCodes.Ldsfld
                    && Equals(code.operand, cursorField))
                {
                    if (textureIndex >= 0)
                        return false;

                    textureIndex = i;
                }

                // SDV 1.6の根元のSource Rectangle: 669, 1957, 16, 16。
                if (i + 4 < endIndex
                    && code.LoadsConstant(669L)
                    && codes[i + 1].LoadsConstant(1957L)
                    && codes[i + 2].LoadsConstant(16L)
                    && codes[i + 3].LoadsConstant(16L)
                    && codes[i + 4].opcode == OpCodes.Newobj
                    && codes[i + 4].operand is ConstructorInfo constructor
                    && constructor.DeclaringType == typeof(Rectangle))
                {
                    if (rectangleIndex >= 0)
                        return false;

                    rectangleIndex = i;
                }

                if ((code.opcode == OpCodes.Callvirt || code.opcode == OpCodes.Call)
                    && Equals(code.operand, drawMethod))
                {
                    if (drawIndex >= 0)
                        return false;

                    drawIndex = i;
                }
            }

            if (textureIndex < 0
                || rectangleIndex <= textureIndex
                || drawIndex <= rectangleIndex
                || codes[drawIndex].blocks.Count != 0)
            {
                return false;
            }

            // 元の描画引数をすべて保持したまま、FruitTreeだけを追加します。
            CodeInstruction originalDraw = codes[drawIndex];
            CodeInstruction loadTree = new(OpCodes.Ldarg_0);
            loadTree.labels.AddRange(originalDraw.labels);
            originalDraw.labels.Clear();

            codes.Insert(drawIndex, loadTree);
            originalDraw.opcode = OpCodes.Call;
            originalDraw.operand = helper;

            return true;
        }

        /// <summary>
        /// 設定されたTextureとSource Rectangleだけを変更します。
        /// 位置、色、倍率、描画順等のVanilla引数はそのまま使用します。
        /// </summary>
        private static void DrawFruitTreeGround(
            SpriteBatch spriteBatch,
            Texture2D texture,
            Vector2 position,
            Rectangle? sourceRectangle,
            Color color,
            float rotation,
            Vector2 origin,
            float scale,
            SpriteEffects effects,
            float layerDepth,
            FruitTree tree)
        {
            if (TsCoreGreenhouseService.TryGetFruitTreeGroundTexture(
                    tree,
                    out Texture2D? customTexture,
                    out Rectangle customSource)
                && customTexture != null)
            {
                texture = customTexture;
                sourceRectangle = customSource;
            }

            spriteBatch.Draw(
                texture,
                position,
                sourceRectangle,
                color,
                rotation,
                origin,
                scale,
                effects,
                layerDepth);
        }

        /// <summary>
        /// 温室用地面描画のVanilla判定を取得し、
        /// マッププロパティがあればその設定を優先します。
        /// </summary>
        private static bool ShouldDrawFruitTreeGround(
            NetBool vanillaFlag,
            FruitTree tree)
        {
            return TsCoreGreenhouseService.ShouldDrawFruitTreeGround(
                tree,
                vanillaFlag.Value);
        }

        //----------------------------------------
        // GameLocation.loadMap
        //----------------------------------------

        /// <summary>
        /// TsCoreGreenhouse Map PropertyがあるLocationを
        /// VanillaのGreenhouseとして扱います。
        /// </summary>
        private static void AfterLoadMap(
            GameLocation __instance)
        {
            if (TsCoreGreenhouseService.IsTsCoreGreenhouse(
                __instance))
            {
                __instance.IsGreenhouse = true;
            }
        }

        //----------------------------------------
        // GameLocation.CanPlantTreesHere
        //----------------------------------------

        /// <summary>
        /// TsCoreGreenhouseで実際にFruit Treeを設置する場合のみ、
        /// Map Propertyに指定されたBack Layer Type以外への植え付けを禁止します。
        /// 設置プレビュー時はVanillaのGreenhouse判定を維持します。
        /// </summary>
        private static void AfterCanPlantTreesHere(
            GameLocation __instance,
            string itemId,
            int tileX,
            int tileY,
            ref bool __result)
        {
            if (!__result
                || fruitTreePlacementDepth <= 0
                || !TsCoreGreenhouseService.IsTsCoreGreenhouse(
                    __instance)
                || !FruitTree.TryGetData(
                    itemId,
                    out _))
            {
                return;
            }

            if (!TsCoreGreenhouseService.IsFruitTreeTypeAllowed(
                __instance,
                tileX,
                tileY))
            {
                __result = false;
            }
        }

        //----------------------------------------
        // Object.placementAction
        //----------------------------------------

        /// <summary>
        /// TsCoreGreenhouseでFruit Treeを植えようとした場合、
        /// VanillaのCanPlantTreesHere判定まで進めるためDiggableを一時的に付与し、
        /// 実際の設置中だけTsCoreGreenhouseのType制限を有効にします。
        /// </summary>
        private static void BeforePlacementAction(
            StardewValley.Object __instance,
            GameLocation location,
            int x,
            int y,
            out PlacementState __state)
        {
            __state =
                new PlacementState();

            if (!TsCoreGreenhouseService.IsTsCoreGreenhouse(
                location)
                || !FruitTree.TryGetData(
                    __instance.ItemId,
                    out _))
            {
                return;
            }

            __state.RestrictFruitTreeType =
                true;

            fruitTreePlacementDepth++;

            int tileX =
                x / 64;

            int tileY =
                y / 64;

            if (location.doesTileHaveProperty(
                tileX,
                tileY,
                "Diggable",
                "Back") != null)
            {
                return;
            }

            Tile? tile =
                location.Map?.GetLayer("Back")?.Tiles[
                    tileX,
                    tileY];

            if (tile == null)
            {
                return;
            }

            tile.Properties["Diggable"] =
                "T";

            __state.Tile =
                tile;

            __state.AddedDiggable =
                true;
        }

        /// <summary>
        /// Fruit Tree設置判定後に一時追加したDiggableを戻します。
        /// </summary>
        private static void AfterPlacementAction(
            PlacementState __state)
        {
            RestoreTemporaryDiggable(
                __state);
        }

        /// <summary>
        /// 例外発生時にも一時追加したDiggableを戻します。
        /// </summary>
        private static Exception? FinalizePlacementAction(
            Exception? __exception,
            PlacementState __state)
        {
            RestoreTemporaryDiggable(
                __state);

            return __exception;
        }

        /// <summary>
        /// 一時追加したDiggable Tile Propertyを削除します。
        /// </summary>
        private static void RestoreTemporaryDiggable(
            PlacementState? state)
        {
            if (state == null)
            {
                return;
            }

            if (state.AddedDiggable
                && state.Tile != null)
            {
                state.Tile.Properties.Remove(
                    "Diggable");

                state.AddedDiggable =
                    false;
            }

            if (state.RestrictFruitTreeType)
            {
                fruitTreePlacementDepth =
                    Math.Max(
                        0,
                        fruitTreePlacementDepth - 1);

                state.RestrictFruitTreeType =
                    false;
            }
        }

        //----------------------------------------
        // FarmerSprite.checkForFootstep
        //----------------------------------------

        /// <summary>
        /// TsCoreGreenhouseではFootstep判定前にDefaultへ戻し、
        /// Type未設定Tileで直前の足音が残らないようにします。
        /// </summary>
        private static void BeforeCheckForFootstep(
            ref string ___currentStep)
        {
            if (TsCoreGreenhouseService.IsTsCoreGreenhouse(
                Game1.currentLocation))
            {
                ___currentStep =
                    "thudStep";
            }
        }
    }
}
