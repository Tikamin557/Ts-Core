# Custom Fish Areas（v2.1.6以降）

← [Modder Guideに戻る](ModderGuide.md)

`TsCore/CustomFishAreas` は、実際の水槽家具を配置せずに、マップ上の指定した長方形領域へ魚・底生生物・泡・水槽用装飾品を描画する機能です。水中の風景、大型水槽の窓、海底などの演出に利用できます。

バニラの水槽内描画を利用した表示専用機能です。設置・操作可能な水槽、釣り上げ可能な魚、プレイヤーが取得できるアイテム、釣り場を生成するものではありません。水タイルやマップの当たり判定も変更しません。実際の家具を拡張する [Custom Furniture](ModderGuide_CustomFurniture.md) とは別の機能です。

## 設定方法

Content Packの `manifest.json` で、T's Core **2.1.6以降** を必須にします。

```json
"Dependencies": [
  {
    "UniqueID": "Tikamin557.TsCore",
    "MinimumVersion": "2.1.6",
    "IsRequired": true
  }
]
```

Content Patcherの `EditData` で定義を登録します。各定義のキーは一意にし、自分のMod IDを接頭辞にすることを推奨します。対象Location・マップは別途用意してください。

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFishAreas",
  "Entries": {
    "{{ModId}}_Underwater": {
      "LocationName": "Custom_YourMod_Underwater",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "ExcludedAreas": [
        { "X": 10, "Y": 5, "Width": 3, "Height": 4 }
      ],
      "SpreadFloorDecorations": true,
      "SpreadBottomFish": true,
      "FishShadowMode": "RandomFollowFish",
      "FishShadowArea": { "X": 2, "Y": 8, "Width": 20, "Height": 6 },
      "Items": [
        { "ItemId": "(O)129", "Count": 5, "Condition": "SEASON spring fall" },
        { "ItemId": "(O)720", "Count": 3 },
        { "ItemId": "(O)717", "Count": 2 },
        { "ItemId": "(O)393", "Count": 4 }
      ]
    }
  }
}
```

`Custom_YourMod_Underwater` は対象Locationの内部名に変更してください。この例では、春・秋にカタクチイワシを表示し、エビ・カニ・サンゴも配置します。障害物用の侵入禁止領域と影の描画範囲も指定しています。

## 定義のプロパティ

| プロパティ | 型 / デフォルト | 説明 |
|------------|----------------|------|
| `LocationName` | 文字列（必須） | Locationの内部名または一意名。一時イベントマップの場合は後述の指定方法を参照してください。 |
| `FishArea` | 長方形（必須） | マップの絶対タイル座標による描画範囲。Width・Heightは正の値が必要です。 |
| `ExcludedAreas` | 長方形のリスト、`[]` | 魚・泡・影・装飾品の侵入禁止領域。 |
| `DrawLayer` | 文字列、`Default` | キャラクター・イベントアクターに対する描画順（v2.1.7以降）。後述の説明を参照してください。 |
| `SpreadFloorDecorations` | 真偽値、`false` | 装飾品を下端付近だけでなく、配置可能な範囲の縦方向に分散します。 |
| `SpreadBottomFish` | 真偽値、`false` | 底生生物ごとの海底基準位置を縦方向に分散します。 |
| `FishShadowMode` | 文字列、`Bottom` | 泳ぐ魚の影の描画方法。後述の説明を参照してください。 |
| `FishShadowArea` | 長方形、省略可能 | `RandomFollowFish` 専用の影の描画範囲。 |
| `Items` | アイテム定義のリスト、`[]` | 描画する魚・装飾品の定義。 |

### 座標の指定

`FishArea`、`ExcludedAreas`、`FishShadowArea` はすべて同じ形式で指定します。

```json
{ "X": 2, "Y": 2, "Width": 20, "Height": 12 }
```

- X/Yは左上の**マップの絶対タイル座標**です。他の長方形からの相対座標ではありません。
- Width/Heightはタイル数です。上の例はX=2～21、Y=2～13（両端を含む、20×12タイル）を対象とします。1タイルはゲーム内64ピクセルです。
- Custom Furnitureの実際の水槽の `FishArea` と異なり、テクスチャ上のピクセル座標ではありません。
- 同じLocationに複数の定義を作成でき、領域を重ねることもできます。それぞれの魚や装飾品・侵入禁止領域・影の設定は独立します。例えば泳ぐ魚と海底の生物を別の領域で管理できます。

<a id="drawlayer"></a>

### DrawLayer（描画順、v2.1.7）

領域ごとの定義に `DrawLayer` を指定することで、キャラクターや一時イベントアクターに対する描画順を変更できます。

| 設定値 | 動作 |
|--------|------|
| `Default` | デフォルト。v2.1.6と同じ通常の深度ソートによる描画順を維持します。 |
| `BehindCharacters` | 通常のワールド描画（World_Sorted）の内容より先に領域全体を描画し、キャラクターやイベントアクターの背面に配置します。 |
| `InFrontOfCharacters` | キャラクター・イベントアクター・通常のFrontレイヤーを含むWorld_Sortedの内容より後に領域全体を描画します。 |

未指定時は従来の動作を維持します。設定値の大文字・小文字は区別しません。不明な値は警告を出力し、`Default` として扱います。

泳ぐ魚・底生生物・装飾品・泡・影を含む定義全体に適用され、領域内の深度ソートは維持されます。実際の水槽家具には影響せず、TMXに新しいレイヤーを追加する機能でもありません。すべての設定で `TsCoreAlwaysFront` およびバニラの `AlwaysFront` より前に描画します。

例えば、一時イベントマップで海底の装飾品と泳ぐ魚を別々の定義にします。

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFishAreas",
  "Entries": {
    "{{ModId}}_Seabed": {
      "LocationName": "Custom_YourMod_UnderwaterEvent",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "DrawLayer": "BehindCharacters",
      "SpreadFloorDecorations": true,
      "Items": [ { "ItemId": "(O)393", "Count": 4 } ]
    },
    "{{ModId}}_SwimmingFish": {
      "LocationName": "Custom_YourMod_UnderwaterEvent",
      "FishArea": { "X": 2, "Y": 2, "Width": 20, "Height": 12 },
      "DrawLayer": "InFrontOfCharacters",
      "Items": [ { "ItemId": "(O)129", "Count": 5 } ]
    }
  }
}
```

