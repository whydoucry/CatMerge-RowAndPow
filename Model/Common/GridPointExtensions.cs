namespace CatMergeRowPaw.Model.Common
{
    public static class GridPointExtensions
    {
        public static GridPoint ToGridPoint(this (int X, int Y) cell) => new(cell.X, cell.Y);
    }
}
