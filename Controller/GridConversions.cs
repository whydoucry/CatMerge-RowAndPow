using CatMergeRowPaw.Model.Common;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.Controller
{
    internal static class GridConversions
    {
        public static GridPoint ToGrid(Point point) => new(point.X, point.Y);

        public static Point ToPoint(GridPoint grid) => new(grid.X, grid.Y);
    }
}