潜水艦などのイベントアクターを海底の装飾品より前に、泳ぐ魚を潜水艦より前に描画できます。`DrawLayer` を使用する場合は T's Core **2.1.7以降** を必須にしてください。

### ExcludedAreas（侵入禁止領域）

潜水艦・岩・窓枠など、魚や装飾品を重ねたくない場所を1つ以上の長方形で指定します。

`FishArea` と重なる範囲のみが有効です。幅・高さが0以下の定義や重ならない定義は無視されます。魚はスプライトの推定描画範囲を考慮して侵入禁止領域を避け、接触する場合に移動方向を変えます。配置できる空きがない場合、該当する魚や装飾品が描画されないことがあります。禁止領域に入った泡を除去し、重なる影も非表示にします。

マップ自体の当たり判定やプレイヤーの移動は変更されません。ウナギなど大きな生物を描画する場合は、禁止領域の周囲に十分な余白を確保してください。

### Items（魚・装飾品）

| プロパティ | 型 / デフォルト | 説明 |
|------------|----------------|------|
| `ItemId` | 文字列（必須） | バニラの水槽に入れられるアイテムID。例：`(O)129` のようなQualified Item IDを推奨。 |
| `Count` | 整数、`1` | 描画する個体・個数。0以下は無視されます。 |
| `Condition` | 文字列、省略可能 | 任意のGame State Query。条件を満たす場合だけ対象になります。 |

バニラの水槽に入れられると判定される魚・装飾品が対象です。不明なIDや非対応アイテムは警告を出力してスキップします。通常の水槽の収容上限は適用されませんが、描画負荷を考慮して数量を設定してください。装飾品は重なることがあります。

