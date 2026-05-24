using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.Controller
{
    public sealed class MergeCatSpawnAnimator
    {
        public const int SpawnCatLevel = 1;

        private const float FallSecondsPerCell = 0.11f;
        private const float FallDurationMinSeconds = 0.22f;
        private const float SpawnDelayStaggerSeconds = 0.07f;
        private const float StartSpreadCells = 0.38f;

        private readonly List<MergeCatSpawnAnimation> _animations = new();
        private readonly HashSet<Point> _pendingCells = new();
        private readonly List<Cat> _inventoryQueue = new();

        public bool IsAnimating => _animations.Any(a => !a.IsFinished);

        public IReadOnlyList<MergeCatSpawnAnimation> Animations => _animations;

        public int PendingInventoryCount => _inventoryQueue.Count;

        public bool IsCellPending(Point cell) => _pendingCells.Contains(cell);

        public void Clear()
        {
            _animations.Clear();
            _pendingCells.Clear();
            _inventoryQueue.Clear();
        }

        public IReadOnlyList<Cat> DrainInventoryQueue()
        {
            if (_inventoryQueue.Count == 0)
            {
                return Array.Empty<Cat>();
            }

            var cats = _inventoryQueue.ToList();
            _inventoryQueue.Clear();
            return cats;
        }

        private void QueueForInventory(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _inventoryQueue.Add(new Cat(SpawnCatLevel));
            }
        }

        public static bool TryGetSpawnCount(int mergedFromLevel, out int spawnCount)
        {
            spawnCount = mergedFromLevel switch
            {
                3 => 2,
                4 => 2,
                5 => 2,
                6 => 2,
                7 => 3,
                _ => 0,
            };

            return spawnCount > 0;
        }

        public bool TryStartAfterMerge(Board board, Point mergeCell, int mergedFromLevel, int maxSpawnCount)
        {
            if (maxSpawnCount <= 0 || !TryGetSpawnCount(mergedFromLevel, out var spawnCount))
            {
                return false;
            }

            spawnCount = Math.Min(spawnCount, maxSpawnCount);
            if (spawnCount <= 0)
            {
                return false;
            }

            var targets = FindOpenSpawnCells(board, mergeCell, spawnCount);
            var animatedCount = Math.Min(targets.Count, spawnCount);

            for (var i = 0; i < animatedCount; i++)
            {
                var target = targets[i];
                _pendingCells.Add(target);
                _animations.Add(new MergeCatSpawnAnimation
                {
                    OriginCell = mergeCell,
                    TargetCell = target,
                    Cat = new Cat(SpawnCatLevel),
                    StartOffsetXCells = GetStartOffsetX(i, spawnCount),
                    StartOffsetYCells = -0.35f,
                    Delay = _animations.Count(a => !a.IsFinished) * SpawnDelayStaggerSeconds + i * SpawnDelayStaggerSeconds,
                });
            }

            var inventoryCount = spawnCount - animatedCount;
            if (inventoryCount > 0)
            {
                QueueForInventory(inventoryCount);
            }

            return animatedCount > 0 || inventoryCount > 0;
        }

        private static float GetStartOffsetX(int index, int spawnCount) =>
            spawnCount switch
            {
                2 => index == 0 ? -StartSpreadCells : StartSpreadCells,
                3 => index switch
                {
                    0 => -StartSpreadCells,
                    1 => 0f,
                    _ => StartSpreadCells,
                },
                _ => 0f,
            };

        public void Update(float elapsedSeconds, Board board)
        {
            if (_animations.Count == 0)
            {
                return;
            }

            var seconds = elapsedSeconds;
            foreach (var anim in _animations)
            {
                if (anim.IsFinished)
                {
                    continue;
                }

                if (anim.Delay > 0f)
                {
                    anim.Delay = Math.Max(0f, anim.Delay - seconds);
                    continue;
                }

                var duration = GetDurationSeconds(anim);
                anim.Progress = Math.Min(1f, anim.Progress + seconds / duration);
                if (anim.Progress >= 1f)
                {
                    PlaceCatOnBoard(board, anim);
                    _pendingCells.Remove(anim.TargetCell);
                }
            }

            _animations.RemoveAll(a => a.IsFinished);
        }

        private static float GetDurationSeconds(MergeCatSpawnAnimation anim)
        {
            var verticalCells = Math.Max(1, Math.Abs(anim.TargetCell.Y - anim.OriginCell.Y) + 1);
            var horizontalCells = Math.Abs(anim.TargetCell.X - anim.OriginCell.X);
            var distance = Math.Max(verticalCells, horizontalCells);
            return Math.Max(FallDurationMinSeconds, distance * FallSecondsPerCell);
        }

        private void PlaceCatOnBoard(Board board, MergeCatSpawnAnimation anim)
        {
            var x = anim.TargetCell.X;
            var y = anim.TargetCell.Y;
            if (!TryPlaceOnOpenCell(board, x, y, anim.Cat))
            {
                var fallback = FindFallbackOpenCell(board, anim.OriginCell);
                if (!fallback.HasValue || !TryPlaceOnOpenCell(board, fallback.Value.X, fallback.Value.Y, anim.Cat))
                {
                    _inventoryQueue.Add(anim.Cat);
                }
            }

            anim.IsFinished = true;
        }

        private static bool TryPlaceOnOpenCell(Board board, int x, int y, Cat cat)
        {
            if (!board.IsPlayableCell(x, y) || board.Cats[x, y] != null)
            {
                return false;
            }

            if (!board.IsOpenCell[x, y])
            {
                return false;
            }

            board.Cats[x, y] = cat;
            return true;
        }

        private List<Point> FindOpenSpawnCells(Board board, Point near, int count)
        {
            var candidates = new List<Point>();
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var cell = new Point(x, y);
                    if (!CanPlaceSpawn(board, cell))
                    {
                        continue;
                    }

                    candidates.Add(cell);
                }
            }

            candidates.Sort((a, b) =>
            {
                var distA = Math.Abs(a.X - near.X) + Math.Abs(a.Y - near.Y);
                var distB = Math.Abs(b.X - near.X) + Math.Abs(b.Y - near.Y);
                var cmp = distA.CompareTo(distB);
                if (cmp != 0)
                {
                    return cmp;
                }

                return a.Y != b.Y ? b.Y.CompareTo(a.Y) : a.X.CompareTo(b.X);
            });

            if (candidates.Count <= count)
            {
                return candidates;
            }

            return candidates.GetRange(0, count);
        }

        private static Point? FindFallbackOpenCell(Board board, Point near)
        {
            Point? best = null;
            var bestDist = int.MaxValue;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.Cats[x, y] != null || !board.IsPlayableCell(x, y) || !board.IsOpenCell[x, y])
                    {
                        continue;
                    }

                    var dist = Math.Abs(x - near.X) + Math.Abs(y - near.Y);
                    if (dist >= bestDist)
                    {
                        continue;
                    }

                    bestDist = dist;
                    best = new Point(x, y);
                }
            }

            return best;
        }

        private bool CanPlaceSpawn(Board board, Point cell) =>
            board.IsPlayableCell(cell.X, cell.Y) &&
            board.IsOpenCell[cell.X, cell.Y] &&
            board.Cats[cell.X, cell.Y] == null &&
            !_pendingCells.Contains(cell);

        private static float SmoothStep(float t) => t * t * (3f - 2f * t);
    }
}
