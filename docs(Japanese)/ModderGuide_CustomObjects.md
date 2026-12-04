# Custom Objects（オブジェクトの生成・追加ドロップ） (v2.1.2)

← [Modder Guide](ModderGuide.md) | [README](../README.md)

T's Core 2.1.2では、破壊可能なObjectに関する2つのContent Patcher用Data Assetを追加しました。

- `TsCore/CustomObjectSpawns`：指定した範囲に破壊可能なObjectを毎日生成します。
- `TsCore/CustomObjectDrops`：対象Objectの破壊時に追加アイテムをドロップさせます。

2つの機能は独立しており、TsCoreで生成したもの以外の対応Objectにも追加ドロップを設定できます。C#コードは不要です。Content PackのmanifestではT's Core v2.1.2以降を必須にしてください。

## 目次

- [CustomObjectSpawns](#customobjectspawns)
- [CustomObjectDrops](#customobjectdrops)
- [対応Object名称](#supported-object-names)
- [雑草の季節別生成](#seasonal-weeds)

<a id="customobjectspawns"></a>

## CustomObjectSpawns

毎朝、Content Patcherの通常の日付更新後に現在の定義を取得して生成処理を行います。マルチプレイではホストのメイン画面のみで生成します。この機能によって既存Objectを削除・上書きすることはありません。

### Content Patcherでの登録例

`content.json`（またはInclude先のJSON）の `Changes` に以下の `EditData` パッチを追加します。例の定義ID、Location内部名、座標は自分のModに合わせて変更してください。定義IDは他のContent Packと重複しないようにします。

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_RiverSpawns": {
            "Location": "Custom_ExampleRiver",
            "MaxCount": 20,
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 12,
                    "AllowedTileTypes": [
                        "Dirt",
                        "Grass"
                    ],
                    "MaxCount": 12,
                    "SpawnAmounts": [
                        {
                            "Amount": 0,
                            "Weight": 20
                        },
                        {
                            "Amount": 2,
                            "Weight": 50
                        },
                        {
                            "Amount": 4,
                            "Weight": 30
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Stone",
                            "Weight": 60
                        },
                        {
                            "Item": "ClayNode",
                            "Weight": 25,
                            "MaxCount": 4
                        },
                        {
                            "Item": "Weeds",
                            "Weight": 15
                        }
                    ]
                },
                {
                    "StartX": 22,
                    "StartY": 5,
                    "EndX": 26,
                    "EndY": 10,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "MaxCount": 8,
                    "SpawnAmounts": [
                        {
                            "Amount": 2
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Twig"
                        }
                    ]
                }
            ]
        }
    }
}
```

### 定義のプロパティ

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `Location` | 必須 | 対象Locationの内部名。Map Assetのパスや翻訳された表示名ではありません。 |
| `MaxCount` | 上限なし | この定義の全エリアの有効な `Items` に対応するIDのLocation全体での現存数上限。範囲外のObjectも含みます。 |
| `Areas` | 必須 | 1つ以上のエリア定義。リスト順に処理します。 |

### エリアのプロパティ（`Areas`）

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `StartX`, `StartY`, `EndX`, `EndY` | Backレイヤー全体 | 両端を含む長方形のタイル座標。4つすべてを指定するか、すべて省略します。マップ外は切り詰め、逆順や空範囲は無視します。 |
| `AllowedTileTypes` | All | 許可するBackレイヤーの `Type` のリスト。`All` は全Type、`None` はType未設定を許可します。省略または `null` は全Type、空リストは許可なしです。`All` 以外のTypeの比較は大文字・小文字を区別します。 |
| `MaxCount` | 上限なし | エリア内の対象Objectの合計現存数上限。 |
| `SpawnAmounts` | 必須 | 1日に新しく生成を試みる個数のウェイト抽選候補。 |
| `Items` | 必須 | 生成するObjectのウェイト抽選候補。1個ごとに抽選します。 |

### 生成数・Itemのプロパティ

| リスト | プロパティ | 省略時 | 説明 |
|---|---|---|---|
| `SpawnAmounts` | `Amount` | `0` | 新たに生成を試みる個数（0以上）。`0` はそのエリアで当日生成しません。 |
| `SpawnAmounts` | `Weight` | `1` | 相対抽選ウェイト。 |
| `Items` | `Item` | 必須 | [対応Object名称](#supported-object-names)の個別名称またはグループ名称。QualifiedItemIdではありません。 |
| `Items` | `Weight` | `1` | 名称単位の相対抽選ウェイト。グループ内の各ID単位ではありません。 |
| `Items` | `MaxCount` | 上限なし | エリア内のこの名称に対応する全IDの合計現存数上限。 |

`Weight` は0以上の有限数で、`0` は抽選対象外です。合計を100にする必要はありません。上記の `SpawnAmounts` のウェイト20/50/30では、生成なし20%、2個の生成を試みる確率50%、4個の生成を試みる確率30%です。抽選には有効な正のウェイトを持つ候補が必要です。グループ指定時は先に名称を抽選し、その後、生成可能なIDを均等抽選します。同一エリア内の重複名称は最初に受理された名称以降を無視します。

`MaxCount` は1日あたりの生成数ではなく、対象Objectの現存数の上限です。省略または `null` で上限なし、`0` で該当範囲への追加生成を行いません。対応IDの現存Objectは生成元や季節を問わずカウントします。同じ定義内でエリアや個別名称・グループ名称が重複する場合、物理的なObjectを重複計上せず、該当するすべての上限を維持します。別の定義IDはそれぞれ独立して処理されます。既に上限を超えていても現存Objectは削除しません。空きタイルや生成可能な候補が足りなければ、実際の生成数は抽選された個数より少なくなる場合があります。

### 生成可能なタイル

`Back` レイヤーにタイルが必要です。`Back2`、`Back-1` などの数字付きBack系レイヤーは許可しますが、それ以外のレイヤー（`Buildings`、`Front`、`AlwaysFront` など）にタイルがある位置は除外します。BackのType条件も適用されます。水面、通行不可タイル、既存Object、TerrainFeature、ResourceClump、占有タイル、BigCraftableの拡張当たり判定も除外します。対象Locationがゲーム内に存在しない場合やBackレイヤーがない場合はスキップします。この機能は任意のアイテムの設置機能ではありません。登録された破壊可能な石・雑草・小枝のObjectのみ、実行時の検証を通過した場合に生成できます。TerrainFeatureやResourceClumpとして扱われる木・大きな切り株・丸太・巨石などには対応していません。

<a id="customobjectdrops"></a>

## CustomObjectDrops

対応する破壊可能Objectに追加ドロップを設定するData Assetです。バニラの通常ドロップを置き換えたり無効にしたりする機能ではなく、`CustomObjectSpawns` で生成したObject以外にも使用できます。

### Content Patcherでの登録例

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectDrops",
    "Entries": {
        "Example.Mod_ClayNodeDrops": {
            "Location": "Custom_ExampleRiver",
            "Object": "ClayNode",
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 12
                }
            ],
            "DropOptions": [
                {
                    "Amount": 0,
                    "Weight": 60
                },
                {
                    "ItemId": "(O)330",
                    "Amount": 1,
                    "Weight": 30
                },
                {
                    "ItemId": "(O)330",
                    "Amount": 2,
                    "Weight": 10
                }
            ]
        }
    }
}
```

