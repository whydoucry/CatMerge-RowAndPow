using CatMergeRowPaw.Model.Common;
using CatMergeRowPaw.Model.Merge;

namespace CatMergeRowPaw.Model.Core
{
    public class MergeSystem
    {
        private readonly List<Cat> _lastWinSalvage = new();
        private MergeBoardSnapshot? _levelBaseline;

        public IReadOnlyList<Cat> LastWinSalvage => _lastWinSalvage;

        public int CurrentLevel { get; private set; } = 1;
        public int TargetCatLevel => MergeSolvability.TargetCatLevel;
        public int MaxLevel => MergeLevelDatabase.MaxLevel;
        public bool IsFinalLevel => CurrentLevel >= MaxLevel;

        public void StartLevel(Board board, int level)
        {
            CurrentLevel = Math.Clamp(level, 1, MaxLevel);
            var config = MergeLevelDatabase.GetLevel(CurrentLevel);
            MergeLevelGenerator.BuildBoard(board, config);
            _levelBaseline = MergeBoardSnapshot.Capture(board);
        }

        public void SetLevelBaseline(MergeBoardSnapshot baseline) => _levelBaseline = baseline;

        public void RestoreCellToBaseline(Board board, int x, int y) => _levelBaseline?.RestoreCell(board, x, y);

        public void RestoreBoardToBaseline(Board board) => _levelBaseline?.RestoreAllPlayableCells(board);

        public MergeCellBaseline GetCellBaseline(int x, int y) =>
            _levelBaseline?.GetBaseline(x, y) ?? MergeCellBaseline.NonPlayable;

        public void PrepareNextLevel(Board board)
        {
            if (CurrentLevel < MaxLevel)
            {
                StartLevel(board, CurrentLevel + 1);
            }
        }

        public bool IsLevelComplete(Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cat = board.Cats[x, y];
                    if (cat != null && cat.Level >= TargetCatLevel)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool AddCat(Board board, Cat cat)
        {
            var emptySlots = new List<GridPoint>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsPlayableCell(x, y) && board.Cats[x, y] == null && board.IsOpenCell[x, y])
                    {
                        emptySlots.Add(new GridPoint(x, y));
                    }
                }
            }

            if (emptySlots.Count == 0)
            {
                return false;
            }

            var slot = emptySlots[Random.Shared.Next(emptySlots.Count)];
            board.Cats[slot.X, slot.Y] = cat;
            return true;
        }

        public bool CanMerge(Board board, int x1, int y1, int x2, int y2)
        {
            if (!board.IsPlayableCell(x1, y1) || !board.IsPlayableCell(x2, y2))
            {
                return false;
            }

            if (!board.IsOpenCell[x1, y1] && !board.IsOpenCell[x2, y2])
            {
                return false;
            }

            var sourceCat = board.Cats[x1, y1];
            var targetCat = board.Cats[x2, y2];
            if (sourceCat == null || targetCat == null)
            {
                return false;
            }

            return sourceCat.Level == targetCat.Level;
        }

        public bool TryMerge(Board board, GridPoint source, GridPoint target)
        {
            if (!CanMerge(board, source.X, source.Y, target.X, target.Y))
            {
                return false;
            }

            var targetCat = board.Cats[target.X, target.Y]!;
            board.Cats[source.X, source.Y] = null;
            var merged = targetCat.Upgrade();
            board.Cats[target.X, target.Y] = merged;

            if (!board.IsOpenCell[target.X, target.Y])
            {
                board.IsOpenCell[target.X, target.Y] = true;
            }

            ClearAdjacentSand(board, target);

            if (merged.Level >= TargetCatLevel)
            {
                ConsolidateWinningBoard(board, target);
            }

            return true;
        }

        public void ClearLastWinSalvage() => _lastWinSalvage.Clear();

        /// <summary>
        /// После получения самого большого кота поле остаётся только с ним.
        /// Остальные коты сохраняются для панели «Котики».
        /// </summary>
        private void ConsolidateWinningBoard(Board board, GridPoint winner)
        {
            _lastWinSalvage.Clear();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    board.HasSandCover[x, y] = false;
                    board.IsOpenCell[x, y] = true;

                    if (x == winner.X && y == winner.Y)
                    {
                        continue;
                    }

                    var cat = board.Cats[x, y];
                    if (cat != null)
                    {
                        _lastWinSalvage.Add(cat);
                    }

                    board.Cats[x, y] = null;
                }
            }
        }

        private static void ClearAdjacentSand(Board board, GridPoint center)
        {
            var directions = new[] { new GridPoint(0, -1), new GridPoint(0, 1), new GridPoint(-1, 0), new GridPoint(1, 0) };
            foreach (var dir in directions)
            {
                var x = center.X + dir.X;
                var y = center.Y + dir.Y;
                if (!board.IsPlayableCell(x, y))
                {
                    continue;
                }

                if (board.HasSandCover[x, y])
                {
                    board.HasSandCover[x, y] = false;
                }
            }
        }
    }
}
