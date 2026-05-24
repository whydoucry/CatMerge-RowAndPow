using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using CatMergeRowPaw.Controller;
using CatMergeRowPaw.View;
using CatMergeRowPaw.View.Match3;
using System.IO;

namespace CatMergeRowPaw
{
    public class Game1 : Game
    {
        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch? _spriteBatch;
        private Texture2D? _pixel;
        private TextRenderer? _textRenderer;
        private GameView? _view;
        private Texture2D? _menuBackgroundTexture;
        private Texture2D? _matchBackgroundTexture;
        private Texture2D? _mergeBackgroundTexture;
        private readonly GameController _controller;

        private bool _mousePressedLastFrame;
        private KeyboardState _previousKeyboard;
        private float _scaleX;
        private float _scaleY;
        private int _screenWidth;
        private int _screenHeight;
        private bool _isBorderlessFullscreen = true;

        private const int LogicalWidth = 960;
        private const int LogicalHeight = 560;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this)
            {
                PreferredBackBufferWidth = 960,
                PreferredBackBufferHeight = 560,
                IsFullScreen = false,
            };
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _controller = new GameController();
        }

        protected override void Initialize()
        {
            _screenWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
            _screenHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
            _graphics.PreferredBackBufferWidth = _screenWidth;
            _graphics.PreferredBackBufferHeight = _screenHeight;
            ApplyDisplayMode();

            _controller.Initialize();
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _textRenderer = new TextRenderer(GraphicsDevice);

            var contentPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content");
            _menuBackgroundTexture = LoadTexture(Path.Combine(contentPath, "d4b18c06cd194c64ef427fa4e678d3cd.jpg"));
            _matchBackgroundTexture = LoadTexture(Path.Combine(contentPath, "catinspace2.jpg"));
            _mergeBackgroundTexture = LoadTexture(Path.Combine(contentPath, "catinspace1.jpg"));

            var pawTextures = new Texture2D[9];
            for (var i = 0; i < pawTextures.Length; i++)
            {
                pawTextures[i] = LoadTexture(Path.Combine(contentPath, "paws", $"paw{i + 1}.png"));
            }

            var catTextures = new Texture2D[8];
            for (var i = 0; i < catTextures.Length; i++)
            {
                catTextures[i] = LoadTexture(Path.Combine(contentPath, "cats", $"{i + 1}.png"));
            }

            var floorTexture = LoadTexture(Path.Combine(contentPath, "floor.png"));
            var sandTexture = LoadTexture(Path.Combine(contentPath, "sand.png"));
            var chestTexture = LoadTexture(Path.Combine(contentPath, "chest.jpg"));
            var iceTexture = LoadTexture(Path.Combine(contentPath, "ice.jpg"));
            var castleTexture = LoadTexture(Path.Combine(contentPath, "castle.png"));
            var keyTexture = LoadTexture(Path.Combine(contentPath, "key.png"));

            _view = new GameView(_spriteBatch, _pixel, _textRenderer, _menuBackgroundTexture!, _matchBackgroundTexture!, _mergeBackgroundTexture!, pawTextures, catTextures, floorTexture, sandTexture, chestTexture, iceTexture, castleTexture, keyTexture);
            _view.Attach(_controller, _controller.Match3, _controller.Merge);
        }

        private Texture2D LoadTexture(string path)
        {
            using var stream = File.OpenRead(path);
            return Texture2D.FromStream(GraphicsDevice, stream);
        }

        protected override void Update(GameTime gameTime)
        {
            var keyboard = Keyboard.GetState();
            if (WasKeyPressed(keyboard, Keys.Escape))
            {
                if (_controller.CurrentMode == GameMode.Match3)
                {
                    if (_controller.ShowMatch3Instruction)
                    {
                        _controller.ShowMatch3Instruction = false;
                    }
                    else if (_controller.Match3.IsLevelWon() || _controller.Match3.IsLevelLost())
                    {
                        _controller.GoToMenu();
                    }
                    else if (_controller.Match3.HasStartedPlaying)
                    {
                        _controller.IsPaused = !_controller.IsPaused;
                    }
                    else
                    {
                        _controller.GoToMenu();
                    }
                }
                else if (_controller.CurrentMode == GameMode.Merge)
                {
                    if (_controller.ShowMergeInstruction)
                    {
                        _controller.ShowMergeInstruction = false;
                    }
                    else
                    {
                        _controller.GoToMenu();
                    }
                }
                else if (_controller.CurrentMode == GameMode.LevelTrack)
                {
                    _controller.GoToMenu();
                }
                else if (_controller.CurrentMode == GameMode.Menu)
                {
                    Exit();
                }
                else
                {
                    _controller.GoToMenu();
                }
            }

            if (WasKeyPressed(keyboard, Keys.Tab) || WasKeyPressed(keyboard, Keys.Space))
            {
                _controller.SwitchMode();
            }

            var mouse = Mouse.GetState();
            var mouseClicked = mouse.LeftButton == ButtonState.Pressed && !_mousePressedLastFrame;
            if (mouseClicked && _view != null)
            {
                var scaledPos = ScreenToLogical(mouse.Position);

                if (TryHandleWindowChromeClick(scaledPos))
                {
                    _mousePressedLastFrame = mouse.LeftButton == ButtonState.Pressed;
                    _previousKeyboard = keyboard;
                    base.Update(gameTime);
                    return;
                }
            }

            if (mouseClicked && _view != null && !_controller.IsPaused)
            {
                var scaledPos = ScreenToLogical(mouse.Position);

                if (_controller.CurrentMode == GameMode.Menu)
                {
                    if (_view.MatchButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToMatch3();
                    }
                    else if (_view.MergeButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToMerge();
                    }
                    else if (_view.LevelTrackButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToLevelTrack();
                    }
                    else if (_view.ExitButtonRect.Contains(scaledPos))
                    {
                        Exit();
                    }
                }
                else if (_controller.CurrentMode == GameMode.LevelTrack)
                {
                    if (_view.BackButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToMenu();
                    }
                    else if (_view.LevelTrack.TryHitLevel(scaledPos, out var practiceLevel) &&
                             _controller.CanReplayMatch3LevelOnTrack(practiceLevel))
                    {
                        _controller.StartPracticeMatch3Level(practiceLevel);
                    }
                }
                else if (_controller.CurrentMode == GameMode.Match3)
                {
                    // If instruction overlay is open, any click closes it first
                    if (_controller.ShowMatch3Instruction)
                    {
                        _controller.ShowMatch3Instruction = false;
                    }
                    else if (_controller.Match3.IsLevelWon())
                    {
                        if (_view.LevelNextRect.Contains(scaledPos) && !_controller.Match3.IsFinalLevel)
                        {
                            _controller.AdvanceMatch3Level();
                            _controller.ClearSelection();
                        }
                        else if (_view.LevelMenuRect.Contains(scaledPos) || _view.BackButtonRect.Contains(scaledPos))
                        {
                            _controller.GoToMenu();
                        }
                        else if (_view.LevelExitRect.Contains(scaledPos))
                        {
                            Exit();
                        }
                    }
                    else if (_controller.Match3.IsLevelLost())
                    {
                        if (_view.LevelRetryRect.Contains(scaledPos))
                        {
                            _controller.Match3.RestartCurrentLevel();
                            _controller.ClearSelection();
                        }
                        else if (_view.LevelMenuRect.Contains(scaledPos) || _view.BackButtonRect.Contains(scaledPos))
                        {
                            _controller.GoToMenu();
                        }
                        else if (_view.LevelExitRect.Contains(scaledPos))
                        {
                            Exit();
                        }
                    }
                    else
                    {
                        if (_view.InstructionRect.Contains(scaledPos))
                        {
                            _controller.ShowMatch3Instruction = true;
                        }
                        else if (_view.BackButtonRect.Contains(scaledPos))
                        {
                            if (_controller.Match3.HasStartedPlaying)
                            {
                                _controller.IsPaused = true;
                            }
                            else
                            {
                                _controller.GoToMenu();
                            }
                        }
                        else
                        {
                            var layout = Match3UILayout.Compute(_controller.Match3.Board);
                            var cell = Match3BoardInput.ScreenToCell(scaledPos, layout);
                            if (cell.HasValue)
                            {
                                _controller.HandleClick(cell.Value);
                            }
                        }
                    }
                }
                else if (_controller.CurrentMode == GameMode.Merge)
                {
                    // If merge instruction overlay open, any click closes it first
                    if (_controller.ShowMergeInstruction)
                    {
                        _controller.ShowMergeInstruction = false;
                    }
                    else if (_controller.Merge.IsLevelComplete())
                    {
                        if (_view.MergeWinNextRect.Contains(scaledPos) && !_controller.Merge.IsFinalLevel)
                        {
                            _controller.AdvanceMergeLevel();
                        }
                        else if (_view.MergeWinMenuRect.Contains(scaledPos))
                        {
                            _controller.GoToMenu();
                        }
                        else if (_view.MergeWinExitRect.Contains(scaledPos))
                        {
                            Exit();
                        }
                    }
                    else if (_view.InstructionRect.Contains(scaledPos))
                    {
                        _controller.ShowMergeInstruction = true;
                    }
                    else if (_view.BackButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToMenu();
                    }
                    else if (_view.MergeResetButtonRect.Contains(scaledPos))
                    {
                        _controller.ResetMergeCatsToInventory();
                    }
                    else if (_view.InventoryPanelRect.Contains(scaledPos))
                    {
                        _controller.TryPlaceNextInventoryCat();
                    }
                    else
                    {
                        var cell = _view.ScreenToMergeCell(scaledPos);
                        if (cell.HasValue)
                        {
                            _controller.HandleClick(cell.Value);
                        }
                    }
                }
                else if (_controller.CurrentMode == GameMode.Settings)
                {
                    if (_view.SettingsStretchRect.Contains(scaledPos))
                    {
                        _controller.StretchToFill = !_controller.StretchToFill;
                    }
                    else if (_view.BackButtonRect.Contains(scaledPos))
                    {
                        _controller.GoToMenu();
                    }
                }
            }

            // Handle pause menu clicks
            if (_controller.IsPaused && mouseClicked && _view != null)
            {
                var scaledPos = ScreenToLogical(mouse.Position);

                if (_view.PauseContinueRect.Contains(scaledPos))
                {
                    _controller.IsPaused = false;
                }
                else if (_view.PauseRestartRect.Contains(scaledPos))
                {
                    if (_controller.CurrentMode == GameMode.Match3)
                    {
                        _controller.Match3.RestartCurrentLevel();
                        _controller.ClearSelection();
                    }

                    _controller.IsPaused = false;
                }
                else if (_view.PauseMenuRect.Contains(scaledPos))
                {
                    if (_controller.CurrentMode == GameMode.Match3)
                    {
                        _controller.ReturnMatch3ToMenu();
                    }
                    else
                    {
                        _controller.IsPaused = false;
                        _controller.GoToMenu();
                    }
                }
                else if (_view.PauseExitRect.Contains(scaledPos))
                {
                    Exit();
                }
            }

            if (!_controller.IsPaused)
            {
                _controller.Update(gameTime);
            }

            Window.Title = $"Cat Merge Row Paw - Mode: {_controller.CurrentMode} - Score: {_controller.Match3.Score} - Matches: {_controller.Match3.MatchesMade} - Level: {_controller.Match3.CurrentLevel}";
            _mousePressedLastFrame = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
        }

        private bool WasKeyPressed(KeyboardState keyboard, Keys key)
        {
            return keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);
        }

        private Point ScreenToLogical(Point screenPoint) =>
            new((int)(screenPoint.X / _scaleX), (int)(screenPoint.Y / _scaleY));

        private bool TryHandleWindowChromeClick(Point logicalPoint)
        {
            if (_view == null)
            {
                return false;
            }

            if (_controller.CurrentMode is not (GameMode.Menu or GameMode.Match3 or GameMode.Merge))
            {
                return false;
            }

            if (_view.MaximizeButtonRect.Contains(logicalPoint))
            {
                ToggleDisplayMode();
                return true;
            }

            return false;
        }

        private void ToggleDisplayMode()
        {
            _isBorderlessFullscreen = !_isBorderlessFullscreen;
            ApplyDisplayMode();
        }

        private void ApplyDisplayMode()
        {
            if (_isBorderlessFullscreen)
            {
                _graphics.PreferredBackBufferWidth = _screenWidth;
                _graphics.PreferredBackBufferHeight = _screenHeight;
                _graphics.IsFullScreen = false;
                _graphics.ApplyChanges();
                Window.IsBorderless = true;
                Window.Position = Point.Zero;
                _scaleX = (float)_screenWidth / LogicalWidth;
                _scaleY = (float)_screenHeight / LogicalHeight;
            }
            else
            {
                _graphics.PreferredBackBufferWidth = LogicalWidth;
                _graphics.PreferredBackBufferHeight = LogicalHeight;
                _graphics.IsFullScreen = false;
                _graphics.ApplyChanges();
                Window.IsBorderless = false;
                Window.AllowUserResizing = true;
                Window.Position = new Point(
                    Math.Max(0, (_screenWidth - LogicalWidth) / 2),
                    Math.Max(0, (_screenHeight - LogicalHeight) / 2));
                _scaleX = 1f;
                _scaleY = 1f;
            }
        }

        private static Point? GetCellAtPoint(Point point, Rectangle boardArea, int width, int height)
        {
            if (!boardArea.Contains(point))
            {
                return null;
            }

            var cellWidth = boardArea.Width / width;
            var cellHeight = boardArea.Height / height;
            var x = (point.X - boardArea.X) / cellWidth;
            var y = (point.Y - boardArea.Y) / cellHeight;
            return new Point(x, y);
        }

        protected override void OnExiting(object sender, EventArgs e)
        {
            _controller.SaveProgress();
            base.OnExiting(sender, e);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);
            if (_spriteBatch == null || _pixel == null || _view == null || _textRenderer == null)
            {
                return;
            }

            _spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, Matrix.CreateScale(_scaleX, _scaleY, 1f));
            _view.SetFullscreen(_isBorderlessFullscreen);
            _view.Draw();
            _spriteBatch.End();
            base.Draw(gameTime);
        }
    }
}
