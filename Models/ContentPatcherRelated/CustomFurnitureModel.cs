﻿namespace Ts_Core.Models.ContentPatcherRelated
{
    /// <summary>Data/Furnitureに登録された家具の追加機能を定義します。</summary>
    public sealed class CustomFurnitureModel
    {
        public string Type { get; set; } = "TV";
        /// <summary>家具の説明文。未指定時はゲーム本来の説明文を使用します。</summary>
        public string? Description { get; set; }
        /// <summary>衝突タイルの相対座標 (X, Y) ごとのActionを定義します。</summary>
        public Dictionary<string, CustomFurnitureTileProperty>? TileProperties { get; set; }
        public CustomFurnitureScreenArea? ScreenArea { get; set; }
        /// <summary>水槽画像の左上を基準とする魚の表示領域（元画像のピクセル単位）。</summary>
        public CustomFurnitureFishArea? FishArea { get; set; }
        /// <summary>水槽画像の上段を背景、下段を前面ガラスとして描画します。</summary>
        public CustomFurnitureFishTankLayers? FishTankLayers { get; set; }
        /// <summary>水槽のライトを使用します。省略時はバニラと同じく有効です。</summary>
        public bool FishTankLight { get; set; } = true;
        /// <summary>魚（遊泳・底生）と装飾品の収容数。未指定の分類はバニラの収容数を使用します。</summary>
        public CustomFurnitureFishTankCapacity? FishTankCapacity { get; set; }
        /// <summary>インベントリ・設置プレビュー用の共通画像。未指定時は通常画像を使用します。</summary>
        public string? PreviewTexture { get; set; }
        /// <summary>メニュー内の家具画像をスロットに収まるように縮小します。</summary>
        public bool FitInMenu { get; set; }
        /// <summary>メニュー内の家具アイコン左上に表示するラベルです。</summary>
        public CustomFurnitureMenuLabel? MenuLabel { get; set; }
        public string ScreenFit { get; set; } = "Stretch";
        public CustomFurnitureRotationVariants? RotationVariants { get; set; }
        /// <summary>家具の基本画像に加えて切り替え可能な追加画像です。</summary>
        public CustomFurnitureTextureVariants? TextureVariants { get; set; }
    }

    /// <summary>家具画像の縮小率とは独立したメニューラベルの描画設定です。</summary>
    public sealed class CustomFurnitureMenuLabel
    {
        public string? Text { get; set; }
        /// <summary>ラベルの表示位置。BottomLeft（既定）またはCenterを指定します。</summary>
        public string? Position { get; set; } = "BottomLeft";
        public float Scale { get; set; } = 1f;
        public string Color { get; set; } = "#FFFFFF";
        public string OutlineColor { get; set; } = "#000000";
        public float Opacity { get; set; } = 1f;
    }

    /// <summary>家具の衝突タイルで実行するアクションです。</summary>
    public sealed class CustomFurnitureTileProperty
    {
        public string? Action { get; set; }
        /// <summary>指定タイルの操作。Tableは設置・回収、TVは通常の番組操作です。</summary>
        public string? Interaction { get; set; }
        /// <summary>Table上のアイテム描画位置の補正値（元画像のピクセル単位、X, Y）。未指定時は0, 0です。</summary>
        public string? ItemOffset { get; set; }
    }

    /// <summary>回転操作で切り替える同寸法スプライトの配置を定義します。</summary>
    public sealed class CustomFurnitureRotationVariants
    {
        public bool Enabled { get; set; }
        public int Count { get; set; } = 1;

        /// <summary>1行あたりのスプライト数。未指定時はCountと同じ横一列として扱います。</summary>
        public int? Columns { get; set; }

        /// <summary>1から始まるバリエーション番号ごとのTV画面領域。未指定時は共通のScreenAreaを使用します。</summary>
        public Dictionary<string, CustomFurnitureScreenArea>? ScreenAreas { get; set; }

        /// <summary>1から始まるバリエーション番号ごとの魚表示領域。未指定時は共通のFishAreaを使用します。</summary>
        public Dictionary<string, CustomFurnitureFishArea>? FishAreas { get; set; }

        /// <summary>切り替え後の番号（1始まり）ごとの通知設定です。</summary>
        public Dictionary<string, CustomFurnitureVariantNotification>? Notifications { get; set; }
    }

    /// <summary>基本画像に追加するテクスチャアセットの一覧です。</summary>
    public sealed class CustomFurnitureTextureVariants
    {
        public bool Enabled { get; set; }
        public List<string> Textures { get; set; } = new();

        /// <summary>基本画像を1とする番号ごとのプレビュー画像。未指定の番号は共通設定を使用します。</summary>
        public Dictionary<string, string>? PreviewTextures { get; set; }

        /// <summary>基本画像を1とする切り替え後の番号ごとの通知設定です。</summary>
        public Dictionary<string, CustomFurnitureVariantNotification>? Notifications { get; set; }
    }

    /// <summary>バリエーションを変更した際の画面左上の通知です。未指定の場合は表示しません。</summary>
    public sealed class CustomFurnitureVariantNotification
    {
        public bool Show { get; set; }
        public string? Text { get; set; }
    }

    /// <summary>上下に配置された背景と前面ガラスを使う水槽専用描画設定です。</summary>
    public sealed class CustomFurnitureFishTankLayers
    {
        public bool Enabled { get; set; }
    }

    /// <summary>水槽に収容できる種類別の上限数です。</summary>
    public sealed class CustomFurnitureFishTankCapacity
    {
        /// <summary>泳ぐ魚の収容数。</summary>
        public int? Swim { get; set; }
        /// <summary>水底にいる魚の収容数。</summary>
        public int? Ground { get; set; }
        /// <summary>サンゴ等の装飾品の収容数。</summary>
        public int? Decoration { get; set; }
    }

    /// <summary>水槽画像の左上を基準とする、元画像のピクセル単位の魚表示領域です。</summary>
    public sealed class CustomFurnitureFishArea
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }

    /// <summary>家具画像の左上を基準とする、元画像のピクセル単位の画面領域です。</summary>
    public sealed class CustomFurnitureScreenArea
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
