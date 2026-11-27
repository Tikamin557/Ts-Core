# Terrain Features（地形要素管理）（v1.9.5）

T's Coreに追加された、プレイヤー向けの**地形要素管理メニュー**です。v2.1.1 以降はContent Pack独自のGMCMにも実行ボタンを追加できます。

## メニューの開き方

- セーブデータを読み込んでから、**地形要素管理メニュー**のキー（初期値 `L`）を押します。キーはT's CoreのGMCMで変更・解除できます。
- または、T's Coreのショートカットパネルで **Mod機能** から地形要素管理を登録して開きます。
- セーブデータ読み込み後、他のメニューを開いていないときにホスト（メインプレイヤー）が使用できます。

## 対象範囲と項目

処理範囲は**現在のマップ**、または**すべての屋外マップ＋現在のマップ**から選択できます。後者は多数のマップに影響するため、実行前に範囲を確認してください。

個別項目のほか、**すべて**・**Resource Clumps**・**Objects**・**Terrain Features** の一括指定ができます。17種類の選択項目は次のとおりです。

| 分類 | 項目 |
|---|---|
| 地形要素 | Bush、Tree、Grass、Path、Crop、Tilled Soil |
| オブジェクト | Weeds、Twig、Rock、Forage、Fence |
| 大型障害物 | Stump、Log、Boulder |
| 一括指定 | Resource Clumps、Objects、Terrain Features |

**すべて**を選ぶと、一括指定項目を含む17項目すべてが選択されます。

対象項目と処理範囲は `TerrainFeaturesConfig.json` に保存され、次回メニューを開いたときにも引き継がれます。

## 操作

| 操作 | 内容 |
|---|---|
| **Clear** | 選択した地形要素・オブジェクトを削除します。 |
| **Generate** | 再生成元のマップを作成し、配置可能な場所へ選択対象を追加します。 |
| **Reset** | 選択対象を削除してから、再生成元の初期状態に戻します。 |

実行前に確認画面が表示されます。実行後には成功・失敗したマップ数が表示されます。

> **注意：** ClearやResetは選択項目によって既存の地形要素・オブジェクト・作物・設置物を削除する場合があります。実行前にセーブしておくことを推奨します。GenerateやResetは再生成元のマップを作成できない場合、カスタムマップなどで失敗することがあります。プレイヤーが手動で配置した物の復元は保証されません。

## Mod作者向け

通常の地形要素管理メニューを使用するための登録は不要です。v2.1.1 以降は `TsCore/TerrainFeaturesButtons` Data Assetを使用して、Content Pack独自のGMCMに地形要素管理ボタンを追加できます。公開C# APIではありません。

<a id="terrain-features-buttons"></a>

### TsCore/TerrainFeaturesButtons（v2.1.1）

ConfigSchemaにダミー項目を追加する必要はありません。GMCMが導入されている環境で、次のように `EditData` を使用します。

### Content Patcherでの例

```json
{
  "Action": "EditData",
  "Target": "TsCore/TerrainFeaturesButtons",
  "Entries": {
    "{{ModId}}_ResetBushes": {
      "ContentPackId": "{{ModId}}",
      "GMCM_Name": "{{i18n:reset-bushes.name}}",
      "GMCM_Description": "{{i18n:reset-bushes.description}}",
      "GMCM_Button": "{{i18n:reset-bushes.button}}",
      "Locations": "Custom_MyForest, Custom_MyForest2",
      "LocationDisplayNames": {
        "Custom_MyForest": "{{i18n:location.forest}}",
        "Custom_MyForest2": "{{i18n:location.forest2}}"
      },
      "Targets": "Bush",
      "Operation": "Reset",
      "AfterField": "EnableForest"
    }
  }
}
```

`AfterField` は任意です。例のConfig項目 `EnableForest` が存在しない場合は末尾に追加されます。i18nの例（`i18n/ja.json`）：

