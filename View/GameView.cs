using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CatMergeRowPaw.Model.Campaign;
using CatMergeRowPaw.Model.Observability;
using CatMergeRowPaw.Controller;
using CatMergeRowPaw.Model.Match3;
using CatMergeRowPaw.View.Match3;
using CatMergeRowPaw.View.Merge;
using System.Collections.Generic;
using System.Linq;

namespace CatMergeRowPaw.View
{
    public class GameView : IModelObserver
    {
        private readonly GamePresentationState _state = new();
        private GameController? _gameController;
        private Match3Controller? _match3Controller;
        private MergeController? _mergeController;
        private bool _isFullscreen;
        private readonly SpriteBatch _spriteBatch;
        private readonly Texture2D _pixel;
        private readonly TextRenderer _textRenderer;
        private readonly Texture2D _menuBackgroundTexture;
        private readonly Texture2D _matchBackgroundTexture;
        private readonly Texture2D _mergeBackgroundTexture;
        private readonly Texture2D[] _pawTextures;
        private readonly Texture2D[] _catTextures;
        private readonly Texture2D _floorTexture;
        private readonly Texture2D _sandTexture;
        private readonly Texture2D _chestTexture;
        private readonly Texture2D _iceTexture;
        private readonly Texture2D _castleTexture;
        private readonly Texture2D _keyTexture;

        private static readonly Color GameTextPink = new Color(255, 182, 193);
        private static readonly Color GameBorderColor = new Color(0, 0, 0, 128);
        private static readonly Color LevelTrackCompletedFill = new Color(20, 72, 42, 150);
        private static readonly Color LevelTrackCompletedBorder = new Color(30, 100, 55, 190);
        private static readonly Color MatchSelectionBorderColor = new Color(255, 105, 180);

        public Rectangle MatchBoardRect => new Rectangle(0, 0, 960, 560);
        public Rectangle LevelRetryRect { get; } = new Rectangle(310, 240, 340, 60);
        public static Rectangle MergeBoardArea { get; } = new Rectangle(220, 55, 520, 450);
        public Rectangle MergeBoardRect => MergeBoardArea;
        public Rectangle InventoryPanelRect { get; } = new Rectangle(770, 140, 120, 140);
        public Rectangle MergeResetButtonRect { get; } = new Rectangle(770, 288, 120, 48);
        public Rectangle MenuCatRect { get; } = new Rectangle(360, 80, 240, 240);
        public Rectangle MatchButtonRect { get; } = new Rectangle(300, 200, 360, 58);
        public Rectangle MergeButtonRect { get; } = new Rectangle(300, 272, 360, 58);
        public Rectangle LevelTrackButtonRect { get; } = new Rectangle(300, 344, 360, 58);
        public Rectangle ExitButtonRect { get; } = new Rectangle(300, 416, 360, 58);
        public LevelTrackPanel LevelTrack { get; } = new();
        public Rectangle BackButtonRect { get; } = new Rectangle(20, 20, 160, 50);

        private const int ChromeButtonSize = 26;
        private const int ChromeMargin = 8;
        public Rectangle MaximizeButtonRect { get; } = new Rectangle(960 - ChromeMargin - ChromeButtonSize, ChromeMargin, ChromeButtonSize, ChromeButtonSize);
        public Rectangle LevelCompleteRect { get; } = new Rectangle(160, 200, 640, 220);
        public Rectangle LevelCompletePanelRect { get; } = new Rectangle(220, 110, 520, 360);
        public Rectangle MergeWinPanelRect { get; private set; }
        public Rectangle MergeWinBannerRect { get; private set; }
        public Rectangle MergeWinNextRect { get; private set; }
        public Rectangle MergeWinMenuRect { get; private set; }
        public Rectangle MergeWinExitRect { get; private set; }
        public Rectangle InstructionRect { get; } = new Rectangle(20, 80, 160, 50);
        public Rectangle LevelNextRect { get; } = new Rectangle(310, 240, 340, 60);
        public Rectangle LevelMenuRect { get; } = new Rectangle(310, 315, 340, 60);
        public Rectangle LevelExitRect { get; } = new Rectangle(310, 390, 340, 60);
        public Rectangle PauseContinueRect { get; } = new Rectangle(270, 205, 420, 55);
        public Rectangle PauseRestartRect { get; } = new Rectangle(270, 270, 420, 55);
        public Rectangle PauseMenuRect { get; } = new Rectangle(270, 335, 420, 55);
        public Rectangle PauseExitRect { get; } = new Rectangle(270, 400, 420, 55);
        public Rectangle Match3ConfirmDialogRect { get; } = new Rectangle(260, 140, 440, 300);
        public Rectangle ConfirmReturnGameRect { get; } = new Rectangle(320, 240, 320, 50);
        public Rectangle ConfirmReturnMenuRect { get; } = new Rectangle(320, 305, 320, 50);
        public Rectangle ConfirmExitGameRect { get; } = new Rectangle(320, 370, 320, 50);
        public Rectangle SettingsStretchRect { get; } = new Rectangle(320, 300, 320, 70);

