namespace CatMergeRowPaw.Model.Core
{
    public class Cat
    {
        public int Level { get; private set; }

        public Cat(int level)
        {
            Level = Math.Max(1, level);
        }

        public Cat Upgrade()
        {
            return new Cat(Level + 1);
        }
    }
}
