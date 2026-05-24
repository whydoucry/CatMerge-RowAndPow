using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View.Match3
{
    public static class Match3BoardInput
    {
        public static Point? ScreenToCell(Point screenPoint, Match3UILayout layout)
        {
            var boardRect = layout.BoardScreenRect;
            if (!boardRect.Contains(screenPoint))
            {
                return null;
            }

            var localX = (int)((screenPoint.X - boardRect.X) / layout.CellWidth);
            var localY = (int)((screenPoint.Y - boardRect.Y) / layout.CellHeight);
            return new Point(localX, localY);
        }
    }
}
