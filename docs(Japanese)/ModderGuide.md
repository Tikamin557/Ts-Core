# T's Core Modder Guide

T's CoreのMod開発者向けドキュメントへようこそ。

T's Coreは、Stardew ValleyのSMAPI
Mod向けの共通ライブラリ兼フレームワークです。再利用可能なAPI、Content
Patcher連携、カスタムAction、データ駆動型システム、移行機能、開発用ツールなどを提供し、Mod開発を簡略化するとともにMod間の互換性向上を支援します。

------------------------------------------------------------------------

## 📚 目次

-   [はじめに](#-はじめに)
-   [C#からT's Coreを使用する](#-cからts-coreを使用する)
-   [利用可能なシステム](#-利用可能なシステム)
-   [Content PatcherからT's
    Coreを使用する](#-content-patcherからts-coreを使用する)
-   [デバッグコマンド](#-デバッグコマンド)
-   [APIの安定性](#-apiの安定性)
-   [詳細ドキュメント](#-詳細ドキュメント)

← [READMEに戻る](../../README.md)

------------------------------------------------------------------------

# 🚀 はじめに

## T's Coreの導入

`manifest.json` にT's Coreを依存Modとして追加します。

``` json
"Dependencies": [
  {
    "UniqueID": "Tikamin557.TsCore",
    "IsRequired": true
  }
]
```

T's Coreがなくても動作できるModの場合は、代わりに次のように設定します。

``` json
"IsRequired": false
```

------------------------------------------------------------------------

# 💻 C#からT's Coreを使用する

SMAPI C# Modでは、ドキュメントに記載された公開APIを通してT's
Coreを利用できます。

また、C# ModからT's CoreのShortcut
Panelへ独自のActionを登録し、プレイヤーがゲーム内パネルからその機能を直接利用できるようにすることもできます。

> **重要**
>
> 内部クラス、内部フィールド、ドキュメントに記載されていない動作には依存しないでください。
> 内部実装は予告なく変更される場合があります。

------------------------------------------------------------------------

# 🧩 利用可能なシステム

現在、T's Coreでは以下のシステムを提供しています。

  ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
  System                                     説明
  ------------------------------------------ ---------------------------------------------------------------------------------------------------------------------------------------------------------------------
  Relationship Services                      対応している結婚Modのサポートを含む、関係性やパートナーに関する情報を提供します。

  Location Services                          プレイヤーの現在地に関する情報や関連機能を提供します。

  Warp Services                              Warp Actionと再利用可能なWarp Providerを提供します。

  Event Commands                             一時的なタイル変更、イベント終了時のWarp、イベント中のズーム倍率変更、複数アクターの一括移動。

  Map Properties                             Locationに追加の動作を設定するためのカスタムMap Propertyを追加します。動的BGM切り替え、ループBGM、足音、追従ライト、水面色、設置制限など。

  Transfer Chests                            アイテムを指定日数後に農家へ配送します。

  Map Tilesheet Overrides                    Location単位でタイルシート画像を差し替えます。

  Building Services                          Buildingにカスタム設定や表示機能を追加します。

  BigCraftable Extension                     `TsCore/BigCraftableExtension` を通して登録したBigCraftable
                                             Extensionにより、BigCraftableへ設定可能なインタラクション、当たり判定サイズ、設置条件、テクスチャ、アニメーション、エフェクト、ライトなどの任意機能を追加できます。

  Custom Flooring                           `TsCore/CustomFlooring` によるカスタム床材のテクスチャ・プレビュー・効果音・ランダム表示。

  Custom Recipe Pages                       `TsCore/CustomRecipePages` によるクラフト・料理の専用レシピページとBetter Crafting対応。

  Custom Objects                             `TsCore/CustomObjectSpawns` による破壊可能Object・採取物・樽・木箱・収納箱・宝箱・BigCraftable設備・大型障害物の毎日または一度限りの生成、リセット時期・水面生成・宝箱報酬の抽選と、`TsCore/CustomObjectDrops` による対応Objectの追加ドロップ。

  Ignore Missing Location Warnings           明示的に指定した廃止済みLocationの警告をTRACEへ変更します。

  Custom Triggers                            `TsCoreTimeChanged` によるゲーム内時刻変更時のTrigger Action。

  Ingredient-Free Recipes                   クラフト・料理の必要素材を0にし、材料欄の表示を選択。

  Dialogue System                            条件、選択肢、Action、Dialogueの連結などの任意機能に対応したデータ駆動型のカスタムDialogueと、NPC会話のコンパクト表示タグを提供します。

  Custom Furniture                           TV・水槽、外観・テクスチャ切り替え、プレビュー、メニューラベルなど。

  Custom Fish Areas                          `TsCore/CustomFishAreas` により、通常・一時イベントマップに家具を置かずに魚や装飾品を描画します。v2.1.7では描画順も指定できます。

  Migration System                           既存セーブのID移行（水槽の内容物引き継ぎにも対応）。

  Notification System                        カスタマイズ可能な画面上のNotificationとNotification Themeを提供します。

  Content Patcher Integration                Content Patcherでの開発や設定に関する追加機能を提供します。

  Position Picker                            Content PackのGMCMからMap上でX/Y座標を直接選択できる機能を提供します。

  Mod Conflict Warnings                      同時導入されたModの競合を検出し、起動時に警告を表示します。

  Post Renovation Patch                      FarmHouseのRenovationやその他の実行時のFarmHouseレイアウト変更後に、データ駆動型のMap Patchを適用します。

  Polyamory Sweet Rooms Integration          対応するFarmhouse Modから、Polyamory Sweet Rooms用の設定可能なSpouse Room Presetを提供できるようにします。

  Other Features                             カスタム睡眠ActionやLocationカテゴリ判定など、追加のTile ActionとGame State Queryを提供します。

  Content Patcher Tokens                     Content Patcherで使用できるカスタムTokenを提供します。

  Shortcut Panel                             カスタマイズ可能なゲーム内Shortcut Panelと、C# Modから独自のShortcut Actionを登録できる公開APIを提供します。

  Shared Utilities                           T's Mods間で共有して使用する共通機能を提供します。
  ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

v2.0.0では、[Instant Touch Warp](ModderGuide_WarpServices.md)、[ModConfigトークン](ModderGuide_ContentPatcherIntegration.md)、[tsCoreChangeMapTile](ModderGuide_EventCommands.md)を追加しました。

v2.1.1 以降は [地形要素管理](ModderGuide_TerrainFeatures.md) をContent Pack独自のGMCMから実行できるボタンも登録できます。

各機能の個別ガイドについては、[詳細ドキュメント](#-詳細ドキュメント)を参照してください。

------------------------------------------------------------------------

# 📦 Content PatcherからT's Coreを使用する

T's Coreの多くの機能は、C#コードを書かずにContent
Patcherから直接利用できます。

Content PatcherのContent Packでは、T's CoreのカスタムAction、Game State
Query、Map Property、各種連携機能、カスタムData Assetを使用できます。

以下のカスタム定義を登録できます。

-   Building Provider
-   Warp Provider
-   Notification Theme
-   Migration定義
-   BigCraftable Extension
-   Custom Flooring定義
-   Custom Recipe Pages定義
-   Custom Object生成・追加ドロップ定義（`TsCore/CustomObjectSpawns`、`TsCore/CustomObjectDrops`）
-   Custom Fish Area定義（`TsCore/CustomFishAreas`）
- タイルシート差し替え定義 (`TsCore/MapTilesheetOverrides`)
-   廃止済みLocationの警告設定（`TsCore/IgnoreMissingLocationWarnings`）
-   素材不要レシピのマーカー
-   Dialogue
-   Post Renovation Patch
-   Polyamory Sweet RoomsのSpouse Room Preset
-   Position Picker定義
-   Mod Conflict Warnings定義
-   Polyamory Sweet Rooms設定画面を開くGMCMボタン
-   地形要素管理を実行するGMCMボタン（`TsCore/TerrainFeaturesButtons`）

`TsCore/BigCraftableExtension` を通して登録したBigCraftable
Extensionでは、BigCraftableへ設定可能なインタラクション、当たり判定サイズ、テクスチャ、アニメーション、エフェクト、ライトなどの任意機能を追加できます。

`TsCore/Dialogues` を通して登録したDialogueは、`TsCoreDialogue`
を使用してMapのTile ActionやTouch Actionから表示できます。

`TsCoreTimeChanged` を `Data/TriggerActions` で使用するとゲーム内時刻変更時にActionを実行できます。詳細は [Other Features](ModderGuide_OtherFeatures.md#tscoretimechanged) を参照してください。

T's Coreでは、ゲームプレイ上の追加動作や条件に使用できるカスタムTile
ActionとGame State
Queryも提供しています。これらの比較的小規模な機能については、**[Other
Features Guide](ModderGuide_OtherFeatures.md)** を参照してください。

さらに、カスタムToken、開発時に使用できる拡張Content
Packリロード機能、導入済みModに応じてGMCM項目の表示を切り替える機能、Map上でX/Y座標を直接選択できるPosition Pickerなど、Content
Patcher向けの追加機能も提供しています。

各システムには、それぞれ設定方法と利用可能なオプションがあります。詳細や使用例については、[詳細ドキュメント](#-詳細ドキュメント)内の対応するガイドを参照してください。

------------------------------------------------------------------------

# 🛠 デバッグコマンド

T's
Coreでは、開発中に各システムの状態確認やテストを行うためのコマンドを提供しています。

## Tokenコマンド

  Command                        説明
  ------------------------------ -----------------------------------------
  `tscore_tokens`                利用可能なすべてのToken値を表示します。
  `tscore_tokens_relationship`   Relationship関連のTokenを表示します。
  `tscore_tokens_location`       Location関連のTokenを表示します。

## デバッグコマンド

  -----------------------------------------------------------------------------------------------------
  Command                                    説明
  ------------------------------------------ ----------------------------------------------------------
  `tscore_debug_warp`                        登録されているすべてのWarp Providerを表示します。

  `tscore_debug_buildings`                   登録されているすべてのBuilding Providerを表示します。

  `tscore_debug_buildings <ID>`              指定したBuilding Providerの詳細情報を表示します。

  `tscore_debug_farmbuildings`               現在メインファームに設置されているBuildingを表示します。

  `tscore_debug_dialogue`                    登録されているすべてのDialogueを表示します。

  `tscore_debug_dialogue <ID>`               テスト用に指定したDialogueを表示します。

  `tscore_debug_notification_themes`         利用可能なすべてのNotification Themeを表示します。

  `tscore_debug_notification <ID>`           テスト用のNotificationを表示します。

  `tscore_debug_notification_trigger`        NotificationのTrigger Actionをテストします。
  -----------------------------------------------------------------------------------------------------

## Content Patcher Reload

``` text
tscore_cp_reload <ContentPackId>
```

この開発用コマンドは、ゲームを再起動せずに指定したContent Patcher
Content Packを再読み込みし、対応しているContent
Patcher関連データを更新します。

T's CoreのカスタムData Asset、ConfigSchema、Config
Token、GMCM設定、DynamicTokensの変更にも対応しています。

v2.1.5から `tscore_i18n_cp_reload <ContentPackId>` を使用すると、翻訳ファイルも再読み込みできます。

v2.1.8から短縮コマンド `tsRLD <ContentPackId>` も同じ動作をします。

詳細については、**[Content Patcher Integration
Guide](ModderGuide_ContentPatcherIntegration.md)** を参照してください。

------------------------------------------------------------------------

# 🔒 APIの安定性

T's Coreは現在も継続して開発されています。

公開APIおよびドキュメントに記載された機能については、可能な限り互換性を維持する方針ですが、今後新しい機能や任意プロパティが追加される場合があります。

T's Coreを利用してModを開発する場合は、以下を推奨します。

-   ドキュメントに記載された公開APIを使用してください。
-   内部実装への依存は避けてください。
-   必須とするT's Coreのバージョンを適切に更新してください。
-   T's Coreを更新した後は、自分のModの動作をテストしてください。

------------------------------------------------------------------------

# 📖 詳細ドキュメント

詳しい設定方法、プロパティ、使用例、利用方法については、各ガイドを参照してください。

-   [Relationship Services](ModderGuide_RelationshipServices.md)
-   [Location Services](ModderGuide_LocationServices.md)
-   [Event Commands](ModderGuide_EventCommands.md)
-   [Warp Services](ModderGuide_WarpServices.md)
-   [Map Properties](ModderGuide_MapProperties.md)
    -   [TsCoreDynamicMusic](ModderGuide_MapProperties.md#tscoredynamicmusic)
-   [Transfer Chests](ModderGuide_TransferChests.md)
-   [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md)
-   [Building Services](ModderGuide_BuildingServices.md)
-   [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
-   [Custom Flooring](ModderGuide_CustomFlooring.md)
-   [Custom Recipe Pages](ModderGuide_CustomRecipePages.md)
-   [Custom Objects（生成・追加ドロップ）](ModderGuide_CustomObjects.md)
-   [TsCoreTimeChanged](ModderGuide_OtherFeatures.md#tscoretimechanged)
-   [Ignore Missing Location Warnings](ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings)
-   [Ingredient-Free Recipes](ModderGuide_IngredientFreeRecipes.md)
-   [Dialogue System](ModderGuide_DialogueSystem.md)
    -   [TsCoreCompactDialogue](ModderGuide_DialogueSystem.md#tscorecompactdialogue)
-   [Custom Furniture](ModderGuide_CustomFurniture.md)
-   [Custom Fish Areas](ModderGuide_CustomFishAreas.md)
-   [Migration System](ModderGuide_MigrationSystem.md)
-   [Notification System](ModderGuide_NotificationSystem.md)
-   [Content Patcher
    Integration](ModderGuide_ContentPatcherIntegration.md)
-   [Position Picker](ModderGuide_PositionPicker.md)
-   [Terrain Features（地形要素管理）](ModderGuide_TerrainFeatures.md)
-   [Mod Conflict Warnings](ModderGuide_ModConflictWarnings.md)
-   [Post Renovation Patch](ModderGuide_PostRenovationPatch.md)
-   [Polyamory Sweet Rooms
    Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
-   [Other Features](ModderGuide_OtherFeatures.md)

← [READMEに戻る](../../README.md)


ショートカットパネルの自由配置・CJB Cheats Menu連携・アイコンのカスタマイズ・記号の描画色については、[ショートカットパネルガイド](ModderGuide_ShortcutPanel.md)を参照してください。


## Decoratable Cellar

[Decoratable Cellar（地下室の壁紙・床材変更）](ModderGuide_DecoratableCellar.md)を参照してください。

熟成ダルの初期配置については[Map PropertiesのInitial Casks](ModderGuide_MapProperties.md#initial-casksv203熟成ダルの初期配置)を参照してください。

## v2.0.6 の追加・変更点

- ショートカットパネル：22種類の標準アイコンをゲームアセットとして公開し、Content Patcherの `Load` / `EditImage` に対応。
- GMCMに「記号の描画色」を追加。暗いUIテーマ向けに記号を白に変更でき、通常テキストの色は維持されます。

詳細は [Shortcut Panel](ModderGuide_ShortcutPanel.md) を参照してください。

## v2.0.5 の追加・変更点

- `TsCoreAlwaysFront`：プレイヤーより前面、重なる成木の果樹の樹冠および農場の建物より背面に描画。
- 画面分割時のワープ不具合、通常ワープの画面移行、マップ読み込み時の例外を修正。

詳細は [Map Properties](ModderGuide_MapProperties.md) を参照してください。

## v2.0.4 の追加・変更点

- `TsCoreDecoratableGreenhouse`：温室の壁紙・床材変更
- `TsCoreGreenhouse`：許可Typeに `None` を追加
- `TsCoreNoFruitTree`：果樹の植樹禁止範囲
- `TsCoreFruitTreeGround`：果樹の根元の地面描画制御
- `TsCoreAlwaysFront`：番号付きの複数レイヤー対応
- ショートカットパネル：新規インストール時はデフォルトで無効

詳細は [Map Properties](ModderGuide_MapProperties.md) と [Shortcut Panel](ModderGuide_ShortcutPanel.md) を参照してください。

## v2.0.7で追加・変更された機能

- [Custom Furniture](ModderGuide_CustomFurniture.md)：`TsCore/CustomFurniture`からTVの画面領域・表示方法、回転バリエーション、説明文、タイルごとの操作を設定できます。
- [Migration System](ModderGuide_MigrationSystem.md#furniture-migration-v207)：既存セーブ内の家具Item IDの移行に対応しました。
- Quick Trash：通常のインベントリ画面でカーソルに持っているアイテムをキー操作でゴミ箱に捨てられます。初期キーはTabで、GMCMから変更できます。チェスト等の画面では使用できません。
- マルチプレイ時のBigCraftable睡眠状態の保存・読み込みでゲスト側に発生していたエラーを修正しました。

## v2.1.0 の追加・変更点

- [Custom Furniture](ModderGuide_CustomFurniture.md)：水槽、テクスチャ切り替え、通知、プレビュー画像、FitInMenu、MenuLabel、初期化操作、説明文幅の拡張。
- [Migration System](ModderGuide_MigrationSystem.md)：複数旧IDの指定、水槽の内容物を保持した移行。
- Better Craftingのゲームメニュー内のレシピページボタン、家具複製時のバリエーション、温室・地下室内からロードした際の壁紙・床材復元を修正。

## v2.1.1 の追加・変更点

- [Map Properties](ModderGuide_MapProperties.md)：`TsCoreSecretWoodsEffects`（秘密の森の視覚演出）、`TsCoreSecretWoodsMusic`（BGM）、`TsCoreAllowHorseWarp`（騎乗したまま屋内へWarp）、`TsCoreWaterColor`（水面色・透明度）、`TsCoreSeasonalTerrainFeatures`（栽培条件を維持した季節別描画）を追加。
- `TsCoreGreenhouse` の許可Typeに `All` を追加。
- [Terrain Features](ModderGuide_TerrainFeatures.md)：`TsCore/TerrainFeaturesButtons` によるContent Pack独自のGMCMボタン、複数Location・対象項目、確認画面、翻訳されたLocation表示名に対応。

## v2.1.2 の追加・変更点

- [Custom Objects](ModderGuide_CustomObjects.md)：`TsCore/CustomObjectSpawns` による破壊可能Objectの毎日の生成（ウェイトによる生成数、範囲、Type、現存数上限）、`TsCore/CustomObjectDrops` による破壊時のウェイト抽選追加ドロップ。個別名称・グループ名称と雑草の季節別生成に対応。
- [TsCoreTimeChanged](ModderGuide_OtherFeatures.md#tscoretimechanged)：ゲーム内時刻変更時のカスタムTriggerを追加。
- [IgnoreMissingLocationWarnings](ModderGuide_OtherFeatures.md#ignoremissinglocationwarnings)：指定した廃止済みLocationの警告だけをTRACEへ変更。セーブ読み込み処理には影響しません。
- Mod Name TooltipとBetter Craftingの読み込み順序に依存するツールチップパッチの競合、およびPublicAccessTVの追加番組が表示されなくなる問題を修正しました。詳細は [Compatibility and Game Fixes](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes) を参照してください。

## v2.1.3 の追加・変更点

- [Position Picker](ModderGuide_PositionPicker.md)：同じGMCMページに複数のPickerボタンが表示された場合に、一部のボタンがクリックに反応しない問題を修正しました。各ボタンのクリック領域と定義を個別に管理し、スクロールで見切れた部分はクリック対象外とします。

## v2.1.4 の追加・変更点

- [Custom Objects](ModderGuide_CustomObjects.md)：`TsCore/CustomObjectSpawns` に採取物、破壊可能な樽・木箱、初期内容物付きの収納箱・宝箱の生成を追加しました。
- `ForageItemId`、`RemoveForageAtDayEnd`、`IgnoreFrontLayers` に対応しました。
- `ContainerDrops` で樽・木箱の中身、`ChestContents` で収納箱・宝箱の内容物を指定でき、宝箱は `CanBreakAfterOpen` で開封後の破壊可否を設定できます。
- `SpawnOnce` により定義単位で一度限りの生成ができます。

## v2.1.5 の追加・変更点

- [Custom Objects](ModderGuide_CustomObjects.md)：BigCraftable設備と大型障害物（`Boulder`、`Stump`、`HollowLog`、`Meteorite`）の生成に対応。設備・箱の回収・爆破保護 `PreventRemoval` と既存設備への設定同期を追加。
- [Map Properties](ModderGuide_MapProperties.md)：`TsCoreFruitTreeIgnoreDebris`（果樹の成長判定で石・雑草・木片を無視）、`TsCoreFruitTreeGroundTexture`（根元の地面テクスチャ指定）を追加。
- [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md#i18n-cp-reload)：翻訳ファイルも再読み込みする `tscore_i18n_cp_reload` コマンドを追加。
- [Custom Furniture](ModderGuide_CustomFurniture.md)：PreciseFurnitureによるピクセル単位の移動時に水槽の `FishArea` が追従するよう互換性を修正。
- [Warp Services](ModderGuide_WarpServices.md)：暗転時間0の通常ワープでバニラのフェードを使用するよう修正。
- [Other Features](ModderGuide_OtherFeatures.md#compatibility-and-game-fixes)：ズーム倍率100%未満でロードした際のチャット欄の位置ずれを修正。

## v2.1.6 の追加・変更点

- [Event Commands](ModderGuide_EventCommands.md)：`end TsCoreWarp`、`end TsCoreMagicWarp`、`end TsCoreMagicWarp_Simple` に対応。通常終了・スキップ時のWarp、暗転・移動先BGMへの引き継ぎを追加。
- `TsCoreEventZoom`（イベント中の一時的なズーム倍率変更）、`TsCoreMoveActors`（複数イベントアクターの相対移動）を追加。
- [Custom Fish Areas](ModderGuide_CustomFishAreas.md)（`TsCore/CustomFishAreas`）を追加。通常・一時イベントマップ、タイル単位の描画・侵入禁止領域、個別アイテムの生成条件、底生生物・装飾品の分散、魚の影の描画モードと描画範囲に対応。
- [Custom Furniture](ModderGuide_CustomFurniture.md)：PreciseFurniture使用時の家具Action・Interaction判定の修正、Weapons on Displayとの家具Action・Table/ItemOffset互換性改善。

## v2.1.7 の追加・変更点

- [Custom Fish Areas](ModderGuide_CustomFishAreas.md#drawlayer)：`DrawLayer` を追加。領域ごとにキャラクターやイベントアクターの背面・前面への描画を指定できます。未指定時は従来の描画順を維持します。

## v2.1.8 の追加・変更点

- [Transfer Chests](ModderGuide_TransferChests.md)：農家への配送、受取箱、落とし物BOXへの退避。
- [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md)：Location単位のタイルシート画像差し替え。
- [Map Properties](ModderGuide_MapProperties.md)：雨天オプション付きループBGM、屋内・タイル単位の足音、プレイヤー追従ライト、タイル水面色、NoFurniture例外、水没防止。
- [Custom Objects](ModderGuide_CustomObjects.md)：リセット時期、歩行可能な水タイルへの生成、宝箱報酬のウェイト抽選、未開封ライト。
- [Warp Services](ModderGuide_WarpServices.md)：`StopMusic` オプション。
- [Shortcut Panel](ModderGuide_ShortcutPanel.md)：コンソールコマンドのショートカットと専用アイコン。
- [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md#i18n-cp-reload)：翻訳とパックの再読み込み用短縮コマンド `tsRLD`。

これらの新機能を使用するContent PackではT's Coreの依存関係に `"MinimumVersion": "2.1.8"` を指定してください。

## v2.2.0 の追加・変更点

- [Warp Services](ModderGuide_WarpServices.md#warp-festival-and-arrival-events)：祭り会場への入場開始時刻前のWarpを演出開始前に中止します。また、Warpが拒否・保留された場合や移動先でイベントが開始された場合の暗転解除を修正しました。Actionの引数の追加・変更はありません。

## v2.2.1 の追加・変更点

- [BigCraftable Extension](ModderGuide_BigCraftableExtension.md#ultra-smooth-compatibility)：Ultra Smooth 2.9.22の描画範囲外判定に対応。旧描画処理への互換性も維持します。

## v2.2.2 の追加・変更点

- [TsCoreDynamicMusic](ModderGuide_MapProperties.md#tscoredynamicmusic)：ゲーム内時刻変更時にLocation固有のBGM選曲を再評価するMap Propertyを追加。マップへの再進入なしでBGMを切り替えられます。
- [TsCoreCompactDialogue](ModderGuide_DialogueSystem.md#tscorecompactdialogue)：PC版でNPC会話をポートレートなし・文字送りなしのコンパクトなMessage形式で表示するタグを追加。同じ会話内で通常のページとコンパクトなページを組み合わせられます。

これら2つの新機能を使用するContent PackではT's Core v2.2.2以降を必須とし、依存関係に以下のように指定してください。

```json
{
  "UniqueID": "Tikamin557.TsCore",
  "MinimumVersion": "2.2.2",
  "IsRequired": true
}
```
