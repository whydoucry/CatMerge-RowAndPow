
namespace CatMergeRowPaw.Model.Core
{
    public enum TileType
    {
        Red,
        Green,
        Blue,
        Yellow,
        Purple,
        Orange,
        Cyan,
        Pink,
        Brown,
    }

    public static class TileTypes
    {
        public const int Match3PawCount = 9;

        public static TileType FromIndex(int index) => (TileType)(index % Match3PawCount);
    }

    public class Tile
    {
        public TileType Type { get; set; }
        public bool IsSand { get; set; }

        public Tile(TileType type, bool isSand)
        {
            Type = type;
            IsSand = isSand;
        }

    }
}
