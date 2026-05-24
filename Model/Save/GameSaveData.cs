namespace CatMergeRowPaw.Model.Save
{
    public sealed class GameSaveData
    {
        public int Version { get; set; } = 2;

        public int Match3Level { get; set; } = 1;
        public bool Match3LevelWon { get; set; }
        public bool Match3RewardGranted { get; set; }
        public int Match3CatsEarned { get; set; }
        public int HighestCompletedMatch3Level { get; set; }

        public int SavedGameMode { get; set; }
        public bool MergeCampaignCompleted { get; set; }
        public int MergeLevel { get; set; } = 1;
        public bool HasCatReward { get; set; }
        public List<int> InventoryCatLevels { get; set; } = new();
        public List<SavedMergeCell> MergeCells { get; set; } = new();
        public int MergePeakCatLevel { get; set; } = 1;
    }

    public sealed class SavedMergeCell
    {
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsPlayable { get; set; }
        public bool IsOpen { get; set; }
        public bool HasSand { get; set; }
        public int? CatLevel { get; set; }
    }
}
