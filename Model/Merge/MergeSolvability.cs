using CatMergeRowPaw.Model.Common;

namespace CatMergeRowPaw.Model.Merge
{
    public static class MergeSolvability
    {
        public const int TargetCatLevel = 8;

        public static long GetTotalPower(Board board) => MergePowerBudget.TotalBoardPower(board);

        public static bool HasEnoughMergePotential(Board board, int targetLevel = TargetCatLevel) =>
            GetTotalPower(board) >= MergePowerBudget.TargetWinPower(targetLevel);

        public static bool HasExactMergePotential(Board board, int targetLevel = TargetCatLevel) =>
            GetTotalPower(board) == MergePowerBudget.TargetWinPower(targetLevel);

        public static bool HasAnyMergeMove(Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!CanUseAsMergeSource(board, x, y))
                    {
                        continue;
                    }

                    foreach (var neighbor in Neighbors(x, y))
                    {
                        if (board.IsPlayableCell(neighbor.X, neighbor.Y) &&
                            CanMergePair(board, x, y, neighbor.X, neighbor.Y))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public static bool IsLikelySolvable(Board board) =>
            HasEnoughMergePotential(board) && HasAnyMergeMove(board);

        /// <summary>Песок + 20×L1 из «Три в ряд» = ровно сила одного большого кота.</summary>
        public static bool IsPyramidLayoutSolvable(Board board, int inventoryLevel1Cats = MergeSandPyramid.Match3StarterCatCount) =>
            GetTotalPower(board) + inventoryLevel1Cats * MergePowerBudget.CatPower(1) ==
            MergePowerBudget.TargetWinPower(TargetCatLevel);

        private static bool CanUseAsMergeSource(Board board, int x, int y)
        {
            if (!board.IsPlayableCell(x, y) || board.Cats[x, y] == null)
            {
                return false;
            }

            return board.IsOpenCell[x, y];
        }

        private static bool CanMergePair(Board board, int x1, int y1, int x2, int y2)
        {
            if (!board.IsPlayableCell(x1, y1) || !board.IsPlayableCell(x2, y2))
            {
                return false;
            }

            if (!board.IsOpenCell[x1, y1] && !board.IsOpenCell[x2, y2])
            {
                return false;
            }

            var cat1 = board.Cats[x1, y1];
            var cat2 = board.Cats[x2, y2];
            return cat1 != null && cat2 != null && cat1.Level == cat2.Level;
        }

        private static IEnumerable<GridPoint> Neighbors(int x, int y)
        {
            yield return new GridPoint(x + 1, y);
            yield return new GridPoint(x - 1, y);
            yield return new GridPoint(x, y + 1);
            yield return new GridPoint(x, y - 1);
        }
    }
}

