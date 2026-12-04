using StardewValley;
using SObject = StardewValley.Object;

namespace Ts_Core.Services.ObjectRelated
{
    /// <summary>
    /// Object生成・追加ドロップで共通使用する破壊可能Objectの名称定義です。
    /// 個別名称は1つのID、グループ名称は複数のIDに対応します。
    /// </summary>
    internal static class CustomObjectNameService
    {
        private static readonly Dictionary<string, string[]> names = CreateNames();

        //----------------------------------------
        // Name / Group definitions
        //----------------------------------------

        private static Dictionary<string, string[]> CreateNames()
        {
            var result = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            void Add(string name, string id) => result.Add(name, new[] { "(O)" + id });
            void AddGroup(string name, params string[] members) =>
                result.Add(name, members.SelectMany(p => result[p]).ToArray());

            // 鉱脈・宝石・特殊Object（イベント専用のカリコの卵鉱脈は対象外）。
            Add("ClayNode", "818");
            Add("CopperNode", "751");
            Add("IronNode", "290");
            Add("GoldNode", "764");
            Add("IridiumNode", "765");
            Add("RadioactiveNode", "95");
            Add("VolcanoCopperNode", "849");
            Add("VolcanoIronNode", "850");
            Add("VolcanoGoldNode", "VolcanoGoldNode");
            Add("DiamondNode", "2");
            Add("RubyNode", "4");
            Add("JadeNode", "6");
            Add("AmethystNode", "8");
            Add("TopazNode", "10");
            Add("EmeraldNode", "12");
            Add("AquamarineNode", "14");
            Add("GemNode", "44");
            Add("MysticNode", "46");
            Add("GeodeNode", "75");
            Add("FrozenGeodeNode", "76");
            Add("MagmaGeodeNode", "77");
            Add("OmniGeodeNode", "819");
            Add("MusselNode", "25");
            Add("DryBush", "452");

            // Stone
            Add("Stone_32", "32");
            Add("Stone_34", "34");
            Add("Stone_36", "36");
            Add("Stone_38", "38");
            Add("Stone_40", "40");
            Add("Stone_42", "42");
            Add("Stone_343", "343");
            Add("Stone_450", "450");
            Add("Stone_760", "760");
            Add("Stone_762", "762");
            AddGroup("Stone",
                "Stone_32", "Stone_34", "Stone_36", "Stone_38", "Stone_40",
                "Stone_42", "Stone_343", "Stone_450", "Stone_760", "Stone_762");

            // SnowyStone
            Add("SnowyStone_48", "48");
            Add("SnowyStone_50", "50");
            Add("SnowyStone_52", "52");
            Add("SnowyStone_54", "54");
            Add("SnowyStone_56", "56");
            Add("SnowyStone_58", "58");
            AddGroup("SnowyStone",
                "SnowyStone_48", "SnowyStone_50", "SnowyStone_52", "SnowyStone_54", "SnowyStone_56",
                "SnowyStone_58");

            // CoalStone
            Add("CoalStone_668", "668");
            Add("CoalStone_670", "670");
            Add("CoalStone_845", "845");
            Add("CoalStone_846", "846");
            Add("CoalStone_847", "847");
            Add("BasicCoalNode_0", "BasicCoalNode0");
            Add("BasicCoalNode_1", "BasicCoalNode1");
            Add("VolcanoCoalNode_0", "VolcanoCoalNode0");
            Add("VolcanoCoalNode_1", "VolcanoCoalNode1");
            AddGroup("CoalStone",
                "CoalStone_668", "CoalStone_670", "CoalStone_845", "CoalStone_846", "CoalStone_847",
                "BasicCoalNode_0", "BasicCoalNode_1", "VolcanoCoalNode_0", "VolcanoCoalNode_1");

            // FossilNode
            Add("FossilNode_1", "816");
            Add("FossilNode_2", "817");
            AddGroup("FossilNode",
                "FossilNode_1", "FossilNode_2");

            // CinderShardNode
            Add("CinderShardNode_1", "843");
            Add("CinderShardNode_2", "844");
            AddGroup("CinderShardNode",
                "CinderShardNode_1", "CinderShardNode_2");

            // Weeds
            Add("Weeds_0", "0");
            Add("Weeds_313", "313");
            Add("Weeds_314", "314");
            Add("Weeds_315", "315");
            Add("Weeds_316", "316");
            Add("Weeds_317", "317");
            Add("Weeds_318", "318");
            Add("Weeds_674", "674");
            Add("Weeds_675", "675");
            Add("Weeds_676", "676");
            Add("Weeds_677", "677");
            Add("Weeds_678", "678");
            Add("Weeds_679", "679");
            Add("Weeds_750", "750");
            Add("Weeds_784", "784");
            Add("Weeds_785", "785");
            Add("Weeds_786", "786");
            Add("Weeds_792", "792");
            Add("Weeds_793", "793");
            Add("Weeds_794", "794");
            // 通常の雑草とミックスシード雑草は、全季節のIDを上限・追加ドロップ判定に使用します。
            AddGroup("Weeds",
                "Weeds_674", "Weeds_675", "Weeds_676", "Weeds_677", "Weeds_678",
                "Weeds_679", "Weeds_784", "Weeds_785", "Weeds_786");
            AddGroup("MineWeeds", "Weeds_313", "Weeds_314", "Weeds_315");
            AddGroup("DeepMineWeeds", "Weeds_316", "Weeds_317", "Weeds_318");
            AddGroup("MixedSeedWeeds", "Weeds_792", "Weeds_793", "Weeds_794");
            AddGroup("DesertWeeds", "Weeds_750");

            // IslandWeeds
            Add("IslandWeeds_882", "882");
            Add("IslandWeeds_883", "883");
            Add("IslandWeeds_884", "884");
            AddGroup("IslandWeeds",
                "IslandWeeds_882", "IslandWeeds_883", "IslandWeeds_884");

            // IceCrystal
            Add("IceCrystal_1", "319");
            Add("IceCrystal_2", "320");
            Add("IceCrystal_3", "321");
            AddGroup("IceCrystal",
                "IceCrystal_1", "IceCrystal_2", "IceCrystal_3");

            // GreenRainWeeds
            Add("GreenRainWeeds_0", "GreenRainWeeds0");
            Add("GreenRainWeeds_1", "GreenRainWeeds1");
            Add("GreenRainWeeds_2", "GreenRainWeeds2");
            Add("GreenRainWeeds_3", "GreenRainWeeds3");
            Add("GreenRainWeeds_4", "GreenRainWeeds4");
            Add("GreenRainWeeds_5", "GreenRainWeeds5");
            Add("GreenRainWeeds_6", "GreenRainWeeds6");
            Add("GreenRainWeeds_7", "GreenRainWeeds7");
            AddGroup("GreenRainWeeds",
                "GreenRainWeeds_0", "GreenRainWeeds_1", "GreenRainWeeds_2", "GreenRainWeeds_3", "GreenRainWeeds_4",
                "GreenRainWeeds_5", "GreenRainWeeds_6", "GreenRainWeeds_7");

            // Twig
            Add("Twig_294", "294");
            Add("Twig_295", "295");
            AddGroup("Twig",
                "Twig_294", "Twig_295");

            return result;
        }

