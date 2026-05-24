using CatMergeRowPaw.Model.Core;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View.Merge
{
    public sealed class MergeBoardLayout
    {
        public int MinPlayableX { get; init; }
        public int MinPlayableY { get; init; }
        public int MaxPlayableX { get; init; }
        public int MaxPlayableY { get; init; }
        public float CellSize { get; init; }
        public int OriginX { get; init; }
        public int OriginY { get; init; }

        public static MergeBoardLayout? Compute(Board board, Rectangle area)
        {
            var hasPlayable = false;
            var minX = board.Width;
            var minY = board.Height;
            var maxX = -1;
            var maxY = -1;

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    hasPlayable = true;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
            }

            if (!hasPlayable)
            {
                return null;
            }

            var cols = maxX - minX + 1;
            var rows = maxY - minY + 1;
            var cellSize = Math.Min(area.Width / (float)cols, area.Height / (float)rows);
            var pixelWidth = (int)(cols * cellSize);
            var pixelHeight = (int)(rows * cellSize);
            var originX = area.X + (area.Width - pixelWidth) / 2;
            var originY = area.Y + (area.Height - pixelHeight) / 2;

            return new MergeBoardLayout
            {
                MinPlayableX = minX,
                MinPlayableY = minY,
                MaxPlayableX = maxX,
                MaxPlayableY = maxY,
                CellSize = cellSize,
                OriginX = originX,
                OriginY = originY,
            };
        }

        public Rectangle GetCellRect(int x, int y)
        {
            var localX = x - MinPlayableX;
            var localY = y - MinPlayableY;
            var size = Math.Max(8, (int)CellSize - 4);
            return new Rectangle(
                OriginX + (int)(localX * CellSize) + 1,
                OriginY + (int)(localY * CellSize) + 1,
                size,
                size);
        }

        public Point? ScreenToCell(Point screenPoint, Board board)
        {
            var localX = (int)((screenPoint.X - OriginX) / CellSize);
            var localY = (int)((screenPoint.Y - OriginY) / CellSize);
            var x = MinPlayableX + localX;
            var y = MinPlayableY + localY;
            if (!board.IsInside(x, y))
            {
                return null;
            }

            return new Point(x, y);
        }
    }
}
