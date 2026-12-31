# イベントコマンド

← [Modder Guideに戻る](ModderGuide.md)

## 目次

- [tsCoreChangeMapTile（v2.0.0）](#tscore-change-map-tile)
- [イベント終了時のWarp Action（v2.1.6）](#event-ending-warp)
- [TsCoreEventZoom（v2.1.6）](#tscore-event-zoom)
- [TsCoreMoveActors（v2.1.6）](#tscore-move-actors)

<a id="tscore-change-map-tile"></a>

## tsCoreChangeMapTile（v2.0.0）

T's CoreはStardew Valleyのイベント用コマンド `tsCoreChangeMapTile` を追加します。バニラの `changeMapTile` と同様にイベント中のタイルを変更できますが、変更前のタイルが **AnimatedTile** の場合にも対応します。

### 書式

```text
tsCoreChangeMapTile <Layer> <X> <Y> <TileIndex>
```

使用例：

```text
tsCoreChangeMapTile Buildings7 5 7 41
```

- `Layer`：既存のマップレイヤー名（例：`Buildings7`）。
- `X`, `Y`：タイル座標。イベントの座標オフセットも適用されます。
- `TileIndex`：**元のタイルと同じタイルシート** から使用する変更後のインデックス。

### 動作

1. 元のタイルオブジェクトを保存し、指定インデックスの **StaticTile** に一時的に差し替えます。
2. 元のタイルシート、ブレンドモード、タイルプロパティは引き継ぎます。
3. **イベント終了時には元のタイルオブジェクトを自動復元** します。元が `AnimatedTile` ならアニメーションも元に戻ります。イベントのスキップやロケーション移動でイベントが終了した場合も、終了検出後に復元します。
4. 同じイベント中に同じタイルを複数回変更しても、最初の変更前のタイルを復元します。

これは **イベント中だけ** の一時的な変更であり、マップの恒久的な編集ではありません。対象位置には既存のタイルが必要です。レイヤー名・座標・引数が無効な場合は警告ログを出力します。

> **ヒント：** アニメーションタイルをイベント中だけ別のタイルに切り替えたい場合は、バニラの `changeMapTile` の代わりに使用できます。

<a id="event-ending-warp"></a>

## イベント終了時のWarp Action（v2.1.6）

イベントの**最後のコマンド**で、T's CoreのWarp Actionの先頭に `end` を付けて使用できます。移動演出の終了後に別のLocationへ移動し、到着時のプレイヤーの向きも指定できます。

```text
end <Action> <ProviderOrLocation> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
end <Action> <LocationName> <X> <Y> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
end <Action> <LocationName> <UniqueKey> [FacingDirection] [AudioCue] [RepeatCount] [IntervalMs] [BlackoutDurationMs] [AudioStartDelayMs] [StopMusic]
```

`<Action>` は `TsCoreWarp`、`TsCoreMagicWarp`、`TsCoreMagicWarp_Simple` のいずれかです。引数は通常の [Warp Action](ModderGuide_WarpServices.md#warp-actions) と同じで、Warp Providerや `TsCoreWarpPoint` も使用できます。任意引数は位置で判定されるため、後ろの引数を指定する場合はそれ以前の任意引数も指定してください。

使用例（移動先・座標は実際のマップに合わせて変更してください）：

```text
end TsCoreWarp Farm 64 15 Down
end TsCoreMagicWarp_Simple FarmHouseFront Auto wand
end TsCoreWarp Farmhouse MyRoomEntrance Left
```

3番目の例では、移動先マップに `TsCoreWarpPoint = MyRoomEntrance` を設定したタイルが必要です。

- バニラのイベント終了処理とフェード完了後にWarpを実行するため、終了処理によるプレイヤーの座標・向きの上書きを防ぎます。
- 指定した暗転時間も含め、移動先への遷移中は画面を暗転させます。元のマップのBGMが一瞬再開することを防ぎ、移動先では通常のBGM処理に引き継ぎます。
- イベントをスキップして通常終了処理へ進んだ場合も、末尾の独自 `end` コマンドを参照してWarpを実行します。必ず末尾に記述してください。他のバニラのスキップ・終了処理を置き換えるものではありません。
- バニラの `end` コマンドの拡張であり、イベント途中で実行する独立したWarpコマンドではありません。通常のTile Action・Touch Actionの仕様は変わりません。

v2.1.8の `StopMusic` は末尾に指定可能ですが、イベント終了Warpは従来から専用BGM停止処理を使用するため、指定する必要はありません。

v2.2.0以降、祭りの入場制限で移動先へ入れない場合にもWarp用の暗転を解除します。移動先で新しいイベントが開始された場合は、そのイベントへ画面とプレイヤーの制御を引き継ぎます。詳細は [祭りの入場制限と移動先イベント](ModderGuide_WarpServices.md#warp-festival-and-arrival-events) を参照してください。

<a id="tscore-event-zoom"></a>

## TsCoreEventZoom（v2.1.6）

プレイヤーの保存済みゲームズーム設定やUI Scaleを変更せず、イベント中だけゲーム画面の描画倍率を変更します。

```text
TsCoreEventZoom <Percent>
TsCoreEventZoom Reset
```

- `Percent`：**30～200** の整数（パーセント指定）。例：`67` は67%、`100` は100%。
- `Reset`：一時的な倍率指定を解除し、プレイヤー自身のズーム設定に戻します（100%固定ではありません）。
- 別の倍率指定、Reset、イベント終了まで有効です。イベント終了・スキップ時には自動解除されるため、終了コマンドの前にResetする必要はありません。
- コマンドは即座に次へ進みます。倍率を徐々に変化させる演出ではありません。必要に応じて通常のイベントコマンドで待機やビューポート位置を調整してください。

イベントコマンドの使用例（イベント文字列では `/` で区切ります）：

```text
TsCoreEventZoom 67/pause 1000/TsCoreEventZoom Reset
```

<a id="tscore-move-actors"></a>

## TsCoreMoveActors（v2.1.6）

イベントアクターを1体以上指定し、相対位置・向き・既存のスプライトアニメーションを維持したまま同時に移動させます。位置だけを更新し、歩行アニメーションの開始や経路探索は行いません。

```text
TsCoreMoveActors <OffsetX> <OffsetY> <Speed> <ActorName> [ActorName...]
```

| 引数 | 説明 |
|------|------|
| `OffsetX` | 横方向の移動量。ゲーム内ピクセル単位の符号付き整数。正は右、負は左。 |
| `OffsetY` | 縦方向の移動量。ゲーム内ピクセル単位の符号付き整数。正は下、負は上。 |
| `Speed` | 0.001以上の有限な正数。小数指定に対応（小数点は `.` を使用）。 |
| `ActorName` | 既にイベント内に存在するアクター名を1つ以上、半角スペース区切りで指定。NPC・一時アクター・バニラのfarmer識別子（例：`farmer`）に対応。 |

1タイルはゲーム内64ピクセルです。速度はX/Yそれぞれの速度ではなく、移動方向に沿った距離に適用されます。毎秒60更新の場合、速度1は約15ピクセル/秒、速度2は約30、速度4は約60です。全員が指定距離の移動を完了するまで次のコマンドへ進みません。

使用例（指定したアクターがイベント内に存在している必要があります）：

```text
TsCoreMoveActors 128 0 4 farmer Lewis
TsCoreMoveActors -64 64 2 farmer Lewis
TsCoreMoveActors 0 -64 0.5 farmer
```

1番目は2体を右へ2タイル移動させます（毎秒60更新の場合、約2.13秒）。2番目は左下への斜め移動、3番目はプレイヤーだけを速度0.5で上へ1タイル移動させる例です。

- 移動量はコマンド開始時の各アクターの位置からの相対値です。全員が同じ絶対座標へ移動するわけではありません。
- 移動完了後に次のイベントコマンドへ進み、最終更新では指定した移動量に正確に一致させます。
- 全アクターの取得に成功してから移動を開始し、同じアクターを重複指定しても1回だけ移動します。引数が不正またはアクターが存在しない場合は、警告を出力して一部だけを移動させずに次へ進みます。
- 移動量が0の場合は即座に完了します。イベントのスキップ・中断・Locationの切り替え時には移動状態を破棄し、終了したイベントのアクターをバックグラウンドで移動させることはありません。

乗り物のイベント演出では、通常のイベントコマンドでアクターやアニメーションを準備してから、乗り物と乗客を1つの `TsCoreMoveActors` でまとめて移動できます。個々の `positionOffset` を繰り返し記述する必要がなくなります。