指定した範囲内で `ClayNode` を破壊した際、追加の粘土（`(O)330`）が1個出る確率30%、2個出る確率10%、追加ドロップなし60%となります。通常のドロップも発生します。

### 定義のプロパティ

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `Location` | 全Location | 任意のLocation内部名（NameまたはNameOrUniqueName、大文字・小文字を区別しない）。 |
| `Object` | 必須 | 対応する個別名称またはグループ名称。QualifiedItemIdではありません。グループは季節を問わず対応する全IDが対象です。 |
| `Areas` | Location全体 | 任意の長方形リスト。`StartX`, `StartY`, `EndX`, `EndY` の4座標をすべて指定し、開始座標は終了座標以下にします（両端を含む）。空リストは対象なしです。 |
| `DropOptions` | 必須 | 追加ドロップのウェイト抽選候補。破壊1回につき一致する各定義で1候補を抽選します。 |

### ドロップ候補のプロパティ（`DropOptions`）

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `ItemId` | `Amount` が1以上なら必須 | ドロップする実際のアイテムID（QualifiedItemIdを推奨）。`Object` と異なり、対応Object名称ではありません。 |
| `Amount` | `1` | 個数（0以上）。`0` は追加ドロップなしで、`ItemId` は省略可能です。 |
| `Weight` | `1` | 0以上の有限の相対抽選ウェイト。`0` は抽選対象外。 |

一致する定義ごとに独立して抽選するため、複数の定義から追加ドロップが発生する場合があります。同じ定義内の範囲が重複しても抽選は1回だけです。無効な候補を除外し、有効な正のウェイトを正規化します。破壊したObjectのタイルに通常のアイテムDebrisとして出現し、必要に応じて最大スタック数で分割します。