        public GameView(SpriteBatch spriteBatch, Texture2D pixel, TextRenderer textRenderer, Texture2D menuBackgroundTexture, Texture2D matchBackgroundTexture, Texture2D mergeBackgroundTexture, Texture2D[] pawTextures, Texture2D[] catTextures, Texture2D floorTexture, Texture2D sandTexture, Texture2D chestTexture, Texture2D iceTexture, Texture2D castleTexture, Texture2D keyTexture)
        {
            _spriteBatch = spriteBatch;
            _pixel = pixel;
            _textRenderer = textRenderer;
            _menuBackgroundTexture = menuBackgroundTexture;
            _matchBackgroundTexture = matchBackgroundTexture;
            _mergeBackgroundTexture = mergeBackgroundTexture;
            _pawTextures = pawTextures;
            _catTextures = catTextures;
            _floorTexture = floorTexture;
            _sandTexture = sandTexture;
            _chestTexture = chestTexture;
            _iceTexture = iceTexture;
            _castleTexture = castleTexture;
            _keyTexture = keyTexture;
        }

        public void Attach(GameController game, Match3Controller match3, MergeController merge)
        {
            _gameController = game;
            _match3Controller = match3;
            _mergeController = merge;
            game.Subscribe(this);
            match3.Subscribe(this);
            merge.Subscribe(this);
            OnModelChanged(game, ModelChangeKind.All);
        }

        public void SetFullscreen(bool isFullscreen)
        {
            _isFullscreen = isFullscreen;
            if (_gameController != null)
            {
                _state.RefreshSession(_gameController, isFullscreen);
            }
        }

        public void OnModelChanged(object sender, ModelChangeKind changeKind)
        {
            if (_gameController != null)
            {
                _state.RefreshSession(_gameController, _isFullscreen);
            }

            if (_match3Controller != null &&
                changeKind is ModelChangeKind.All or ModelChangeKind.Match3)
            {
                _state.RefreshMatch3(_match3Controller);
            }

            if (_mergeController != null &&
                changeKind is ModelChangeKind.All or ModelChangeKind.Merge)
            {
                _state.RefreshMerge(_mergeController, MergeBoardArea);
            }
        }

        public Point? ScreenToMergeCell(Point screenPoint)
        {
            var layout = _state.MergeLayout;
            if (layout == null)
            {
                return null;
            }

            var cell = layout.ScreenToCell(screenPoint, _state.MergeBoard);
            if (!cell.HasValue || !_state.MergeBoard.IsPlayableCell(cell.Value.X, cell.Value.Y))
            {
                return null;
            }

            return cell;
        }

        public void Draw()
        {
            var mode = _state.Mode;
            if (mode == GameMode.Menu)
            {
                DrawMenu();
            }
            else if (mode == GameMode.Match3)
            {
                DrawMatchBoard();
            }
            else if (mode == GameMode.Merge)
            {
                DrawMergeBoard();
            }
            else if (mode == GameMode.LevelTrack)
            {
                DrawLevelTrack();
            }
            else if (mode == GameMode.Settings)
            {
                DrawSettings();
            }

            if (mode is GameMode.Menu or GameMode.LevelTrack or GameMode.Match3 or GameMode.Merge)
            {
                DrawWindowChrome(_state.IsFullscreen);
            }

            if (_state.IsPaused && mode == GameMode.Match3)
            {
                DrawPauseMenu();
            }
        }

        private void DrawMergeBoard()
        {
            _spriteBatch.Draw(_mergeBackgroundTexture, new Rectangle(0, 0, 960, 560), Color.White);
            DrawRectangle(BackButtonRect, new Color(0, 0, 0, 128));
            DrawBorder(BackButtonRect, GameBorderColor);
            DrawCenteredText("Меню", BackButtonRect, GameTextPink);

            DrawRectangle(InstructionRect, new Color(0, 0, 0, 128));
            DrawBorder(InstructionRect, GameBorderColor);
            DrawCenteredTextFit("Инструкция", InstructionRect, GameTextPink, 20f);

            var board = _state.MergeBoard;
            var layout = _state.MergeLayout;
            var selectedCell = _state.SelectedMergeCell;
            if (layout == null)
            {
                return;
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cellRect = layout.GetCellRect(x, y);
                    var pendingSpawn = _mergeController != null && _mergeController.IsCellPendingSpawn(new Point(x, y));

                    if (board.IsOpenCell[x, y])
                    {
                        DrawTexture(cellRect, _floorTexture);
                        if (board.Cats[x, y] != null && !pendingSpawn)
                        {
                            DrawTexture(cellRect, GetCatTexture(board.Cats[x, y]!.Level));
                        }
                    }
                    else if (board.HasSandCover[x, y])
                    {
                        DrawTexture(cellRect, _sandTexture);
                    }
                    else if (board.IsLockedCatCell(x, y))
                    {
                        DrawTexture(cellRect, _floorTexture);
                        if (board.Cats[x, y] != null && !pendingSpawn)
                        {
                            DrawTexture(cellRect, GetCatTexture(board.Cats[x, y]!.Level));
                        }

                        DrawRectangle(cellRect, new Color(0, 0, 0, 120));
                    }

                    if (selectedCell.HasValue && selectedCell.Value.X == x && selectedCell.Value.Y == y)
                    {
                        DrawBorder(cellRect, Color.Yellow);
                    }
                }
            }

