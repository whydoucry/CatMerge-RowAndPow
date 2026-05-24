namespace CatMergeRowPaw.Model.Merge
{
    /// <summary>
    /// Песок: пирамида 1×L7, 2×L6, 4×L5, … + котики L2 и L1.
    /// Суммарная сила под песком + 20×L1 из «Три в ряд» = ровно на одного большого кота (L8).
    /// </summary>
    public static class MergeSandPyramid
    {
        public const int Match3StarterCatCount = Campaign.CampaignConstants.Match3LevelsForSand;
        public const int Match3StarterCatLevel = 1;

        private static readonly int[] MaxPyramidCountsByLevel =
        {
            1, 2, 4, 8, 16, 32, 64,
        };

        public static long SandPowerBudget =>
            MergePowerBudget.TargetWinPower(MergeSolvability.TargetCatLevel) -
            Match3StarterCatCount * MergePowerBudget.CatPower(Match3StarterCatLevel);

        public static long TotalWinPower =>
            MergePowerBudget.TargetWinPower(MergeSolvability.TargetCatLevel);

        public static List<int> BuildExactSandLevels(int sandCellCount, Random rng)
        {
            if (sandCellCount <= 0)
            {
                return new List<int>();
            }

            var solved = TrySolvePyramidWithLowLevels(sandCellCount, SandPowerBudget);
            if (solved != null)
            {
                Shuffle(solved, rng);
                return solved;
            }

            var levels = MergePowerBudget.AllocateCatLevels(SandPowerBudget, sandCellCount, rng);
            EnsureLowLevelsPresent(levels, rng);
            Shuffle(levels, rng);
            return levels;
        }

        public static long SandPyramidPower(IReadOnlyList<int> levels)
        {
            long power = 0;
            foreach (var level in levels)
            {
                power += MergePowerBudget.CatPower(level);
            }

            return power;
        }

        public static bool HasExactWinPotential(IReadOnlyList<int> sandLevels) =>
            SandPyramidPower(sandLevels) + Match3StarterCatCount * MergePowerBudget.CatPower(Match3StarterCatLevel) ==
            TotalWinPower;

        /// <summary>
        /// Подбирает верх пирамиды (1,2,4,8,…) и заполняет остаток котиками L2 и L1 ровно до бюджета.
        /// </summary>
        private static List<int>? TrySolvePyramidWithLowLevels(int sandCellCount, long sandPower)
        {
            if (sandCellCount > sandPower)
            {
                return null;
            }

            List<int>? best = null;
            var bestScore = -1;

            for (var c7 = Math.Min(MaxPyramidCountsByLevel[0], sandCellCount); c7 >= 0; c7--)
            {
                var power7 = c7 * MergePowerBudget.CatPower(7);
                if (power7 > sandPower)
                {
                    continue;
                }

                for (var c6 = 0; c6 <= Math.Min(MaxPyramidCountsByLevel[1], sandCellCount - c7); c6++)
                {
                    var power6 = power7 + c6 * MergePowerBudget.CatPower(6);
                    if (power6 > sandPower)
                    {
                        continue;
                    }

                    for (var c5 = 0; c5 <= Math.Min(MaxPyramidCountsByLevel[2], sandCellCount - c7 - c6); c5++)
                    {
                        var power5 = power6 + c5 * MergePowerBudget.CatPower(5);
                        if (power5 > sandPower)
                        {
                            continue;
                        }

                        for (var c4 = 0; c4 <= Math.Min(MaxPyramidCountsByLevel[3], sandCellCount - c7 - c6 - c5); c4++)
                        {
                            var power4 = power5 + c4 * MergePowerBudget.CatPower(4);
                            if (power4 > sandPower)
                            {
                                continue;
                            }

                            for (var c3 = 0; c3 <= Math.Min(MaxPyramidCountsByLevel[4], sandCellCount - c7 - c6 - c5 - c4); c3++)
                            {
                                var usedCells = c7 + c6 + c5 + c4 + c3;
                                var usedPower = power4 + c3 * MergePowerBudget.CatPower(3);
                                if (usedPower > sandPower || usedCells > sandCellCount)
                                {
                                    continue;
                                }

                                var remainingCells = sandCellCount - usedCells;
                                var remainingPower = sandPower - usedPower;
                                if (!TrySolveLevel1And2Fill(remainingCells, remainingPower, out var c1, out var c2))
                                {
                                    continue;
                                }

                                if (c2 < 2 || c1 < 2)
                                {
                                    continue;
                                }

                                var score = PyramidLayoutScore(c7, c6, c5, c4, c3);
                                if (score <= bestScore)
                                {
                                    continue;
                                }

                                bestScore = score;
                                best = BuildLevelList(c7, c6, c5, c4, c3, c2, c1);
                            }
                        }
                    }
                }
            }

            return best;
        }

        private static int PyramidLayoutScore(int c7, int c6, int c5, int c4, int c3)
        {
            var score = 0;
            if (c7 > 0)
            {
                score += 10_000;
            }

            if (c6 > 0)
            {
                score += 5_000 + c6 * 100;
            }

            if (c5 > 0)
            {
                score += 2_000 + c5 * 50;
            }

            if (c4 > 0)
            {
                score += 800 + c4 * 20;
            }

            if (c3 > 0)
            {
                score += 300 + c3 * 5;
            }

            return score;
        }

        /// <summary>remainingCells = c2 + c1, remainingPower = 2*c2 + c1.</summary>
        private static bool TrySolveLevel1And2Fill(int remainingCells, long remainingPower, out int c1, out int c2)
        {
            c1 = 0;
            c2 = 0;

            if (remainingCells < 0 || remainingPower < 0)
            {
                return false;
            }

            if (remainingCells == 0)
            {
                return remainingPower == 0;
            }

            // 2*c2 + c1 = remainingPower, c2 + c1 = remainingCells → c2 = remainingPower - remainingCells
            var level2Count = remainingPower - remainingCells;
            var level1Count = remainingCells - level2Count;

            if (level2Count < 0 || level1Count < 0)
            {
                return false;
            }

            if (2 * level2Count + level1Count != remainingPower)
            {
                return false;
            }

            c2 = (int)level2Count;
            c1 = (int)level1Count;
            return true;
        }

        private static List<int> BuildLevelList(int c7, int c6, int c5, int c4, int c3, int c2, int c1)
        {
            var levels = new List<int>();
            AddLevel(levels, 7, c7);
            AddLevel(levels, 6, c6);
            AddLevel(levels, 5, c5);
            AddLevel(levels, 4, c4);
            AddLevel(levels, 3, c3);
            AddLevel(levels, 2, c2);
            AddLevel(levels, 1, c1);
            return levels;
        }

        private static void AddLevel(List<int> levels, int level, int count)
        {
            for (var i = 0; i < count; i++)
            {
                levels.Add(level);
            }
        }

        private static void EnsureLowLevelsPresent(List<int> levels, Random rng)
        {
            if (levels.Count < 2)
            {
                return;
            }

            var guard = 0;
            while (guard++ < 64 && (CountLevel(levels, 1) < 2 || CountLevel(levels, 2) < 2))
            {
                if (!TrySplitHighestAbove(levels, 2))
                {
                    break;
                }
            }

            Shuffle(levels, rng);
        }

        private static bool TrySplitHighestAbove(List<int> levels, int minLevel)
        {
            var bestIndex = -1;
            for (var i = 0; i < levels.Count; i++)
            {
                if (levels[i] <= minLevel)
                {
                    continue;
                }

                if (bestIndex < 0 || levels[i] > levels[bestIndex])
                {
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
            {
                return false;
            }

            var level = levels[bestIndex];
            levels.RemoveAt(bestIndex);
            levels.Add(level - 1);
            levels.Add(level - 1);
            return true;
        }

        private static int CountLevel(List<int> levels, int level) =>
            levels.Count(value => value == level);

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
