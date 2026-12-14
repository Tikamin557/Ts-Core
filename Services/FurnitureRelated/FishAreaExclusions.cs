using Microsoft.Xna.Framework;
using Ts_Core.Models.ContentPatcherRelated;

namespace Ts_Core.Services.FurnitureRelated
{
    /// <summary>マップのタイル座標で指定した侵入禁止領域を、描画座標で判定します。</summary>
    internal sealed class FishAreaExclusions
    {
        private readonly List<Rectangle> areas = new();
        internal bool HasAreas => areas.Count > 0;

        internal FishAreaExclusions(Rectangle bounds, IEnumerable<CustomFishAreaRectangle>? definitions)
        {
            foreach (var a in definitions ?? Enumerable.Empty<CustomFishAreaRectangle>())
            {
                if (a == null || a.Width <= 0 || a.Height <= 0)
                    continue;
                // 負座標や範囲外の定義も安全にFishArea内へ切り詰めます。
                long left = Math.Max(bounds.Left, (long)a.X * 64);
                long top = Math.Max(bounds.Top, (long)a.Y * 64);
                long right = Math.Min(bounds.Right, ((long)a.X + a.Width) * 64);
                long bottom = Math.Min(bounds.Bottom, ((long)a.Y + a.Height) * 64);
                if (left < right && top < bottom)
                    areas.Add(new Rectangle((int)left, (int)top, (int)(right - left), (int)(bottom - top)));
            }
        }

        internal bool Intersects(Vector2 anchor, float left, float top, float right, float bottom)
        {
            foreach (var a in areas)
                if (anchor.X + right > a.Left && anchor.X - left < a.Right &&
                    anchor.Y + bottom > a.Top && anchor.Y - top < a.Bottom)
                    return true;
            return false;
        }

        /// <summary>乱数試行後、禁止領域の境界も探索します。空きがない場合は処理を打ち切ります。</summary>
        internal bool TryFindAnchor(Random random, float minX, float minY, float maxX, float maxY,
            float left, float top, float right, float bottom, out Vector2 result)
        {
            result = default;
            if (minX > maxX || minY > maxY)
                return false;
            for (int i = 0; i < 32; i++)
            {
                var p = new Vector2(minX + (float)random.NextDouble() * (maxX - minX),
                    minY + (float)random.NextDouble() * (maxY - minY));
                if (!Intersects(p, left, top, right, bottom))
                {
                    result = p;
                    return true;
                }
            }

            var xs = new List<float> { minX, maxX };
            var ys = new List<float> { minY, maxY };
            foreach (var a in areas)
            {
                xs.Add(Math.Clamp(a.Left - right, minX, maxX));
                xs.Add(Math.Clamp(a.Right + left, minX, maxX));
                ys.Add(Math.Clamp(a.Top - bottom, minY, maxY));
                ys.Add(Math.Clamp(a.Bottom + top, minY, maxY));
            }
            foreach (float x in xs)
                foreach (float y in ys)
                {
                    var p = new Vector2(x, y);
                    if (!Intersects(p, left, top, right, bottom))
                    {
                        result = p;
                        return true;
                    }
                }
            return false;
        }
    }
}
