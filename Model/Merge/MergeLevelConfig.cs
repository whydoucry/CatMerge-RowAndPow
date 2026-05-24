using CatMergeRowPaw.Model.Match3;

namespace CatMergeRowPaw.Model.Merge
{
    public sealed class MergeLevelConfig
    {
        public int Level { get; init; }
        public BoardShape Shape { get; init; }
        public bool[,] Mask { get; init; } = null!;
        public int Seed { get; init; }
    }
}
