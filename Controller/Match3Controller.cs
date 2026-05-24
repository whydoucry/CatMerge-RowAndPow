using Microsoft.Xna.Framework;

using CatMergeRowPaw.Model.Match3;
using CatMergeRowPaw.Model.Observability;

using System;

using System.Collections.Generic;



namespace CatMergeRowPaw.Controller

{

    public class Match3Controller : ObservableModel
    {

        private enum SwapPhase

        {

            None,

            Forward,

            Reverse,

        }



        private readonly Match3System _match3System = new();

        private readonly List<TileAnimation> _animatingTiles = new();

        private readonly HashSet<Point> _hiddenCells = new();

        private const float SwapDurationSeconds = 0.28f;
        private const float FallSecondsPerCell = 0.09f;
        private const float FallDurationMinSeconds = 0.12f;
        private const float FallStaggerSeconds = 0.065f;

        private SwapPhase _swapPhase = SwapPhase.None;

        private Point _swapSource;

        private Point _swapTarget;

        public Match3Board Board { get; private set; } = null!;

        public int Score => _match3System.Score;

        public int MovesUsed => _match3System.MovesUsed;

        public int MaxMoves => _match3System.MaxMoves;

        public int CurrentLevel => _match3System.CurrentLevel;

        public int MatchesMade => _match3System.MatchesMade;

        public int MatchesRequired => _match3System.MatchesRequired;

        public Match3LevelState LevelState => _match3System.LevelState;

        public IReadOnlyList<LevelObjective> Objectives => _match3System.Objectives;

        public bool IsFinalLevel => CurrentLevel >= Match3LevelDatabase.MaxLevel;



        public IEnumerable<TileAnimation> GetAnimatingTiles() => _animatingTiles;

        public bool IsLevelWon() => _match3System.IsLevelWon();

        public bool IsLevelLost() => _match3System.IsLevelLost();

        public bool IsLevelComplete() => _match3System.IsLevelComplete();

        public bool HasStartedPlaying => _match3System.HasStartedPlaying;

        public bool IsAnimating => _animatingTiles.Count > 0 || _swapPhase != SwapPhase.None;

        public bool IsPlaying => LevelState == Match3LevelState.Playing;

        public bool IsCellHidden(Point cell) => _hiddenCells.Contains(cell);



        public void Initialize()

        {

            LoadLevel(1);

        }



        public void RestoreFromSave(int level, bool levelWon)

        {

            LoadLevel(level);

            if (levelWon)

            {

                _match3System.RestoreLevelState(Match3LevelState.Won);

            }

        }



        public bool TrySwap(Point source, Point target)

        {

            if (IsAnimating || !IsPlaying)

            {

                return false;

            }



            if (!_match3System.CanSwap(Board, GridConversions.ToGrid(source), GridConversions.ToGrid(target)))

            {

                return false;

            }



            var tileAtSource = Board.Get(source.X, source.Y).Tile;

            var tileAtTarget = Board.Get(target.X, target.Y).Tile;

            _match3System.PerformSwap(Board, GridConversions.ToGrid(source), GridConversions.ToGrid(target));

            _swapSource = source;

            _swapTarget = target;

            _swapPhase = SwapPhase.Forward;

            _animatingTiles.Clear();

            _hiddenCells.Clear();

            _hiddenCells.Add(source);

            _hiddenCells.Add(target);



            if (tileAtSource != null)

            {

                AddMoveAnimation(source, target, tileAtSource);

            }



            if (tileAtTarget != null)

            {

                AddMoveAnimation(target, source, tileAtTarget);

            }



            Notify(ModelChangeKind.Match3);
            return true;

        }



        public void PrepareNextLevel()

        {

            if (IsFinalLevel)

            {

                return;

            }



            LoadLevel(CurrentLevel + 1);

        }



        public void RestartCurrentLevel()

        {

            LoadLevel(CurrentLevel);

        }



        public void LoadLevel(int level)

        {

            _animatingTiles.Clear();

            _hiddenCells.Clear();

            _swapPhase = SwapPhase.None;

            var config = Match3LevelDatabase.GetLevel(level);

            Board = new Match3Board(config.Mask);

            _match3System.LoadLevel(Board, config);
            Notify(ModelChangeKind.Match3);
        }

