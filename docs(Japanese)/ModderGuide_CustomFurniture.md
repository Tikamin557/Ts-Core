# Custom Furniture（v2.1.0）

← [Modder Guideに戻る](ModderGuide.md)

T's Coreは、`Data/Furniture`に登録された家具に対して、Content Patcherのデータアセット`TsCore/CustomFurniture`から追加機能を設定できます。定義のキーには**家具の表示名ではなく、正確なItem ID**を使用します。基本のTV・家具機能はT's Core 2.0.7以降、新機能は2.1.0以降が必要です。

## Content Patcherでの設定例

Content Packの`content.json`に`EditData`を追加します。

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFurniture",
  "Entries": {
    "YourModId_CustomTV": {
      "Type": "TV",
      "Description": "カスタムTVです。\n右クリックで台の種類を変更できます。",
      "ScreenArea": { "X": 4, "Y": 3, "Width": 16, "Height": 12 },
      "ScreenFit": "Contain",
      "RotationVariants": {
        "Enabled": true,
        "Count": 3,
        "Columns": 3,
        "ScreenAreas": {
          "2": { "X": 5, "Y": 3, "Width": 16, "Height": 12 }
        }
      },
      "TileProperties": {
        "0,0": { "Interaction": "Table", "ItemOffset": "0, -2" },
        "1,0": { "Interaction": "TV" }
      }
    }
  }
}
```

この例は、`Data/Furniture`に対応するTV家具`YourModId_CustomTV`が登録され、テクスチャー上に同じ大きさのスプライトが横に3個並んでいることを前提とします。**ID・座標・画像上のピクセル値は実際の家具に合わせて変更してください。** この例だけでは`Data/Furniture`の定義や画像は追加されません。

## プロパティ一覧

| プロパティ | 説明 |
| --- | --- |
| `Type` | `TV`、`Furniture`、または`FishTank`。初期値は`TV`。TV映像を描画する場合は`TV`を使用します。 |
| `Description` | 任意の説明文。`\n`で改行でき、表示幅に合わせて自動で折り返します。 |
| `ScreenArea` | `TV`では必須。スプライト左上を基準に、**元画像のピクセル単位**で`X`、`Y`、`Width`、`Height`を指定します。幅と高さは正の値です。 |
| `ScreenFit` | `Stretch`（初期値：比率を無視して引き伸ばす）、`Contain`（比率を維持して全体を収める）、`Cover`（比率を維持して領域を埋め、はみ出す部分を切り取る）。 |
| `RotationVariants` | 回転操作で見た目のバリエーションを切り替えます。当たり判定は変更しません。 |
| `TileProperties` | 家具の衝突タイルごとに操作やActionを設定します。 |

### RotationVariants

- `Enabled`：`true`で有効にします。
- `Count`：バリエーション数。有効時は**2～64**。
- `Columns`：1行に並べるスプライト数。1～`Count`。省略時は`Count`（横一列）。
- `ScreenAreas`：バリエーションごとの画面領域。キーは**1から始まる番号**（`"1"`、`"2"`など）。未指定のバリエーションには共通の`ScreenArea`を使用します。
- スプライトは同じ大きさで、指定した列数に従って並べてください。回転では表示だけを変更し、家具の当たり判定は変更しません。選択状態は家具に保存されます。

### TileProperties

キーは衝突タイルの**相対座標**で、`"X,Y"`形式（例：`"0,0"`、`"1,0"`）です。

- `Action`：そのタイルを操作した際に実行するマップAction形式の文字列。カスタムショップを開くActionなどを指定できます。ゲームや導入Modが対応しているActionを使用してください。
- `Interaction`：`TV`は通常のTV操作、`Table`はTVの指定タイルをテーブルとして使い、アイテムを設置・回収します。家具が持つ単一の`heldObject`を利用するため、タイルごとに別の収納枠が作られるわけではありません。
- `ItemOffset`：`Table`上のアイテムの描画位置を補正する`"X, Y"`形式の値。元画像のピクセル単位で、省略時は`"0, 0"`です。

> **注意：** 既存の`Data/Furniture`の家具を拡張する機能です。TVの動作には対応するTV家具が必要で、あらゆる家具でTV機能を使えるわけではありません。また、テーブル機能を無効にする前に、載せているアイテムを回収してください。

### 水槽（v2.1.0）

`Data/Furniture`に水槽として登録した対応する`FishTankFurniture`に`Type: "FishTank"`を指定します。`FishArea`は必須です。X・Yは0以上、Width・Heightは正の値とし、各スプライト左上を基準とする元画像のピクセル単位で指定します（マップタイルや画面座標ではありません）。

| プロパティ | 説明 |
| --- | --- |
| `FishArea` | 共通の魚の表示領域（`X`、`Y`、`Width`、`Height`）。 |
| `FishTankLayers.Enabled` | 初期値false。trueで上段を魚の背面、下段を前面ガラスとして描画します。 |
| `FishTankLight` | 初期値true。falseでバニラの水槽照明を無効にします。 |
| `FishTankCapacity` | `Swim`（泳ぐ生き物）、`Ground`（水底の生き物）、`Decoration`（装飾品）の収容数。省略した分類はバニラの値を使用します。0は指定可能、負数は無効です。 |
| `RotationVariants.FishAreas` | 1始まりの番号ごとの魚の表示領域。省略した番号は共通の`FishArea`を使用します。 |

レイヤー対応水槽では、通常の家具の参照領域をW×Hとすると、各バリエーションはW×2Hの画像を使用します。背景と前面を上下の組として配置します。4種類・2列の場合：

```text
背景1 | 背景2
前面1 | 前面2
背景3 | 背景4
前面3 | 前面4
```

この例では2W×4Hの画像が必要です。レイヤーを使用しない場合は通常どおり1行の高さはHです。追加テクスチャとプレビュー画像も同じ配置にしてください。メニューアイコンには基本の参照領域を使用し、上下の画像を合成しません。

### TextureVariants（v2.1.0）

`Enabled`の初期値はfalse。有効時の`Textures`には重複しない空でないゲームアセット名を1～63個指定します（CPの`Load`で読み込みます）。`Data/Furniture`の基本画像が暗黙の1番となり、リストは2番から始まります。回転バリエーションや水槽のレイヤーを含め、全画像の配置・寸法を基本画像と揃えてください。回転とテクスチャの選択状態は独立して家具に保存されます。

設置プレビュー中は右クリックで有効な回転バリエーション、Shift + 右クリックで有効なテクスチャバリエーションを切り替えます。修飾キーはT's CoreのGMCM（`TextureVariantsModifierKey`）で変更できます。回転バリエーションが無効なら通常の回転操作が維持されます。Shift + Space（`VariantsResetModifierKey`、変更可能）で有効な両バリエーションを1番に戻します。手持ち家具を優先し、なければカーソル位置の設置済み家具が対象です。プレイヤーが操作可能な状態で使用し、メニュー内では動作しません。内容物は変更せず、初期化通知も表示しません。

### バリエーション変更通知（v2.1.0）

`RotationVariants`と`TextureVariants`の両方で`Notifications`を指定できます。キーは1始まりの番号で、各項目に`Show`（初期値false）と`Text`（Showがtrueなら空でない文字列が必須）を指定します。CPのi18nトークンも使用できます。右クリックでの切り替え時にツールバー上部へ約2秒表示し、次の切り替えで前の通知を置き換えるか消去します。未指定の番号では表示しません。

### PreviewTexture・FitInMenu・MenuLabel（v2.1.0）

- `PreviewTexture`：メニューアイコンと設置プレビュー用の任意のゲーム画像アセット名。設置済み家具には通常の選択画像を使用します。`TextureVariants.PreviewTextures`で1番を含む番号ごとに上書きできます。設置プレビューは選択中の番号、メニューは常に1番を使用します。個別指定が空または未指定なら共通画像、プレビュー指定がなければ設置プレビューは選択中の通常画像、メニューは基本画像を使用します。画像の寸法と配置を揃えてください。
- `FitInMenu`：初期値false。trueでメニュー内の家具画像を56×56論理ピクセルの範囲に収めます。小さい画像は拡大せず、設置時の描画や当たり判定には影響しません。
- `MenuLabel`：家具画像の縮小率とは独立したメニュー専用ラベル。`Text`が空または未指定なら非表示。`Position`は`BottomLeft`（初期値・不明な値の代替）または`Center`。`Scale`は初期値1で、正の値を指定しスロット内に収まるよう上限を調整します。`Color`は初期値`#FFFFFF`、`OutlineColor`は`#000000`。MonoGameの色名または`#RRGGBB`を指定できます。`Opacity`は初期値1、0～1に制限されます。メニューで家具が薄く表示される場合はラベルも薄くなります。ゲームのフォントで表示できる短い文字列を使用してください。改行は空白になります。

