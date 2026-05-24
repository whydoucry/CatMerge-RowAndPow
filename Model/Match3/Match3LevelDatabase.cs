namespace CatMergeRowPaw.Model.Match3

{

    public static class Match3LevelDatabase

    {

        public const int MaxLevel = Campaign.CampaignConstants.Match3LevelsForSand;



        public static Match3LevelConfig GetLevel(int level)

        {

            level = Math.Clamp(level, 1, MaxLevel);

            var rng = new Random(10000 + level * 97);

            var shape = PickShape(level);

            var mask = Match3Masks.CreateForShape(shape);

            var goals = new List<LevelObjective>();

            var obstacles = new List<ObstaclePlacement>();



            if (level <= 3)

            {

                goals.Add(new LevelObjective

                {

                    Type = ObjectiveType.Score,

                    Label = "Очки",

                    Target = 1200 + level * 400,

                });

            }



            ApplyObstaclesForLevel(goals, obstacles, mask, rng, level);

            EnsureScoreGoal(goals, level);



            return new Match3LevelConfig

            {

                Level = level,

                Name = $"Уровень {level}",

                Shape = shape,

                Mask = mask,

                ActivePawTypes = PickActivePawTypes(level),

                Seed = 10000 + level * 97,

                MaxMoves = ComputeMaxMoves(goals, level),

                Goals = goals,

                Obstacles = obstacles,

            };

        }



        private static TileType[] PickActivePawTypes(int level)

        {

            const int total = TileTypes.Match3PawCount;

            // Уровни с льдом (10–12 и одиночный лёд 15, 21…) — проще набор лапок.
            if (level is >= 10 and <= 12 || IsSoloIceLevel(level) || IsBoxesAndIceLevel(level) || IsBoxOnlyVariantLevel(level))
            {
                return RangeTypes(0, 5);
            }

            // Ключ + замок (7–9 и цикл с доставкой ключа) — меньше цветов, проще прочистить колонку.
            if (level is >= 7 and <= 9 || IsKeyDeliveryLevel(level))
            {
                return RangeTypes(0, 5);
            }

            var block = (level - 1) / 5;



            if (block == 0)

            {

                return RangeTypes(0, 5);

            }



            if (block == 1)

            {

                return RangeTypes(0, 5);

            }



            if (block == 2)

            {

                return RangeTypes(3, 6);

            }



            if (block == 3)

            {

                return RangeTypes(0, 8);

            }



            return RangeTypes(0, total);

        }



        private static TileType[] RangeTypes(int startIndex, int count)

        {

            var types = new TileType[count];

            for (var i = 0; i < count; i++)

            {

                types[i] = TileTypes.FromIndex(startIndex + i);

            }



            return types;

        }



        private static BoardShape PickShape(int level)
        {
            if (RequiresSquareBoard(level))
            {
                return BoardShape.Square;
            }

            var shapes = new[]
            {
                BoardShape.Square,
                BoardShape.Circle,
                BoardShape.Heart,
                BoardShape.Diamond,
                BoardShape.Triangle,
                BoardShape.Parallelogram,
            };

            var block = (level - 1) / 2;
            return shapes[block % shapes.Length];
        }

        private static bool RequiresSquareBoard(int level)
        {
            if (level is >= 7 and <= 12)
            {
                return true;
            }

            if (level >= 13)
            {
                var variant = (level - 13) % 6;
                return variant is not 1;
            }

            return false;
        }



        private static void EnsureScoreGoal(List<LevelObjective> goals, int level)

        {

            if (level > 3 || goals.Any(g => g.Type == ObjectiveType.Score))

            {

                return;

            }



            goals.Insert(0, new LevelObjective

            {

                Type = ObjectiveType.Score,

                Label = "Очки",

                Target = 1400 + level * 500,

            });

        }



        private static int ComputeMaxMoves(List<LevelObjective> goals, int level)
        {
            var obstacleGoals = goals.Where(g =>
                g.Type is ObjectiveType.OpenBoxes or ObjectiveType.BreakIce or ObjectiveType.DeliverKeys).ToList();

            if (obstacleGoals.Count == 0)
            {
                var scoreGoal = goals.FirstOrDefault(g => g.Type == ObjectiveType.Score);
                if (scoreGoal != null)
                {
                    return Math.Clamp((int)Math.Ceiling(scoreGoal.Target / 260f) + 8, 16, 38);
                }

                return 22;
            }

            var estimate = 0;
            foreach (var goal in obstacleGoals)
            {
                estimate += goal.Type switch
                {
                    ObjectiveType.OpenBoxes => goal.Target * 4 + 6,
                    ObjectiveType.BreakIce => goal.Target * 8 + 10,
                    ObjectiveType.DeliverKeys => goal.Target * 24 + 20,
                    _ => 2,
                };

            }

            if (obstacleGoals.Count >= 2)
            {
                estimate += IsBoxesAndIceLevel(level) ? 14 : 6;
            }

            var onlyIce = obstacleGoals.Count == 1
                && obstacleGoals[0].Type == ObjectiveType.BreakIce;

            if (onlyIce)
            {
                estimate += 10;
            }

            const int maxMoves = 50;
            var minMoves = Math.Min(maxMoves - 10, 20 + level / 4);

            // Ледяные уровни: щедрый лимит ходов.
            if (onlyIce)
            {
                var iceTarget = obstacleGoals[0].Target;
                var bonus = iceTarget <= 1 ? 22 : 14;
                return Math.Clamp(estimate + bonus, 40, maxMoves);
            }

            var onlyKeys = obstacleGoals.Count == 1
                && obstacleGoals[0].Type == ObjectiveType.DeliverKeys;

            if (onlyKeys)
            {
                return Math.Clamp(estimate + 8, 42, maxMoves);
            }

            if (IsBoxesAndIceLevel(level))
            {
                return Math.Clamp(estimate, 44, maxMoves);
            }

            return Math.Clamp(estimate, minMoves, maxMoves);
        }

        private static bool IsSoloIceLevel(int level) =>
            level >= 13 && (level - 13) % 6 == 2;

        private static bool IsBoxesAndIceLevel(int level) =>
            level >= 13 && (level - 13) % 6 == 0;

        private static bool IsBoxOnlyVariantLevel(int level) =>
            level >= 13 && (level - 13) % 6 == 1;

        private static bool IsKeyDeliveryLevel(int level)
        {
            if (level < 13)
            {
                return false;
            }

            return (level - 13) % 6 is 3 or 4 or 5;
        }

        private static int GetSoloIceCount(int level) =>
            level < 21 ? 1 : Math.Clamp(2 + (level - 21) / 12, 2, 3);

        private static void ApplyObstaclesForLevel(

            List<LevelObjective> goals,

            List<ObstaclePlacement> obstacles,

            bool[,] mask,

            Random rng,

            int level)

        {

            if (level <= 3)

            {

                return;

            }



            const int iceHp = 1;



            if (level <= 6)

            {

                var boxCount = Math.Clamp(2 + (level - 4) / 2, 2, 3);
                AddBoxGoal(goals, obstacles, mask, rng, boxCount);
                return;
            }

            if (level <= 9)
            {
                var pairCount = level >= 8 ? 2 : 1;
                AddCastleKeyGoal(goals, obstacles, mask, rng, pairCount);
                return;
            }

            if (level <= 12)
            {
                AddIceGoal(goals, obstacles, mask, rng, 1, iceHp);
                return;
            }

            var variant = (level - 13) % 6;
            var scaledBoxCount = Math.Clamp(2 + (level - 13) / 12, 2, 4);
            var scaledKeyPairs = Math.Clamp(1 + (level - 13) / 18, 1, 2);

            switch (variant)
            {
                case 0:
                    AddBoxGoal(goals, obstacles, mask, rng, scaledBoxCount);
                    AddCombinedIceGoal(goals, obstacles, mask, rng, iceHp);
                    break;
                case 1:
                    AddBoxGoal(goals, obstacles, mask, rng, scaledBoxCount);
                    break;
                case 2:
                    AddIceGoal(goals, obstacles, mask, rng, GetSoloIceCount(level), iceHp);
                    break;
                case 3:
                    AddCastleKeyGoal(goals, obstacles, mask, rng, scaledKeyPairs);
                    break;
                case 4:
                    AddCastleKeyGoal(goals, obstacles, mask, rng, scaledKeyPairs);
                    AddBoxGoal(goals, obstacles, mask, rng, scaledBoxCount, GetKeyColumns(obstacles));
                    break;
                default:
                    AddCombinedIceGoal(goals, obstacles, mask, rng, iceHp);
                    AddCastleKeyGoal(goals, obstacles, mask, rng, scaledKeyPairs);
                    break;
            }

        }



        private static void AddBoxGoal(
            List<LevelObjective> goals,
            List<ObstaclePlacement> obstacles,
            bool[,] mask,
            Random rng,
            int count,
            HashSet<int>? blockedColumns = null)
        {
            goals.Add(new LevelObjective
            {
                Type = ObjectiveType.OpenBoxes,
                Label = "Коробки",
                Target = count,
            });

            PlaceObstacles(obstacles, mask, rng, CellObstacle.Box, count, blockedColumns: blockedColumns);
        }



        private static void AddCombinedIceGoal(
            List<LevelObjective> goals,
            List<ObstaclePlacement> obstacles,
            bool[,] mask,
            Random rng,
            int iceHp) =>
            AddIceGoal(goals, obstacles, mask, rng, 1, iceHp);

        private static void AddIceGoal(

            List<LevelObjective> goals,

            List<ObstaclePlacement> obstacles,

            bool[,] mask,

            Random rng,

            int count,

            int iceHp)

        {

            goals.Add(new LevelObjective

            {

                Type = ObjectiveType.BreakIce,

                Label = "Лёд",

                Target = count,

            });

            PlaceIceAtTopRow(obstacles, mask, rng, count, iceHp);

        }



        private static void AddCastleKeyGoal(
            List<LevelObjective> goals,
            List<ObstaclePlacement> obstacles,
            bool[,] mask,
            Random rng,
            int pairCount)
        {
            pairCount = Math.Clamp(pairCount, 1, 2);
            goals.Add(new LevelObjective
            {
                Type = ObjectiveType.DeliverKeys,
                Label = "Ключ",
                Target = pairCount,
            });

            var usedKeyColumns = new HashSet<int>();
            for (var i = 0; i < pairCount; i++)
            {
                if (!PlaceCastleKeyPair(obstacles, mask, rng, usedKeyColumns))
                {
                    break;
                }
            }

            var keys = obstacles.Count(o => o.Type == CellObstacle.Key);
            var castles = obstacles.Count(o => o.Type == CellObstacle.Castle);
            if (keys != castles)
            {
                obstacles.RemoveAll(o => o.Type is CellObstacle.Key or CellObstacle.Castle);
                usedKeyColumns.Clear();
                for (var i = 0; i < pairCount; i++)
                {
                    PlaceCastleKeyPair(obstacles, mask, rng, usedKeyColumns);
                }
            }
        }

        private const int CastleColumnOffsetFromKey = 4;

        private static int ScoreKeyCastlePlacement(int keyX, int width)
        {
            var left = keyX - CastleColumnOffsetFromKey;
            var right = keyX + CastleColumnOffsetFromKey;
            var score = 0;
            if (left >= 0)
            {
                score += 2;
            }

            if (right < width)
            {
                score += 2;
            }

            if (keyX >= CastleColumnOffsetFromKey && keyX < width - CastleColumnOffsetFromKey)
            {
                score += 3;
            }

            return score;
        }

        /// <summary>
        /// Ключ вверху своей колонки, замок внизу колонки ровно в 4 клетки по горизонтали.
        /// </summary>
        private static bool PlaceCastleKeyPair(
            List<ObstaclePlacement> obstacles,
            bool[,] mask,
            Random rng,
            HashSet<int> usedKeyColumns)
        {
            var topY = FindTopPlayableRow(mask);
            if (topY < 0)
            {
                return false;
            }

            var width = mask.GetLength(1);
            var placements = new List<(int keyX, int castleX)>();
            for (var keyX = 0; keyX < width; keyX++)
            {
                if (usedKeyColumns.Contains(keyX))
                {
                    continue;
                }

                if (!mask[topY, keyX] || obstacles.Any(o => o.X == keyX && o.Y == topY))
                {
                    continue;
                }

                if (!HasClearKeyFallPath(mask, obstacles, keyX, topY))
                {
                    continue;
                }

                foreach (var castleX in new[] { keyX - CastleColumnOffsetFromKey, keyX + CastleColumnOffsetFromKey })
                {
                    if (castleX < 0 || castleX >= width)
                    {
                        continue;
                    }

                    if (usedKeyColumns.Contains(castleX))
                    {
                        continue;
                    }

                    var castleY = GetBottomPlayableRowInColumn(mask, castleX);
                    if (!castleY.HasValue || castleY.Value <= topY)
                    {
                        continue;
                    }

                    if (obstacles.Any(o => o.X == castleX && o.Y == castleY.Value))
                    {
                        continue;
                    }

                    if (!HasClearKeyFallPath(mask, obstacles, castleX, topY))
                    {
                        continue;
                    }

                    placements.Add((keyX, castleX));
                }
            }

            if (placements.Count == 0)
            {
                return false;
            }

            placements.Sort((a, b) =>
            {
                var scoreA = ScoreKeyCastlePlacement(a.keyX, width);
                var scoreB = ScoreKeyCastlePlacement(b.keyX, width);
                return scoreB.CompareTo(scoreA);
            });

            var topChoices = placements.Take(Math.Min(4, placements.Count)).ToList();
            var (chosenKeyX, chosenCastleX) = topChoices[rng.Next(topChoices.Count)];
            var bottomY = GetBottomPlayableRowInColumn(mask, chosenCastleX)!.Value;

            obstacles.Add(new ObstaclePlacement { X = chosenKeyX, Y = topY, Type = CellObstacle.Key });
            obstacles.Add(new ObstaclePlacement { X = chosenCastleX, Y = bottomY, Type = CellObstacle.Castle });
            usedKeyColumns.Add(chosenKeyX);
            usedKeyColumns.Add(chosenCastleX);
            return true;
        }

        private static int? GetBottomPlayableRowInColumn(bool[,] mask, int x)
        {
            var height = mask.GetLength(0);
            for (var y = height - 1; y >= 0; y--)
            {
                if (mask[y, x])
                {
                    return y;
                }
            }

            return null;
        }

        private static bool HasClearKeyFallPath(bool[,] mask, List<ObstaclePlacement> obstacles, int x, int keyY)
        {
            var height = mask.GetLength(0);
            for (var y = keyY + 1; y < height; y++)
            {
                if (!mask[y, x])
                {
                    continue;
                }

                if (obstacles.Any(o => o.X == x && o.Y == y && o.Type == CellObstacle.Box))
                {
                    return false;
                }
            }

            return true;
        }

        private static int FindTopPlayableRow(bool[,] mask)
        {
            var height = mask.GetLength(0);
            var width = mask.GetLength(1);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (mask[y, x])
                    {
                        return y;
                    }
                }
            }

            return -1;
        }

        /// <summary>
        /// Лёд только в самом верхнем ряду игрового поля.
        /// </summary>
        private static void PlaceIceAtTopRow(
            List<ObstaclePlacement> obstacles,
            bool[,] mask,
            Random rng,
            int count,
            int iceHp)
        {
            var height = mask.GetLength(0);
            var width = mask.GetLength(1);
            var topRowCells = new List<(int x, int y)>();

            var topY = FindTopPlayableRow(mask);
            if (topY < 0)
            {
                return;
            }

            for (var x = 0; x < width; x++)
            {
                if (!mask[topY, x])
                {
                    continue;
                }

                if (obstacles.Any(o => o.X == x && o.Y == topY))
                {
                    continue;
                }

                topRowCells.Add((x, topY));
            }

            Shuffle(topRowCells, rng);

            foreach (var (x, y) in topRowCells.Take(count))

            {

                obstacles.Add(new ObstaclePlacement

                {

                    X = x,

                    Y = y,

                    Type = CellObstacle.Ice,

                    IceHp = iceHp,

                });

            }

        }



        private static HashSet<int> GetKeyColumns(List<ObstaclePlacement> obstacles)
        {
            var columns = new HashSet<int>();
            foreach (var placement in obstacles)
            {
                if (placement.Type == CellObstacle.Key)
                {
                    columns.Add(placement.X);
                }
            }

            return columns;
        }

        private static void PlaceObstacles(

            List<ObstaclePlacement> obstacles,

            bool[,] mask,

            Random rng,

            CellObstacle type,

            int count,

            int iceHp = 1,

            HashSet<int>? blockedColumns = null)

        {

            var height = mask.GetLength(0);

            var width = mask.GetLength(1);

            var candidates = new List<(int x, int y)>();



            for (var y = 0; y < height; y++)

            {

                for (var x = 0; x < width; x++)

                {

                    if (!mask[y, x])

                    {

                        continue;

                    }



                    if (blockedColumns != null && blockedColumns.Contains(x))

                    {

                        continue;

                    }



                    if (obstacles.Any(o => o.X == x && o.Y == y))

                    {

                        continue;

                    }



                    candidates.Add((x, y));

                }

            }



            Shuffle(candidates, rng);

            foreach (var (x, y) in candidates.Take(count))

            {

                obstacles.Add(new ObstaclePlacement

                {

                    X = x,

                    Y = y,

                    Type = type,

                    IceHp = type == CellObstacle.Ice ? iceHp : 0,

                });

            }

        }



        private static void Shuffle<T>(List<T> list, Random rng)

        {

            for (var i = list.Count - 1; i > 0; i--)

            {

                var j = rng.Next(i + 1);

                (list[i], list[j]) = (list[j], list[i]);

            }

        }

    }

}


