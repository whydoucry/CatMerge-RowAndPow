using CatMergeRowPaw.Model.Campaign;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View
{
    /// <summary>Сетка 5×4: уровни 1–20 «Три в ряд» для перепрохождения.</summary>
    public sealed class LevelTrackPanel
    {
        public const int Columns = 5;
        public const int Rows = 4;
        private const int ScreenWidth = 960;
        private const int ScreenHeight = 560;
        private const int CellGap = 10;
        private const int CellWidth = 132;
        private const int CellHeight = 74;

        public Rectangle GridArea { get; }

        private readonly List<Rectangle> _buttonRects = new();
        private readonly List<int> _levels = new();

        public IReadOnlyList<Rectangle> ButtonRects => _buttonRects;
        public IReadOnlyList<int> Levels => _levels;

        public LevelTrackPanel()
        {
            var gridWidth = Columns * CellWidth + (Columns - 1) * CellGap;
            var gridHeight = Rows * CellHeight + (Rows - 1) * CellGap;
            var gridX = (ScreenWidth - gridWidth) / 2;
            var gridY = (ScreenHeight - gridHeight) / 2 + 8;
            GridArea = new Rectangle(gridX, gridY, gridWidth, gridHeight);
            BuildLayout();
        }

        public bool TryHitLevel(Point point, out int level)
        {
            for (var i = 0; i < _buttonRects.Count; i++)
            {
                if (_buttonRects[i].Contains(point))
                {
                    level = _levels[i];
                    return true;
                }
            }

            level = 0;
            return false;
        }

        private void BuildLayout()
        {
            _buttonRects.Clear();
            _levels.Clear();

            for (var level = 1; level <= CampaignConstants.Match3LevelsForSand; level++)
            {
                var index = level - 1;
                var col = index % Columns;
                var row = index / Columns;
                _buttonRects.Add(new Rectangle(
                    GridArea.X + col * (CellWidth + CellGap),
                    GridArea.Y + row * (CellHeight + CellGap),
                    CellWidth,
                    CellHeight));
                _levels.Add(level);
            }
        }
    }
}