```json
{
  "reset-bushes.name": "ブッシュのリセット",
  "reset-bushes.description": "対象の森のブッシュを現在のマップの初期配置に戻します。",
  "reset-bushes.button": "リセット",
  "location.forest": "森",
  "location.forest2": "森の奥地"
}
```

### 定義項目

| 項目 | 必須 | 内容 |
|---|---|---|
| `ContentPackId` | 必須 | 対象Content PackのUniqueID。 |
| `Locations` | 必須 | 対象Locationの内部ID。カンマ区切り。 |
| `Targets` | 必須 | 対象要素の識別名。カンマ区切り。 |
| `Operation` | 必須 | Reset / Clear / Generate。 |
| `LocationDisplayNames` | 任意 | Location IDをキー、確認画面用の表示名を値とする辞書。 |
| `GMCM_Name` | 任意 | GMCMの項目名。 |
| `GMCM_Description` | 任意 | 項目説明。 |
| `GMCM_Button` | 任意 | ボタンの文字列。 |
| `GMCM_WorldRequired` | 任意 | セーブ未読込・イベント等で使用不可の際のHover Text。 |
| `GMCM_HostRequired` | 任意 | ホスト以外で使用不可の際のHover Text。 |
| `GMCM_LocationRequired` | 任意 | 対象Locationが存在しない場合のHover Text。 |
| `BeforeField` | 任意 | 指定Config項目の直前へ追加。 |
| `AfterField` | 任意 | 指定Config項目の直後へ追加。 |

`GMCM_` 項目は省略時・空白時にT's Coreの標準翻訳を使用します。Content Patcherのi18nトークンも使用できます。`BeforeField` と `AfterField` を両方指定した場合は `BeforeField` を優先し、指定なし・該当項目なしの場合は末尾へ追加します。ConfigSchemaを持たないContent Packでも使用できます。

`LocationDisplayNames` は確認画面だけに使用します。`Locations` には必ず実際のIDを指定してください。辞書のキーは大文字・小文字を区別せず、表示名が未指定・空白の場合はIDを表示します。翻訳された文字列にカンマが含まれていても使用できます。

### Targetsの指定値

| 分類 | 指定値 |
|---|---|
| 地形要素 | `Bush`, `Tree`, `Grass`, `Path`, `Crop`, `TilledSoil` |
| オブジェクト | `Weeds`, `Twig`, `Rock`, `Forage`, `Fence` |
| 大型障害物 | `Stump`, `Log`, `Boulder` |
| 一括指定 | `ResourceClump`, `Object`, `TFeature` |

`Locations`、`Targets` はカンマ区切りで複数指定でき、空白・重複は整理されます。`Targets` と `Operation` の識別名は大文字・小文字を区別しません。数値や `All` は `Targets` の識別名として使用できません。一括指定は個別指定より広い範囲を削除する可能性があります。

### 実行条件と動作

- セーブ読込済みのホストのみ実行可能です。タイトル画面、ゲスト、イベント・ミニゲーム中、不正な定義、対象Locationが一つでも存在しない場合はボタンが無効になります。
- 対象Locationに滞在している必要はありません。複数Locationの指定にも対応します。
- 確認画面で対象と処理内容を確認し、実行またはキャンセルできます。実行時に条件を再検証し、成功・失敗したLocation数を表示します。元のGMCMに戻り、未保存のConfig値を強制保存しません。
- T's Coreの地形要素管理キー・ショートカットパネルの設定に依存しません。複数ボタンを登録することもできます。
- 定義を変更した場合は `tscore_cp_reload <ContentPackId>` で再読み込みできます。言語変更にも対応します。

処理は通常の地形要素管理メニューと共通です。Reset / Clear / Generate の動作・制限は上記「操作」を参照してください。大型障害物の生成など、再生成元やLocation固有の制限があります。Reset / Clear はプレイヤーの設置物や作物を削除する可能性があり、失敗時に削除内容が自動復元される保証はありません。必要な対象だけを指定してください。

← [Modder Guideに戻る](ModderGuide.md)

← [READMEに戻る](../../README.md)
