using CatMergeRowPaw.Model.Merge;

namespace CatMergeRowPaw.Model.Save
{
    public static class MergeBoardPersistence
    {
        public static List<SavedMergeCell> Capture(Board board)
        {
            var cells = new List<SavedMergeCell>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayable[x, y])
                    {
                        continue;
                    }

                    cells.Add(new SavedMergeCell
                    {
                        X = x,
                        Y = y,
                        IsPlayable = true,
                        IsOpen = board.IsOpenCell[x, y],
                        HasSand = board.HasSandCover[x, y],
                        CatLevel = board.Cats[x, y]?.Level,
                    });
                }
            }

            return cells;
        }

        public static void Restore(Board board, IReadOnlyList<SavedMergeCell> cells)
        {
            if (cells.Count == 0)
            {
                return;
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    board.IsPlayable[x, y] = false;
                    board.IsOpenCell[x, y] = false;
                    board.HasSandCover[x, y] = false;
                    board.Cats[x, y] = null;
                }
            }

            foreach (var cell in cells)
            {
                if (!board.IsInside(cell.X, cell.Y))
                {
                    continue;
                }

                board.IsPlayable[cell.X, cell.Y] = cell.IsPlayable;
                board.IsOpenCell[cell.X, cell.Y] = cell.IsOpen;
                board.HasSandCover[cell.X, cell.Y] = cell.HasSand;
                board.Cats[cell.X, cell.Y] = cell.CatLevel.HasValue ? new Cat(cell.CatLevel.Value) : null;
            }
        }
    }
}
