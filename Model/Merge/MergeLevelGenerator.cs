using CatMergeRowPaw.Model.Common;
using CatMergeRowPaw.Model.Match3;

namespace CatMergeRowPaw.Model.Merge
{
    public static class MergeLevelGenerator
    {
        private const int MinBottomPlacementSlots = 3;
        private const float EarlyLevelSandCoverage = 0.70f;

        public static void BuildBoard(Board board, MergeLevelConfig config)
        {
            if (config.Level == 1)
            {
                BuildLevel1Board(board, config);
                return;
            }

            var sandCoverage = config.Level == 2 ? EarlyLevelSandCoverage : 0.70f;

            for (var attempt = 0; attempt < 48; attempt++)
            {
                var rng = new Random(config.Seed + attempt * 17);
                ClearBoard(board);
                ApplyMask(board, config.Mask);
                var openCells = ComputeOpenCells(board, rng, sandCoverage);
                SetOpenAndSand(board, openCells);

                if (config.Level == 2)
                {
                    PlaceVariedSandCats(board, rng, maxLevel: 7);
                }
                else
                {
                    PlaceSandCatsShuffled(board, rng);
                }

                if (IsLayoutValid(board, config.Level) &&
                    CountBottomPlacementSlots(board, openCells) >= MinBottomPlacementSlots)
                {
                    return;
                }
            }

            var fallbackRng = new Random(config.Seed);
            ClearBoard(board);
            ApplyMask(board, config.Mask);
            var fallbackOpen = ComputeOpenCells(board, fallbackRng, sandCoverage);
            SetOpenAndSand(board, fallbackOpen);
            if (config.Level == 2)
            {
                PlaceVariedSandCats(board, fallbackRng, maxLevel: 7);
            }
            else
            {
                PlaceSandCatsShuffled(board, fallbackRng);
            }
        }

        private static void BuildLevel1Board(Board board, MergeLevelConfig config)
        {
            var rng = new Random(config.Seed);
            ClearBoard(board);
            ApplyMask(board, config.Mask);
            var openCells = ComputeLevel1OpenCells(board);
            SetOpenAndSand(board, openCells);
            PlaceLevel1SandCats(board, rng);
        }

        /// <summary>5-й ряд (низ): три центральные клетки — открытый пол.</summary>
        private static HashSet<GridPoint> ComputeLevel1OpenCells(Board board)
        {
            var bottomY = GetBottomPlayableRow(board);
            return new HashSet<GridPoint>
            {
                new(1, bottomY),
                new(2, bottomY),
                new(3, bottomY),
            };
        }

        private static bool IsLayoutValid(Board board, int level) =>
            MergeSolvability.IsPyramidLayoutSolvable(board);

        private static void ClearBoard(Board board)
        {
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
        }

