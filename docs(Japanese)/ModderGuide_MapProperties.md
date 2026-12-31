# 📖 Modder Guide

このガイドでは、**T's Core** がContent
Patcher向けに提供している公開機能の使用方法を説明します。

<a id="top"></a>

## Guide Index

-   📄 [Relationship Services](ModderGuide_RelationshipServices.md)
-   📄 [Location Services](ModderGuide_LocationServices.md)
-   📄 [Warp Services](ModderGuide_WarpServices.md)
-   ✅ **Map Properties** *(現在のページ)*
-   📄 [Building Services](ModderGuide_BuildingServices.md)
-   📄 [BigCraftable Extension](ModderGuide_BigCraftableExtension.md)
-   📄 [Custom Objects](ModderGuide_CustomObjects.md)
-   📄 [Dialogue System](ModderGuide_DialogueSystem.md)
-   📄 [Migration System](ModderGuide_MigrationSystem.md)
-   📄 [Notification System](ModderGuide_NotificationSystem.md)
-   📄 [Content Patcher
    Integration](ModderGuide_ContentPatcherIntegration.md)
-   📄 [Position Picker](ModderGuide_PositionPicker.md)
-   📄 [Post Renovation Patch](ModderGuide_PostRenovationPatch.md)
-   📄 [Polyamory Sweet Rooms
    Integration](ModderGuide_PolyamorySweetRoomsIntegration.md)
-   📄 [Other Features](ModderGuide_OtherFeatures.md)

← [READMEに戻る](../../README.md)

← [Modder Guideに戻る](ModderGuide.md)

------------------------------------------------------------------------

# Map Properties

T's
Coreでは、C#コードを必要とせずにLocationへ追加の動作を設定できるカスタムMap
Propertyを提供しています。

これらのPropertyはMapへ直接追加でき、Content
Patcherやその他のMapベースのModから使用することを想定しています。

このガイドでは、現在T's Coreが対応しているカスタムMap
Propertyについて説明します。

------------------------------------------------------------------------

## 目次

