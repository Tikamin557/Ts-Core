# 📖 Modder Guide

このガイドでは、**T's Core** がContent Patcher向けに提供している公開機能の使用方法を説明します。

<a id="top"></a>

## Guide Index

-   📄 [Relationship Services](ModderGuide_RelationshipServices.md)
-   📄 [Location Services](ModderGuide_LocationServices.md)
-   📄 [Warp Services](ModderGuide_WarpServices.md)
-   📄 [Map Properties](ModderGuide_MapProperties.md)
-   📄 [Building Services](ModderGuide_BuildingServices.md)
-   📄 [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
-   📄 [Custom Objects](ModderGuide_CustomObjects.md)
-   📄 [Dialogue System](ModderGuide_DialogueSystem.md)
-   📄 [Migration System](ModderGuide_MigrationSystem.md)
-   📄 [Notification System](ModderGuide_NotificationSystem.md)
-   📄 [Content Patcher Integration](ModderGuide_ContentPatcherIntegration.md)
-   📄 [Position Picker](ModderGuide_PositionPicker.md)
-   ✅ **Other Features** *(現在のページ)*

← [READMEに戻る](../../README.md)

← [Modder Guideに戻る](ModderGuide.md)

------------------------------------------------------------------------

# Other Features

このページでは、現在は個別のガイドを必要としないT's Coreの追加機能について説明します。

これらの機能は、独自のC#コードを必要とせずContent Patcher Packから使用できます。

------------------------------------------------------------------------

<a id="contents"></a>

## 目次

-   [Tile Actions](#tile-actions)
    -   [TsCore_Sleep](#tscore_sleep)
    -   [TsCore_Sleep Remove](#tscore_sleep-remove)
-   [Game State Queries](#game-state-queries)
    -   [TsCore_LOCATION_CATEGORY](#tscore_location_category)
-   [TsCoreTimeChanged](#tscoretimechanged)
-   [IgnoreMissingLocationWarnings](#ignoremissinglocationwarnings)
-   [Compatibility and Game Fixes](#compatibility-and-game-fixes)
-   [Notes](#notes)

------------------------------------------------------------------------

<a id="tile-actions"></a>

# Tile Action

T's Coreでは、Stardew ValleyのTile Actionに対応している場所で使用できるカスタムTile Actionを提供しています。

T's Core BigCraftable Extensionの `TileAction` Propertyでも使用できます。

------------------------------------------------------------------------

## TsCore_Sleep

`TsCore_Sleep` を使用すると、対象のBig Craftableをプレイヤーの睡眠場所として使用できます。

BigCraftable Extensionでの例:

``` json
{
    "TileAction": "TsCore_Sleep"
}
```

プレイヤーがBig Craftableを操作すると、T's Coreは通常の睡眠判定を行い、睡眠確認Dialogueを表示します。

プレイヤーが睡眠を選択すると、現在のLocationがその夜の一時的な睡眠場所として使用されます。

さらに、T's Coreは後でPass Outした場合に使用する睡眠場所としてそのLocationを記憶します。

この睡眠場所はGameをSaveして再読み込みした場合も維持されます。

例:

``` text
Sleep using TsCore_Sleep
        ↓
Wake up at that location
        ↓
Later pass out outside at 2:00 AM
        ↓
Wake up at the previously used TsCore_Sleep location
```

保存される睡眠場所では、次の情報を使用してBig Craftableを識別します:

``` text
Location
    +
Anchor position
    +
Big Craftable type
```

Big CraftableのTypeはQualified Item IDによって識別されます。

Big Craftableが削除されたり別の位置へ移動された場合、保存されている位置は有効な睡眠場所とはみなされなくなります。

その後、同じTypeのBig Craftableを同じ位置へ再び設置すると、その睡眠場所は再び有効になります。

別のBig Craftableで `TsCore_Sleep` を使用すると、それまで記憶されていたT's Coreの睡眠場所が置き換えられます。

> **注意:** Locationを起床場所として使用できるかどうかを判定するStardew Valleyの通常の制限は引き続き適用されます。

------------------------------------------------------------------------

## TsCore_Sleep Remove

`TsCore_Sleep Remove` は `TsCore_Sleep` と同様に動作しますが、使い捨てまたは1回限りの睡眠Object向けです。

例:

``` json
{
    "TileAction": "TsCore_Sleep Remove"
}
```

プレイヤーはBig Craftableを操作し、そこで通常どおり睡眠できます。

睡眠後、そのActionに使用したBig Craftableは削除されます。

`TsCore_Sleep` とは異なり、このActionではBig Craftableを永続的な睡眠場所として保存しません。

また、`TsCore_Sleep Remove` を使用すると、それまで記憶されていたT's Coreの睡眠場所も消去されます。

次のようなObjectに便利です:

``` text
Single-use sleeping bags
Temporary camps
Disposable sleeping objects
```

------------------------------------------------------------------------

<a id="tscore_sleep-comparison"></a>

### TsCore_Sleepの比較

  -------------------------------------------------------------------------------------------
  Action                  対象Locationで睡眠     睡眠後にObjectを削除   睡眠場所を記憶
  ----------------------- ---------------------- ---------------------- ---------------------
  `TsCore_Sleep`          はい                   いいえ                 はい

  `TsCore_Sleep Remove`   はい                   はい                   いいえ
  -------------------------------------------------------------------------------------------

どちらのActionもStardew Valleyの通常の睡眠判定と睡眠確認Dialogueを使用します。

------------------------------------------------------------------------

<a id="game-state-queries"></a>

# Game State Query

T's Coreでは、対応するGame State Query Conditionを使用できる場所で利用可能なカスタムGame State Queryを提供しています。

BigCraftable Extensionの次のようなPropertyでも使用できます:

``` text
Condition
PlacementCondition
```

------------------------------------------------------------------------

## TsCore_LOCATION_CATEGORY

`TsCore_LOCATION_CATEGORY` は、LocationがT's CoreのLocation Categoryに属しているかを確認します。

形式:

``` text
TsCore_LOCATION_CATEGORY <Location> <Category>
```

Location引数には、Stardew Valley標準のGame State Query Location引数形式を使用します。

例:

``` text
TsCore_LOCATION_CATEGORY Target Dungeon
```

は、対象Locationが `Dungeon` Categoryに属しているかを確認します。

Categoryは複数指定できます:

``` text
TsCore_LOCATION_CATEGORY Target Category1 Category2
```

対象Locationが指定したCategoryのいずれかに一致するとQueryは成功します。

------------------------------------------------------------------------

### Dungeon

現在対応しているCategory:

``` text
Dungeon
```

`Dungeon` は、Stardew ValleyのMineおよびVolcano DungeonのLocation Typeで表されるDungeon形式のLocationを識別します。

これには次のようなLocationが含まれます:

``` text
The Mines
Skull Cavern
Quarry Mine
Volcano Dungeon
```

例:

``` text
TsCore_LOCATION_CATEGORY Target Dungeon
```

は、対象LocationがこれらのDungeon Locationのいずれかである場合にtrueを返します。

通常のGame State Query構文を使用してQueryを否定することもできます:

``` text
!TsCore_LOCATION_CATEGORY Target Dungeon
```

機能をDungeon Location以外でのみ利用可能にしたい場合に便利です。

たとえばBigCraftable Extensionでは、Dungeon内へのBig Craftable設置を禁止できます:

``` json
{
    "PlacementCondition": "!TsCore_LOCATION_CATEGORY Target Dungeon"
}
```

------------------------------------------------------------------------

<a id="tscoretimechanged"></a>

# TsCoreTimeChanged (v2.1.2)

`TsCoreTimeChanged` は `Data/TriggerActions` で使用するカスタムTriggerです。セーブを読み込んでいる状態でSMAPIの `TimeChanged` イベントが発生した際（通常はゲーム内時刻が10分進むごと）に実行されます。現在のプレイヤーとLocationがTriggerのContextとして渡されます。画面分割マルチプレイを含め各プレイヤー・画面で実行されるため、ホストだけで実行する必要があるActionではバニラの `HostOnly: true` を指定してください。

`Condition`、`Actions`、`MarkActionApplied` などはバニラのTrigger Actionと同じ書式です。繰り返し実行する場合は `MarkActionApplied` を `false` にします。Trigger自体の実行にはContent Patcherの `Update: OnTimeChange` は不要です。これはパッチの更新指定であり、Trigger Actionを実行するものではありません。

## 使用例：次の時刻変更までDialogueを一度だけ表示する

`TsCore/Dialogues` にDialogueを登録し、プレイヤーごとの受信済みメールフラグを使用します。Content Packのi18nファイルに `ReturnMessage` を定義してください。

```json
{
    "Action": "EditData",
    "Target": "TsCore/Dialogues",
    "Entries": {
        "Example.Mod_ReturnMessage": {
            "Text": "{{i18n:ReturnMessage}}",
            "Condition": "!PLAYER_HAS_MAIL Current Example.Mod_ReturnMessage_Shown Received",
            "AfterActions": [
                "AddMail Current Example.Mod_ReturnMessage_Shown Received"
            ]
        }
    }
}
```

メッセージを表示するタイルのBackレイヤーに以下のタイルプロパティを設定します。

```text
TouchAction = TsCoreDialogue Example.Mod_ReturnMessage
```

Dialogueを閉じると `AfterActions` で受信済みメールフラグが追加されます（実際の手紙は届きません）。フラグがある場合は `Condition` が成立せず、`FailText` を指定していないのでDialogueは表示されません。詳細は [Dialogue System](ModderGuide_DialogueSystem.md) を参照してください。

`Data/TriggerActions` にリセット処理を登録します。

```json
{
    "Action": "EditData",
    "Target": "Data/TriggerActions",
    "Entries": {
        "Example.Mod_ReturnMessage_Reset": {
            "Id": "Example.Mod_ReturnMessage_Reset",
            "Trigger": "DayStarted TsCoreTimeChanged",
            "Condition": "PLAYER_HAS_MAIL Current Example.Mod_ReturnMessage_Shown Received",
            "Actions": [
                "RemoveMail Current Example.Mod_ReturnMessage_Shown Received"
            ],
            "MarkActionApplied": false
        }
    }
}
```

次にゲーム内時刻が変化した際にフラグを削除します。`DayStarted` を併記することで翌日まで残ったフラグも削除できます。実時間のクールダウンやDialogueを閉じてからゲーム内時間で必ず10分経過するという意味ではありません。次のTrigger実行後に再度メッセージを表示できます。例のIDは自分のContent Pack固有のIDに置き換えてください。

------------------------------------------------------------------------

<a id="ignoremissinglocationwarnings"></a>

# IgnoreMissingLocationWarnings (v2.1.2)

既存セーブに保存されているLocationが現在存在せず、移行先も見つからない場合、Stardew Valleyは通常 `Ignored unknown location '...' in save data.` という警告を出力します。意図的に廃止したLocation（イベント再生用のダミーマップなど）については、`TsCore/IgnoreMissingLocationWarnings` でその警告だけをT's CoreのTRACEログに変更できます。

```json
{
    "Action": "EditData",
    "Target": "TsCore/IgnoreMissingLocationWarnings",
    "Entries": {
        "Custom_ExampleMod_OldEventMap": true
    }
}
```

Data AssetはLocation内部名（`string`）をキー、真偽値（`bool`）を値とする辞書です。セーブに保存されている正確なLocation名（`NameOrUniqueName`、大文字・小文字を区別）を指定します。Map Assetのパスや翻訳された名称ではありません。複数登録可能です。`true` で該当WARNをTRACEへ変更し、`false` または未登録の場合はバニラのWARNを維持します。部分一致やワイルドカードは使用できません。

TRACEログの例（元の警告に追加情報がある場合は保持します）：

```text
[T's Core] Ignored retired location 'Custom_ExampleMod_OldEventMap' in save data.
```

通常のSMAPIコンソールには表示されず、ログファイルには記録されます。セーブの読み込み・Location移行・保存処理は変更しません。現存するLocationは通常どおり読み込まれ、`FormerLocationNames` の移行処理にも影響しません。設定を取得できない場合やゲーム側のコード変更等で警告パッチを適用できない場合は、バニラの警告を維持します。

> **重要：** 保存データが不要になった、意図的に廃止したLocationだけを登録してください。消失したLocationやそのアイテムを復元する機能ではありません。導入ミスなどによる想定外のLocation消失の警告を隠す目的には使用しないでください。セーブの読み込み時点で定義を取得できるよう、例えば条件のない `EditData` パッチで登録します。

------------------------------------------------------------------------

<a id="compatibility-and-game-fixes"></a>

# Compatibility and Game Fixes

T's Coreには、T's Modsで使用するための内部的な互換性修正やゲーム動作の補完も含まれています。

これらは個別の公開APIを提供する機能ではなく、該当するFarmHouse、Map、天候、配偶者部屋の動作を必要に応じて自動的に補正します。

## FarmHouse Warp Fix

通常の玄関ではなくカスタムWarpからFarmHouseへ入った場合、Stardew ValleyがLocationの初期化時にプレイヤーをFarmHouseの玄関位置へ移動させることがあります。

T's Coreはこの場合に本来のカスタムWarp先を維持します。通常の玄関からのWarpやCellarからFarmHouseへのWarpでは、Stardew Valley標準の動作を維持します。

## Rain Totem Location Context Fix

Stardew ValleyのLocationでは、`RainTotemAffectsContext` を使用してレイントーテムの効果を別のLocation Contextへ向けることができます。

T's Coreは、Default以外のContextが指定された場合に、翌日の雨が対象Contextへ正しく反映されないことがある問題を補正します。

## Cellar Entrance Fix

FarmHouse Mapの再構築や再読み込み後に、Cellarへの入口やWarp状態が消える場合があります。

T's CoreはCellarが開放済みのFarmHouseで必要に応じてStardew Valley標準のCellarタイル、Cellar Warp、関連する床状態を再適用します。 v1.9.1ではFarmHouseのMap Assetが無効化された場合にも再適用を予約し、Content PatcherなどによるMap再読み込み後にFarmHouse Mapが再構築された場合でもCellar入口を復元できるようになりました。

## Spouse Room Tile Fix

Stardew ValleyのFarmHouse Renovation処理によって、配偶者部屋付近のカスタムFront LayerタイルがVanillaタイルで上書きされる場合があります。

T's Coreは、その位置がVanillaのタイル状態ではない場合に既存のカスタムタイルを維持できます。

この修正はT's Coreの設定にある **配偶者部屋のタイル修正** で切り替えられます。使用しているFarmHouse Modによっては、この設定は必要ありません。

## Custom Spouse Room Window Fix

Content Patcherから読み込まれたカスタム配偶者部屋では、通常の `indoor` の窓タイルを使用していても、配偶者部屋のMap Override処理によって別のTileSheet IDが割り当てられる場合があります。その結果、Stardew Valley標準の `DayTiles`、`NightTiles`、`WindowLight` による窓の昼夜切り替えが正しく生成・維持されないことがあります。

T's Coreは、このような配偶者部屋の窓でもStardew Valley標準の昼夜切り替え処理を利用できるよう補正します。また、すでに夜または雨天の状態でカスタム配偶者部屋が再読み込みされた場合は、夜用タイル状態を再適用します。

## Mod Name Tooltip・Better Crafting互換性修正 (v2.1.2)

Mod Name TooltipとT's Coreを併用する場合に、Modの読み込み順序によってBetter CraftingのレシピツールチップへのHarmonyパッチ適用が失敗する問題を修正しました。素材不要レシピの表示仕様は変わりません。Content Packの定義やModの読み込み順序を変更する必要はありません。詳細は [Ingredient-Free Recipes](ModderGuide_IngredientFreeRecipes.md) を参照してください。

## PublicAccessTV互換性修正 (v2.1.2)

PublicAccessTVによる追加番組がTVの番組選択メニューに表示されなくなる問題を修正しました。PublicAccessTVが導入されている場合は、T's CoreのカスタムTV操作用パッチのみをMod初期化時ではなく `GameLaunched` 時に適用します。未導入の場合は従来の適用タイミングを維持します。Content Packの変更は不要です。詳細は [Custom Furniture](ModderGuide_CustomFurniture.md) を参照してください。

------------------------------------------------------------------------

<a id="notes"></a>

## チャット欄の位置修正（v2.1.5）

ゲームのズーム倍率が100%未満の状態でセーブを読み込んだ際、バニラのチャット欄が画面上方へずれる問題を修正しました。ロード後のUI描画時に画面ごとに一度だけ正しい位置を確認し、必要な場合のみゲーム標準の位置再計算を行います。独自のチャット欄を使用するModには介入しません。設定は不要です。

## 通常ワープ・水槽の互換性修正（v2.1.5）

通常ワープのフェード修正については[Warp Services](ModderGuide_WarpServices.md)、PreciseFurnitureとの水槽互換性については[Custom Furniture](ModderGuide_CustomFurniture.md)を参照してください。

## Warpの画面移行と祭りの入場制限（v2.2.0）

移動先でイベントが開始される場合や、祭りの入場制限でWarpが実行されない場合に暗転したままになる問題を修正しました。演出開始前の入場制限の判定など、現在の動作は [Warp Services](ModderGuide_WarpServices.md#warp-festival-and-arrival-events) を参照してください。

## Ultra Smoothとの互換性修正（v2.2.1）

BigCraftable Extensionのテクスチャ描画範囲外判定について、Ultra Smooth 2.9.22の描画処理の変更に対応しました。旧Object描画ループにも引き続き対応します。詳細は [BigCraftable Extension](ModderGuide_BigCraftableExtension.md#ultra-smooth-compatibility) を参照してください。

## 注意事項

T's CoreのTile ActionはBigCraftable Extensionで使用できます:

``` json
{
    "TileAction": "TsCore_Sleep"
}
```

または:

``` json
{
    "TileAction": "TsCore_Sleep Remove"
}
```

`TsCore_Sleep` は最後に使用した永続的なT's Core睡眠場所を記憶します。

`TsCore_Sleep Remove` は睡眠場所を保存せず、それまで記憶されていたT's Core睡眠場所を消去します。

永続的なT's Core睡眠場所は次の情報を基に識別されます:

``` text
Location + Anchor position + Big Craftable type
```

個々の物理的なObject Instanceそのものを識別するものではありません。

T's CoreのGame State Queryでは、否定を含む標準のGame State Query構文を使用できます:

``` text
!TsCore_LOCATION_CATEGORY Target Dungeon
```

現在対応しているT's CoreのLocation Category:

``` text
Dungeon
```

今後のT's Core Versionでは、追加のTile Action、Game State Query、その他の小規模な公開機能がこのページに記載される場合があります。

------------------------------------------------------------------------

## Modder Guide

-   ← [Polyamory Sweet Rooms Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
-   ↑ [Guide Index](#top)
-   → *(ガイド終了)*

← [READMEに戻る](../../README.md)

← [Modder Guideに戻る](ModderGuide.md)

## イベントと家具の互換性改善（v2.1.6）

イベント終了時のWarp・暗転・BGMの引き継ぎについては [Event Commands](ModderGuide_EventCommands.md) を参照してください。PreciseFurnitureとWeapons on Displayの家具互換性については [Custom Furniture](ModderGuide_CustomFurniture.md) を参照してください。