        //----------------------------------------
        // Resolution / Validation
        //----------------------------------------

        /// <summary>大文字小文字を区別せず、対応するQualifiedItemIdの一覧を取得します。</summary>
        internal static IReadOnlyList<string> Resolve(string? name) =>
            !string.IsNullOrWhiteSpace(name) && names.TryGetValue(name.Trim(), out var ids)
                ? ids : Array.Empty<string>();

        /// <summary>
        /// 生成先の季節に適したIDだけを取得します。上限管理と追加ドロップにはResolveの全IDを使用します。
        /// 季節による制限はWeedsとMixedSeedWeedsのグループ指定だけに適用します。
        /// </summary>
        internal static string[] GetSpawnIds(string name, Season season, IReadOnlyList<string> validIds)
        {
            string[]? seasonalIds = null;
            if (string.Equals(name, "Weeds", StringComparison.OrdinalIgnoreCase))
            {
                seasonalIds = season switch
                {
                    Season.Spring => new[] { "(O)674", "(O)675", "(O)784" },
                    Season.Summer => new[] { "(O)676", "(O)677", "(O)785" },
                    Season.Fall => new[] { "(O)678", "(O)679", "(O)786" },
                    _ => Array.Empty<string>()
                };
            }
            else if (string.Equals(name, "MixedSeedWeeds", StringComparison.OrdinalIgnoreCase))
            {
                seasonalIds = season switch
                {
                    Season.Spring => new[] { "(O)792" },
                    Season.Summer => new[] { "(O)793" },
                    Season.Fall => new[] { "(O)794" },
                    _ => Array.Empty<string>()
                };
            }

            return seasonalIds == null ? validIds.ToArray() :
                validIds.Where(id => seasonalIds.Contains(id, StringComparer.Ordinal)).ToArray();
        }

        /// <summary>現在のゲームデータでも石・雑草・小枝として破壊できる通常Objectか確認します。</summary>
        internal static bool IsSupported(SObject obj, string id) =>
            id.StartsWith("(O)", StringComparison.Ordinal) &&
            string.Equals(obj.QualifiedItemId, id, StringComparison.Ordinal) &&
            (obj.IsBreakableStone() || obj.IsWeeds() || obj.IsTwig());

        /// <summary>登録IDが現在のゲームデータで破壊可能なObjectとして生成できるか確認します。</summary>
        internal static bool IsSupportedId(string id) =>
            ItemRegistry.GetData(id) is { IsErrorItem: false } &&
            ItemRegistry.Create(id, allowNull: true) is SObject obj && IsSupported(obj, id);
    }
}