        private static void ApplyMask(Board board, bool[,] mask)
        {
            var height = mask.GetLength(0);
            var width = mask.GetLength(1);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (board.IsInside(x, y))
                    {
                        board.IsPlayable[x, y] = mask[y, x];
                    }
                }
            }
        }

        /// <summary>
        /// ~70% клеток — песок с котами, ~30% — открытый пол снизу вверх.
        /// </summary>
        private static HashSet<GridPoint> ComputeOpenCells(Board board, Random rng, float sandCoverageRatio)
        {
            var playable = CollectPlayableCells(board);
            if (playable.Count == 0)
            {
                return new HashSet<GridPoint>();
            }

            var sandCount = (int)Math.Round(playable.Count * sandCoverageRatio);
            sandCount = Math.Clamp(sandCount, 0, playable.Count - MinBottomPlacementSlots);
            var openCount = playable.Count - sandCount;

            var open = new HashSet<GridPoint>();
            var byRow = playable
                .GroupBy(cell => cell.Y)
                .OrderByDescending(group => group.Key)
                .ToList();

            foreach (var row in byRow)
            {
                var rowCells = row.OrderBy(cell => cell.X).ToList();
                if (open.Count + rowCells.Count <= openCount)
                {
                    foreach (var cell in rowCells)
                    {
                        open.Add(cell);
                    }

                    continue;
                }

                if (open.Count >= openCount)
                {
                    break;
                }

                var remaining = openCount - open.Count;
                foreach (var cell in PickCellsForPartialRow(rowCells, remaining, rng))
                {
                    open.Add(cell);
                }

                break;
            }

            EnsureBottomRowHasOpenCells(board, open, openCount);
            return open;
        }

        private static void EnsureBottomRowHasOpenCells(Board board, HashSet<GridPoint> open, int targetOpenCount)
        {
            var bottomY = GetBottomPlayableRow(board);
            if (bottomY < 0)
            {
                return;
            }

            var bottomCells = new List<GridPoint>();
            for (var x = 0; x < board.Width; x++)
            {
                if (board.IsPlayableCell(x, bottomY))
                {
                    bottomCells.Add(new GridPoint(x, bottomY));
                }
            }

            if (bottomCells.Count == 0)
            {
                return;
            }

            var bottomOpen = bottomCells.Count(cell => open.Contains(cell));
            if (bottomOpen >= MinBottomPlacementSlots)
            {
                return;
            }

            foreach (var cell in bottomCells)
            {
                if (open.Contains(cell))
                {
                    continue;
                }

                if (open.Count >= targetOpenCount && bottomOpen >= MinBottomPlacementSlots)
                {
                    break;
                }

                open.Add(cell);
                bottomOpen++;
            }
        }

        private static IEnumerable<GridPoint> PickCellsForPartialRow(List<GridPoint> rowCells, int count, Random rng)
        {
            var shuffled = rowCells.ToList();
            Shuffle(shuffled, rng);
            return shuffled.Take(count);
        }

        private static List<GridPoint> CollectPlayableCells(Board board)
        {
            var cells = new List<GridPoint>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsPlayableCell(x, y))
                    {
                        cells.Add(new GridPoint(x, y));
                    }
                }
            }

            return cells;
        }

        private static int CountBottomPlacementSlots(Board board, HashSet<GridPoint>? openCells = null, int? bottomY = null)
        {
            var bottom = bottomY ?? GetBottomPlayableRow(board);
            if (bottom < 0)
            {
                return 0;
            }

            var count = 0;
            for (var x = 0; x < board.Width; x++)
            {
                if (!board.IsPlayableCell(x, bottom))
                {
                    continue;
                }

                if (openCells != null && !openCells.Contains(new GridPoint(x, bottom)))
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        private static int GetBottomPlayableRow(Board board)
        {
            for (var y = board.Height - 1; y >= 0; y--)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsPlayableCell(x, y))
                    {
                        return y;
                    }
                }
            }

            return -1;
        }

        private static void SetOpenAndSand(Board board, HashSet<GridPoint> openCells)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var isOpen = openCells.Contains(new GridPoint(x, y));
                    board.IsOpenCell[x, y] = isOpen;
                    board.HasSandCover[x, y] = !isOpen;
                    board.Cats[x, y] = null;
                }
            }
        }

        /// <summary>Уровень 1 (5×5): 22 кота под песком, сила 108 (см. MergeLevel1Balance).</summary>
        private static void PlaceLevel1SandCats(Board board, Random rng)
        {
            var sandCells = CollectSandCells(board);
            if (sandCells.Count != MergeLevel1Balance.SandCellCount)
            {
                return;
            }

            var levels = MergeLevel1Balance.SandCatLevels.ToList();
            Shuffle(sandCells, rng);
            Shuffle(levels, rng);

            for (var i = 0; i < sandCells.Count; i++)
            {
                var cell = sandCells[i];
                board.Cats[cell.X, cell.Y] = new Cat(levels[i]);
            }
        }

        private static void PlaceVariedSandCats(Board board, Random rng, int maxLevel)
        {
            var sandCells = CollectSandCells(board);
            if (sandCells.Count == 0)
            {
                return;
            }

            Shuffle(sandCells, rng);
            foreach (var cell in sandCells)
            {
                var level = rng.Next(1, maxLevel + 1);
                board.Cats[cell.X, cell.Y] = new Cat(level);
            }
        }

        private static void PlaceSandCatsShuffled(Board board, Random rng)
        {
            var sandCells = CollectSandCells(board);
            if (sandCells.Count == 0)
            {
                return;
            }

            var catLevels = MergeSandPyramid.BuildExactSandLevels(sandCells.Count, rng);
            Shuffle(sandCells, rng);

            for (var i = 0; i < sandCells.Count && i < catLevels.Count; i++)
            {
                var cell = sandCells[i];
                board.Cats[cell.X, cell.Y] = new Cat(catLevels[i]);
            }
        }

        private static List<GridPoint> CollectSandCells(Board board)
        {
            var sandCells = new List<GridPoint>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsPlayableCell(x, y) && board.HasSandCover[x, y])
                    {
                        sandCells.Add(new GridPoint(x, y));
                    }
                }
            }

            return sandCells;
        }

        private static void Shuffle<T>(List<T> list, Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
