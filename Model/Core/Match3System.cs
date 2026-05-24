using CatMergeRowPaw.Model.Common;
using CatMergeRowPaw.Model.Match3;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CatMergeRowPaw.Model.Core
{
    public class Match3System
    {
        private Random _random = new();
        private Match3LevelConfig? _activeConfig;

        public int Score { get; private set; }
        public int CurrentLevel { get; private set; } = 1;
        public int MovesUsed { get; private set; }
        public int MaxMoves { get; private set; }
        public Match3LevelState LevelState { get; private set; } = Match3LevelState.Playing;
        public IReadOnlyList<LevelObjective> Objectives => _objectives;
        public Match3LevelConfig? ActiveConfig => _activeConfig;

        private readonly List<LevelObjective> _objectives = new();

        public int MatchesMade => GetObjectiveProgress(ObjectiveType.Matches);
        public int MatchesRequired => GetObjectiveTarget(ObjectiveType.Matches);

        public void StartNewGame(Match3Board board)
        {
            Score = 0;
            StartLevel(board, 1);
        }

        public void StartLevel(Match3Board board, int level)
        {
            var config = Match3LevelDatabase.GetLevel(level);
            LoadLevel(board, config);
        }

        public void LoadLevel(Match3Board board, Match3LevelConfig config)
        {
            _activeConfig = config;
            CurrentLevel = config.Level;
            MaxMoves = config.MaxMoves;
            MovesUsed = 0;
            Score = 0;
            LevelState = Match3LevelState.Playing;
            _objectives.Clear();
            foreach (var goal in config.Goals)
            {
                _objectives.Add(new LevelObjective
                {
                    Type = goal.Type,
                    Label = goal.Label,
                    Target = goal.Target,
                    Current = 0,
                });
            }

            _random = new Random(config.Seed);
            InitializeBoard(board, config);
        }

        public void PrepareNextLevel(Match3Board board)
        {
            if (CurrentLevel >= Match3LevelDatabase.MaxLevel)
            {
                return;
            }

            StartLevel(board, CurrentLevel + 1);
        }

        public bool IsLevelWon() => LevelState == Match3LevelState.Won;
        public bool IsLevelLost() => LevelState == Match3LevelState.Lost;

        public void RestoreLevelState(Match3LevelState state) => LevelState = state;
        public bool IsLevelComplete() => IsLevelWon();
        public bool HasStartedPlaying => MovesUsed > 0;

        public bool CanSwap(Match3Board board, GridPoint source, GridPoint target) =>
            LevelState == Match3LevelState.Playing && CanSwapCells(board, source, target);

        public void PerformSwap(Match3Board board, GridPoint source, GridPoint target) => SwapTiles(board, source, target);

        public void CommitSwapMove()
        {
            if (LevelState == Match3LevelState.Playing)
            {
                MovesUsed++;
            }
        }

        public bool ResolveMatchStep(Match3Board board)
        {
            if (LevelState != Match3LevelState.Playing)
            {
                return false;
            }

            var groups = FindMatchGroups(board);
            if (groups.Count == 0)
            {
                return false;
            }

            var allMatched = new HashSet<GridPoint>();
            foreach (var group in groups)
            {
                foreach (var GridPoint in group.Cells)
                {
                    allMatched.Add(GridPoint);
                }

                var points = CalculateGroupScore(group, board);
                Score += points;
                IncrementObjective(ObjectiveType.Score, points);
            }

            IncrementObjective(ObjectiveType.Matches, 1);
            ProcessObstaclesAroundMatches(board, allMatched);

            foreach (var GridPoint in allMatched)
            {
                board.Get(GridPoint.X, GridPoint.Y).Tile = null;
            }

            return true;
        }

        public void ApplyGravityAndFill(Match3Board board)
        {
            ApplyGravity(board);
            while (ProcessFallingObstaclesAtBottom(board))
            {
                ApplyGravity(board);
            }

            FillEmptyTiles(board);
            EnsurePlayableBoard(board);
        }

        private bool ProcessFallingObstaclesAtBottom(Match3Board board) =>
            ProcessIceAtBottom(board) || ProcessKeyDeliveryAtBottom(board);

        public void EnsurePlayableBoard(Match3Board board)
        {
            var attempts = 0;
            while (attempts < 120)
            {
                if (!HasAnyMatch(board) && HasPossibleMove(board))
                {
                    return;
                }

                attempts++;
                if (HasAnyMatch(board))
                {
                    foreach (var GridPoint in FindMatches(board))
                    {
                        board.Get(GridPoint.X, GridPoint.Y).Tile = null;
                    }

                    ApplyGravity(board);
                    while (ProcessFallingObstaclesAtBottom(board))
                    {
                        ApplyGravity(board);
                    }

                    FillEmptyTilesWithoutEnsure(board);
                }
                else
                {
                    ReshuffleSwappableTilesInPlace(board);
                }
            }

            if (!HasPossibleMove(board))
            {
                PlantGuaranteedSwap(board);
            }
        }

        public void EvaluateLevelEnd(Match3Board board)
        {
            EnsurePlayableBoard(board);
            CheckLevelEnd();
        }

        private static int CalculateGroupScore(MatchGroup group, Match3Board board)
        {
            var baseScore = 100 * group.RunLength;
            return group.TouchesBox(board) ? baseScore + 300 : baseScore;
        }

        public Tile CreateRandomTile(Match3Board board)
        {
            var pool = _activeConfig?.ActivePawTypes;
            if (pool is null or { Length: 0 })
            {
                pool = DefaultPawPool;
            }

            var type = pool[_random.Next(pool.Length)];
            return new Tile(type, false);
        }

        private static readonly TileType[] DefaultPawPool =
        {
            TileType.Red,
            TileType.Green,
            TileType.Blue,
            TileType.Yellow,
            TileType.Purple,
        };

        public bool HasAnyMatch(Match3Board board) => FindMatches(board).Count > 0;

        public bool HasPossibleMove(Match3Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var right = new GridPoint(x + 1, y);
                    var down = new GridPoint(x, y + 1);
                    if (board.IsPlayableCell(right.X, right.Y) && CanSwapCells(board, new GridPoint(x, y), right))
                    {
                        SwapTiles(board, new GridPoint(x, y), right);
                        var ok = HasAnyMatch(board);
                        SwapTiles(board, new GridPoint(x, y), right);
                        if (ok)
                        {
                            return true;
                        }
                    }

                    if (board.IsPlayableCell(down.X, down.Y) && CanSwapCells(board, new GridPoint(x, y), down))
                    {
                        SwapTiles(board, new GridPoint(x, y), down);
                        var ok = HasAnyMatch(board);
                        SwapTiles(board, new GridPoint(x, y), down);
                        if (ok)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private void InitializeBoard(Match3Board board, Match3LevelConfig config)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var cell = board.Get(x, y);
                    cell.Tile = null;
                    cell.HiddenUnderBox = null;
                    cell.Obstacle = CellObstacle.None;
                    cell.IceHp = 0;
                }
            }

            for (var x = 0; x < board.Width; x++)
            {
                var topY = board.GetHighestPlayableY(x);
                if (!topY.HasValue)
                {
                    continue;
                }

                for (var y = topY.Value; y < board.Height; y++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    board.Get(x, y).Tile = CreateSpawnTile(board, x, y);
                }
            }

            foreach (var placement in config.Obstacles)
            {
                if (!board.IsPlayableCell(placement.X, placement.Y))
                {
                    continue;
                }

                var cell = board.Get(placement.X, placement.Y);
                switch (placement.Type)
                {
                    case CellObstacle.Box:
                        cell.HiddenUnderBox = CreateRandomTile(board);
                        cell.Tile = null;
                        cell.Obstacle = CellObstacle.Box;
                        break;
                    case CellObstacle.Ice:
                        cell.Tile = null;
                        cell.Obstacle = CellObstacle.Ice;
                        cell.IceHp = Math.Max(1, placement.IceHp);
                        break;
                    case CellObstacle.Castle:
                        cell.Tile = null;
                        cell.Obstacle = CellObstacle.Castle;
                        break;
                    case CellObstacle.Key:
                        cell.Tile = null;
                        cell.Obstacle = CellObstacle.Key;
                        break;
                }
            }

            EnsurePlayableBoard(board);
        }

        private void RefillPlayableTiles(Match3Board board)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    if (cell.HasBox || cell.HasFallingObstacle)
                    {
                        continue;
                    }

                    cell.Tile = CreateSpawnTile(board, x, y);
                }
            }
        }

        private bool CanSwapCells(Match3Board board, GridPoint a, GridPoint b)
        {
            if (!board.IsPlayableCell(a.X, a.Y) || !board.IsPlayableCell(b.X, b.Y))
            {
                return false;
            }

            if (Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) != 1)
            {
                return false;
            }

            var cellA = board.Get(a.X, a.Y);
            var cellB = board.Get(b.X, b.Y);
            if (cellA.BlocksSwap || cellB.BlocksSwap)
            {
                return false;
            }

            return cellA.Tile != null && cellB.Tile != null;
        }

        private void SwapTiles(Match3Board board, GridPoint a, GridPoint b)
        {
            var cellA = board.Get(a.X, a.Y);
            var cellB = board.Get(b.X, b.Y);
            (cellA.Tile, cellB.Tile) = (cellB.Tile, cellA.Tile);
        }

        private sealed class MatchGroup
        {
            public List<GridPoint> Cells { get; } = new();
            public int RunLength { get; init; }

            public bool TouchesBox(Match3Board board)
            {
                foreach (var GridPoint in Cells)
                {
                    foreach (var offset in AdjacentOffsets)
                    {
                        var neighbor = new GridPoint(GridPoint.X + offset.X, GridPoint.Y + offset.Y);
                        if (board.IsPlayableCell(neighbor.X, neighbor.Y) && board.Get(neighbor.X, neighbor.Y).HasBox)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        private List<MatchGroup> FindMatchGroups(Match3Board board)
        {
            var groups = new List<MatchGroup>();
            CollectLineGroups(board, horizontal: true, groups);
            CollectLineGroups(board, horizontal: false, groups);
            return groups;
        }

        private static void CollectLineGroups(Match3Board board, bool horizontal, List<MatchGroup> groups)
        {
            var primary = horizontal ? board.Height : board.Width;
            var secondary = horizontal ? board.Width : board.Height;

            for (var p = 0; p < primary; p++)
            {
                var runStart = -1;
                TileType? runType = null;
                for (var s = 0; s <= secondary; s++)
                {
                    TileType? currentType = null;
                    if (s < secondary)
                    {
                        var x = horizontal ? s : p;
                        var y = horizontal ? p : s;
                        if (board.IsPlayableCell(x, y))
                        {
                            var cell = board.Get(x, y);
                            if (!cell.HasBox)
                            {
                                currentType = cell.Tile?.Type;
                            }
                        }
                    }

                    if (currentType.HasValue && currentType == runType)
                    {
                        continue;
                    }

                    if (runType.HasValue && runStart >= 0 && s - runStart >= 3)
                    {
                        var group = new MatchGroup { RunLength = s - runStart };
                        for (var i = runStart; i < s; i++)
                        {
                            var x = horizontal ? i : p;
                            var y = horizontal ? p : i;
                            group.Cells.Add(new GridPoint(x, y));
                        }

                        groups.Add(group);
                    }

                    runStart = s;
                    runType = currentType;
                }
            }
        }

        private HashSet<GridPoint> FindMatches(Match3Board board)
        {
            var matched = new HashSet<GridPoint>();
            foreach (var group in FindMatchGroups(board))
            {
                foreach (var cell in group.Cells)
                {
                    matched.Add(cell);
                }
            }

            return matched;
        }

        private void ProcessObstaclesAroundMatches(Match3Board board, HashSet<GridPoint> matches)
        {
            foreach (var GridPoint in matches)
            {
                foreach (var offset in AdjacentOffsets)
                {
                    var neighbor = new GridPoint(GridPoint.X + offset.X, GridPoint.Y + offset.Y);
                    if (!board.IsPlayableCell(neighbor.X, neighbor.Y))
                    {
                        continue;
                    }

                    TryOpenBox(board, neighbor);
                }
            }
        }

        private void TryOpenBox(Match3Board board, GridPoint GridPoint)
        {
            var cell = board.Get(GridPoint.X, GridPoint.Y);
            if (!cell.HasBox)
            {
                return;
            }

            cell.Tile = cell.HiddenUnderBox ?? CreateRandomTile(board);
            cell.HiddenUnderBox = null;
            cell.Obstacle = CellObstacle.None;
            IncrementObjective(ObjectiveType.OpenBoxes, 1);
        }

        private const int KeyCastleColumnOffset = 4;

        private static bool IsKeyAtDeliveryPosition(Match3Board board, int x, int y)
        {
            if (!board.Get(x, y).HasKey)
            {
                return false;
            }

            for (var ny = y + 1; ny < board.Height; ny++)
            {
                if (!board.IsPlayableCell(x, ny))
                {
                    continue;
                }

                var below = board.Get(x, ny);
                if (below.HasCastle)
                {
                    return true;
                }

                if (below.HasBox || below.HasIce || below.HasKey || below.Tile != null)
                {
                    return false;
                }
            }

            if (board.IsBottomPlayableRow(x, y))
            {
                foreach (var dx in new[] { -KeyCastleColumnOffset, KeyCastleColumnOffset })
                {
                    var castleX = x + dx;
                    if (!board.IsPlayableCell(castleX, y))
                    {
                        continue;
                    }

                    if (board.Get(castleX, y).HasCastle)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool ProcessKeyDeliveryAtBottom(Match3Board board)
        {
            var delivered = false;
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    if (!cell.HasKey || !IsKeyAtDeliveryPosition(board, x, y))
                    {
                        continue;
                    }

                    ClearFallingObstacle(cell);
                    RemoveCastleForDeliveredKey(board, x, y);
                    IncrementObjective(ObjectiveType.DeliverKeys, 1);
                    delivered = true;
                }
            }

            return delivered;
        }

        /// <summary>Убирает замок, связанный с доставленным ключом.</summary>
        private static void RemoveCastleForDeliveredKey(Match3Board board, int keyX, int keyY)
        {
            for (var ny = keyY + 1; ny < board.Height; ny++)
            {
                if (!board.IsPlayableCell(keyX, ny))
                {
                    continue;
                }

                var below = board.Get(keyX, ny);
                if (below.HasCastle)
                {
                    ClearFallingObstacle(below);
                    return;
                }

                if (below.HasBox || below.HasIce || below.HasKey || below.Tile != null)
                {
                    return;
                }
            }

            if (!board.IsBottomPlayableRow(keyX, keyY))
            {
                return;
            }

            foreach (var dx in new[] { -KeyCastleColumnOffset, KeyCastleColumnOffset })
            {
                var castleX = keyX + dx;
                if (!board.IsPlayableCell(castleX, keyY))
                {
                    continue;
                }

                var castleCell = board.Get(castleX, keyY);
                if (castleCell.HasCastle)
                {
                    ClearFallingObstacle(castleCell);
                    return;
                }
            }
        }

        private static void ClearFallingObstacle(Match3Cell cell)
        {
            cell.Obstacle = CellObstacle.None;
            cell.IceHp = 0;
            cell.Tile = null;
        }

        private bool ProcessIceAtBottom(Match3Board board)
        {
            var anyBroken = false;
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    if (!cell.HasIce)
                    {
                        continue;
                    }

                    if (!board.IsBottomPlayableRow(x, y))
                    {
                        continue;
                    }

                    ClearFallingObstacle(cell);
                    IncrementObjective(ObjectiveType.BreakIce, 1);
                    anyBroken = true;
                }
            }

            return anyBroken;
        }

        private void ApplyGravity(Match3Board board)
        {
            for (var x = 0; x < board.Width; x++)
            {
                var playableYs = new List<int>();
                for (var y = 0; y < board.Height; y++)
                {
                    if (board.IsPlayableCell(x, y))
                    {
                        playableYs.Add(y);
                    }
                }

                var fixedCells = new Dictionary<int, Match3Cell>();
                var movable = new List<GravityItem>();

                foreach (var y in playableYs)
                {
                    var cell = board.Get(x, y);
                    if (cell.HasBox || cell.HasCastle)
                    {
                        fixedCells[y] = CloneCell(cell);
                        ClearCell(cell);
                        continue;
                    }

                    if (cell.HasFallingObstacle)
                    {
                        movable.Add(new GravityItem
                        {
                            Obstacle = cell.Obstacle,
                            IceHp = cell.IceHp,
                            Tile = cell.Tile,
                        });
                    }
                    else if (cell.Tile != null)
                    {
                        movable.Add(new GravityItem { Obstacle = CellObstacle.None, Tile = cell.Tile });
                    }

                    ClearCell(cell);
                }

                var movableIndex = movable.Count - 1;
                for (var i = playableYs.Count - 1; i >= 0; i--)
                {
                    var y = playableYs[i];
                    var cell = board.Get(x, y);
                    if (fixedCells.TryGetValue(y, out var fixedCell))
                    {
                        RestoreCell(cell, fixedCell);
                        continue;
                    }

                    if (movableIndex < 0)
                    {
                        continue;
                    }

                    var item = movable[movableIndex--];
                    if (item.Obstacle != CellObstacle.None)
                    {
                        cell.Obstacle = item.Obstacle;
                        cell.IceHp = item.Obstacle == CellObstacle.Ice ? Math.Max(1, item.IceHp) : 0;
                        cell.Tile = item.Tile;
                    }
                    else
                    {
                        cell.Tile = item.Tile;
                    }
                }

                EnforceKeyAboveCastleInColumn(board, x);
            }
        }

        /// <summary>В колонке ключ всегда выше замка (падает вниз на замок).</summary>
        private static void EnforceKeyAboveCastleInColumn(Match3Board board, int x)
        {
            int? castleY = null;
            int? keyY = null;
            for (var y = 0; y < board.Height; y++)
            {
                if (!board.IsPlayableCell(x, y))
                {
                    continue;
                }

                var cell = board.Get(x, y);
                if (cell.HasCastle)
                {
                    castleY = y;
                }
                else if (cell.HasKey)
                {
                    keyY = y;
                }
            }

            if (!castleY.HasValue || !keyY.HasValue || keyY.Value < castleY.Value)
            {
                return;
            }

            var castleCell = CloneCell(board.Get(x, castleY.Value));
            var keyCell = CloneCell(board.Get(x, keyY.Value));
            ClearCell(board.Get(x, castleY.Value));
            ClearCell(board.Get(x, keyY.Value));
            RestoreCell(board.Get(x, keyY.Value), castleCell);
            RestoreCell(board.Get(x, castleY.Value), keyCell);
        }

        private struct GravityItem
        {
            public CellObstacle Obstacle;
            public int IceHp;
            public Tile? Tile;
        }

        private static Match3Cell CloneCell(Match3Cell source) =>
            new()
            {
                Tile = source.Tile,
                Obstacle = source.Obstacle,
                IceHp = source.IceHp,
                HiddenUnderBox = source.HiddenUnderBox,
            };

        private static void ClearCell(Match3Cell cell)
        {
            cell.Tile = null;
            cell.HiddenUnderBox = null;
            cell.Obstacle = CellObstacle.None;
            cell.IceHp = 0;
        }

        private static void RestoreCell(Match3Cell target, Match3Cell source)
        {
            target.Tile = source.Tile;
            target.Obstacle = source.Obstacle;
            target.IceHp = source.IceHp;
            target.HiddenUnderBox = source.HiddenUnderBox;
        }

        private void FillEmptyTiles(Match3Board board)
        {
            FillEmptyTilesWithoutEnsure(board);
        }

        private void FillEmptyTilesWithoutEnsure(Match3Board board)
        {
            for (var x = 0; x < board.Width; x++)
            {
                var topY = board.GetHighestPlayableY(x);
                if (!topY.HasValue)
                {
                    continue;
                }

                for (var y = topY.Value; y < board.Height; y++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    if (cell.HasBox || cell.HasFallingObstacle)
                    {
                        continue;
                    }

                    if (cell.Tile == null)
                    {
                        cell.Tile = CreateSpawnTile(board, x, y);
                    }
                }
            }
        }

        /// <summary>
        /// Перемешивает уже стоящие лапки (без полной перегенерации поля).
        /// </summary>
        private void ReshuffleSwappableTilesInPlace(Match3Board board)
        {
            var positions = new List<GridPoint>();
            var types = new List<TileType>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cell = board.Get(x, y);
                    if (cell.HasBox || cell.HasFallingObstacle || cell.Tile == null)
                    {
                        continue;
                    }

                    positions.Add(new GridPoint(x, y));
                    types.Add(cell.Tile!.Type);
                }
            }

            if (positions.Count < 2)
            {
                PlantGuaranteedSwap(board);
                return;
            }

            for (var attempt = 0; attempt < 80; attempt++)
            {
                ShuffleList(types);
                for (var i = 0; i < positions.Count; i++)
                {
                    var p = positions[i];
                    board.Get(p.X, p.Y).Tile = new Tile(types[i], false);
                }

                if (!HasAnyMatch(board) && HasPossibleMove(board))
                {
                    return;
                }
            }

            PlantGuaranteedSwap(board);
        }

        private void ShuffleList<T>(List<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = _random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private TileType[] GetActivePawPool()
        {
            var pool = _activeConfig?.ActivePawTypes;
            if (pool is null or { Length: 0 })
            {
                return DefaultPawPool;
            }

            return pool;
        }

        private Tile CreateSpawnTile(Match3Board board, int x, int y)
        {
            var pool = GetActivePawPool();
            var forbidden = BuildForbiddenInstantMatchTypes(board, x, y);
            var candidates = pool.Where(t => !forbidden.Contains(t)).ToList();
            if (candidates.Count == 0)
            {
                candidates = pool.ToList();
            }

            var neighborColors = new HashSet<TileType>();
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                var neighborType = GetTileTypeAt(board, x + dx, y + dy);
                if (neighborType.HasValue)
                {
                    neighborColors.Add(neighborType.Value);
                }
            }

            var varied = candidates.Where(t => !neighborColors.Contains(t)).ToList();
            if (varied.Count > 0)
            {
                return new Tile(varied[_random.Next(varied.Count)], false);
            }

            return new Tile(candidates[_random.Next(candidates.Count)], false);
        }

        private HashSet<TileType> BuildForbiddenInstantMatchTypes(Match3Board board, int x, int y)
        {
            var forbidden = new HashSet<TileType>();
            AddForbiddenFromRun(board, x, y, -1, 0, forbidden);
            AddForbiddenFromRun(board, x, y, 1, 0, forbidden);
            AddForbiddenFromRun(board, x, y, 0, -1, forbidden);
            AddForbiddenFromRun(board, x, y, 0, 1, forbidden);
            return forbidden;
        }

        private void PlantGuaranteedSwap(Match3Board board)
        {
            var pool = GetActivePawPool();
            for (var attempt = 0; attempt < 40; attempt++)
            {
                var matchType = pool[_random.Next(pool.Length)];
                var otherType = pool.First(t => t != matchType);

                for (var y = 0; y < board.Height; y++)
                {
                    for (var x = 0; x < board.Width - 3; x++)
                    {
                        if (TryPlantHorizontalSwap(board, x, y, matchType, otherType) && HasPossibleMove(board))
                        {
                            return;
                        }
                    }
                }

                for (var x = 0; x < board.Width; x++)
                {
                    for (var y = 0; y < board.Height - 3; y++)
                    {
                        if (TryPlantVerticalSwap(board, x, y, matchType, otherType) && HasPossibleMove(board))
                        {
                            return;
                        }
                    }
                }
            }
        }

        private static bool TryPlantHorizontalSwap(Match3Board board, int x, int y, TileType matchType, TileType otherType)
        {
            if (!CanPlantSwapPattern(board, x, y) ||
                !CanPlantSwapPattern(board, x + 1, y) ||
                !CanPlantSwapPattern(board, x + 2, y) ||
                !CanPlantSwapPattern(board, x + 3, y))
            {
                return false;
            }

            board.Get(x, y).Tile = new Tile(matchType, false);
            board.Get(x + 1, y).Tile = new Tile(matchType, false);
            board.Get(x + 2, y).Tile = new Tile(otherType, false);
            board.Get(x + 3, y).Tile = new Tile(matchType, false);
            return true;
        }

        private static bool TryPlantVerticalSwap(Match3Board board, int x, int y, TileType matchType, TileType otherType)
        {
            if (!CanPlantSwapPattern(board, x, y) ||
                !CanPlantSwapPattern(board, x, y + 1) ||
                !CanPlantSwapPattern(board, x, y + 2) ||
                !CanPlantSwapPattern(board, x, y + 3))
            {
                return false;
            }

            board.Get(x, y).Tile = new Tile(matchType, false);
            board.Get(x, y + 1).Tile = new Tile(matchType, false);
            board.Get(x, y + 2).Tile = new Tile(otherType, false);
            board.Get(x, y + 3).Tile = new Tile(matchType, false);
            return true;
        }

        private static bool CanPlantSwapPattern(Match3Board board, int x, int y)
        {
            if (!board.IsPlayableCell(x, y))
            {
                return false;
            }

            return !board.Get(x, y).BlocksSwap;
        }

        private static void AddForbiddenFromRun(Match3Board board, int x, int y, int dx, int dy, HashSet<TileType> forbidden)
        {
            var first = GetTileTypeAt(board, x + dx, y + dy);
            var second = GetTileTypeAt(board, x + dx * 2, y + dy * 2);
            if (first.HasValue && first == second)
            {
                forbidden.Add(first.Value);
            }
        }

        private static TileType? GetTileTypeAt(Match3Board board, int x, int y)
        {
            if (!board.IsPlayableCell(x, y))
            {
                return null;
            }

            var cell = board.Get(x, y);
            if (cell.HasBox || cell.HasFallingObstacle)
            {
                return null;
            }

            return cell.Tile?.Type;
        }

        private void CheckLevelEnd()
        {
            if (LevelState != Match3LevelState.Playing)
            {
                return;
            }

            if (HasStartedPlaying && AreWinObjectivesComplete())
            {
                LevelState = Match3LevelState.Won;
                return;
            }

            if (MovesUsed >= MaxMoves)
            {
                LevelState = Match3LevelState.Lost;
            }
        }

        private void IncrementObjective(ObjectiveType type, int amount)
        {
            var objective = _objectives.FirstOrDefault(o => o.Type == type);
            if (objective == null)
            {
                return;
            }

            objective.Current = Math.Min(objective.Target, objective.Current + amount);
            if (HasStartedPlaying && AreWinObjectivesComplete())
            {
                LevelState = Match3LevelState.Won;
            }
        }

        private bool AreWinObjectivesComplete()
        {
            var required = _objectives
                .Where(o => o.Type is not ObjectiveType.Matches and not ObjectiveType.Score)
                .ToList();

            if (required.Count > 0)
            {
                return required.All(o => o.IsComplete);
            }

            required = _objectives.Where(o => o.Type != ObjectiveType.Matches).ToList();
            return required.Count > 0 && required.All(o => o.IsComplete);
        }

        private int GetObjectiveProgress(ObjectiveType type)
        {
            return _objectives.FirstOrDefault(o => o.Type == type)?.Current ?? 0;
        }

        private int GetObjectiveTarget(ObjectiveType type)
        {
            return _objectives.FirstOrDefault(o => o.Type == type)?.Target ?? 0;
        }

        private static readonly GridPoint[] AdjacentOffsets =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1)
        };
    }
}