-   [Timed Exit](#timed-exit)
-   [TsCoreGreenhouse](#tscoregreenhouse)
-   [TsCoreNoFruitTree](#tscorenofruittree)
-   [TsCoreFruitTreeGround](#tscorefruittreeground)
-   [TsCoreFruitTreeGroundTexture](#tscorefruittreegroundtexture)
-   [TsCoreFruitTreeIgnoreDebris](#tscorefruittreeignoredebris)
-   [TsCoreDecoratableGreenhouse](#tscoredecoratablegreenhouse)
-   [TsCoreAlwaysFront レイヤー](#tscorealwaysfront-レイヤー)
-   [TsCoreAmbientLight](#tscoreambientlight)
-   [TsCoreSecretWoodsEffects](#tscoresecretwoodseffects)
-   [TsCoreSecretWoodsMusic](#tscoresecretwoodsmusic)
-   [TsCoreAllowHorseWarp](#tscoreallowhorsewarp)
-   [TsCoreWaterColor](#tscorewatercolor)
-   [TsCoreUseTileFootstepSounds](#tscoreusetilefootstepsounds)
-   [TsCoreFixedFootstepType](#tscorefixedfootsteptype)
-   [TsCoreFootstepSound](#tscorefootstepsound)
-   [TsCorePlayerLight](#tscoreplayerlight)
-   [TsCoreLoopMusic](#tscoreloopmusic)
-   [TsCoreDynamicMusic](#tscoredynamicmusic)
-   [TsCoreNoFurniture](#tscorenofurniture)
-   [TsCorePreventDebrisSinking](#tscorepreventdebrissinking)
-   [Transfer Chests](ModderGuide_TransferChests.md)
-   [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md)
-   [TsCoreSeasonalTerrainFeatures](#tscoreseasonalterrainfeatures)
-   [TsCoreTimedExit](#tscoretimedexit)
-   [TsCoreTimedExitMessage](#tscoretimedexitmessage)
-   [TsCoreTimedExitSound](#tscoretimedexitsound)
-   [翻訳されたMessageを使用する](#using-translated-messages)
-   [使用例](#examples)
-   [動作](#behavior)
-   [エラー処理](#error-handling)
-   [注意事項](#notes)

------------------------------------------------------------------------

## Timed Exit

Timed
Exitを使用すると、指定したゲーム内時刻以降にプレイヤーをLocationから自動的にワープさせることができます。

次のMap Propertyを使用して設定します。

  -----------------------------------------------------------------------------------------------------------------
  Property                   必須                  説明
  -------------------------- --------------------- ----------------------------------------------------------------
  `TsCoreTimedExit`          ✅                    Locationから退出する時刻と、使用するT's Core Warp
                                                   Actionを指定します。

  `TsCoreTimedExitMessage`   ✅                    ワープ前に表示するMessageを指定するか、Messageを無効にします。

  `TsCoreTimedExitSound`     任意                  Timed Exitが発動したときに再生するAudio Cueを指定します。
  -----------------------------------------------------------------------------------------------------------------

Timed Exitは既存のT's Core Warp
Actionを使用するため、行き先には次の機能を利用できます。

-   Warp Provider
-   Location名
-   座標の直接指定
-   向きの指定
-   WarpのAudio Cue
-   Audio Cueの繰り返し設定
-   Blackoutの時間設定
-   Audio Cueの再生開始遅延

Warp ActionとWarp Providerの詳しい情報については、[Warp
Services](ModderGuide_WarpServices.md) ガイドを参照してください。

------------------------------------------------------------------------

## TsCoreTimedExit

`TsCoreTimedExit` は、Timed Exitが有効になるゲーム内時刻と、実行するWarp
Actionを指定します。

### 構文

``` text
<Time> <WarpAction> <WarpAction arguments...>
```

例:

``` text
2100 TsCoreWarp Farm 64 15
```

または:

``` text
2100 TsCoreMagicWarp FarmHouseFront Down
```

最初の値はゲーム内時刻です。

時刻より後ろの部分には、既存のT's Core Warp
Actionと同じ通常の構文を使用します。

対応しているWarp Action:

-   `TsCoreWarp`
-   `TsCoreMagicWarp`
-   `TsCoreMagicWarp_Simple`

例:

``` text
2100 TsCoreWarp Farm 64 15
2100 TsCoreMagicWarp Farm 64 15
2100 TsCoreMagicWarp_Simple FarmHouseFront
2100 TsCoreMagicWarp FarmHouseFront Down wand
2100 TsCoreMagicWarp FarmHouseFront Auto wand 3 100 200 250
```

Timed Exitは独自のワープシステムを使用しているわけではありません。

Warp Actionは、通常のTile ActionやTouch Actionと同じT's Core Warp
Servicesへ渡されます。

そのため、Warp ProviderやWarp Actionの省略可能な引数は、[Warp
Services](ModderGuide_WarpServices.md)
ガイドに記載されているものと同じように動作します。

------------------------------------------------------------------------

### 時刻による動作

現在のゲーム内時刻が設定時刻と同じか、それより後になるとTimed
Exitが有効になります。

例:

``` text
2100 TsCoreWarp Farm 64 15
```

は次の時刻に有効になります:

``` text
21:00
```

設定時刻になった時点ですでにプレイヤーがそのLocation内にいる場合、Timed
Exitが発動します。

設定時刻を過ぎてからプレイヤーがそのLocationへ入った場合も、Timed
Exitはすぐに発動します。

たとえば次の設定では:

``` text
2100 TsCoreWarp Farm 64 15
```

Timed Exitは次のどちらの場合にも発動します:

``` text
20:50 → 21:00
```

また、プレイヤーが次の時刻にLocationへ入った場合:

``` text
22:00
```

この動作により、設定時刻を過ぎてからLocationへ入るだけでTimed
Exitを回避することはできません。

------------------------------------------------------------------------

## TsCoreTimedExitMessage

`TsCoreTimedExitMessage` は、Timed
Exitが発動したときに表示するMessageを制御します。

MessageはWarp Actionを実行する前に表示されます。

3種類の形式に対応しています。

------------------------------------------------------------------------

### Messageを直接指定する

通常の値を指定すると、その内容がDialogueとして直接表示されます。

``` text
TsCoreTimedExitMessage = The facility is now closed.
```

プレイヤーがDialogueを閉じた後にWarp Actionが実行されます。

------------------------------------------------------------------------

### Messageを表示しない

次のように指定します:

``` text
TsCoreTimedExitMessage = false
```

これによりDialogueを無効にできます。

Timed Exitが発動すると、Warp Actionがすぐに実行されます。

大文字と小文字は区別されないため、次の値はすべて同じように扱われます:

``` text
false
FALSE
False
```

これらはすべて同じ扱いになります。

`false` として判定されるのは、実際のMap Propertyの値だけです。

翻訳されたMessage内にたまたま次の文字列が含まれていても:

``` text
false
```

通常どおりDialogueとして表示されます。

------------------------------------------------------------------------

### Strings/StringsFromMapsのKey

値全体がダブルクォーテーションで囲まれている場合、T's
Coreはその値を次のData AssetのKeyとして扱います:

``` text
Strings/StringsFromMaps
```

例:

``` text
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
```

T's Coreは次の値を読み込み:

``` text
Strings/StringsFromMaps:MyMod_TimedExitMessage
```

取得したテキストを表示します。

この形式は翻訳されたMessageを使用する場合に便利です。

値全体がダブルクォーテーションで囲まれていない場合は、通常のMessage本文として扱われます。

例:

``` text
The shop closes at "21:00".
```

は、値全体がダブルクォーテーションで囲まれていないため、そのまま直接表示されます。

------------------------------------------------------------------------

### Dialogueの書式

Timed ExitのMessageでは、Stardew ValleyのMap
Messageと同じ基本的なDialogue書式を使用できます。

次のように指定します:

``` text
^
```

で改行します。

例:

``` text
The facility is now closed.^Please come again tomorrow.
```

おおよそ次のように表示されます:

``` text
The facility is now closed.
Please come again tomorrow.
```

次のように指定します:

``` text
#
```

で次のDialogueページへ進みます。

例:

``` text
The facility is now closed.#Thank you for visiting.
```

ページ間を移動している間はWarp Actionは実行されません。

最後のDialogueを閉じた後にのみ実行されます。

2つの記号を組み合わせて使用することもできます:

``` text
The facility is now closed.^Please prepare to leave.#Thank you for visiting.
```

------------------------------------------------------------------------

## TsCoreTimedExitSound

`TsCoreTimedExitSound` は、Timed Exitが発動したときにStardew
ValleyのAudio Cueを任意で再生します。

例:

``` text
TsCoreTimedExitSound = crystal
```

Audio CueはTimed Exitの処理開始時に再生されます。

Messageが有効な場合、Messageを表示するときにSoundが再生されます。

次の場合:

``` text
TsCoreTimedExitMessage = false
```

Warp Actionが始まる直前にSoundが再生されます。

例:

``` text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

処理の流れは次のとおりです:

``` text
Timed Exit triggered
    ↓
Play "crystal"
    ↓
Display message
    ↓
Player closes message
    ↓
Perform Warp Action
```

`TsCoreTimedExitSound` Propertyが指定されていない場合、Timed
Exit用の追加Soundは再生されません。

空の値も、追加Soundなしとして扱われます。

> **注意:** `TsCoreTimedExitSound` は、Warp Action自体に設定するAudio
> Cueとは別のものです。
>
> そのため、Timed
> Exitでは退出Messageの表示時に1つのSoundを再生し、実際のワープ中にはWarp
> Action側で別のSoundを使用できます。

例:

``` text
TsCoreTimedExit = 2100 TsCoreMagicWarp Farm 64 15 Auto wand
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

では次のSoundが再生されます:

``` text
crystal
```

Timed Exitの発動時に再生され、

``` text
wand
```

はMagic Warpの一部として再生されます。

------------------------------------------------------------------------

<a id="using-translated-messages"></a>

## 翻訳されたMessageを使用する

翻訳されたDialogueを使用する場合は、Messageを次のData Assetへ追加します:

``` text
Strings/StringsFromMaps
```

Content Patcherを使用して追加します。

例:

``` json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

次に、Content Packのi18nファイルへ対応するEntryを追加します。

例:

``` json
{
    "MyMod_TimedExitMessage": "The facility is now closed.^Please prepare to leave.#Thank you for visiting."
}
```

その後、Map PropertyからそのKeyを参照できます:

``` text
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
```

Content Patcherは `Strings/StringsFromMaps` を編集する際にi18n
Tokenを解決し、Timed Exitが発動したときにT's
Coreがその翻訳済みテキストを読み込みます。

これにより、同じMap
Propertyから現在のプレイヤーに適した言語のMessageを表示できます。

> **注意:** Content Patcherのi18n TokenをMap
> Propertyへ直接記述する方法には対応していません。
>
> 例:
>
> ``` text
> TsCoreTimedExitMessage = {{i18n:MyMod_TimedExitMessage}}
> ```
>
> この形式はT's Coreでは解決されません。
>
> 代わりに、上記のように `Strings/StringsFromMaps` を使用してください。

------------------------------------------------------------------------

<a id="examples"></a>

## 使用例

### 基本的なTimed Exit

次のPropertyでは21:00にMessageを表示し、Dialogueを閉じた後にプレイヤーをFarmへワープさせます。

``` text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
```

------------------------------------------------------------------------

### MessageなしのTimed Exit

``` text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = false
```

21:00以降になると、Warp Actionがすぐに実行されます。

------------------------------------------------------------------------

### Sound付きのTimed Exit

``` text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

Timed Exitが発動すると:

1.  `crystal` が再生されます。
2.  Messageが表示されます。
3.  Messageを閉じた後にWarp Actionが実行されます。

------------------------------------------------------------------------

### Warp Providerを使用するTimed Exit

``` text
TsCoreTimedExit = 2100 TsCoreMagicWarp FarmHouseFront Down
TsCoreTimedExitMessage = The facility is now closed.
TsCoreTimedExitSound = crystal
```

この例では組み込みの:

``` text
FarmHouseFront
```

Warp Providerを、固定された行き先座標の代わりに使用します。

------------------------------------------------------------------------

### 翻訳されたMessageを使用するTimed Exit

Map Property:

``` text
TsCoreTimedExit = 2100 TsCoreWarp Farm 64 15
TsCoreTimedExitMessage = "MyMod_TimedExitMessage"
TsCoreTimedExitSound = crystal
```

Content Patcher:

``` json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

i18n:

``` json
{
    "MyMod_TimedExitMessage": "The facility is now closed.^Please prepare to leave.#Thank you for visiting."
}
```

------------------------------------------------------------------------

### Content Patcher EditMapの例

Timed Exit Propertyは、Content
Patcherを使用してMapへ追加することもできます。

例:

``` json
{
    "Action": "EditMap",
    "Target": "Maps/Custom_MyLocation",
    "MapProperties": {
        "TsCoreTimedExit": "2100 TsCoreMagicWarp FarmHouseFront Down",
        "TsCoreTimedExitMessage": "\"MyMod_TimedExitMessage\"",
        "TsCoreTimedExitSound": "crystal"
    }
}
```

翻訳テキストは別のPatchで登録できます:

``` json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "MyMod_TimedExitMessage": "{{i18n:MyMod_TimedExitMessage}}"
    }
}
```

------------------------------------------------------------------------

<a id="behavior"></a>

## 動作

Timed Exitは主に次の2つの状況で確認されます:

-   ゲーム内時刻が変化したとき
-   ローカルプレイヤーがLocationへ入ったとき

これにより、設定した退出時刻の時点ですでにLocation内にいる場合と、退出時刻を過ぎてからLocationへ入った場合の両方に対応できます。

Timed Exitの処理が開始されると、T's
CoreはDialogueが終了するまで待ってからWarp Actionを実行します。

Messageに次の記号で区切られた複数ページが含まれている場合:

``` text
#
```

プレイヤーは通常どおり各ページを進めることができます。

Warp Actionは、Dialogue全体を閉じた後にのみ開始されます。

次の場合:

``` text
TsCoreTimedExitMessage = false
```

Dialogueによる待機はなく、Warp Actionがすぐに開始されます。

------------------------------------------------------------------------

<a id="error-handling"></a>

## エラー処理

T's Coreは退出処理を実行する前にTimed Exit Propertyを検証します。

不正な設定はSMAPIログへ出力されます。

例:

-   `TsCoreTimedExitMessage` が存在しない
-   `TsCoreTimedExitMessage` が空
-   時刻の値が不正
-   対応していないWarp Action
-   `Strings/StringsFromMaps` のKeyが存在しない
-   翻訳Keyが空
-   Warp Actionの引数が不正

T's CoreがTimed Exitの動作を判断できなくなる設定エラーの場合、Warp
Actionは実行されません。

たとえば次の場合:

``` text
TsCoreTimedExitMessage = "MissingMessageKey"
```

が次のData Assetに存在しないKeyを参照している場合:

``` text
Strings/StringsFromMaps
```

T's Coreはエラーをログへ出力し、Timed Exitを実行しません。

------------------------------------------------------------------------

### 不正なAudio Cue

次のPropertyに不正な値が指定されていても:

``` text
TsCoreTimedExitSound
```

Timed Exitの処理自体は継続されます。

例:

``` text
TsCoreTimedExitSound = InvalidAudioCue
```

T's Coreはエラーをログへ出力しますが、通常のTimed Exit処理は継続します。

Messageが有効な場合:

``` text
Invalid audio cue
    ↓
Error logged
    ↓
Display message
    ↓
Perform Warp Action
```

Messageが無効な場合:

``` text
Invalid audio cue
    ↓
Error logged
    ↓
Perform Warp Action
```

これにより、任意設定であるSoundの設定エラーによって実際の退出処理が妨げられることを防ぎます。

------------------------------------------------------------------------

<a id="notes"></a>

## TsCoreGreenhouse

`TsCoreGreenhouse` を設定すると、カスタムLocationをGreenhouseとして扱い、Fruit Treeを植えられるTileをBack Layerの `Type` で制限できます。

### 構文

``` text
TsCoreGreenhouse = <許可するType>[, <許可するType>...]
```

例:

``` text
TsCoreGreenhouse = Dirt
```

複数指定する場合:

``` text
TsCoreGreenhouse = Dirt, Grass
```

v2.0.4 以降は `None` も指定できます。`None` は `Back` タイルの `Type` が未設定であることを意味します（例：`Dirt, Grass, None`）。

v2.1.1 以降は `All` を指定できます。Type未設定や独自Typeも含め、すべての床Typeを許可します。`All` のみ大文字・小文字を区別しません。`TsCoreNoFruitTree` の禁止範囲やバニラの障害物・果樹間隔などの制限は引き続き適用されます。

このMap Propertyが存在するLocationは、T's CoreによってGreenhouseとして扱われます。これにより、Stardew Valley本体のGreenhouseと同様の植え付け動作を利用できます。

Fruit Treeについては、`TsCoreGreenhouse` の値がBack Layerの `Type` Tile Propertyに対する許可リストとしても使用されます。`All` を指定しない場合、Fruit Treeの植樹には許可リストのType（または `None`）との一致が必要です。

たとえば:

``` text
TsCoreGreenhouse = Dirt
```

の場合、Fruit Treeを植えられるTileのBack Layerには次を設定します。

``` text
Type = Dirt
```

複数のTypeはカンマ区切りで指定できます。個別Typeの比較では大文字・小文字を区別します（`All` を除く）。

この制限はFruit Treeを実際に設置する判定時だけ適用されます。設置プレビューについてはStardew Valley本体のGreenhouse判定を維持します。

また、`Type` が設定されていないTileで直前のTileの足音が残らないよう、これらのLocationでは足音判定前にFootstepの状態をリセットします。

`All` の使用例:

``` text
TsCoreGreenhouse = All
TsCoreNoFruitTree = 10 5 15 8
TsCoreSeasonalTerrainFeatures = T
```

季節に応じた地形要素の見た目を維持したい場合は [TsCoreSeasonalTerrainFeatures](#tscoreseasonalterrainfeatures) を併用できます。

### Content Patcherでの例

``` json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyGreenhouse",
  "MapProperties": {
    "TsCoreGreenhouse": "Dirt"
  }
}
```

------------------------------------------------------------------------

## TsCoreSecretWoodsEffects

v2.1.1 以降、バニラの秘密の森（Woods）の視覚的な演出をカスタムMapに適用できます。

``` text
TsCoreSecretWoodsEffects = T
```

Map Propertyの型はStringです。`true` / `T` で有効、`false` / `F` / 未設定 / その他の値では無効です（大文字・小文字は区別しません）。この真偽値の書式は、以下の `TsCoreSecretWoodsMusic`、`TsCoreAllowHorseWarp`、`TsCoreSeasonalTerrainFeatures` でも共通です。

- 秘密の森固有の環境光（RGB 150, 120, 50 を基準）と時刻に応じた変化。
- 浮遊する光の粒と、春・夏・秋の葉っぱの演出。冬は葉っぱのみ生成せず、雨天時は粒と葉っぱを生成しません。
- Map由来の光源（`Light` Map Propertyなど）の透明度を日没に合わせて調整します。家具などの光源は対象外です。
- `TsCoreAmbientLight` と併用する場合は秘密の森の環境光が優先されます。

バニラのWoodsに重複適用することはありません。切り株、スライム、石像などのゲーム処理は追加しません。BGMは別のPropertyで設定します。

## TsCoreSecretWoodsMusic

v2.1.1 以降、秘密の森のBGMの選曲動作を再現できます。

``` text
TsCoreSecretWoodsMusic = T
```

`Data/Locations` の `Woods` の音楽定義を参照し、選曲・再生・停止はゲーム本体の処理を使用します。対象Mapの旧 `Music` Map Propertyによる選曲も抑制されます。独自の `Music` / `MusicIgnoredInRain` をLocationDataへ定義する必要はありません。BGM以外のLocationDataは変更されません。

バニラの条件では日中に `woodsTheme` が選択され、雨天時や夜間の入場時には再生が抑制されます。すでに再生中のBGMが夜になった瞬間に強制停止するわけではありません。滞在中は再生が続き、Map移動時に停止・切り替えが行われることがあります（バニラ準拠）。他ModによるWoodsの音楽定義の変更も反映されます。

### Content Patcherでの例

``` json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyWoods",
  "MapProperties": {
    "TsCoreSecretWoodsEffects": "T",
    "TsCoreSecretWoodsMusic": "T"
  }
}
```

2つのPropertyは独立して使用できます。

## TsCoreAllowHorseWarp

v2.1.1 以降、屋外から屋内へ馬に乗ったままWarpできるようにします。

``` text
TsCoreAllowHorseWarp = T
```

**Warp先の屋内Map** に設定します。バニラの降馬判定のみを変更し、馬やプレイヤーの移動・同期には既存処理を使用します。未設定・無効のMap、屋外へのWarp、祭りなどの別の降馬処理には変更を加えません。通路の幅や当たり判定も変更しません。

## TsCoreWaterColor

v2.1.1 以降、水面エフェクト（波）の描画色と透明度倍率を指定できます。屋内・屋外の両方で使用できます。

### 構文

``` text
TsCoreWaterColor = R G B Opacity
```

| 項目 | 内容 |
|---|---|
| R / G / B | 0～255の整数 |
| Opacity | 0～1の倍率。小数点は `.` を使用 |

空白区切りのStringで指定します。内部では `new Color(r, g, b) * opacity` を使用し、RGBとアルファ値に倍率を適用します。`0` は波のみを完全に透明化します。マップ・タイルともに未設定・不正な値の場合はバニラの描画色を維持し、不正な値では警告が出力されます。

季節で色が変化することはなく、水面の描画処理だけを変更します。水タイル自体、釣り判定、波のアニメーションは変更しません。

### 屋内Mapでの例

``` text
indoorWater = T
TsCoreWaterColor = 50 100 200 0.5
```

Back Layerの対象Tileにバニラの `Water` Tile Propertyも設定してください。`indoorWater` は屋内で水面エフェクトを有効にするバニラのMap Propertyです。屋外では通常不要です。

### カラー設定例

#### バニラの特殊マップ

| 用途 | 設定値 |
|---|---|
| 鉱山20階（通常） | `50 100 200 0.5` |
| 鉱山60階（氷） | `50 100 200 0.5` |
| 鉱山100階（溶岩） | `255 0 0 0.8` |
| 下水道 | `50 205 50 0.75` |

#### バニラの季節別カラー

| 用途 | 設定値 |
|---|---|
| 春 | `120 200 255 0.5` |
| 夏 | `60 240 255 0.5` |
| 秋 | `255 130 200 0.5` |
| 冬 | `130 80 255 0.5` |

#### カスタムカラー

| 用途 | 設定値 |
|---|---|
| 白 | `255 255 255 0.5` |
| 水色 | `100 200 255 0.5` |
| 深青色 | `30 60 180 0.5` |
| 青緑色 | `50 220 200 0.5` |
| 緑 | `50 200 100 0.5` |
| 黄緑 | `150 200 50 0.5` |
| 紫 | `180 80 255 0.5` |
| 桃色 | `255 150 200 0.5` |
| 黄色 | `255 215 50 0.5` |
| 橙色 | `255 120 30 0.8` |
| 茶色 | `150 100 50 0.5` |
| 灰色 | `150 150 150 0.5` |

#### 透明度などの設定例

| 用途 | 設定値 |
|---|---|
| 完全透明 | `255 255 255 0` |
| 薄い白 | `255 255 255 0.25` |
| 減衰なしの白 | `255 255 255 1.0` |
| 薄い黒 | `0 0 0 0.2` |

色の見え方は水面テクスチャ、背景Tile、環境光などに依存します。カスタムカラーは調整用の参考値です。

### タイル単位の水面色（v2.1.8）

同じ4項目の書式を `Buildings` または `Back` のタイル個別プロパティ・タイルシート側のプロパティにも使用できます。有効なBuildings指定、Back指定、マッププロパティ、バニラの順に優先されます。各タイルでは個別プロパティがタイルシート側より優先されます。例：対象の水タイルに `TsCoreWaterColor = 30 90 150 0.7` を指定します。矩形の幅・高さは指定せず、対象の各タイルまたはタイルシートのタイルに設定してください。

## TsCoreUseTileFootstepSounds

マッププロパティ（v2.1.8、屋内のみ）：

```text
TsCoreUseTileFootstepSounds = T
```

`T` または `true`（大文字・小文字を区別しません）。屋内でもバニラの屋外と同様にタイルのTypeに応じた足音を使用します。実際の屋内外判定やタイルデータは変更しません。

## TsCoreFixedFootstepType

マッププロパティ（v2.1.8、屋内のみ）：

```text
TsCoreFixedFootstepType = Stone
```

指定可能なタイプ：`Stone`、`Grass`、`Dirt`、`Wood`、`Snow`、`Indoor`（大文字・小文字不問）。有効な固定タイプはType依存の足音より優先され、季節で変化しません。不正な値ではTypeによる設定またはバニラへ戻ります。

## TsCoreFootstepSound

タイルプロパティ（v2.1.8、屋内外）：

```text
TsCoreFootstepSound = Example.Mod_WaterStep
```

登録済みAudioCue名を指定します（独自SEは `Data/AudioChanges` などで事前に登録）。Buildings、Backの順で検索し、タイル個別プロパティがタイルシート側より優先されます。有効な独自Cueは固定タイプや通常の足音より優先され、利用できない場合は通常の足音選択へ戻ります。音声のみを変更し、Type、砂煙、移動処理は変更しません。

## TsCorePlayerLight

マッププロパティ（v2.1.8）：

```text
TsCorePlayerLight = 4 2
```

空白区切りで半径（0～32、バニラの光源半径の単位）と明るさ（0～10）を指定します。どちらか0なら無効です。小数点は `.` を使用します。現在のマップ内のプレイヤーを追従し、バニラの照明描画を使用します。装備・環境光設定・セーブデータは変更しません。

## TsCoreLoopMusic

マッププロパティ（v2.1.8）：

```text
TsCoreLoopMusic = Example.Mod_CaveMusic
```

登録済みBGMのAudioCueを指定し、曲が終了するたびに同じ曲を再要求します。書式は `AudioCue [MusicIgnoredInRain]` で、末尾に `true` または `false` を指定できます（省略時false）。例：`TsCoreLoopMusic = Example.Mod_CaveMusic true` では現在地が雨天時に通常のBGM制御へ戻ります。イベント、ミニゲーム、日終了、StopMusic付きWarpを優先し、マップを離れるとループ要求を解除します。無効・未登録のCueは通常のBGM制御に戻ります。

## TsCoreDynamicMusic

マッププロパティ（v2.2.2）：

```text
TsCoreDynamicMusic = true
```

プレイヤーが同じLocationに滞在したまま、マップ固有のBGMをゲーム内時刻の変化に応じて切り替える機能です。タイルではなく **Map Property** として設定します。`true` または `T`（大文字・小文字不問）で有効になり、省略または `false` では従来の動作になります。

### 選曲と動作

- 設定されたマップへ進入すると、バニラの進入時BGM制御には介入せず、選択された曲を記録します。日開始時にもこの状態を初期化します。
- ゲーム内時刻が変化するたびにバニラのLocation固有の選曲処理を再評価します。`Data/Locations` の `Music`（Game State Queryによる条件付き選曲、リストの順に判定）、`MusicDefault`、天候・季節の除外設定、および適用される場合は従来の `Music` Map Propertyを使用します。
- 選択曲またはMusicContextが変化した場合にのみ再生要求を変更します。同じ曲の自然終了後に曲を再開したり、常に再生し続けたりする機能ではありません。
- Location固有の曲が選択されず、現在地が雨天の場合はバニラの `rain` を選択します。それ以外で曲が選択されない場合は、以前の再生要求が一致していれば解除し、通常のBGM制御へ戻します。
- 対象となるMusicContextは `Default` と `SubLocation` のみです。他のMusicContextはゲーム側に任せます。

### Content Patcherでの設定例

Content Packの `Changes` 配列に以下の2つのPatchを追加します。マップのアセット名、Location ID、BGMのAudio Cue IDは自分のModに合わせて変更してください。LocationとAudio Cueはあらかじめ登録されている必要があります。

```json
[
  {
    "Action": "EditMap",
    "Target": "Maps/Example.Mod_CustomLocation",
    "MapProperties": {
      "TsCoreDynamicMusic": "true"
    }
  },
  {
    "Action": "EditData",
    "Target": "Data/Locations",
    "Fields": {
      "Example.Mod_CustomLocation": {
        "Music": [
          {
            "Id": "Evening",
            "Track": "Example.Mod_EveningMusic",
            "Condition": "TIME 1800 2600"
          }
        ],
        "MusicDefault": "Example.Mod_DayMusic",
        "MusicContext": "Default",
        "MusicIgnoredInRain": true
      }
    }
  }
]
```

1つ目のPatchでマップの動的BGMを有効にし、2つ目でStardew Valleyの通常のLocation BGMを設定します。この例では `TIME 1800 2600` の条件を満たす時間帯に夜の曲が選択され、条件に合う曲がなければ昼の曲が選択されます。`MusicIgnoredInRain` が有効なので、雨天時はLocation固有の曲が除外されます。

`TsCoreDynamicMusic` 自体に曲名や条件を指定するのではなく、ゲームの通常のBGMデータで選曲を設定します。

### 他のBGM機能との併用

- イベント、ミニゲーム、ミニジュークボックス、日終了処理、Warp中（`StopMusic` を含む）、他の専用MusicContextの制御を優先します。保留された再評価は、それらの制御による制限が解除されると再試行します。
- 他の処理が設定した無関係な `SubLocation` のBGM要求は上書きしません。
- 動的な選曲を使用したい場合は、同じマップに空でない `TsCoreLoopMusic` を設定しないでください。雨天オプションを使用している場合もループプロパティが優先されます。固定曲を繰り返す場合は `TsCoreLoopMusic`、条件によって曲を切り替える場合は `TsCoreDynamicMusic` を使用してください。
- `TsCoreSecretWoodsMusic` が機能している場合は、対象Location独自のBGM定義ではなく、従来どおりWoodsのBGM定義が使用されます。

この機能を使用するContent PackではT's Core v2.2.2以降を必須とし、依存関係に `"MinimumVersion": "2.2.2"` を指定してください。

## TsCoreNoFurniture

Backのタイルプロパティ（v2.1.8）：

```text
TsCoreNoFurniture = (O)286,(O)287,(O)288
```

通常のNoFurniture制限を適用し、カンマ区切りで指定した完全修飾IDだけを例外とします。修飾なしのIDは通常Objectとして扱います（例：`286` = `(O)286`）。空の値は例外なし。他の設置条件は維持されるため、例外アイテムの設置が必ず成功するわけではありません。

## TsCorePreventDebrisSinking

Backのタイルプロパティ（v2.1.8）：

```text
TsCorePreventDebrisSinking = T
```

`T` または `true` を指定します。歩行可能な水タイルでのみDebrisの水没開始を防止し、水以外・歩行不可の水はバニラ判定になります。水の描画、釣り、回収、足音は変更しません。`AllowWaterTiles` とは独立して使用できます。

マップに転送箱を設置するには [Transfer Chests](ModderGuide_TransferChests.md)、Location単位の画像差し替えは [Map Tilesheet Overrides](ModderGuide_MapTilesheetOverrides.md) も参照してください。

## TsCoreSeasonalTerrainFeatures

v2.1.1 以降、温室としての栽培条件を維持したまま、地形要素をLocationの実際の季節に応じて描画できます。屋内・屋外に対応し、`TsCoreGreenhouse` とは独立したPropertyです。

``` text
TsCoreSeasonalTerrainFeatures = T
```

小・大サイズのブッシュ、茶の木、通常の木、果樹、耕した土の季節別描画に対応します。中サイズのブッシュは元から季節対応しており、特殊なブッシュの固有描画は維持します。耕した土の秋の色・冬用テクスチャに対応し、鉱山・火山・浜辺の特殊な土の着色は維持します。作物・牧草の描画は変更しません。

温室判定そのもの、作物の生育条件、果実生成、果樹の植樹制御は変更しません。`TsCoreNoFruitTree` と `TsCoreFruitTreeGround` も引き続き使用できます。

``` json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MySeasonalGreenhouse",
  "MapProperties": {
    "TsCoreGreenhouse": "All",
    "TsCoreSeasonalTerrainFeatures": "T"
  }
}
```

設定変更後は、木のテクスチャ更新などのためMapに入り直してください。

------------------------------------------------------------------------

## TsCoreNoFruitTree

v2.0.4 以降、`TsCoreGreenhouse` を設定したマップで、果樹を植えられない長方形領域を指定できます。`TsCoreGreenhouse` の許可Typeより優先されます。

```text
TsCoreNoFruitTree = 0 1 3 10, 10 15 12 15
```

各領域は `開始X 開始Y 終了X 終了Y` の4つの整数で指定し、カンマで複数指定します。**開始・終了座標の両端を含みます。** 無効な形式の領域は無視されます。

## TsCoreFruitTreeGround

v2.0.4 以降、果樹の根元の地面描画を、植樹位置の `Back` レイヤーにある `Type` タイルプロパティで制御できます。

| マッププロパティの値 | 動作 |
|---|---|
| プロパティ未設定 | バニラの描画判定を維持 |
| `Stone` | `Type=Stone` の位置のみ描画 |
| `Dirt, Wood` | `Type=Dirt` または `Wood` の位置のみ描画 |
| `None` | `Type` が未設定の位置のみ描画 |
| 空文字 `""` | すべての位置で非表示 |

Type名は大文字・小文字を区別します。これは**果樹の根元の地面の表示**に関する設定であり、植樹可能な場所を変更するものではありません。

## TsCoreFruitTreeGroundTexture

v2.1.5から、果樹の根元の地面画像をマップごとに変更できます。

```text
TsCoreFruitTreeGroundTexture = Mods/Example.Mod/FruitTreeGround 16 0
```

書式は `AssetName X Y` です。X/Yは画像内の左上ピクセル座標（0以上）で、16×16ピクセルの範囲を使用します。AssetNameのみの指定では `0 0` を使用します。画像はContent Patcherの `Load` で登録したゲームアセットなどを指定してください。画像範囲外、無効な指定、ロード失敗時はバニラの画像へフォールバックします。

`TsCoreFruitTreeGround` の描画条件は引き続き適用されます。このプロパティだけでは根元の描画を強制せず、植樹条件・果樹本体・果実・影や共有テクスチャを変更しません。

Content Patcherの例：

```json
[
    {
        "Action": "Load",
        "Target": "Mods/Example.Mod/FruitTreeGround",
        "FromFile": "assets/FruitTreeGround.png"
    },
    {
        "Action": "EditMap",
        "Target": "Maps/Custom_ExampleCave",
        "MapProperties": {
            "TsCoreFruitTreeGround": "Stone",
            "TsCoreFruitTreeGroundTexture": "Mods/Example.Mod/FruitTreeGround 16 0",
            "TsCoreFruitTreeIgnoreDebris": "T"
        }
    }
]
```

## TsCoreFruitTreeIgnoreDebris

v2.1.5から、果樹の成長判定時に周囲の雑草・破壊可能な石（鉱石等を含む）・小枝（木片）を無視できます。

```text
TsCoreFruitTreeIgnoreDebris = T
```

`T`（大文字・小文字を区別しない）で有効です。未設定時またはそれ以外の値ではバニラの判定を使用します。これらのObjectを削除する機能ではなく、他の障害物、果樹の植樹条件、通常の木の成長判定は変更しません。`TsCoreGreenhouse` の設定を必須としません。

## TsCoreDecoratableGreenhouse

v2.0.4 以降、`Cellar` 以外のマップに `TsCoreDecoratableGreenhouse = T` を設定すると、地下室と同じ仕組みで壁紙・床材の変更を有効化できます。バニラ温室やカスタム温室向けの機能です。

```json
{
  "Action": "EditMap",
  "Target": "Maps/Greenhouse",
  "MapProperties": {
    "TsCoreDecoratableGreenhouse": "T",
    "FloorIDs": "MyGreenhouseFloor 0",
    "WallIDs": "MyGreenhouseWall 0"
  }
}
```

装飾対象のタイルには `FloorID` / `WallID` を指定してください。領域指定・初期素材・保存の詳細は [Decoratable Cellar ガイド](ModderGuide_DecoratableCellar.md) を参照してください。`Cellar` 型の場所では従来どおり `TsCoreDecoratableCellar` を使用します。

## TsCoreAlwaysFront レイヤー

v2.0.4 以降、`TsCoreAlwaysFront` に加え、末尾に数字を付けた複数のレイヤーを使用できます。

```text
TsCoreAlwaysFront
TsCoreAlwaysFront1
TsCoreAlwaysFront2
```

番号は連番である必要はありません。**末尾が数字のみ**のレイヤー名を認識し、TMX内のレイヤー順に描画します。通常のプレイヤー描画より前面に表示され、重なる成木の果樹の樹冠と農場の建物より背面に表示されます。樹冠は対象レイヤーをすべて描画した後に一度だけ再描画し、農場の建物は重なる部分を前面に再描画します。

---

## TsCoreAmbientLight

`TsCoreAmbientLight` を使用すると、カスタムLocationでVanillaのFarmHouseと同じAmbient Light計算を使用できます。

現在対応している値:

``` text
TsCoreAmbientLight = Farmhouse
```

`Farmhouse` は大文字・小文字を区別しません。

有効なLocationでは、夜へ向かう明るさの変化や雨天時のLightingを含め、Vanilla FarmHouseと同じ方式でAmbient Lightを計算します。FarmHouseと同じ昼夜の明るさ変化を使用したいカスタム屋内Mapなどに利用できます。

### Content Patcherでの例

``` json
{
  "Action": "EditMap",
  "Target": "Maps/Custom_MyHouse",
  "MapProperties": {
    "TsCoreAmbientLight": "Farmhouse"
  }
}
```

------------------------------------------------------------------------

## 注意事項

Map PropertiesはMapベースのModやContent Patcher Content
Packから使用することを想定しており、独自のC#コードは必要ありません。

現在、Timed Exitでは次のPropertyに対応しています:

``` text
TsCoreTimedExit
TsCoreTimedExitMessage
TsCoreTimedExitSound
```

`TsCoreTimedExit` は独自のワープシステムを実装するのではなく、既存のT's
Core Warp Actionを使用します。

そのため、Warp Providerや任意のワープエフェクトを含む通常のWarp
Action機能をすべて利用できます。

可能な場合は固定座標よりWarp
Providerの使用を推奨します。対応するカスタムMapやLocationの変更へ、より柔軟に追従できるためです。

Warp Actionの詳しい構文と利用可能なWarp Providerについては、[Warp
Services](ModderGuide_WarpServices.md) ガイドを参照してください。

今後のT's Coreで、カスタムMap Propertyが追加される場合があります。

------------------------------------------------------------------------

## Modder Guide

-   ← [Warp Services](ModderGuide_WarpServices.md)
-   ↑ [Guide Index](#top)
-   → [Building Services](ModderGuide_BuildingServices.md)

← [READMEに戻る](../../README.md)

← [Modder Guideに戻る](ModderGuide.md)


## `TsCoreOutOfBoundsMask`（v1.9.2）

Map Property `TsCoreOutOfBoundsMask` を `true` にすると、画面に見えているMap範囲外を黒い前景マスクで覆います。Map端に階段や出入口を配置する場合などに利用できます。World_Sorted描画後、AlwaysFrontレイヤーより前のタイミングでマスクを描画します。

```json
{
  "Action": "EditMap",
  "Target": "Maps/FarmHouse",
  "MapProperties": { "TsCoreOutOfBoundsMask": "true" }
}
```

無効にする場合は `"false"` にするかPropertyを削除してください。値は真偽値として判定され、大文字・小文字は区別しません。これは表示用マスクであり、当たり判定やMapの移動可能範囲は変更しません。


## Decoratable Cellar

Cellarマップに`TsCoreDecoratableCellar=T`を指定します。詳しくは[Decoratable Cellarガイド](ModderGuide_DecoratableCellar.md)を参照してください。


## Initial Casks（v2.0.3／熟成ダルの初期配置）

Map Property `TsCoreInitialCasks` で、`Cellar` の**初期配置**に使う熟成ダルや、熟成ダル入りチェストを指定できます。`TsCoreDecoratableCellar` とは独立しており、壁紙・床材の張り替え機能を有効にする必要はありません。

Content PatcherでCellarマップに指定する例：

```json
{
  "Action": "EditMap",
  "Target": "Maps/Cellar",
  "MapProperties": {
    "TsCoreInitialCasks": "6 8 Chest 2 NoStack, 7 8 StoneChest 5, 8 8, 9 8"
  }
}
```

各指定はカンマで区切り、次のいずれかの形式で記述します。

| 形式 | 動作 |
|---|---|
| `X Y` | 座標 `(X, Y)` に熟成ダルを1個配置 |
| `X Y ChestType Count` | 熟成ダルを `Count` 個収納したチェストを配置 |
| `X Y ChestType Count NoStack` | 熟成ダルを1個ずつ別のスロットに収納したチェストを配置 |

`ChestType` に指定できる値は `Chest`、`StoneChest`、`JunimoChest`、`BigChest`、`BigStoneChest` です（大文字・小文字を区別します）。`Count` は1～999です。`NoStack` も大文字・小文字を区別します。`NoStack` 指定時は熟成ダル1個につき1スロットを使うため、個数がチェストの実際の容量を超えないようにしてください。省略時は通常どおりスタック可能です。

**動作と注意事項：**

- 初期配置だけを変更します。継続的に生成したり、配置を並べ直したりする機能ではありません。
- プロパティがない場合は、バニラの熟成ダル初期配置を使用します。
- 有効な指定がある場合は、バニラの初期配置に追加するのではなく、置き換えます。
- セーブデータの読み込み中はカスタム初期配置を行いません。また、既にオブジェクトがあるCellarには適用しないため、保存済みの熟成ダルやチェストを削除・置換しません。
- 座標はマップ範囲内に指定してください。同じ座標を複数指定した場合は最初の指定が優先されます。
- 指定が不正な場合や、チェストに指定数を収納できない場合は警告ログを出し、バニラの初期配置に戻します。
- プロパティを空文字列にすると、初期配置オブジェクトなしを指定できます。

壁紙・床材の張り替えについては[Decoratable Cellarガイド](ModderGuide_DecoratableCellar.md)を参照してください。