            foreach (var spawnAnim in _state.MergeSpawnAnimations)
            {
                if (spawnAnim.IsFinished)
                {
                    continue;
                }

                var progress = spawnAnim.Delay > 0f ? 0f : (float?)null;
                var drawRect = MergeSpawnRenderer.GetDrawRect(spawnAnim, layout, progress);
                if (drawRect.Width > 0)
                {
                    DrawTexture(drawRect, GetCatTexture(spawnAnim.Cat.Level));
                }
            }

            DrawInventoryPanel();

            if (!_state.MergeLevelComplete)
            {
                DrawMergeResetButton();
            }

            if (_state.MergeLevelComplete)
            {
                DrawMergeCompletePanel();
            }

            // Draw instruction overlay for Merge mode if requested
            if (_state.ShowMergeInstruction)
            {
                DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(0, 0, 0, 180));

                var lines = new[]
                {
                    "Здравствуй, новый игрок! Ты попал на песочное поле!",
                    "Если ты зашёл на него первым — сначала зайди в «Три в ряд»!",
                    "",
                    "Здесь ты должен развеивать песок, соединяя котиков рядом,",
                    "и мержить котиков с котиками под «замком»",
                    "(тёмное затемнение на котике).",
                    "",
                    "Имей в виду: чтобы дойти до конечного котика и победить,",
                    "нужно мержить котиков с наград за «Три в ряд»",
                    "с котиками под замком — после развеивания песка!",
                    "",
                    "Удачной игры!",
                };

                var textures = new List<Texture2D>();
                const float size = 18f;
                float totalHeight = 0f;
                float spacing = 8f;

                foreach (var line in lines)
                {
                    var tex = _textRenderer.GetTextTexture(line, GameTextPink, size);
                    textures.Add(tex);
                    totalHeight += tex.Height;
                }

                totalHeight += spacing * (textures.Count - 1);

