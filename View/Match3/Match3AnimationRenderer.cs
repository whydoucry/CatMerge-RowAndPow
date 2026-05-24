using CatMergeRowPaw.Controller;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View.Match3
{
    public static class Match3AnimationRenderer
    {
        public static Rectangle GetAnimDrawRect(TileAnimation anim, Match3UILayout layout)
        {
            var boardRect = layout.BoardScreenRect;
            var fromRect = GetCellScreenRect(anim.FromGrid, layout);
            var toRect = GetCellScreenRect(anim.ToGrid, layout);
            var t = anim.Kind == Match3TileAnimationKind.Swap
                ? EaseInOutCubic(anim.Progress)
                : SmoothStep(anim.Progress);
            return new Rectangle(
                (int)MathF.Round(MathHelper.Lerp(fromRect.X, toRect.X, t)),
                (int)MathF.Round(MathHelper.Lerp(fromRect.Y, toRect.Y, t)),
                toRect.Width,
                toRect.Height);
        }

        private static Rectangle GetCellScreenRect(Point grid, Match3UILayout layout)
        {
            var boardRect = layout.BoardScreenRect;
            return new Rectangle(
                boardRect.X + (int)(grid.X * layout.CellWidth),
                boardRect.Y + (int)(grid.Y * layout.CellHeight),
                (int)layout.CellWidth,
                (int)layout.CellHeight);
        }

        private static float SmoothStep(float t) => t * t * (3f - 2f * t);

        private static float EaseInOutCubic(float t) =>
            t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