対象となる破壊経路は、バニラの石・鉱脈の破壊処理、工具による雑草・小枝の破壊成功、爆発によって実際に消滅した対応Objectです。通常の拾い上げ、単純な配置解除、ResourceClumpの除去では発生しません。マルチプレイでは通常破壊を実行したローカルプレイヤーまたは爆発処理の実行権限に基づいて重複ドロップを防ぎます。バニラの設置爆弾はホスト側で処理されます。

<a id="supported-object-names"></a>

## 対応Object名称

`Items[].Item` と `Object` には以下の**T's Core独自の名称**を使用します。大文字・小文字は区別しません。翻訳された表示名や任意のItemIdではありません。表のIDは参照用です。使用時に現在のゲームデータで破壊可能な石・雑草・小枝のObjectであることを検証し、無効なIDは除外します。カリコの卵鉱脈は対象外です。

### 個別名称

| 名称 | QualifiedItemId |
|---|---|
| `ClayNode` | `(O)818` |
| `CopperNode` | `(O)751` |
| `IronNode` | `(O)290` |
| `GoldNode` | `(O)764` |
| `IridiumNode` | `(O)765` |
| `RadioactiveNode` | `(O)95` |
| `VolcanoCopperNode` | `(O)849` |
| `VolcanoIronNode` | `(O)850` |
| `VolcanoGoldNode` | `(O)VolcanoGoldNode` |
| `DiamondNode` | `(O)2` |
| `RubyNode` | `(O)4` |
| `JadeNode` | `(O)6` |
| `AmethystNode` | `(O)8` |
| `TopazNode` | `(O)10` |
| `EmeraldNode` | `(O)12` |
| `AquamarineNode` | `(O)14` |
| `GemNode` | `(O)44` |
| `MysticNode` | `(O)46` |
| `GeodeNode` | `(O)75` |
| `FrozenGeodeNode` | `(O)76` |
| `MagmaGeodeNode` | `(O)77` |
| `OmniGeodeNode` | `(O)819` |
| `MusselNode` | `(O)25` |
| `DryBush` | `(O)452` |
| `Stone_32` | `(O)32` |
| `Stone_34` | `(O)34` |
| `Stone_36` | `(O)36` |
| `Stone_38` | `(O)38` |
| `Stone_40` | `(O)40` |
| `Stone_42` | `(O)42` |
| `Stone_343` | `(O)343` |
| `Stone_450` | `(O)450` |
| `Stone_760` | `(O)760` |
| `Stone_762` | `(O)762` |
| `SnowyStone_48` | `(O)48` |
| `SnowyStone_50` | `(O)50` |
| `SnowyStone_52` | `(O)52` |
| `SnowyStone_54` | `(O)54` |
| `SnowyStone_56` | `(O)56` |
| `SnowyStone_58` | `(O)58` |
| `CoalStone_668` | `(O)668` |
| `CoalStone_670` | `(O)670` |
| `CoalStone_845` | `(O)845` |
| `CoalStone_846` | `(O)846` |
| `CoalStone_847` | `(O)847` |
| `BasicCoalNode_0` | `(O)BasicCoalNode0` |
| `BasicCoalNode_1` | `(O)BasicCoalNode1` |
| `VolcanoCoalNode_0` | `(O)VolcanoCoalNode0` |
| `VolcanoCoalNode_1` | `(O)VolcanoCoalNode1` |
| `FossilNode_1` | `(O)816` |
| `FossilNode_2` | `(O)817` |
| `CinderShardNode_1` | `(O)843` |
| `CinderShardNode_2` | `(O)844` |
| `Weeds_0` | `(O)0` |
| `Weeds_313` | `(O)313` |
| `Weeds_314` | `(O)314` |
| `Weeds_315` | `(O)315` |
| `Weeds_316` | `(O)316` |
| `Weeds_317` | `(O)317` |
| `Weeds_318` | `(O)318` |
| `Weeds_674` | `(O)674` |
| `Weeds_675` | `(O)675` |
| `Weeds_676` | `(O)676` |
| `Weeds_677` | `(O)677` |
| `Weeds_678` | `(O)678` |
| `Weeds_679` | `(O)679` |
| `Weeds_750` | `(O)750` |
| `Weeds_784` | `(O)784` |
| `Weeds_785` | `(O)785` |
| `Weeds_786` | `(O)786` |
| `Weeds_792` | `(O)792` |
| `Weeds_793` | `(O)793` |
| `Weeds_794` | `(O)794` |
| `IslandWeeds_882` | `(O)882` |
| `IslandWeeds_883` | `(O)883` |
| `IslandWeeds_884` | `(O)884` |
| `IceCrystal_1` | `(O)319` |
| `IceCrystal_2` | `(O)320` |
| `IceCrystal_3` | `(O)321` |
| `GreenRainWeeds_0` | `(O)GreenRainWeeds0` |
| `GreenRainWeeds_1` | `(O)GreenRainWeeds1` |
| `GreenRainWeeds_2` | `(O)GreenRainWeeds2` |
| `GreenRainWeeds_3` | `(O)GreenRainWeeds3` |
| `GreenRainWeeds_4` | `(O)GreenRainWeeds4` |
| `GreenRainWeeds_5` | `(O)GreenRainWeeds5` |
| `GreenRainWeeds_6` | `(O)GreenRainWeeds6` |
| `GreenRainWeeds_7` | `(O)GreenRainWeeds7` |
| `Twig_294` | `(O)294` |
| `Twig_295` | `(O)295` |

