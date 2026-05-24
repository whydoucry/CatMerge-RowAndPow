
namespace CatMergeRowPaw.Model.Core
{
    public class Board
    {
        public const int MaxMergeWidth = 8;
        public const int MaxMergeHeight = 8;

        public int Width { get; }
        public int Height { get; }
        public Tile?[,] Tiles { get; }
        public Cat?[,] Cats { get; }
        public bool[,] IsPlayable { get; }
        public bool[,] IsOpenCell { get; }
        public bool[,] HasSandCover { get; }

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            Tiles = new Tile?[width, height];
            Cats = new Cat?[width, height];
            IsPlayable = new bool[width, height];
            IsOpenCell = new bool[width, height];
            HasSandCover = new bool[width, height];
        }

        public static Board CreateMergeBoard() => new(MaxMergeWidth, MaxMergeHeight);

        public bool IsInside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public bool IsPlayableCell(int x, int y) => IsInside(x, y) && IsPlayable[x, y];

        public bool IsLockedCatCell(int x, int y) =>
            IsPlayableCell(x, y) &&
            !IsOpenCell[x, y] &&
            !HasSandCover[x, y] &&
            Cats[x, y] != null;
    }
}
