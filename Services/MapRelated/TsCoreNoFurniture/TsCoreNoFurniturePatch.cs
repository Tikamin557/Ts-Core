using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using System.Reflection;
using System.Reflection.Emit;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.MapRelated.TsCoreNoFurniture
{
    /// <summary>
    /// BackのTsCoreNoFurnitureをNoFurnitureとして扱い、指定したアイテムだけ除外します。
    /// タイルの実データや、NoFurniture以外の配置条件は変更しません。
    /// </summary>
    internal static class TsCoreNoFurniturePatch
    {
        private const string PropertyName = "TsCoreNoFurniture";
        private static IMonitor? _monitor;
        private static bool _propertyErrorLogged;

        // PC版のisTilePlaceableにはItem引数がないため、配置判定中だけ実アイテムを保持する。
        // 分割画面や別の配置判定が入れ子になる場合も、元のコンテキストへ復帰する。
        private sealed record PlacementContext(GameLocation Location, Item? Item);
        private sealed record PlacementState(PlacementContext? Previous);
        [ThreadStatic]
        private static PlacementContext? _context;

        //----------------------------------------
        // Apply
        //----------------------------------------

        /// <summary>PC版とAndroid版のNoFurniture判定箇所に限定してパッチを適用します。</summary>
        internal static void Apply(Harmony harmony, IMonitor monitor)
        {
            _monitor = monitor;
            var patched = new List<MethodBase>();
            try
            {
                Type[] canBePlacedArgs = { typeof(GameLocation), typeof(Vector2), typeof(CollisionMask), typeof(bool) };
                MethodInfo objectCheck = RequireMethod(typeof(SObject), nameof(SObject.canBePlacedHere), canBePlacedArgs);
                MethodInfo furnitureCheck = RequireMethod(typeof(Furniture), nameof(Furniture.canBePlacedHere), canBePlacedArgs);
                MethodInfo furnitureStatus = RequireMethod(typeof(Furniture), "GetAdditionalFurniturePlacementStatus",
                    new[] { typeof(GameLocation), typeof(int), typeof(int), typeof(Farmer) });
                MethodInfo tileCheck = RequireMethod(typeof(GameLocation), "isTilePlaceable", new[] { typeof(Vector2), typeof(bool) });

                PatchScope(objectCheck, nameof(BeforeItemPlacement));
                PatchScope(furnitureCheck, nameof(BeforeItemPlacement));
                PatchScope(furnitureStatus, nameof(BeforeItemPlacement), true);
                PatchRead(tileCheck);

                // Android版固有のタップ操作などで使用される、Itemを直接受け取るオーバーロード。
                MethodInfo? mobileCheck = AccessTools.DeclaredMethod(typeof(GameLocation), "isTilePlaceable",
                    new[] { typeof(Vector2), typeof(Item) });
                if (mobileCheck != null)
                    PatchScope(mobileCheck, nameof(BeforeMobilePlacement), true);

                void PatchScope(MethodInfo method, string prefix, bool replaceRead = false)
                {
                    patched.Add(method);
                    harmony.Patch(method,
                        prefix: new HarmonyMethod(typeof(TsCoreNoFurniturePatch), prefix) { priority = Priority.First },
                        finalizer: new HarmonyMethod(typeof(TsCoreNoFurniturePatch), nameof(AfterPlacement)),
                        transpiler: replaceRead ? new HarmonyMethod(typeof(TsCoreNoFurniturePatch), nameof(ReplaceNoFurnitureRead)) : null);
                }

                void PatchRead(MethodInfo method)
                {
                    patched.Add(method);
                    harmony.Patch(method, transpiler: new HarmonyMethod(typeof(TsCoreNoFurniturePatch), nameof(ReplaceNoFurnitureRead)));
                }
            }
            catch (Exception ex)
            {
                // 一部だけ適用した状態を残さない。他のTsCoreパッチは解除しない。
                foreach (MethodBase method in patched)
                {
                    foreach (string name in new[] { nameof(BeforeItemPlacement), nameof(BeforeMobilePlacement),
                        nameof(AfterPlacement), nameof(ReplaceNoFurnitureRead) })
                    {
                        try
                        {
                            harmony.Unpatch(method, AccessTools.Method(typeof(TsCoreNoFurniturePatch), name));
                        }
                        catch (Exception rollbackError)
                        {
                            monitor.Log($"TsCoreNoFurniture could not unpatch {method.Name}: {rollbackError.Message}", LogLevel.Warn);
                        }
                    }
                }
                monitor.Log($"TsCoreNoFurniture was disabled: {ex.Message}", LogLevel.Warn);
            }
        }

        private static MethodInfo RequireMethod(Type type, string name, Type[] args) =>
            AccessTools.DeclaredMethod(type, name, args)
            ?? throw new MissingMethodException(type.FullName, name);

        //----------------------------------------
        // Placement context
        //----------------------------------------

        private static void BeforeItemPlacement(Item __instance, GameLocation __0, out PlacementState __state)
        {
            __state = new PlacementState(_context);
            _context = new PlacementContext(__0, __instance);
        }

        private static void BeforeMobilePlacement(GameLocation __instance, Item? __1, out PlacementState __state)
        {
            __state = new PlacementState(_context);
            _context = new PlacementContext(__instance, __1);
        }

        /// <summary>正常終了・例外発生のどちらでも、アイテムの判定範囲を元に戻します。</summary>
        private static void AfterPlacement(PlacementState? __state)
        {
            if (__state != null)
                _context = __state.Previous;
        }

        //----------------------------------------
        // NoFurniture property
        //----------------------------------------

        /// <summary>VanillaのNoFurniture/Back取得1箇所だけを差し替えます。</summary>
        private static IEnumerable<CodeInstruction> ReplaceNoFurnitureRead(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var codes = instructions.ToList();
            MethodInfo original = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.doesTileHaveProperty),
                new[] { typeof(int), typeof(int), typeof(string), typeof(string), typeof(bool) });
            MethodInfo replacement = AccessTools.Method(typeof(TsCoreNoFurniturePatch), nameof(ReadNoFurniture));
            var matches = Enumerable.Range(3, Math.Max(0, codes.Count - 3)).Where(i =>
                codes[i].Calls(original)
                && codes[i - 3].opcode == OpCodes.Ldstr && Equals(codes[i - 3].operand, "NoFurniture")
                && codes[i - 2].opcode == OpCodes.Ldstr && Equals(codes[i - 2].operand, "Back")
                && codes[i - 1].opcode == OpCodes.Ldc_I4_0).ToArray();

            if (matches.Length != 1)
                throw new InvalidOperationException($"Unexpected NoFurniture IL in {__originalMethod.DeclaringType?.Name}.{__originalMethod.Name}.");

            // 同じ引数・戻り値のためスタックや分岐、他のVanilla判定はそのまま。
            codes[matches[0]].opcode = OpCodes.Call;
            codes[matches[0]].operand = replacement;
            return codes;
        }

        /// <summary>
        /// 新プロパティがあるタイルだけNoFurnitureの値を調整します。
        /// 省略時はVanillaの結果をそのまま使用します。
        /// </summary>
        private static string? ReadNoFurniture(GameLocation location, int x, int y, string property, string layer, bool ignoreTileSheetProperties)
        {
            string? original = location.doesTileHaveProperty(x, y, property, layer, ignoreTileSheetProperties);
            try
            {
                var back = location.map?.GetLayer("Back");
                if (back == null || x < 0 || y < 0 || x >= back.LayerWidth || y >= back.LayerHeight)
                    return original;

                var tile = back.Tiles[x, y];
                if (tile == null || (!tile.Properties.TryGetValue(PropertyName, out var value)
                    && !tile.TileIndexProperties.TryGetValue(PropertyName, out value)))
                    return original;

                Item? item = ReferenceEquals(_context?.Location, location) ? _context?.Item : null;
                if (item != null && IsExcepted(value?.ToString(), item.QualifiedItemId))
                    return null;

                // 未指定アイテムには通常のNoFurniture:T相当を適用する。
                // 既存のNoFurniture:total等の値がある場合は維持する。
                return original ?? "T";
            }
            catch (Exception ex)
            {
                if (!_propertyErrorLogged)
                {
                    _propertyErrorLogged = true;
                    _monitor?.Log($"TsCoreNoFurniture could not read a tile property: {ex.Message}", LogLevel.Warn);
                }
                return original;
            }
        }

        /// <summary>完全修飾IDを比較し、修飾なしのIDは通常ObjectのIDとして扱います。</summary>
        private static bool IsExcepted(string? list, string qualifiedId)
        {
            if (string.IsNullOrWhiteSpace(list) || string.IsNullOrEmpty(qualifiedId))
                return false;

            foreach (string entry in list.Split(','))
            {
                string id = entry.Trim();
                if (id.Length == 0)
                    continue;

                // 通常Objectの短縮表記を許可し、他のアイテム種別とのID衝突を防止する。
                if (id[0] != '(')
                    id = "(O)" + id;

                if (string.Equals(id, qualifiedId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}