### グループ名称

| 名称 | 含まれる個別名称 |
|---|---|
| `Stone` | `Stone_32`, `Stone_34`, `Stone_36`, `Stone_38`, `Stone_40`, `Stone_42`, `Stone_343`, `Stone_450`, `Stone_760`, `Stone_762` |
| `SnowyStone` | `SnowyStone_48`, `SnowyStone_50`, `SnowyStone_52`, `SnowyStone_54`, `SnowyStone_56`, `SnowyStone_58` |
| `CoalStone` | `CoalStone_668`, `CoalStone_670`, `CoalStone_845`, `CoalStone_846`, `CoalStone_847`, `BasicCoalNode_0`, `BasicCoalNode_1`, `VolcanoCoalNode_0`, `VolcanoCoalNode_1` |
| `FossilNode` | `FossilNode_1`, `FossilNode_2` |
| `CinderShardNode` | `CinderShardNode_1`, `CinderShardNode_2` |
| `Weeds` | `Weeds_674`, `Weeds_675`, `Weeds_676`, `Weeds_677`, `Weeds_678`, `Weeds_679`, `Weeds_784`, `Weeds_785`, `Weeds_786` |
| `MineWeeds` | `Weeds_313`, `Weeds_314`, `Weeds_315` |
| `DeepMineWeeds` | `Weeds_316`, `Weeds_317`, `Weeds_318` |
| `MixedSeedWeeds` | `Weeds_792`, `Weeds_793`, `Weeds_794` |
| `DesertWeeds` | `Weeds_750` |
| `IslandWeeds` | `IslandWeeds_882`, `IslandWeeds_883`, `IslandWeeds_884` |
| `IceCrystal` | `IceCrystal_1`, `IceCrystal_2`, `IceCrystal_3` |
| `GreenRainWeeds` | `GreenRainWeeds_0`, `GreenRainWeeds_1`, `GreenRainWeeds_2`, `GreenRainWeeds_3`, `GreenRainWeeds_4`, `GreenRainWeeds_5`, `GreenRainWeeds_6`, `GreenRainWeeds_7` |
| `Twig` | `Twig_294`, `Twig_295` |

<a id="seasonal-weeds"></a>

## 雑草の季節別生成

`Weeds` と `MixedSeedWeeds` のグループ名称で生成する場合のみ、生成先Locationの季節に応じた外見を自動選択します。上限数のカウントと追加ドロップの判定には全季節のIDを使用します。

| グループ | 春 | 夏 | 秋 | 冬 |
|---|---|---|---|---|
| `Weeds` | `Weeds_674`, `Weeds_675`, `Weeds_784` | `Weeds_676`, `Weeds_677`, `Weeds_785` | `Weeds_678`, `Weeds_679`, `Weeds_786` | 生成なし |
| `MixedSeedWeeds` | `Weeds_792` | `Weeds_793` | `Weeds_794` | 生成なし |

個別名称や `IslandWeeds`、`MineWeeds`、`DeepMineWeeds`、`DesertWeeds`、`GreenRainWeeds`、その他のグループにはこの季節による絞り込みは適用されません。特定の外見を固定して生成したい場合は個別名称を指定します。この機能は季節が変わった際に既存の雑草の外見を変更・削除・置換するものではありません。

← [Modder Guideに戻る](ModderGuide.md)
