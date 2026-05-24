
namespace CatMergeRowPaw.Model.Match3
{
    public sealed class Match3Board
    {
        public int Width { get; }
        public int Height { get; }
        public bool[,] IsPlayable { get; }
        public Match3Cell[,] Cells { get; }

        public Match3Board(bool[,] mask)
        {
            Height = mask.GetLength(0);
            Width = mask.GetLength(1);
            IsPlayable = mask;
            Cells = new Match3Cell[Width, Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    Cells[x, y] = new Match3Cell();
                }
            }
        }

        public bool IsInside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public bool IsPlayableCell(int x, int y) => IsInside(x, y) && IsPlayable[y, x];

        public Match3Cell Get(int x, int y) => Cells[x, y];

        public int? GetLowestPlayableY(int x)
        {
            for (var y = Height - 1; y >= 0; y--)
            {
                if (IsPlayableCell(x, y))
                {
                    return y;
                }
            }

            return null;
        }

        public int? GetHighestPlayableY(int x)
        {
            for (var y = 0; y < Height; y++)
            {
                if (IsPlayableCell(x, y))
                {
                    return y;
                }
            }

            return null;
        }

        public bool IsBottomPlayableRow(int x, int y)
        {
            return GetLowestPlayableY(x) == y;
        }
    }
}