                float startY = (560 - totalHeight) / 2f;
                for (int i = 0; i < textures.Count; i++)
                {
                    var tex = textures[i];
                    var pos = new Vector2((960 - tex.Width) / 2f, startY);
                    _spriteBatch.Draw(tex, pos, Color.White);
                    startY += tex.Height + spacing;
                }
            }
        }

        private void DrawMergeResetButton()
        {
            DrawRectangle(MergeResetButtonRect, new Color(52, 38, 62, 210));
            DrawBorder(MergeResetButtonRect, new Color(255, 182, 193));
            DrawCenteredText("Сбросить", MergeResetButtonRect, GameTextPink, 18f);
            var hintRect = new Rectangle(MergeResetButtonRect.X, MergeResetButtonRect.Bottom + 2, MergeResetButtonRect.Width, 16);
            DrawCenteredText("в запас", hintRect, new Color(200, 185, 210), 13f);
        }

        private void DrawMergeCompletePanel()
        {
            DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(8, 6, 18, 200));

            var panel = new Rectangle(150, 72, 660, 416);
            MergeWinPanelRect = panel;

            DrawRectangle(new Rectangle(panel.X - 3, panel.Y - 3, panel.Width + 6, panel.Height + 6), new Color(255, 200, 120, 90));
            DrawRectangle(panel, new Color(28, 20, 48, 250));
            DrawBorder(panel, new Color(255, 215, 140), 3);
            DrawRectangle(new Rectangle(panel.X + 8, panel.Y + 8, panel.Width - 16, 4), new Color(255, 182, 193, 220));

            var isCampaignDone = _state.MergeIsFinalLevel;
            MergeWinBannerRect = new Rectangle(panel.X, panel.Y + 20, panel.Width, 56);
            DrawCenteredText(
                isCampaignDone ? "Победа!" : "Уровень пройден!",
                MergeWinBannerRect,
                new Color(255, 236, 160),
                36f);

            var subtitleRect = new Rectangle(panel.X + 24, panel.Y + 78, panel.Width - 48, 52);
            var subtitle = isCampaignDone
                ? "Кампания пройдена! Большой котик на песочном поле побеждён."
                : "Вы вырастили большого котика. Можно идти дальше!";
            DrawCenteredText(subtitle, subtitleRect, new Color(225, 210, 240), 17f);

            var accentLine = new Rectangle(panel.X + 48, panel.Y + 132, panel.Width - 96, 2);
            DrawRectangle(accentLine, new Color(140, 200, 150, 200));

            var catIconSize = 88;
            var catRect = new Rectangle(
                panel.X + (panel.Width - catIconSize) / 2,
                panel.Y + 148,
                catIconSize,
                catIconSize);
            DrawRectangle(new Rectangle(catRect.X - 4, catRect.Y - 4, catRect.Width + 8, catRect.Height + 8), new Color(255, 255, 255, 35));
            DrawTexture(catRect, GetCatTexture(8));
            DrawBorder(catRect, new Color(255, 215, 140), 2);

            const int buttonWidth = 340;
            const int buttonHeight = 50;
            var buttonX = panel.X + (panel.Width - buttonWidth) / 2;
            var buttonY = panel.Y + 252;

            if (!isCampaignDone)
            {
                MergeWinNextRect = new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight);
                DrawActionButton(MergeWinNextRect, "Следующий уровень", primary: true);
                buttonY += buttonHeight + 14;
            }
            else
            {
                MergeWinNextRect = Rectangle.Empty;
            }

            MergeWinMenuRect = new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight);
            DrawActionButton(MergeWinMenuRect, "В меню", primary: false);
            buttonY += buttonHeight + 14;

            MergeWinExitRect = new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight);
            DrawActionButton(MergeWinExitRect, "Выход", primary: false);
        }

        private void DrawActionButton(Rectangle rect, string label, bool primary)
        {
            var fill = primary ? new Color(72, 120, 72, 230) : new Color(45, 38, 62, 220);
            var border = primary ? new Color(180, 240, 170) : new Color(255, 182, 193);
            DrawRectangle(rect, fill);
            DrawBorder(rect, border, 2);
            DrawCenteredText(label, rect, primary ? new Color(240, 255, 235) : GameTextPink, 20f);
        }

        private Texture2D GetPawTexture(TileType type)
        {
            return _pawTextures[(int)type % _pawTextures.Length];
        }

        private Texture2D GetCatTexture(int level)
        {
            var index = MathHelper.Clamp(level - 1, 0, _catTextures.Length - 1);
            return _catTextures[index];
        }

        private void DrawInventoryPanel()
        {
            DrawRectangle(InventoryPanelRect, new Color(0, 0, 0, 180));
            DrawBorder(InventoryPanelRect, GameBorderColor);
            DrawCenteredText("Котики", new Rectangle(InventoryPanelRect.X, InventoryPanelRect.Y + 8, InventoryPanelRect.Width, 26), GameTextPink);

            var waiting = _state.UnplacedCatCount;
            const int counterHeight = 36;
            var counterRect = new Rectangle(
                InventoryPanelRect.X,
                InventoryPanelRect.Bottom - counterHeight,
                InventoryPanelRect.Width,
                counterHeight);

            if (waiting > 0)
            {
                const int iconSize = 56;
                var iconAreaTop = InventoryPanelRect.Y + 34;
                var iconAreaBottom = counterRect.Y - 6;
                var iconX = InventoryPanelRect.X + (InventoryPanelRect.Width - iconSize) / 2;
                var iconY = iconAreaTop + (iconAreaBottom - iconAreaTop - iconSize) / 2;
                var iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);
                var nextLevel = _gameController?.NextPlacementCatLevel ?? 1;
                DrawTexture(iconRect, GetCatTexture(nextLevel));
                DrawBorder(iconRect, GameBorderColor);
            }

            DrawCenteredText(waiting.ToString(), counterRect, GameTextPink);
        }

        private void DrawMenu()
        {
            _spriteBatch.Draw(_menuBackgroundTexture, new Rectangle(0, 0, 960, 560), Color.White);
            DrawCenteredTitle("Cat Merge Row Paw", 100, Color.Black);

            DrawRectangle(MatchButtonRect, new Color(0, 0, 0, 180));
            DrawBorder(MatchButtonRect, Color.Black);
            DrawCenteredText("Три в ряд", MatchButtonRect, GameTextPink);

            DrawRectangle(MergeButtonRect, new Color(0, 0, 0, 180));
            DrawBorder(MergeButtonRect, Color.Black);
            DrawCenteredText("Песочное поле", MergeButtonRect, GameTextPink);

            DrawRectangle(LevelTrackButtonRect, new Color(0, 0, 0, 180));
            DrawBorder(LevelTrackButtonRect, Color.Black);
            DrawCenteredText("Дорожка уровней", LevelTrackButtonRect, GameTextPink);

            DrawRectangle(ExitButtonRect, new Color(0, 0, 0, 180));
            DrawBorder(ExitButtonRect, Color.Black);
            DrawCenteredText("Выйти из игры", ExitButtonRect, GameTextPink);
        }

        private void DrawLevelTrack()
        {
            _spriteBatch.Draw(_menuBackgroundTexture, new Rectangle(0, 0, 960, 560), Color.White);

            DrawRectangle(BackButtonRect, new Color(0, 0, 0, 160));
            DrawBorder(BackButtonRect, GameBorderColor);
            DrawCenteredText("Меню", BackButtonRect, GameTextPink);

            DrawCenteredTitle("Дорожка уровней", 52, Color.Black);
            DrawCenteredText(
                "перепрохождение пройденных · новые — в «Три в ряд»",
                new Rectangle(80, 78, 800, 22),
                new Color(200, 200, 220),
                14f);

            var grid = LevelTrack.GridArea;
            DrawRectangle(grid, new Color(0, 0, 0, 120));
            DrawBorder(grid, GameBorderColor);

            var nextCampaignLevel = _state.CampaignMatch3Level;
            for (var i = 0; i < LevelTrack.Levels.Count; i++)
            {
                var level = LevelTrack.Levels[i];
                var rect = LevelTrack.ButtonRects[i];
                var isCompleted = _gameController != null && _gameController.IsMatch3LevelCompleted(level);
                var isNext = level == nextCampaignLevel && !isCompleted;
                var isLocked = _gameController != null && _gameController.IsMatch3LevelLockedOnTrack(level);

                Color fill;
                Color border;
                if (isCompleted)
                {
                    fill = LevelTrackCompletedFill;
                    border = LevelTrackCompletedBorder;
                }
                else if (isNext)
                {
                    fill = new Color(70, 50, 90, 230);
                    border = GameBorderColor;
                }
                else if (isLocked)
                {
                    fill = new Color(28, 28, 38, 200);
                    border = new Color(60, 60, 70, 160);
                }
                else
                {
                    fill = new Color(40, 40, 55, 220);
                    border = GameBorderColor;
                }

                DrawRectangle(rect, fill);
                DrawBorder(rect, border);
                var textColor = isCompleted
                    ? new Color(235, 255, 240)
                    : isLocked
                        ? new Color(120, 120, 135)
                        : GameTextPink;
                DrawCenteredText($"Уровень {level}", rect, textColor, 15f);
            }
        }

        private enum WindowChromeIcon
        {
            Maximize,
            Restore,
        }

        private void DrawWindowChrome(bool isFullscreen)
        {
            DrawWindowChromeButton(
                MaximizeButtonRect,
                isFullscreen ? WindowChromeIcon.Restore : WindowChromeIcon.Maximize);
        }

        private void DrawWindowChromeButton(Rectangle rect, WindowChromeIcon icon)
        {
            DrawRectangle(rect, new Color(0, 0, 0, 110));
            DrawBorder(rect, GameBorderColor);

            const int pad = 7;
            var inner = new Rectangle(rect.X + pad, rect.Y + pad, rect.Width - pad * 2, rect.Height - pad * 2);
            var iconColor = new Color(255, 230, 240);

            switch (icon)
            {
                case WindowChromeIcon.Maximize:
                    DrawBorder(inner, iconColor, 2);
                    break;
                case WindowChromeIcon.Restore:
                    var inset = 4;
                    var back = new Rectangle(inner.X + inset, inner.Y, inner.Width - inset, inner.Height - inset);
                    var front = new Rectangle(inner.X, inner.Y + inset, inner.Width - inset, inner.Height - inset);
                    DrawBorder(back, iconColor, 2);
                    DrawBorder(front, iconColor, 2);
                    break;
            }
        }

        private void DrawMatchTopBars()
        {
            var layout = _state.Match3Layout;
            DrawRectangle(layout.LevelBarRect, new Color(0, 0, 0, 128));
            DrawBorder(layout.LevelBarRect, GameBorderColor);
            DrawCenteredText($"Уровень {_state.Match3CurrentLevel}", layout.LevelBarRect, GameTextPink, 22f);

            DrawRectangle(layout.ScoreBarRect, new Color(0, 0, 0, 128));
            DrawBorder(layout.ScoreBarRect, GameBorderColor);
            DrawCenteredText($"Счёт: {_state.Match3Score}", layout.ScoreBarRect, GameTextPink, 22f);
        }

        private void DrawMatchGoalsPanel()
        {
            var panel = _state.Match3Layout.GoalsPanelRect;
            const int leftPadding = 10;
            DrawRectangle(panel, new Color(0, 0, 0, 140));
            DrawBorder(panel, GameBorderColor);
            DrawCenteredText("Цели", new Rectangle(panel.X, panel.Y + 6, panel.Width, 22), GameTextPink, 18f);

            var movesLeft = Math.Max(0, _state.Match3MaxMoves - _state.Match3MovesUsed);
            var movesColor = movesLeft <= 5 ? new Color(255, 140, 140) : GameTextPink;
            var y = panel.Y + 34;
            DrawLeftText("Ходы:", panel.X + leftPadding, y, GameTextPink, 16f);
            DrawLeftText($"{movesLeft}/{_state.Match3MaxMoves}", panel.X + leftPadding, y + 18, movesColor, 17f);
            y += 42;

            var scoreGoal = _state.Match3Objectives.FirstOrDefault(o => o.Type == ObjectiveType.Score);

            if (scoreGoal != null)
            {
                var scoreColor = scoreGoal.IsComplete ? new Color(160, 255, 180) : GameTextPink;
                DrawLeftText("Счёт:", panel.X + leftPadding, y, GameTextPink, 16f);
                DrawLeftText($"{scoreGoal.Current}/{scoreGoal.Target}", panel.X + leftPadding, y + 18, scoreColor, 17f);
                y += 40;
            }

            const int rowHeight = 28;
            const int iconSize = 22;
            foreach (var objective in _state.Match3Objectives)
            {
                if (objective.Type is ObjectiveType.Matches or ObjectiveType.Score)
                {
                    continue;
                }

                var icon = objective.Type switch
                {
                    ObjectiveType.OpenBoxes => _chestTexture,
                    ObjectiveType.BreakIce => _iceTexture,
                    ObjectiveType.DeliverKeys => _keyTexture,
                    _ => null,
                };
                var color = objective.IsComplete ? new Color(160, 255, 180) : GameTextPink;
                DrawGoalRowLeft(panel, y, leftPadding, iconSize, icon, $"{objective.Current}/{objective.Target}", color);
                y += rowHeight;
            }
        }

        private void DrawLeftText(string text, int x, int y, Color color, float size)
        {
            var texture = _textRenderer.GetTextTexture(text, color, size);
            _spriteBatch.Draw(texture, new Vector2(x, y), Color.White);
        }

        private void DrawGoalRowLeft(Rectangle panel, int rowY, int leftPadding, int iconSize, Texture2D? iconTexture, string counter, Color color)
        {
            var startX = panel.X + leftPadding;
            if (iconTexture != null)
            {
                var iconRect = new Rectangle(startX, rowY + (30 - iconSize) / 2, iconSize, iconSize);
                DrawTexture(iconRect, iconTexture);
                startX += iconSize + 8;
            }

            var counterTexture = _textRenderer.GetTextTexture(counter, color, 17f);
            var counterY = rowY + (30 - counterTexture.Height) / 2;
            _spriteBatch.Draw(counterTexture, new Vector2(startX, counterY), Color.White);
        }

        private void DrawMatchGrid()
        {
            var board = _state.Match3Board;
            var layout = _state.Match3Layout;
            var boardRect = layout.BoardScreenRect;
            var selectedCell = _state.SelectedMatchCell;
            var match3 = _match3Controller;

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    var cellPos = new Point(x, y);
                    var cellRect = GetMatch3CellScreenRect(cellPos, layout);

                    DrawRectangle(cellRect, new Color(0, 0, 0, 115));
                    DrawRectangle(cellRect, new Color(25, 25, 35));

                    if (match3 == null || !match3.IsCellHidden(cellPos))
                    {
                        var tile = cell.GetDisplayTile();
                        if (tile != null)
                        {
                            DrawTexture(cellRect, GetPawTexture(tile.Type));
                        }

                        DrawCellObstacle(cell, cellRect);
                    }
                }
            }

            foreach (var anim in _state.Match3AnimatingTiles)
            {
                var drawRect = Match3AnimationRenderer.GetAnimDrawRect(anim, layout);
                if (anim.Overlay == CellObstacle.Ice)
                {
                    DrawTexture(drawRect, _iceTexture);
                }
                else if (anim.Overlay == CellObstacle.Castle)
                {
                    DrawTexture(drawRect, _castleTexture);
                }
                else if (anim.Overlay == CellObstacle.Key)
                {
                    DrawTexture(drawRect, _keyTexture);
                }
                else if (anim.Tile != null)
                {
                    DrawTexture(drawRect, GetPawTexture(anim.Tile.Type));
                }
            }

            if (selectedCell.HasValue && board.IsPlayableCell(selectedCell.Value.X, selectedCell.Value.Y))
            {
                var cellRect = GetMatch3CellScreenRect(selectedCell.Value, layout);
                DrawSelectionHighlight(cellRect);
            }
        }

        private static Rectangle GetMatch3CellScreenRect(Point cell, Match3UILayout layout)
        {
            var boardRect = layout.BoardScreenRect;
            return new Rectangle(
                boardRect.X + (int)(cell.X * layout.CellWidth) + 1,
                boardRect.Y + (int)(cell.Y * layout.CellHeight) + 1,
                Math.Max(8, (int)layout.CellWidth - 2),
                Math.Max(8, (int)layout.CellHeight - 2));
        }

        private void DrawSelectionHighlight(Rectangle cellRect)
        {
            DrawBorder(cellRect, MatchSelectionBorderColor, 3);
        }

        private void DrawCellObstacle(Match3Cell cell, Rectangle cellRect)
        {
            if (cell.HasBox)
            {
                DrawTexture(cellRect, _chestTexture);
                DrawBorder(cellRect, GameBorderColor);
                return;
            }

            if (cell.HasIce)
            {
                DrawTexture(cellRect, _iceTexture, new Color(255, 255, 255, 220));
                if (cell.IceHp > 1)
                {
                    DrawCenteredText(cell.IceHp.ToString(), cellRect, GameTextPink, 18f);
                }
            }

            if (cell.HasCastle)
            {
                DrawTexture(cellRect, _castleTexture);
                DrawBorder(cellRect, GameBorderColor);
            }

            if (cell.HasKey)
            {
                DrawTexture(cellRect, _keyTexture);
                DrawBorder(cellRect, GameBorderColor);
            }
        }

        private void DrawLevelCompletePanel()
        {
            DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(0, 0, 0, 180));
            DrawCenteredText("Уровень пройден!", new Rectangle(260, 120, 440, 40), GameTextPink);

            DrawRectangle(LevelNextRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelNextRect, GameBorderColor);
            DrawCenteredText(_state.Match3IsFinalLevel ? "Все уровни пройдены" : "Следующий уровень", LevelNextRect, GameTextPink);

            DrawRectangle(LevelMenuRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelMenuRect, GameBorderColor);
            DrawCenteredText("Вернуться в меню", LevelMenuRect, GameTextPink);

            DrawRectangle(LevelExitRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelExitRect, GameBorderColor);
            DrawCenteredText("Выйти из игры", LevelExitRect, GameTextPink);
        }

        private void DrawLevelFailedPanel()
        {
            DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(0, 0, 0, 180));
            DrawCenteredText("Уровень не пройден", new Rectangle(260, 120, 440, 40), GameTextPink);
            DrawCenteredText("Попробуйте ещё раз!", new Rectangle(260, 165, 440, 30), GameTextPink);

            DrawRectangle(LevelRetryRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelRetryRect, GameBorderColor);
            DrawCenteredText("Повторить", LevelRetryRect, GameTextPink);

            DrawRectangle(LevelMenuRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelMenuRect, GameBorderColor);
            DrawCenteredText("Вернуться в меню", LevelMenuRect, GameTextPink);

            DrawRectangle(LevelExitRect, new Color(0, 0, 0, 128));
            DrawBorder(LevelExitRect, GameBorderColor);
            DrawCenteredText("Выйти из игры", LevelExitRect, GameTextPink);
        }

        private void DrawMatch3ExitConfirmation()
        {
            DrawCenteredText("Вы уверены, что хотите выйти?", new Rectangle(260, 160, 440, 40), GameTextPink);
            DrawCenteredText("Прогресс не сохранится.", new Rectangle(260, 200, 440, 30), GameTextPink);

            DrawRectangle(ConfirmReturnGameRect, new Color(0, 0, 0, 128));
            DrawBorder(ConfirmReturnGameRect, GameBorderColor);
            DrawCenteredText("Вернуться в игру", ConfirmReturnGameRect, GameTextPink);

            DrawRectangle(ConfirmReturnMenuRect, new Color(0, 0, 0, 128));
            DrawBorder(ConfirmReturnMenuRect, GameBorderColor);
            DrawCenteredText("Вернуться в меню", ConfirmReturnMenuRect, GameTextPink);

            DrawRectangle(ConfirmExitGameRect, new Color(0, 0, 0, 128));
            DrawBorder(ConfirmExitGameRect, GameBorderColor);
            DrawCenteredText("Выйти из игры", ConfirmExitGameRect, GameTextPink);
        }

        private void DrawSettings()
        {
            DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(40, 40, 80));
            DrawText("Настройки", new Vector2(400, 20), Color.Black);

            DrawRectangle(SettingsStretchRect, new Color(80, 80, 120, 180));
            DrawBorder(SettingsStretchRect, Color.White);
            var stretch = _gameController?.StretchToFill ?? true;
            DrawText("Растянуть на экран: " + (stretch ? "Вкл" : "Выкл"), new Vector2(SettingsStretchRect.X + 20, SettingsStretchRect.Y + 20), Color.Black);

            DrawRectangle(BackButtonRect, new Color(80, 80, 120, 180));
            DrawBorder(BackButtonRect, Color.White);
            DrawText("Назад", new Vector2(BackButtonRect.X + 14, BackButtonRect.Y + 12), Color.Black);
        }

        private void DrawMatchBoard()
        {
            _spriteBatch.Draw(_matchBackgroundTexture, new Rectangle(0, 0, 960, 560), Color.White);
            DrawRectangle(BackButtonRect, new Color(0, 0, 0, 128));
            DrawBorder(BackButtonRect, GameBorderColor);
            DrawCenteredText("Меню", BackButtonRect, GameTextPink);

            DrawRectangle(InstructionRect, new Color(0, 0, 0, 128));
            DrawBorder(InstructionRect, GameBorderColor);
            DrawCenteredTextFit("Инструкция", InstructionRect, GameTextPink, 20f);

            DrawMatchTopBars();
            DrawMatchGoalsPanel();
            DrawMatchGrid();

            if (_state.Match3LevelWon)
            {
                DrawLevelCompletePanel();
                if (_state.Match3CurrentLevel == 1)
                {
                    DrawCenteredText("Загляните на песочное поле в меню!", new Rectangle(200, 175, 560, 40), GameTextPink);
                }
            }
            else if (_match3Controller != null && _match3Controller.IsLevelLost())
            {
                DrawLevelFailedPanel();
            }

            if (_state.ShowMatch3Instruction)
            {
                DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(0, 0, 0, 180));

                var lines = new[]
                {
                    "Здравствуй, новый игрок! Ты попал на поле «Три в ряд»!",
                    "Твоя задача — находить тройки и объединять их.",
                    "После успешно пройденного уровня ты получаешь в награду котика,",
                    "который автоматически появляется на песочном поле!",
                    "",
                    "В этой игре есть три усложнения: коробки, лёд и замок с ключом.",
                    "Чтобы избавиться от коробки, нужно разбить тройку рядом с ней.",
                    "Чтобы избавиться от льда, нужно разбивать тройки под льдом",
                    "и довести его до дна.",
                    "Чтобы избавиться от замка с ключом, нужно довести ключ до дна —",
                    "тогда замок откроется и уровень пройдётся!",
                    "",
                    "Если захочешь перепройти уровень — «Дорожка уровней» в главном меню.",
                    "Перепройти можно только успешно пройденные уровни!",
                    "",
                    "Удачной игры!",
                };

                var textures = new List<Texture2D>();
                const float size = 18f;
                float totalHeight = 0f;
                float spacing = 8f;
                float maxWidth = 0f;

                foreach (var line in lines)
                {
                    var tex = _textRenderer.GetTextTexture(line, GameTextPink, size);
                    textures.Add(tex);
                    totalHeight += tex.Height;
                    if (tex.Width > maxWidth) maxWidth = tex.Width;
                }

                totalHeight += spacing * (textures.Count - 1);

                float startY = (560 - totalHeight) / 2f;
                for (int i = 0; i < textures.Count; i++)
                {
                    var tex = textures[i];
                    var pos = new Vector2((960 - tex.Width) / 2f, startY);
                    _spriteBatch.Draw(tex, pos, Color.White);
                    startY += tex.Height + spacing;
                }
            }
        }

        private void DrawCenteredTextFit(string text, Rectangle rect, Color color, float maxSize = 24f, float minSize = 10f)
        {
            // Try decreasing sizes until the text fits within rect width
            for (var size = maxSize; size >= minSize; size -= 1f)
            {
                var texture = _textRenderer.GetTextTexture(text, color, size);
                if (texture.Width <= rect.Width - 8)
                {
                    var position = new Vector2(rect.X + (rect.Width - texture.Width) / 2, rect.Y + (rect.Height - texture.Height) / 2);
                    _spriteBatch.Draw(texture, position, Color.White);
                    return;
                }
            }
            // Fallback: draw at min size
            var fallback = _textRenderer.GetTextTexture(text, color, minSize);
            var posFallback = new Vector2(rect.X + (rect.Width - fallback.Width) / 2, rect.Y + (rect.Height - fallback.Height) / 2);
            _spriteBatch.Draw(fallback, posFallback, Color.White);
        }

        private void DrawText(string text, Vector2 position, Color color)
        {
            var texture = _textRenderer.GetTextTexture(text, color);
            _spriteBatch.Draw(texture, position, Color.White);
        }

        private void DrawCenteredText(string text, Rectangle rect, Color color, float size = 24f)
        {
            var texture = _textRenderer.GetTextTexture(text, color, size);
            var position = new Vector2(rect.X + (rect.Width - texture.Width) / 2, rect.Y + (rect.Height - texture.Height) / 2);
            _spriteBatch.Draw(texture, position, Color.White);
        }

        private void DrawCenteredTitle(string text, int topY, Color color)
        {
            var texture = _textRenderer.GetTextTexture(text, color);
            var position = new Vector2((960 - texture.Width) / 2, topY);
            _spriteBatch.Draw(texture, position, Color.White);
        }

        private void DrawCenteredTitleWithShadow(string text, int topY, Color color, Color shadowColor, float size = 24f)
        {
            var texture = _textRenderer.GetTextTexture(text, color, size);
            var position = new Vector2((960 - texture.Width) / 2, topY);
            _spriteBatch.Draw(texture, position + new Vector2(4, 4), shadowColor);
            _spriteBatch.Draw(texture, position, color);
        }

        private void DrawRectangle(Rectangle rect, Color color)
        {
            _spriteBatch.Draw(_pixel, rect, color);
        }

        private void DrawTexture(Rectangle rect, Texture2D texture, Color color)
        {
            _spriteBatch.Draw(texture, rect, color);
        }

        private void DrawTexture(Rectangle rect, Texture2D texture)
        {
            _spriteBatch.Draw(texture, rect, Color.White);
        }

        private void DrawPauseMenu()
        {
            DrawRectangle(new Rectangle(0, 0, 960, 560), new Color(0, 0, 0, 180));
            DrawCenteredText("Вы уверены, что хотите выйти?", new Rectangle(260, 120, 440, 40), GameTextPink);
            DrawCenteredText("Прогресс не сохранится.", new Rectangle(260, 165, 440, 30), GameTextPink);

            DrawRectangle(PauseContinueRect, new Color(0, 0, 0, 128));
            DrawBorder(PauseContinueRect, GameBorderColor);
            DrawCenteredText("Вернуться в игру", PauseContinueRect, GameTextPink);

            DrawRectangle(PauseRestartRect, new Color(0, 0, 0, 128));
            DrawBorder(PauseRestartRect, GameBorderColor);
            DrawCenteredText("Заново", PauseRestartRect, GameTextPink);

            DrawRectangle(PauseMenuRect, new Color(0, 0, 0, 128));
            DrawBorder(PauseMenuRect, GameBorderColor);
            DrawCenteredText("Вернуться в меню", PauseMenuRect, GameTextPink);

            DrawRectangle(PauseExitRect, new Color(0, 0, 0, 128));
            DrawBorder(PauseExitRect, GameBorderColor);
            DrawCenteredText("Выйти из игры", PauseExitRect, GameTextPink);
        }

        private void DrawBorder(Rectangle rect, Color color, int thickness = 2)
        {
            DrawRectangle(new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
            DrawRectangle(new Rectangle(rect.X, rect.Y + rect.Height - thickness, rect.Width, thickness), color);
            DrawRectangle(new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
            DrawRectangle(new Rectangle(rect.X + rect.Width - thickness, rect.Y, thickness, rect.Height), color);
        }
    }
}
