using CatMergeRowPaw.Model.Core;
using CatMergeRowPaw.Model.Match3;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.Controller
{
    public class TileAnimation
    {
        public Match3TileAnimationKind Kind { get; set; } = Match3TileAnimationKind.Swap;
        public Point FromGrid { get; set; }
        public Point ToGrid { get; set; }
        public float Progress { get; set; }
        public Tile? Tile { get; set; }
        public CellObstacle Overlay { get; set; }
        public int IceHp { get; set; }
        public float Delay { get; set; }
    }
}
