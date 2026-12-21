# Custom Objects（オブジェクトの生成・追加ドロップ） (v2.1.8)

← [Modder Guide](ModderGuide.md) | [README](../README.md)

T's Core 2.1.2で追加した2つのContent Patcher用Data Assetを、2.1.4、2.1.5、2.1.8でさらに拡張しました。

- `TsCore/CustomObjectSpawns`：指定した範囲に破壊可能Object・採取物・樽・木箱・収納箱・宝箱・BigCraftable設備・大型障害物を毎日、または一度限り生成します。
- `TsCore/CustomObjectDrops`：対象Objectの破壊時に追加アイテムをドロップさせます。

2つの機能は独立しており、TsCoreで生成したもの以外の対応Objectにも追加ドロップを設定できます。C#コードは不要です。2.1.2から利用できる基本機能に加え、本ページの2.1.4の追加機能を使用するContent PackではmanifestのT's Core依存関係に `MinimumVersion: "2.1.4"` を設定してください。2.1.5の追加機能を使用する場合は `MinimumVersion: "2.1.5"` を設定してください。

2.1.8の追加機能を使用する場合は依存関係の `MinimumVersion: "2.1.8"` を指定してください。

## 目次

- [CustomObjectSpawns](#customobjectspawns)
    - [生成物のリセット](#scheduled-resets)
    - [採取物の生成](#forage-spawning)
    - [破壊可能な樽・木箱](#breakable-containers)
    - [収納箱・宝箱](#chests)
    - [BigCraftable設備と回収保護](#equipment-spawning)
    - [大型障害物の生成](#resource-clumps)
    - [一度限りの生成](#one-time-spawning)
- [CustomObjectDrops](#customobjectdrops)
- [対応Object名称](#supported-object-names)
- [雑草の季節別生成](#seasonal-weeds)

<a id="customobjectspawns"></a>

## CustomObjectSpawns

毎朝、Content Patcherの通常の日付更新後に現在の定義を取得して生成処理を行います。マルチプレイではホストのメイン画面のみで生成します。生成時に既存Objectを削除・上書きすることはありません（下記の採取物の就寝時削除はオプションです）。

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
| `SpawnOnce` | `false` | 1個以上生成できた最初の日だけ生成。定義ID・Location単位で履歴を保存します（v2.1.4）。 |
| `ResetTiming` | `None` | 生成物のリセット時期。Item個別設定で上書き可能（v2.1.8）。 |
| `Areas` | 必須 | 1つ以上のエリア定義。リスト順に処理します。 |

### エリアのプロパティ（`Areas`）

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `StartX`, `StartY`, `EndX`, `EndY` | Backレイヤー全体 | 両端を含む長方形のタイル座標。4つすべてを指定するか、すべて省略します。マップ外は切り詰め、逆順や空範囲は無視します。 |
| `AllowedTileTypes` | All | 許可するBackレイヤーの `Type` のリスト。`All` は全Type、`None` はType未設定を許可します。省略または `null` は全Type、空リストは許可なしです。`All` 以外のTypeの比較は大文字・小文字を区別します。 |
| `AllowWaterTiles` | `false` | 歩行可能な水タイルへの生成を許可（v2.1.8）。 |
| `IgnoreFrontLayers` | なし | 生成判定から除外する装飾レイヤーの正確な名称（v2.1.4）。 |
| `RemoveForageAtDayEnd` | `false` | 旧方式の未回収採取物の就寝時削除。互換性のため維持。新規設定では `ResetTiming: "Daily"` を推奨。 |
| `ContainerDrops` | 通常ドロップ | 樽・木箱ごとの独立抽選ドロップリスト（v2.1.4）。 |
| `MaxCount` | 上限なし | エリア内の対象Objectの合計現存数上限。 |
| `SpawnAmounts` | 必須 | 1日に新しく生成を試みる個数のウェイト抽選候補。 |
| `Items` | 必須 | 生成するObjectのウェイト抽選候補。1個ごとに抽選します。 |

### 生成数・Itemのプロパティ

| リスト | プロパティ | 省略時 | 説明 |
|---|---|---|---|
| `SpawnAmounts` | `Amount` | `0` | 新たに生成を試みる個数（0以上）。`0` はそのエリアで当日生成しません。 |
| `SpawnAmounts` | `Weight` | `1` | 相対抽選ウェイト。 |
| `Items` | `Item` | `ForageItemId` と排他 | [対応Object名称](#supported-object-names)の個別・グループ名称、または下記の樽・木箱・箱の生成専用名称。2.1.5ではBigCraftableの完全修飾ID（`(BC)ID`）と大型障害物の名称も使用できます。 |
| `Items` | `ForageItemId` | `Item` と排他 | 採取物として生成するObjectの完全修飾ID（v2.1.4）。 |
| `Items` | `ChestContents` | 収納箱は空 | 箱の初期内容物。宝箱はv2.1.8からウェイトで1種類を抽選。 |
| `Items` | `PreventRemoval` | `false` | 生成したBigCraftable設備・箱をツールでの回収・爆発による破壊から保護します（v2.1.5）。 |
| `Items` | `CanBreakAfterOpen` | `false` | TreasureChestの開封後の破壊を許可（v2.1.4）。 |
| `Items` | `LightUntilOpened` | `0` | 未開封時のみ点灯するライトの種類番号（v2.1.8）。 |
| `Items` | `ResetTiming` | 定義全体を継承 | 個別のリセット時期。Noneで対象外。 |
| `Items` | `Weight` | `1` | 名称単位の相対抽選ウェイト。グループ内の各ID単位ではありません。 |
| `Items` | `MaxCount` | 上限なし | エリア内のこの名称に対応する全IDの合計現存数上限。 |

`Weight` は0以上の有限数で、`0` は抽選対象外です。合計を100にする必要はありません。上記の `SpawnAmounts` のウェイト20/50/30では、生成なし20%、2個の生成を試みる確率50%、4個の生成を試みる確率30%です。抽選には有効な正のウェイトを持つ候補が必要です。グループ指定時は先に名称を抽選し、その後、生成可能なIDを均等抽選します。同一エリア内の重複名称は最初に受理された名称以降を無視します。

`MaxCount` は1日あたりの生成数ではなく、対象Objectの現存数の上限です。省略または `null` で上限なし、`0` で該当範囲への追加生成を行いません。対応IDの現存Objectは生成元や季節を問わずカウントします。同じ定義内でエリアや個別名称・グループ名称が重複する場合、物理的なObjectを重複計上せず、該当するすべての上限を維持します。別の定義IDはそれぞれ独立して処理されます。既に上限を超えていても現存Objectは削除しません。空きタイルや生成可能な候補が足りなければ、実際の生成数は抽選された個数より少なくなる場合があります。

### 生成可能なタイル

`Back` レイヤーにタイルが必要です。`Back2`、`Back-1` などの数字付きBack系レイヤーは許可しますが、通常はそれ以外のレイヤーにタイルがある位置を除外します。`IgnoreFrontLayers` に正確なレイヤー名（大文字・小文字を区別）を指定した場合、`Front`・`AlwaysFront` で始まるレイヤーは全生成候補について、`Buildings2`・`Buildings7` など数字付きBuildingsレイヤーは採取物候補についてのみ、このレイヤー判定から除外します。通常の `Buildings` は除外できません。

BackのType条件、水面（`AllowWaterTiles: true` の場合を除く）、通行不可タイル、既存Object、TerrainFeature、ResourceClump、占有タイル、BigCraftableの拡張当たり判定は引き続き適用されます。対象Locationが存在しない場合やBackレイヤーがない場合はスキップします。通常の木などTerrainFeatureの生成には対応していません。2.1.5からは下記の大型障害物（ResourceClump）にも対応しています。

<a id="scheduled-resets"></a>

### 生成物のリセット・水タイルへの生成（v2.1.8）

`ResetTiming` は定義全体（`Areas` の外側）に指定し、`Items` 内の各候補で個別に上書きできます。

| 値 | 次回リセット |
|---|---|
| `None` | リセットなし（デフォルト） |
| `Daily` | 翌日 |
| `Weekly` または `Monday` | 次の月曜日 |
| `Tuesday` ～ `Sunday` | 次の指定曜日 |
| `Monthly` または `Seasonal` | 次の季節の1日 |

大文字・小文字は区別しません。リセット当日に生成されたものは次の周期まで残ります。`SpawnOnce: true` が優先され、リセットは無効になります。生成成功時に期限を記録してセーブに保存し、期限日の前夜に元の位置に残っている対象のみを削除します。既存の無関係なObjectや回収後の別の設置物は削除しません。通常の破壊処理を実行しないためドロップは発生しません。その後は通常の生成数・ウェイト・上限に従って生成され、再生成が保証されるわけではありません。

**注意：** 収納箱や設備をリセットすると中身も失われるため、プレイヤーが収納や加工に使用する候補は `ResetTiming: "None"` にしてください。設定変更は既に記録された期限に遡って適用されません。旧 `RemoveForageAtDayEnd` は互換性のため維持していますが、新方式を使う場合は旧設定を省略してください。

`TsCore/CustomObjectSpawns` へのEditDataパッチの `Entries` 内に記述する例：

```json
"Example.Mod_CaveReset": {
    "Location": "Custom_ExampleCave",
    "ResetTiming": "Daily",
    "Areas": [
        {
            "StartX": 5, "StartY": 5, "EndX": 10, "EndY": 10,
            "AllowWaterTiles": true,
            "SpawnAmounts": [{ "Amount": 3 }],
            "Items": [
                { "Item": "Stone", "Weight": 8 },
                { "ForageItemId": "(O)16", "Weight": 2, "ResetTiming": "Weekly" }
            ]
        }
    ]
}
```

`AllowWaterTiles` はエリア単位で指定します。水タイルの除外だけを解除し、通行・レイヤー・重複等の判定は維持されます。ドロップの水没を防止するには、対象のBackタイルに別途 `TsCorePreventDebrisSinking: T` を指定してください（[Map Properties](ModderGuide_MapProperties.md#tscorepreventdebrissinking)）。

<a id="forage-spawning"></a>

### 採取物の生成（v2.1.4）

`Item` の代わりに `ForageItemId` を指定すると、拾うことのできるObjectを生成できます。ゲームデータに登録されている有効な、`(O)` から始まる完全修飾IDを指定します（対応するカスタムObjectも可）。1つの候補に両方を指定することはできません。採取物として生成され、拾うことができます。収納用アイテムの設置や任意のBigCraftableの設置機能ではありません。

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveForage": {
            "Location": "Custom_ExampleCave",
            "ResetTiming": "Daily",
            "Areas": [
                {
                    "StartX": 5,
                    "StartY": 5,
                    "EndX": 10,
                    "EndY": 8,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "IgnoreFrontLayers": [
                        "Front2",
                        "Buildings2"
                    ],
                    "MaxCount": 1,
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "ForageItemId": "(O)16",
                            "Weight": 1
                        },
                        {
                            "ForageItemId": "(O)18",
                            "Weight": 1
                        }
                    ]
                }
            ]
        }
    }
}
```

この例では、エリア内に最大1個の採取物が存在するように、野生のワサビとラッパスイセンから等確率で生成します。`ResetTiming: "Daily"` により残った生成物を就寝時に取り除き、翌日の生成時に再抽選します。旧 `RemoveForageAtDayEnd` も互換性のため利用できます。

<a id="breakable-containers"></a>

### 破壊可能な樽・木箱（v2.1.4）

`Items[].Item` に `MineBarrel` または `MineCrate` を指定すると、鉱山風の破壊可能な樽・木箱を生成します。ゲーム上では同じObject IDですが、現存数の上限判定では外見ごとに区別します。セーブ・再ロード後も外見、耐久値、破壊時の挙動を維持します。

`ContainerDrops` は個々のItemsではなくエリアに指定します。樽・木箱を1個生成するごとに各項目を独立して抽選するため、複数の報酬が入ることも、何も入らないこともあります。抽選結果は保存され、ツールや爆発で破壊された際に一度だけ放出されます。

| プロパティ | 省略時 | 説明 |
|---|---|---|
| `ItemId` | 必須 | 有効なアイテムID（完全修飾IDを推奨）。 |
| `Amount` | `1` | 正の個数。 |
| `Chance` | `1` | 0～1の独立した抽選確率（相対ウェイトではありません）。 |

`ContainerDrops` を省略または `null` にするとゲーム標準のコンテナドロップになります。空リストを明示するとドロップなしになります。このリストを指定すると樽・木箱の通常のドロップ抽選を置き換えます。対応する通常の破壊可能Objectにドロップを追加する `CustomObjectDrops` とは異なります。不正なContainerDrops項目がある場合はエリア全体が無効になります。

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveContainers": {
            "Location": "Custom_ExampleCave",
            "Areas": [
                {
                    "StartX": 12,
                    "StartY": 5,
                    "EndX": 16,
                    "EndY": 8,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "MaxCount": 4,
                    "SpawnAmounts": [
                        {
                            "Amount": 2
                        }
                    ],
                    "ContainerDrops": [
                        {
                            "ItemId": "(O)388",
                            "Amount": 5,
                            "Chance": 1
                        },
                        {
                            "ItemId": "(O)390",
                            "Amount": 3,
                            "Chance": 0.25
                        }
                    ],
                    "Items": [
                        {
                            "Item": "MineBarrel",
                            "Weight": 1
                        },
                        {
                            "Item": "MineCrate",
                            "Weight": 1
                        }
                    ]
                }
            ]
        }
    }
}
```

この例では、樽・木箱の各個体に木材5個が必ず入り、さらに25%の確率で石3個が入ります。定義を変更しても、既に生成済みの樽・木箱の中身は再抽選されません。

<a id="chests"></a>

### 収納箱・宝箱（v2.1.4）

生成専用の名称として、`Items[].Item` に以下を指定できます。

| 名称 | 種類 / ID |
|---|---|
| `Chest` | 木のチェスト、`(BC)130` |
| `StoneChest` | 石のチェスト、`(BC)232` |
| `BigChest` | 大きなチェスト、`(BC)BigChest` |
| `BigStoneChest` | 大きな石のチェスト、`(BC)BigStoneChest` |
| `TreasureChest` | 鉱山風の一度限りの報酬箱 |

`ChestContents` は箱のItem候補ごとに指定します。各要素に有効な完全修飾 `ItemId` と正の `Amount`（省略時1）を指定します。通常の収納箱は複数の内容物や空の状態に対応し、バニラの収納容量内に収まる必要があります。スタック上限に応じて分割されます。収納や操作はバニラの箱と同じです。

`TreasureChest` はv2.1.8から複数の報酬候補に対応し、生成時に1種類を抽選します（各候補の個数は1スタック以内）。操作すると収納UIを開かず、鉱山の進捗にも影響を与えず、掲げ入手の演出で報酬を一度だけ受け取れます。インベントリに入らない場合は報酬が箱に残ります。開封済みの見た目はセーブ・再ロード後も維持され、アイテムを投入することはできません。

宝箱はデフォルトで破壊できません。`CanBreakAfterOpen: true` にすると、報酬を受け取った後に限り強打系ツールや爆発で破壊できます。箱自体はアイテムとしてドロップしません。元の定義とエリアを照合できる場合、Data Assetの変更時、ロード時、毎朝に生成済み宝箱の破壊可否も同期されます。定義IDとAreasの並び順は維持してください。Content Patcherの `When` 条件などで定義が存在しない場合は保存済みの設定を維持します。設定変更による開封済みの箱の補充や報酬の置き換えは行いません。

#### 報酬のウェイト抽選と未開封ライト（v2.1.8）

`ChestContents[].Weight` は省略時1、有限の0以上の相対ウェイトを指定します。0は抽選対象外で、正のウェイトの候補が1つ以上必要です。開封時ではなく箱の生成時に1種類を選びます。`Amount` は選ばれた報酬の個数です。普通の収納箱ではこのウェイトは使いません。`LightUntilOpened` にはバニラのマッププロパティ `Light` と同じライトの種類番号を指定します。有効な種類番号は1、2、4～10です。省略または0で点灯しません。報酬取得時に消灯し、既存の対応する宝箱にも設定を同期しますが、内容物は補充しません。

Itemの例（金鉱石90%、ダイヤモンド10%）：

```json
{
    "Item": "TreasureChest",
    "CanBreakAfterOpen": true,
    "LightUntilOpened": 1,
    "ChestContents": [
        { "ItemId": "(O)384", "Amount": 5, "Weight": 90 },
        { "ItemId": "(O)72", "Amount": 1, "Weight": 10 }
    ]
}
```

```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_CaveRewards": {
            "Location": "Custom_ExampleCave",
            "SpawnOnce": true,
            "Areas": [
                {
                    "StartX": 20,
                    "StartY": 5,
                    "EndX": 20,
                    "EndY": 5,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "BigStoneChest",
                            "ChestContents": [
                                {
                                    "ItemId": "(BC)163",
                                    "Amount": 4
                                },
                                {
                                    "ItemId": "(O)388",
                                    "Amount": 10
                                }
                            ]
                        }
                    ]
                },
                {
                    "StartX": 22,
                    "StartY": 5,
                    "EndX": 22,
                    "EndY": 5,
                    "AllowedTileTypes": [
                        "All"
                    ],
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "TreasureChest",
                            "ChestContents": [
                                {
                                    "ItemId": "(O)72",
                                    "Amount": 1
                                }
                            ],
                            "CanBreakAfterOpen": true
                        }
                    ]
                }
            ]
        }
    }
}
```

この例では、熟成ダル4個と木材10個入りの大きな石のチェストと、ダイヤモンド1個入りの宝箱を別々の固定タイルに生成しようとします。`SpawnOnce` を設定しているため、それぞれの箱について設置場所が埋まっている場合も個別に再試行させたいときは、定義IDを分けてください。

<a id="equipment-spawning"></a>

### BigCraftable設備と回収保護（v2.1.5）

`Items[].Item` にゲームデータに登録済みのBigCraftableの完全修飾ID（例：溶鉱炉の `(BC)13`）を指定できます。通常の設置済み設備として生成されます。収納箱・宝箱の初期内容物を設定する場合は、上記の専用名称と `ChestContents` を使用してください。

`PreventRemoval: true` を指定すると、生成した設備・収納箱・宝箱をツールでの回収や爆発による破壊から保護します。設備の通常の使用や収納箱の開閉・出し入れは可能です。省略時は `false` で、従来の挙動を維持します。宝箱では `CanBreakAfterOpen: true` でも保護が優先されます。果樹、通常の破壊可能Object、採取物、樽・木箱、ResourceClumpには適用されません。

保護設定はセーブ読込後、Data Asset更新後、毎朝の生成処理前に、生成元を照合できる既存設備にも反映します。 `false` に戻しても設備の内容物・稼働状態・位置・生成履歴は維持されます。定義ID・Areasの並び順・対象ID・範囲を維持してください。定義が無効・削除されている場合や対応が一意に確定できない場合には保存済みの状態を維持します。

旧版やFTM等で配置済みの固定設備についても、`SpawnOnce: true`、1エリア、1 Item、StartとEndが同一座標で、IDと座標が一意に一致する場合は移行できます。生成履歴のない設備は保護を指定した場合などに限り移行され、移行後は再生成されません。意図しない設備の取り込みを避けるため、固定座標には対象設備を指定してください。

次のEditDataパッチは固定位置に回収不可の溶鉱炉を生成します。


```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_FixedFurnace": {
            "Location": "Custom_ExampleCave",
            "SpawnOnce": true,
            "Areas": [
                {
                    "StartX": 10,
                    "StartY": 5,
                    "EndX": 10,
                    "EndY": 5,
                    "SpawnAmounts": [
                        {
                            "Amount": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "(BC)13",
                            "PreventRemoval": true
                        }
                    ]
                }
            ]
        }
    }
}
```

<a id="resource-clumps"></a>

### 大型障害物の生成（v2.1.5）

`Items[].Item` に次の名称を指定できます（大文字・小文字は区別しません）。

| 名称 | 種類 |
|---|---|
| `Boulder` | 巨石 |
| `Stump` | 大きな切り株 |
| `HollowLog` | 大きな丸太 |
| `Meteorite` | 隕石 |

各障害物は2×2タイルのResourceClumpとして生成されます。左上の座標を基準とし、4タイルすべてがエリア内に収まり、BackのTypeやレイヤー、占有判定など通常の配置条件を満たす必要があります。既存Objectの上限と同様に、現存数の上限には同じ種類の既存ResourceClumpも含まれ、エリア別上限は左上座標で判定されます。破壊・ドロップはバニラの挙動に従います（`PreventRemoval` や `CustomObjectDrops` の対象外）。

以下の例では、Stoneタイルの範囲内に最大2個の巨石を配置し、毎朝0個または1個の生成を等確率で試みます。


```json
{
    "Action": "EditData",
    "Target": "TsCore/CustomObjectSpawns",
    "Entries": {
        "Example.Mod_Boulders": {
            "Location": "Custom_ExampleCave",
            "Areas": [
                {
                    "StartX": 40,
                    "StartY": 6,
                    "EndX": 66,
                    "EndY": 19,
                    "AllowedTileTypes": [
                        "Stone"
                    ],
                    "MaxCount": 2,
                    "SpawnAmounts": [
                        {
                            "Amount": 0,
                            "Weight": 1
                        },
                        {
                            "Amount": 1,
                            "Weight": 1
                        }
                    ],
                    "Items": [
                        {
                            "Item": "Boulder"
                        }
                    ]
                }
            ]
        }
    }
}
```

<a id="one-time-spawning"></a>

### 一度限りの生成（v2.1.4）

`SpawnOnce: true` は `Areas` の外側、定義単位で指定します。1個以上のObjectの配置に成功するまで毎朝生成を試みます。最初に配置に成功した日はその定義の全エリアを処理し、その後LocationのmodDataに定義キーごとの生成履歴を保存します。翌日以降は生成したObjectを回収・破壊しても再生成しません。1個も生成できなかった日は履歴を記録しません。個々のItemやエリアごとに1回の生成を保証する設定ではありません。

定義IDが異なれば履歴は独立します。意図しない一度限りの報酬の再生成を防ぐため、定義IDは維持してください。定義を一時的に無効にしたりオプションを切り替えたりしても履歴は消えません。`SpawnOnce: false`（省略時）では通常の上限を守りながら毎日生成を続けます。箱の初期内容物は新規生成時にのみ設定され、毎日の補充は行いません。

<a id="customobjectdrops"></a>

## CustomObjectDrops

対応する破壊可能Objectに追加ドロップを設定するData Assetです。バニラの通常ドロップを置き換えたり無効にしたりする機能ではなく、`CustomObjectSpawns` で生成したObject以外にも使用できます。v2.1.4で追加した樽・木箱の中身は `ContainerDrops`、収納箱・宝箱の内容物は `ChestContents` を使用して指定します。これらの生成専用名称、および2.1.5のBigCraftable・ResourceClumpは `CustomObjectDrops` の対象ではありません。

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

通常の破壊可能Objectについて、`Items[].Item` と `Object` には以下の**T's Core独自の名称**を使用します。樽・木箱・箱・BigCraftable・大型障害物の生成専用名称やIDについては上記の各節を参照してください。大文字・小文字は区別しません。翻訳された表示名や任意のItemIdではありません。表のIDは参照用です。使用時に現在のゲームデータで破壊可能な石・雑草・小枝のObjectであることを検証し、無効なIDは除外します。カリコの卵鉱脈は対象外です。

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
