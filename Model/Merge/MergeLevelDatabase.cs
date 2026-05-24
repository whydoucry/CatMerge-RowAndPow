using CatMergeRowPaw.Model.Match3;

namespace CatMergeRowPaw.Model.Merge
{
    public static class MergeLevelDatabase
    {
        public const int MaxLevel = Campaign.CampaignConstants.MergeLevelsCount;

        public static MergeLevelConfig GetLevel(int level)
        {
            level = Math.Clamp(level, 1, MaxLevel);
            var shape = PickShape(level);
            var mask = CreateMask(shape, level);

            return new MergeLevelConfig
            {
                Level = level,
                Shape = shape,
                Mask = mask,
                Seed = 22000 + level * 131,
            };
        }

        // Уровень 1 — квадрат, 2 — сердце, 3 — круг, далее по кругу.
        private static BoardShape PickShape(int level) => level switch
        {
            1 => BoardShape.Square,
            2 => BoardShape.Heart,
            3 => BoardShape.Circle,
            _ => ((level - 1) % 3) switch
            {
                0 => BoardShape.Square,
                1 => BoardShape.Heart,
                _ => BoardShape.Circle,
            },
        };

        private const int MergeFieldSize = 8;

        private const int Level1FieldSize = 5;

        private static bool[,] CreateMask(BoardShape shape, int level) =>
            shape switch
            {
                BoardShape.Square when level == 1 => Match3Masks.CreateSquare(Level1FieldSize),
                BoardShape.Square => Match3Masks.CreateSquare(MergeFieldSize),
                BoardShape.Heart => Match3Masks.CreateHeart8(),
                BoardShape.Circle => Match3Masks.CreateCircle(MergeFieldSize, MergeFieldSize),
                _ => Match3Masks.CreateSquare(MergeFieldSize),
            };
    }
}
