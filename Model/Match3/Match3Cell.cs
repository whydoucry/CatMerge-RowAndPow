namespace CatMergeRowPaw.Model.Match3

{

    public sealed class Match3Cell

    {

        public Tile? Tile { get; set; }

        public CellObstacle Obstacle { get; set; }

        public int IceHp { get; set; }

        public Tile? HiddenUnderBox { get; set; }



        public bool HasBox => Obstacle == CellObstacle.Box;

        public bool HasIce => Obstacle == CellObstacle.Ice && IceHp > 0;

        public bool HasCastle => Obstacle == CellObstacle.Castle;

        public bool HasKey => Obstacle == CellObstacle.Key;

        public bool HasFallingObstacle => HasIce || HasCastle || HasKey;

        public bool BlocksSwap => HasBox || HasFallingObstacle;



        public Tile? GetDisplayTile()

        {

            if (HasBox || HasIce || HasCastle || HasKey)

            {

                return null;

            }



            return Tile;

        }

    }

}


