using CatMergeRowPaw.Controller;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View.Merge
{
    public static class MergeSpawnRenderer
    {
        public static Rectangle GetDrawRect(MergeCatSpawnAnimation anim, MergeBoardLayout layout, float? progressOverride = null)
        {
            var originRect = layout.GetCellRect(anim.OriginCell.X, anim.OriginCell.Y);
            var targetRect = layout.GetCellRect(anim.TargetCell.X, anim.TargetCell.Y);
            var originCenter = new Vector2(originRect.Center.X, originRect.Center.Y);
            var targetCenter = new Vector2(targetRect.Center.X, targetRect.Center.Y);
            var cellSize = layout.CellSize;

            var start = originCenter + new Vector2(
                anim.StartOffsetXCells * cellSize,
                anim.StartOffsetYCells * cellSize);

            var t = SmoothStep(progressOverride ?? anim.Progress);
            var pos = Vector2.Lerp(start, targetCenter, t);
            pos.Y -= MathF.Sin(MathF.PI * t) * cellSize * 0.22f;

            var size = originRect.Width;
            return new Rectangle(
                (int)(pos.X - size / 2f),
                (int)(pos.Y - size / 2f),
                size,
                size);
        }

        private static float SmoothStep(float t) => t * t * (3f - 2f * t);
    }
}