### 水槽の設定例（v2.1.0）

```json
{
  "Action": "EditData",
  "Target": "TsCore/CustomFurniture",
  "Entries": {
    "YourModId_Tank": {
      "Type": "FishTank",
      "FishArea": { "X": 5, "Y": 16, "Width": 39, "Height": 29 },
      "FishTankLayers": { "Enabled": true },
      "FishTankLight": false,
      "FishTankCapacity": { "Swim": 5, "Ground": 2, "Decoration": 2 },
      "RotationVariants": {
        "Enabled": true, "Count": 2, "Columns": 2,
        "FishAreas": { "2": { "X": 5, "Y": 16, "Width": 39, "Height": 39 } },
        "Notifications": { "2": { "Show": true, "Text": "Low tank" } }
      },
      "TextureVariants": {
        "Enabled": true,
        "Textures": ["Mods/YourModId/TankBlue"],
        "PreviewTextures": { "2": "Mods/YourModId/TankBluePreview" },
        "Notifications": { "1": { "Show": true, "Text": "Default color" } }
      },
      "PreviewTexture": "Mods/YourModId/TankPreview",
      "FitInMenu": true,
      "MenuLabel": { "Text": "3", "Position": "Center", "Scale": 2, "Color": "White", "OutlineColor": "Black", "Opacity": 1 }
    }
  }
}
```

