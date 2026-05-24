namespace CatMergeRowPaw.Model.Merge
{
    /// <summary>Исходная раскладка уровня — для восстановления клетки при «Сбросить».</summary>
    public sealed class MergeBoardSnapshot
    {
        private readonly MergeCellBaseline[,] _cells;

        private MergeBoardSnapshot(MergeCellBaseline[,] cells)
        {
            _cells = cells;
        }

        public static MergeBoardSnapshot Capture(Board board)
        {
            var cells = new MergeCellBaseline[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    cells[x, y] = board.IsPlayableCell(x, y)
                        ? new MergeCellBaseline(
                            isOpen: board.IsOpenCell[x, y],
                            hasSand: board.HasSandCover[x, y],
                            catLevel: board.Cats[x, y]?.Level ?? 0)
                        : MergeCellBaseline.NonPlayable;
                }
            }

            return new MergeBoardSnapshot(cells);
        }

        public static MergeBoardSnapshot CreateForLevel(int level)
        {
            var temp = Board.CreateMergeBoard();
            var config = MergeLevelDatabase.GetLevel(level);
            MergeLevelGenerator.BuildBoard(temp, config);
            return Capture(temp);
        }

        public MergeCellBaseline GetBaseline(int x, int y) =>
            IsInside(x, y) ? _cells[x, y] : MergeCellBaseline.NonPlayable;

        public void RestoreCell(Board board, int x, int y)
        {
            if (!board.IsInside(x, y))
            {
                return;
            }

            var baseline = _cells[x, y];
            if (!baseline.IsPlayable)
            {
                return;
            }

            board.IsOpenCell[x, y] = baseline.IsOpen;
            board.HasSandCover[x, y] = baseline.HasSand;
            board.Cats[x, y] = baseline.CatLevel > 0 ? new Cat(baseline.CatLevel) : null;
        }

        public void RestoreAllPlayableCells(Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsPlayableCell(x, y))
                    {
                        RestoreCell(board, x, y);
                    }
                }
            }
        }

        public static bool DiffersFromBaseline(Board board, int x, int y, MergeCellBaseline baseline)
        {
            if (!baseline.IsPlayable || !board.IsPlayableCell(x, y))
            {
                return false;
            }

            var catLevel = board.Cats[x, y]?.Level ?? 0;
            return catLevel != baseline.CatLevel ||
                   board.IsOpenCell[x, y] != baseline.IsOpen ||
                   board.HasSandCover[x, y] != baseline.HasSand;
        }

        private bool IsInside(int x, int y) =>
            x >= 0 && x < _cells.GetLength(0) && y >= 0 && y < _cells.GetLength(1);
    }

    public readonly struct MergeCellBaseline
    {
        public static MergeCellBaseline NonPlayable => new(false, false, false, 0);

        public bool IsPlayable { get; }
        public bool IsOpen { get; }
        public bool HasSand { get; }
        public int CatLevel { get; }

        public MergeCellBaseline(bool isOpen, bool hasSand, int catLevel)
            : this(true, isOpen, hasSand, catLevel)
        {
        }

        private MergeCellBaseline(bool isPlayable, bool isOpen, bool hasSand, int catLevel)
        {
            IsPlayable = isPlayable;
            IsOpen = isOpen;
            HasSand = hasSand;
            CatLevel = catLevel;
        }
    }
}