        public void Update(GameTime gameTime)
        {
            if (_animatingTiles.Count > 0)
            {
                AdvanceAnimations(gameTime);
                if (AllAnimationsFinished())
                {
                    OnAnimationsFinished();
                }
            }
            else if (_swapPhase == SwapPhase.None && IsPlaying)
            {
                ContinueCascadeIfNeeded();
            }

            Notify(ModelChangeKind.Match3);
        }

        private void AdvanceAnimations(GameTime gameTime)
        {
            var seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            foreach (var anim in _animatingTiles)
            {
                if (anim.Delay > 0f)
                {
                    anim.Delay = Math.Max(0f, anim.Delay - seconds);
                    continue;
                }

                if (anim.Progress >= 1f)
                {
                    continue;
                }

                var duration = GetAnimationDurationSeconds(anim);
                anim.Progress = Math.Min(1f, anim.Progress + seconds / duration);
            }
        }

        private float GetAnimationDurationSeconds(TileAnimation anim)
        {
            if (anim.Kind == Match3TileAnimationKind.Swap)
            {
                return SwapDurationSeconds;
            }

            var cellDistance = Math.Max(1, Math.Abs(anim.ToGrid.Y - anim.FromGrid.Y));
            return Math.Max(FallDurationMinSeconds, cellDistance * FallSecondsPerCell);
        }

        private void OnAnimationsFinished()
        {
            _animatingTiles.Clear();
            _hiddenCells.Clear();

            if (_swapPhase == SwapPhase.Forward)
            {
                if (_match3System.HasAnyMatch(Board))
                {
                    _swapPhase = SwapPhase.None;
                    _match3System.CommitSwapMove();
                    RunCascade();
                }
                else
                {
                    _match3System.PerformSwap(Board, GridConversions.ToGrid(_swapSource), GridConversions.ToGrid(_swapTarget));
                    _swapPhase = SwapPhase.Reverse;
                    var tileAtSource = Board.Get(_swapSource.X, _swapSource.Y).Tile;
                    var tileAtTarget = Board.Get(_swapTarget.X, _swapTarget.Y).Tile;
                    _hiddenCells.Add(_swapSource);
                    _hiddenCells.Add(_swapTarget);
                    if (tileAtSource != null)
                    {
                        AddMoveAnimation(_swapSource, _swapTarget, tileAtSource);
                    }

                    if (tileAtTarget != null)
                    {
                        AddMoveAnimation(_swapTarget, _swapSource, tileAtTarget);
                    }
                }

                return;
            }

            if (_swapPhase == SwapPhase.Reverse)
            {
                _swapPhase = SwapPhase.None;
                _match3System.EvaluateLevelEnd(Board);
                return;
            }

            ContinueCascadeIfNeeded();
        }

        private void ContinueCascadeIfNeeded()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (_match3System.HasAnyMatch(Board))
            {
                RunCascade();
                return;
            }

            _match3System.EvaluateLevelEnd(Board);
        }



        private void RunCascade()

        {

            if (_match3System.ResolveMatchStep(Board))

            {

                StartFallAnimation();

                return;

            }



            _match3System.EvaluateLevelEnd(Board);

        }



        private void StartFallAnimation()
        {
            var beforeColumns = CaptureColumns();
            _match3System.ApplyGravityAndFill(Board);
            var afterColumns = CaptureColumns();

            _animatingTiles.Clear();
            _hiddenCells.Clear();

            for (var x = 0; x < Board.Width; x++)
            {
                if (!afterColumns.TryGetValue(x, out var afterList))
                {
                    continue;
                }

                beforeColumns.TryGetValue(x, out var beforeList);
                beforeList ??= new List<ColumnPiece>();
                var columnMoves = new List<ColumnFallMove>();

                for (var i = 0; i < afterList.Count; i++)
                {
                    var afterPiece = afterList[i];
                    var dest = new Point(x, afterPiece.Y);

                    if (i < beforeList.Count)
                    {
                        var beforePiece = beforeList[i];
                        if (beforePiece.Y < afterPiece.Y)
                        {
                            columnMoves.Add(new ColumnFallMove
                            {
                                From = new Point(x, beforePiece.Y),
                                To = dest,
                                Tile = afterPiece.Tile,
                                Overlay = afterPiece.Overlay,
                                IceHp = afterPiece.IceHp,
                                IsSpawn = false,
                            });
                        }
                    }
                    else
                    {
                        columnMoves.Add(new ColumnFallMove
                        {
                            To = dest,
                            Tile = afterPiece.Tile,
                            Overlay = afterPiece.Overlay,
                            IceHp = afterPiece.IceHp,
                            IsSpawn = true,
                        });
                    }
                }

                columnMoves.Sort((a, b) => b.To.Y.CompareTo(a.To.Y));

                for (var i = 0; i < columnMoves.Count; i++)
                {
                    var move = columnMoves[i];
                    var delay = i * FallStaggerSeconds;
                    if (move.IsSpawn)
                    {
                        AddSpawnAnimation(move.To, move.Tile, move.Overlay, move.IceHp, delay);
                    }
                    else
                    {
                        AddFallAnimation(move.From, move.To, move.Tile, move.Overlay, move.IceHp, delay);
                    }
                }
            }

            if (_animatingTiles.Count == 0)
            {
                ContinueCascadeIfNeeded();
            }
        }

