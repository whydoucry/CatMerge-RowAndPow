namespace CatMergeRowPaw.Model.Match3
{
    public enum BoardShape
    {
        Square,
        Circle,
        Heart,
        Diamond,
        Triangle,
        Parallelogram
    }

    public enum CellObstacle
    {
        None,
        Box,
        Ice,
        Castle,
        Key,
    }

    public enum ObjectiveType
    {
        Matches,
        BreakIce,
        OpenBoxes,
        DeliverKeys,
        Score
    }

    public enum Match3LevelState
    {
        Playing,
        Won,
        Lost
    }

    public sealed class LevelObjective
    {
        public ObjectiveType Type { get; init; }
        public string Label { get; init; } = string.Empty;
        public int Target { get; init; }
        public int Current { get; set; }

        public bool IsComplete => Current >= Target;
    }

    public sealed class ObstaclePlacement
    {
        public int X { get; init; }
        public int Y { get; init; }
        public CellObstacle Type { get; init; }
        public int IceHp { get; init; } = 1;
    }

    public sealed class Match3LevelConfig
    {
        public int Level { get; init; } = 1;
        public string Name { get; init; } = string.Empty;
        public BoardShape Shape { get; init; }
        public bool[,] Mask { get; init; } = new bool[8, 8];
        public TileType[] ActivePawTypes { get; init; } = Array.Empty<TileType>();

        public int PawTypeCount => ActivePawTypes.Length > 0 ? ActivePawTypes.Length : 5;
        public int Seed { get; init; }
        public int MaxMoves { get; init; } = 30;
        public List<LevelObjective> Goals { get; init; } = new();
        public List<ObstaclePlacement> Obstacles { get; init; } = new();
    }
}
