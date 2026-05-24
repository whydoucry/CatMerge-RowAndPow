namespace CatMergeRowPaw.Model.Merge
{
    public static class MergePowerBudget
    {
        public static long CatPower(int level) => 1L << (Math.Clamp(level, 1, 31) - 1);

        public static long TotalBoardPower(Board board)
        {
            long power = 0;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cat = board.Cats[x, y];
                    if (cat != null)
                    {
                        power += CatPower(cat.Level);
                    }
                }
            }

            return power;
        }

        public static long TargetWinPower(int targetCatLevel) =>
            1L << (Math.Clamp(targetCatLevel, 1, 31) - 1);

        /// <summary>Минимальное число котов (и песчаных клеток с котами) для заданной силы.</summary>
        public static List<int> AllocateMinimalCatLevels(long powerBudget, Random rng)
        {
            var levels = new List<int>();
            var remaining = powerBudget;

            while (remaining > 0)
            {
                var level = HighestPairLevelWithin(remaining);
                if (level < 1)
                {
                    break;
                }

                levels.Add(level);
                levels.Add(level);
                remaining -= 1L << level;
            }

            if (remaining != 0)
            {
                levels.Clear();
                return AllocateCatLevelsFallback(powerBudget, Math.Max(2, (int)Math.Min(64, powerBudget)), rng);
            }

            Shuffle(levels, rng);
            return levels;
        }

        public static List<int> AllocateCatLevels(long powerBudget, int cellCount, Random rng)
        {
            if (cellCount <= 0)
            {
                return new List<int>();
            }

            if (cellCount == 1)
            {
                return new List<int> { PowerToLevel(powerBudget) };
            }

            if (powerBudget < cellCount)
            {
                return AllocateCatLevelsFallback(powerBudget, cellCount, rng);
            }

            var levels = Enumerable.Repeat(1, cellCount).ToList();
            var extra = powerBudget - cellCount;

            while (extra > 0)
            {
                var upgraded = false;
                for (var level = 1; level <= 6; level++)
                {
                    var pairGain = 1L << level;
                    if (extra < pairGain)
                    {
                        continue;
                    }

                    var indices = FindPairIndices(levels, level);
                    if (indices == null)
                    {
                        continue;
                    }

                    levels[indices.Value.a] = level + 1;
                    levels[indices.Value.b] = level + 1;
                    extra -= pairGain;
                    upgraded = true;
                    break;
                }

                if (!upgraded)
                {
                    return AllocateCatLevelsFallback(powerBudget, cellCount, rng);
                }
            }

            if (extra != 0)
            {
                return AllocateCatLevelsFallback(powerBudget, cellCount, rng);
            }

            Shuffle(levels, rng);
            return levels;
        }

        private static (int a, int b)? FindPairIndices(List<int> levels, int level)
        {
            for (var i = 0; i < levels.Count; i++)
            {
                if (levels[i] != level)
                {
                    continue;
                }

                for (var j = i + 1; j < levels.Count; j++)
                {
                    if (levels[j] == level)
                    {
                        return (i, j);
                    }
                }
            }

            return null;
        }

        private static int PowerToLevel(long power)
        {
            for (var level = 7; level >= 1; level--)
            {
                if (CatPower(level) == power)
                {
                    return level;
                }
            }

            return 1;
        }

        private static List<int> AllocateCatLevelsFallback(long powerBudget, int cellCount, Random rng)
        {
            var levels = new List<int>();
            var remaining = powerBudget;
            var remainingCells = cellCount;

            while (remainingCells > 0 && remaining > 0)
            {
                if (remainingCells >= 2)
                {
                    var level = HighestPairLevelWithin(remaining);
                    if (level < 1)
                    {
                        break;
                    }

                    var pairPower = 1L << level;
                    if (pairPower > remaining)
                    {
                        levels.Add(1);
                        remaining--;
                        remainingCells--;
                        continue;
                    }

                    levels.Add(level);
                    levels.Add(level);
                    remaining -= pairPower;
                    remainingCells -= 2;
                }
                else
                {
                    levels.Add(PowerToLevel(remaining));
                    remaining = 0;
                    remainingCells--;
                }
            }

            while (levels.Count < cellCount)
            {
                levels.Add(1);
            }

            while (levels.Count > cellCount)
            {
                levels.RemoveAt(levels.Count - 1);
            }

            Shuffle(levels, rng);
            return levels;
        }

        private static int HighestPairLevelWithin(long remaining)
        {
            for (var level = 7; level >= 1; level--)
            {
                if ((1L << level) <= remaining)
                {
                    return level;
                }
            }

            return 0;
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
