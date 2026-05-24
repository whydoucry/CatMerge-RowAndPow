namespace CatMergeRowPaw.Model.Campaign
{
    /// <summary>Связка кампании: 20 уровней «Три в ряд» → один уровень песочного поля.</summary>
    public static class CampaignConstants
    {
        public const int Match3LevelsForSand = 20;
        public const int MergeLevelsCount = 1;
        public const int MergeTargetCatLevel = 8;

        /// <summary>
        /// Спавн L1 при мердже L3+ добавляет силу сверх бюджета 128 — для кампании выключен.
        /// </summary>
        public const bool EnableMergeSpawnRewards = false;
    }
}
