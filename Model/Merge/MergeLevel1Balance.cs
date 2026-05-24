namespace CatMergeRowPaw.Model.Merge
{
    /// <summary>
    /// Песок 5×5: 22 кота, суммарная сила 108.
    /// С 20×L1 из «Три в ряд» (20) = 128 — ровно на большого кота (L8).
    /// </summary>
    public static class MergeLevel1Balance
    {
        public const int SandCellCount = 22;
        public const long SandPower = 108;

        public static readonly int[] SandCatLevels =
        {
            6, 5, 4, 4, 4,
            3, 3, 3, 3, 3,
            2, 2, 2, 2,
            1, 1, 1, 1, 1, 1, 1, 1,
        };

        static MergeLevel1Balance()
        {
            if (SandCatLevels.Length != SandCellCount)
            {
                throw new InvalidOperationException("Level 1 sand cat count mismatch.");
            }

            long power = 0;
            foreach (var level in SandCatLevels)
            {
                power += MergePowerBudget.CatPower(level);
            }

            if (power != SandPower)
            {
                throw new InvalidOperationException($"Level 1 sand power must be {SandPower}, got {power}.");
            }

            if (power + Campaign.CampaignConstants.Match3LevelsForSand * MergePowerBudget.CatPower(1) !=
                MergePowerBudget.TargetWinPower(Campaign.CampaignConstants.MergeTargetCatLevel))
            {
                throw new InvalidOperationException("Campaign power budget mismatch.");
            }
        }
    }
}
