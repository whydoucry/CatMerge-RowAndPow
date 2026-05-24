using CatMergeRowPaw.Model.Campaign;

namespace CatMergeRowPaw.Model.Merge
{
    /// <summary>
    /// Бюджет силы кампании: песок + котики из «Три в ряд» = ровно большой кот (L8).
    /// Награды-спавны при мердже добавляют лишнюю силу — для кампании отключены.
    /// </summary>
    public static class MergeCampaignPower
    {
        public static long TargetPower =>
            MergePowerBudget.TargetWinPower(CampaignConstants.MergeTargetCatLevel);

        public static long InventoryCatPower(IEnumerable<Cat> inventory)
        {
            long power = 0;
            foreach (var cat in inventory)
            {
                power += MergePowerBudget.CatPower(cat.Level);
            }

            return power;
        }

        public static long GetOwnedPower(Board board, IEnumerable<Cat> inventory) =>
            MergeSolvability.GetTotalPower(board) + InventoryCatPower(inventory);

        public static bool CanAddLevel1Cats(Board board, IEnumerable<Cat> inventory, int count) =>
            count <= 0 || GetOwnedPower(board, inventory) + count * MergePowerBudget.CatPower(1) <= TargetPower;

        public static int MaxSpawnCountAllowed(Board board, IEnumerable<Cat> inventory, int requested) =>
            (int)Math.Min(
                requested,
                Math.Max(0, TargetPower - GetOwnedPower(board, inventory)));
    }
}
