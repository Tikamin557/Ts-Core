# Map Tilesheet Overrides（タイルシート画像差し替え）（v2.1.8）

← [Modder Guide](ModderGuide.md) | [README](../README.md)

Location単位でタイルシート画像のみを差し替え、マップ自体、タイル番号、プロパティ、レイヤー、アニメーションを変更せずに外観を変更します。T's Core 2.1.8以降が必要です。

## Content Patcherでの登録

Content Packの `Changes` にEditDataパッチを追加します。

```json
{
    "Action": "EditData",
    "Target": "TsCore/MapTilesheetOverrides",
    "Entries": {
        "Example.Mod_CaveTiles": {
            "Location": "Custom_ExampleCave",
            "TilesheetId": "z_cave",
            "Texture": "Mods/Example.Mod/CaveTiles"
        }
    }
}
```

| 項目 | 内容 |
|---|---|
| Location | 内部Location名（NameOrUniqueName）。マップアセットや表示名ではありません。 |
| TilesheetId | 実際のマップで定義されたタイルシートID。画像ファイル名ではありません。 |
| Texture | バニラまたはModが提供するゲームコンテンツのテクスチャーアセット名。 |

定義キーは他のContent Packと重複しないものを使用します。Location名・タイルシートIDは大文字・小文字を区別しません。同一Location・タイルシートを対象とする複数の定義がある場合は最後の定義が優先されます。上記の独自アセットはLoadで登録します。

```json
{
    "Action": "Load",
    "Target": "Mods/Example.Mod/CaveTiles",
    "FromFile": "assets/CaveTiles.png"
}
```

バニラ画像の場合はゲーム内のアセット名を直接指定でき、追加のLoadは不要です。Content Patcherの条件やトークンで定義を切り替えることもできます。

## 画像の条件と動作

- 元のタイルシートと同じ画像幅（タイルの列数・配置、余白や間隔を含む）を維持してください。実際に使われるタイルの画像領域が収まっていれば、高さは元画像と同じでなくても構いません。
- マップの全レイヤーで実際に使用するタイルとアニメーションの全フレームが画像内に収まる必要があります。画像サイズだけでなくタイルの配置・番号も合わせてください。
- 画像ソースだけを変更し、マッププロパティや衝突判定は元マップのままです。不正な画像やサイズの場合は警告を出力し、元画像に戻します。
- 現在のLocationに適用され、移動・定義削除などで不要になった差し替えは元画像に戻します。アセットの無効化・再読み込みにも対応します。開発時には必要に応じて `tsRLD YourName.MyContentPack` を使用できます。

← [Map Properties](ModderGuide_MapProperties.md) | [Modder Guide](ModderGuide.md)