        private bool AllAnimationsFinished() =>
            _animatingTiles.TrueForAll(a => a.Delay <= 0f && a.Progress >= 1f);

        private sealed class ColumnFallMove
        {
            public Point From { get; init; }
            public Point To { get; init; }
            public Tile? Tile { get; init; }
            public CellObstacle Overlay { get; init; }
            public int IceHp { get; init; }
            public bool IsSpawn { get; init; }
        }

        private sealed class ColumnPiece

        {

            public int Y { get; init; }

            public Tile? Tile { get; init; }

            public CellObstacle Overlay { get; init; }

            public int IceHp { get; init; }

        }



        private Dictionary<int, List<ColumnPiece>> CaptureColumns()

        {

            var columns = new Dictionary<int, List<ColumnPiece>>();

            for (var x = 0; x < Board.Width; x++)

            {

                var list = new List<ColumnPiece>();

                for (var y = Board.Height - 1; y >= 0; y--)

                {

                    if (!Board.IsPlayableCell(x, y))

                    {

                        continue;

                    }



                    var cell = Board.Get(x, y);

                    if (cell.HasBox)

                    {

                        continue;

                    }



                    if (cell.HasKey)

                    {

                        list.Add(new ColumnPiece { Y = y, Overlay = CellObstacle.Key });

                    }

                    else if (cell.HasCastle)

                    {

                        list.Add(new ColumnPiece { Y = y, Overlay = CellObstacle.Castle });

                    }

                    else if (cell.HasIce)

                    {

                        list.Add(new ColumnPiece { Y = y, Tile = cell.Tile, Overlay = CellObstacle.Ice, IceHp = cell.IceHp });

                    }

                    else if (cell.Tile != null)

                    {

                        list.Add(new ColumnPiece { Y = y, Tile = cell.Tile, Overlay = CellObstacle.None });

                    }

                }



                if (list.Count > 0)

                {

                    columns[x] = list;

                }

            }



            return columns;

        }



        private void AddMoveAnimation(Point from, Point to, Tile tile)

        {

            _animatingTiles.Add(new TileAnimation

            {

                Kind = Match3TileAnimationKind.Swap,

                FromGrid = from,

                ToGrid = to,

                Progress = 0f,

                Tile = tile,

                Overlay = CellObstacle.None,

            });

        }



        private void AddFallAnimation(Point from, Point to, Tile? tile, CellObstacle overlay, int iceHp = 1, float delay = 0f)
        {
            _animatingTiles.Add(new TileAnimation
            {
                Kind = Match3TileAnimationKind.Fall,
                FromGrid = from,
                ToGrid = to,
                Progress = 0f,
                Tile = tile,
                Overlay = overlay,
                IceHp = iceHp,
                Delay = delay,
            });

            _hiddenCells.Add(to);
        }

        private void AddSpawnAnimation(Point to, Tile? tile, CellObstacle overlay, int iceHp = 1, float delay = 0f)
        {
            var topY = Board.GetHighestPlayableY(to.X) ?? to.Y;
            var fromY = topY - 1;
            _animatingTiles.Add(new TileAnimation
            {
                Kind = Match3TileAnimationKind.Spawn,
                FromGrid = new Point(to.X, fromY),
                ToGrid = to,
                Progress = 0f,
                Tile = tile,
                Overlay = overlay,
                IceHp = iceHp,
                Delay = delay,
            });

            _hiddenCells.Add(to);
        }

        public bool TryGetAnimatingTile(Point cell, out TileAnimation? animation)

        {

            animation = _animatingTiles.Find(a => a.ToGrid == cell);

            return animation != null;

        }



    }

}


