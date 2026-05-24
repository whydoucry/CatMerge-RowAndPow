using CatMergeRowPaw.Model.Match3;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View.Match3
{
    public sealed class Match3UILayout
    {
        public const int TopBarY = 20;
        public const int TopBarHeight = 50;
        public const int GoalsPanelWidth = 148;
        public const int GoalsPanelHeight = 200;
        public const int PlayAreaTop = 90;

        public Rectangle BoardScreenRect { get; init; }
        public Rectangle GoalsPanelRect { get; init; }
        public Rectangle LevelBarRect { get; init; }
        public Rectangle ScoreBarRect { get; init; }
        public float CellWidth { get; init; }
        public float CellHeight { get; init; }

        public static Match3UILayout Compute(Match3Board board, int screenWidth = 960, int screenHeight = 560)
        {
            const int horizontalPadding = 16;
            const int bottomPadding = 16;

            var goalsRect = new Rectangle(
                screenWidth - GoalsPanelWidth - horizontalPadding,
                TopBarY + 22,
                GoalsPanelWidth,
                GoalsPanelHeight);

            var infoLeft = 190;
            var infoRight = goalsRect.X - 12;
            var barWidth = Math.Max(120, (infoRight - infoLeft - 8) / 2);
            var levelRect = new Rectangle(infoLeft, TopBarY, barWidth, TopBarHeight);
            var scoreRect = new Rectangle(infoLeft + barWidth + 8, TopBarY, barWidth, TopBarHeight);

            var boardTop = PlayAreaTop;
            var boardBottom = screenHeight - bottomPadding;
            var boardLeft = horizontalPadding;
            var boardRight = screenWidth - horizontalPadding;
            var maxBoardWidth = boardRight - boardLeft;
            var maxBoardHeight = boardBottom - boardTop;

            var cellSize = Math.Min(
                maxBoardWidth / (float)board.Width,
                maxBoardHeight / (float)board.Height);
            cellSize = Math.Min(cellSize, 50f);

            var boardPixelWidth = (int)(board.Width * cellSize);
            var boardPixelHeight = (int)(board.Height * cellSize);

            var boardX = boardLeft + (maxBoardWidth - boardPixelWidth) / 2;
            var boardY = boardTop + (maxBoardHeight - boardPixelHeight) / 2;
            var boardRect = new Rectangle(boardX, boardY, boardPixelWidth, boardPixelHeight);

            return new Match3UILayout
            {
                BoardScreenRect = boardRect,
                GoalsPanelRect = goalsRect,
                LevelBarRect = levelRect,
                ScoreBarRect = scoreRect,
                CellWidth = cellSize,
                CellHeight = cellSize,
            };
        }
    }
}