この例は48×64の参照領域と2種類のレイヤー対応バリエーションを前提とし、96×128の画像が必要です。`Data/Furniture`への水槽登録と各画像アセットの読み込みは別途行ってください。座標や収容数は実際の家具に合わせて調整します。v2.1.0では説明文の自動折り返し幅は480ピクセルです。`\n`による明示的な改行も使用できます。

## 関連ガイド

旧家具IDから既存セーブの家具を移行する場合は、[Migration System — Furniture Migration](ModderGuide_MigrationSystem.md#furniture-migration-v207)を参照してください。

## v2.1.2 PublicAccessTV互換性修正

PublicAccessTVで追加されたTV番組が表示されなくなる問題を修正しました。Custom Furnitureの定義や既存TV操作の仕様に変更はありません。詳細は [Other Features](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes) を参照してください。

## v2.1.5 PreciseFurniture互換性修正

PreciseFurnitureによるピクセル単位の移動後の水槽位置に合わせて `FishArea` を適用し、魚・装飾品の表示領域がずれる問題を修正しました。回転ごとの `RotationVariants.FishAreas` も従来どおり使用できます。Content Pack側の定義変更は不要です。

## v2.1.6 家具互換性修正

- PreciseFurniture：タイル境界からピクセル単位で移動した家具の `TileProperties` の `Action`・`Interaction` 判定を修正しました。操作対象タイルにカーソルがある場合はその実ピクセル位置を、その他の判定には従来のタイル中央を使用し、移動後の当たり判定矩形を基準に相対タイル座標を求めます。
- Weapons on Display：カスタム家具のActionを先に判定するよう調整しました。また、Weapons on Display 1.0.5の独自家具描画に `Table`・`ItemOffset` の保持アイテム座標補正を適用します。他Modの描画実装が変更された場合は、描画互換パッチをスキップして警告を出力することがあります。
- 既存のContent Packの定義変更は不要です。

## マップ上に魚だけを描画する場合（v2.1.6）

実際の水槽家具を配置せずに魚や装飾品を描画する場合は [Custom Fish Areas](ModderGuide_CustomFishAreas.md) を使用してください。そちらは `TsCore/CustomFishAreas` の独立したデータアセットで、`FishArea` はテクスチャ座標ではなくマップの絶対タイル座標で指定します。