Game State Queryはローカルプレイヤーと実際の描画対象Locationをコンテキストとして評価します（一時イベントマップでも同様）。`Condition` が空欄または未指定なら常に有効です。領域生成時と、ゲーム内の日付・時刻が変化した際に再評価し、有効なアイテムのリストが変化した領域だけを再生成します。毎フレーム評価するわけではありません。アセット変更やLocation移動時にも再生成します。

アイテムリストで季節ごとに魚を切り替える例：

```json
[
  { "ItemId": "(O)129", "Count": 5, "Condition": "SEASON spring fall" },
  { "ItemId": "(O)130", "Count": 3, "Condition": "SEASON summer winter" },
  { "ItemId": "(O)393", "Count": 2 }
]
```

### FishShadowMode（魚の影）

| 設定値 | 動作 |
|--------|------|
| `Bottom` | デフォルト。バニラの水槽と同様、領域下端を基準に影を描画します。 |
| `FollowFish` | 泳ぐ魚に一定の下方向の距離（ゲーム内32ピクセル）で影を追従させ、描画領域内に収めます。 |
| `RandomFollowFish` | 泳ぐ魚ごとに異なるランダムな下方向の距離（ゲーム内16～96ピクセル）で影を追従させます。影の範囲指定がなければ描画領域内に収めます。 |
| `None` | 泳ぐ魚の影を非表示にします。 |

底生生物は `None` の場合も自身の影を維持し、`SpreadBottomFish` が有効なら分散後の基準位置に合わせます。すべてのモードで侵入禁止領域も考慮します。不明なモードは `Bottom` として扱います。

#### FishShadowArea（影の描画範囲）

`RandomFollowFish` の場合のみ使用されます。影を描画したい領域（海底など）をマップの絶対タイル座標で指定できます。

魚ごとに範囲内の縦方向の基準位置がランダムに決まります。横方向は魚に追従し、魚の下に影が位置するよう必要に応じて下方向へ補正します。影の画像全体が範囲内に収まり、かつ魚より下に描画できる場合だけ表示されます。この長方形は `FishArea` 内に限定されません。切り詰め後の侵入禁止領域に影が重なる場合も非表示になります。

未指定の場合は通常のランダムな距離で追従します。不正な範囲の場合は警告を出力し、同様の動作へ戻ります。

## 一時イベントマップへの対応

バニラのイベントで一時マップを使用する場合は、`LocationName` に内部名の `Temp` ではなく、**先頭の `Maps/` を除いた実際のマップアセット名**を指定します。

例：`Maps/Custom_YourMod_UnderwaterEvent` を使用する場合は `"LocationName": "Custom_YourMod_UnderwaterEvent"` と指定します。マップのロードやイベントでの使用は別途設定してください。通常のLocationでは、マップアセット名ではなくLocationの内部名（または一意名）を使用します。

Location移動時、一時マップ切り替え時、Content Patcherによるアセット変更時に描画領域を生成・更新します。現在の描画対象Locationのみを管理し、家具としてセーブデータには保存しません。

## 描画順・マップ制作

デフォルトでは通常のワールド描画（World_Sorted）で描画します。v2.1.7以降は `DrawLayer` により領域全体をキャラクターの背面・前面に描画できます。すべての設定で `TsCoreAlwaysFront` およびバニラの `AlwaysFront` より前に描画します。前景のタイルで魚を隠したい場合は適切なマップレイヤーを使用し、魚を描画させたくない障害物は侵入禁止領域を設定してください。背景や海底・水面のタイルはMod側で用意してください。

表示されない場合はSMAPIログの `CustomFishAreas` の警告、Location名、座標、幅・高さ、アイテムIDを確認してください。開発時の再読み込みについては [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md) を参照してください。

イベント中の移動演出・ズーム変更については [Event Commands](ModderGuide_EventCommands.md) を参照してください。
