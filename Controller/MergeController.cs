using CatMergeRowPaw.Model.Campaign;
using CatMergeRowPaw.Model.Merge;
using CatMergeRowPaw.Model.Observability;
using CatMergeRowPaw.Model.Save;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.Controller
{
    public class MergeController : ObservableModel
    {
        public Board Board { get; }
        private readonly MergeSystem _mergeSystem = new();
        private readonly MergeCatSpawnAnimator _spawnAnimator = new();

        public int CurrentLevel => _mergeSystem.CurrentLevel;
        public int MaxLevel => _mergeSystem.MaxLevel;
        public int TargetCatLevel => _mergeSystem.TargetCatLevel;
        public bool IsFinalLevel => _mergeSystem.IsFinalLevel;

        public MergeController()
        {
            Board = Board.CreateMergeBoard();
        }

        public void Initialize()
        {
            _mergeSystem.StartLevel(Board, 1);
            _spawnAnimator.Clear();
            Notify(ModelChangeKind.Merge);
        }

        public void RestoreBoardFromSave(IReadOnlyList<SavedMergeCell> cells)
        {
            if (cells.Count == 0)
            {
                return;
            }

            MergeBoardPersistence.Restore(Board, cells);
        }

        public void RefreshLevelBaseline() =>
            _mergeSystem.SetLevelBaseline(MergeBoardSnapshot.CreateForLevel(CurrentLevel));

        public void RestoreCellToBaseline(int x, int y) => _mergeSystem.RestoreCellToBaseline(Board, x, y);

        public void RestoreBoardToBaseline() => _mergeSystem.RestoreBoardToBaseline(Board);

        public MergeCellBaseline GetCellBaseline(int x, int y) => _mergeSystem.GetCellBaseline(x, y);

        public bool IsSpawnAnimating => _spawnAnimator.IsAnimating;

        public IReadOnlyList<MergeCatSpawnAnimation> SpawnAnimations => _spawnAnimator.Animations;

        public bool IsCellPendingSpawn(Point cell) => _spawnAnimator.IsCellPending(cell);

        public void Update(float elapsedSeconds)
        {
            _spawnAnimator.Update(elapsedSeconds, Board);
            Notify(ModelChangeKind.Merge);
        }

        public IReadOnlyList<Cat> DrainSpawnInventoryCats() => _spawnAnimator.DrainInventoryQueue();

        public void ClearSpawnAnimations() => _spawnAnimator.Clear();

        public void NotifyBoardChanged() => Notify(ModelChangeKind.Merge);

        public bool IsLevelComplete() => _mergeSystem.IsLevelComplete(Board);

        public void PrepareNextLevel()
        {
            _spawnAnimator.Clear();
            _mergeSystem.PrepareNextLevel(Board);
        }

        public bool AddCat(Cat cat) => _mergeSystem.AddCat(Board, cat);

        public bool TryMerge(Point source, Point target, IEnumerable<Cat>? inventoryForBudget = null)
        {
            var mergedFromLevel = Board.Cats[target.X, target.Y]?.Level ?? 0;
            if (!_mergeSystem.TryMerge(Board, GridConversions.ToGrid(source), GridConversions.ToGrid(target)))
            {
                return false;
            }

            if (!CampaignConstants.EnableMergeSpawnRewards ||
                !MergeCatSpawnAnimator.TryGetSpawnCount(mergedFromLevel, out var spawnCount))
            {
                Notify(ModelChangeKind.Merge);
                return true;
            }

            var maxSpawn = MergeCampaignPower.MaxSpawnCountAllowed(
                Board,
                inventoryForBudget ?? Array.Empty<Cat>(),
                spawnCount);
            _spawnAnimator.TryStartAfterMerge(Board, target, mergedFromLevel, maxSpawn);
            Notify(ModelChangeKind.Merge);
            return true;
        }

        public IReadOnlyList<Cat> LastWinSalvage => _mergeSystem.LastWinSalvage;

        public void ClearLastWinSalvage() => _mergeSystem.ClearLastWinSalvage();
    }
}
