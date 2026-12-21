# Transfer Chests（転送箱）（v2.1.8）

← [Modder Guide](ModderGuide.md) | [README](../README.md)

マップに設置した共有の転送箱から、指定日数後にアイテムを農家へ配送します。目的地には取り出し専用の一時的な受取箱が出現します。C#コードは不要です。依存関係のT's Coreに `MinimumVersion: "2.1.8"` を指定してください。

## マッププロパティ

TiledまたはContent Patcherの `EditMap` / `MapProperties` で、マップ全体に次のStringプロパティを指定します。

```text
TsCoreTransferChest = X Y Destination Days
```

| 項目 | 内容 |
|---|---|
| X Y | 設置元マップのタイル座標（0始まり）。 |
| Destination | `Valley` = ホストの農家、`Island` = 修復済みジンジャーアイランドの農家。大文字・小文字不問。 |
| Days | 最初の投入から配送までのゲーム内日数。0以上の整数、0は1として扱います。 |

複数の定義はカンマ区切りで指定します。同一座標の重複は最初の定義が優先されます。通行可能な水以外のBackタイルを使用し、Buildings・Front・AlwaysFrontのタイル、Warp、既存Objectなどの障害物と重ならないようにしてください。既存Objectは上書きせず、設置できない位置は後から再確認します。

## Content Patcherの例

以下のパッチを `Changes` に追加します。マップ名と座標は使用するものに変更してください。

```json
{
    "Action": "EditMap",
    "Target": "Maps/Custom_ExampleCave",
    "MapProperties": {
        "TsCoreTransferChest": "5 8 Valley 1, 8 8 Island 2",
        "TsCoreTransferChestMessage": "Example.Mod_CargoArrived",
        "TsCoreTransferChestLostAndFoundMessage": "Example.Mod_CargoLostAndFound"
    }
}
```

通知用プロパティは任意です。直接の文章やアセットパスではなく `Strings/StringsFromMaps` のキーを指定します。Content Patcherから翻訳された文章を登録する例：

```json
{
    "Action": "EditData",
    "Target": "Strings/StringsFromMaps",
    "Entries": {
        "Example.Mod_CargoArrived": "{{i18n:cargo.arrived}}",
        "Example.Mod_CargoLostAndFound": "{{i18n:cargo.lostAndFound}}"
    }
}
```

Content Packのi18nに対応するキーを用意してください。未設定・空・存在しないキーの場合はT's Coreの標準翻訳を使用します。

## 配送の動作

- 最初のアイテム投入時にその箱の配送期限を設定します。追加投入しても期限は延長されず、配送前に取り出すこともできます。空になった場合は期限を解除します。
- 期限日以降、ホストが実際のアイテムを目的地の受取箱へ移動します。既存の同じ配送先の受取箱を再利用し、容量内でスタックをまとめます。使用中の箱は閉じられるまで待ちます。
- 受取箱は入口から到達可能で、他の床への通路も塞がない安全な位置に設置します。取り出し専用で、空になると消滅します。
- 目的地が存在しない、安全な設置場所がない、または容量不足の場合、残りの荷物はルイスの家のバニラの落とし物BOXへ配送し、対応する通知を表示します。定義の削除や配送先・日数の変更時も旧箱の荷物を落とし物BOXへ退避してから旧箱を削除します。
- マルチプレイではホストが共有箱の設置・配送を管理します。内容物・期限はバニラのChestとmodDataで保存され、専用アイテムの登録は不要です。

転送箱・受取箱は専用外観と案内付きの通常の収納UIを使用しますが、色の変更や回収等は制限されます。CustomObjectSpawnsで生成する通常の収納箱とは別の機能です。

## テクスチャーの変更

`Mods/Tikamin557.TsCore/TransferChest` をContent Patcherの `Load` または `EditImage` で変更できます。画像は96×32ピクセル固定、通常の箱と同じ配置（本体16×32、蓋5コマ）です。読み込み失敗やサイズ不正の場合は元の箱画像を使用します。

```json
{
    "Action": "Load",
    "Target": "Mods/Tikamin557.TsCore/TransferChest",
    "FromFile": "assets/TransferChest.png"
}
```

← [Map Properties](ModderGuide_MapProperties.md) | [Modder Guide](ModderGuide.md)
