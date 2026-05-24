namespace CatMergeRowPaw.Model.Match3
{
    public static class Match3Masks
    {
        public static bool[,] CreateForShape(BoardShape shape)
        {
            return shape switch
            {
                BoardShape.Square => CreateSquare(8),
                BoardShape.Circle => CreateCircle(9, 9),
                BoardShape.Heart => CreateHeart(),
                BoardShape.Diamond => CreateDiamond(9, 9),
                BoardShape.Triangle => CreateTriangle(),
                BoardShape.Parallelogram => CreateParallelogram(),
                _ => CreateSquare(8),
            };
        }

        public static bool[,] CreateSquare(int size)
        {
            var mask = new bool[size, size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    mask[y, x] = true;
                }
            }

            return mask;
        }

        public static bool[,] CreateCircle(int width, int height)
        {
            var mask = new bool[height, width];
            var cx = (width - 1) / 2f;
            var cy = (height - 1) / 2f;
            var radius = Math.Min(cx, cy) + 0.15f;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var dx = x - cx;
                    var dy = y - cy;
                    mask[y, x] = dx * dx + dy * dy <= radius * radius;
                }
            }

            return mask;
        }

        public static bool[,] CreateHeart()
        {
            var pattern = new[]
            {
                "000011000",
                "000111110",
                "001111111",
                "011111111",
                "111111111",
                "111111111",
                "011111110",
                "001111100",
                "000111000",
                "000010000",
                "000000000",
            };

            return PatternToMask(pattern);
        }

        /// <summary>Сердце 7×7 для песочного поля.</summary>
        public static bool[,] CreateHeart7()
        {
            var pattern = new[]
            {
                "0000000",
                "0111110",
                "1111111",
                "1111111",
                "1111111",
                "0111110",
                "0000000",
            };

            return PatternToMask(pattern);
        }

        /// <summary>Сердце 8×8 для песочного поля.</summary>
        public static bool[,] CreateHeart8()
        {
            var pattern = new[]
            {
                "00011000",
                "00111100",
                "01111110",
                "11111111",
                "11111111",
                "01111110",
                "00111100",
                "00011000",
            };

            return PatternToMask(pattern);
        }

        public static bool[,] CreateDiamond(int width, int height)
        {
            var mask = new bool[height, width];
            var cx = (width - 1) / 2f;
            var cy = (height - 1) / 2f;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var dx = Math.Abs(x - cx) / Math.Max(1f, cx);
                    var dy = Math.Abs(y - cy) / Math.Max(1f, cy);
                    mask[y, x] = dx + dy <= 1.02f;
                }
            }

            return mask;
        }

        public static bool[,] CreateTriangle()
        {
            var pattern = new[]
            {
                "000010000",
                "000111000",
                "001111100",
                "011111110",
                "111111111",
                "111111111",
                "011111110",
                "001111100",
                "000111000",
                "000010000",
                "000000000",
            };

            return PatternToMask(pattern);
        }

        public static bool[,] CreateParallelogram()
        {
            var pattern = new[]
            {
                "000111111",
                "001111111",
                "011111111",
                "111111110",
                "111111100",
                "111111000",
                "111110000",
                "111100000",
                "111000000",
                "110000000",
                "000000000",
            };

            return PatternToMask(pattern);
        }

        private static bool[,] PatternToMask(string[] pattern)
        {
            var height = pattern.Length;
            var width = pattern[0].Length;
            var mask = new bool[height, width];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    mask[y, x] = pattern[y][x] == '1';
                }
            }

            return mask;
        }
    }
}
