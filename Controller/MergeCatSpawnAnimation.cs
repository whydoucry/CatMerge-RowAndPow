using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.Controller
{
    public sealed class MergeCatSpawnAnimation
    {
        public required Point OriginCell { get; init; }
        public required Point TargetCell { get; init; }
        public required Cat Cat { get; init; }

        /// <summary>Смещение старта от центра клетки слияния (в долях клетки).</summary>
        public float StartOffsetXCells { get; init; }

        public float StartOffsetYCells { get; init; } = -0.35f;
        public float Delay { get; set; }
        public float Progress { get; set; }
        public bool IsFinished { get; set; }
    }
}
