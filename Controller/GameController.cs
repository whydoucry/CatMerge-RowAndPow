using Microsoft.Xna.Framework;
using CatMergeRowPaw.Model.Campaign;
using CatMergeRowPaw.Model.Match3;
using CatMergeRowPaw.Model.Merge;
using CatMergeRowPaw.Model.Observability;
using CatMergeRowPaw.Model.Save;
using System.Collections.Generic;
using System.Linq;

namespace CatMergeRowPaw.Controller
{
    public class GameController : ObservableModel
    {
        public Match3Controller Match3 { get; }
        public MergeController Merge { get; }
        public GameMode CurrentMode { get; private set; }
        public Point? SelectedMatchCell { get; private set; }
        public Point? SelectedMergeCell { get; private set; }
        public bool HasCatReward { get; private set; }
        public bool IsPaused { get; set; }
        public bool ResetMatch3OnNextReturn { get; private set; }
        public bool ShowMatch3Instruction { get; set; }
        public bool ShowMergeInstruction { get; set; }
        public bool StretchToFill = true;
        private readonly List<Cat> _catInventory = new();
        public IReadOnlyList<Cat> CatInventory => _catInventory.AsReadOnly();
        /// <summary>Котики в панели, ещё не поставленные на поле.</summary>
        public int UnplacedCatCount => _catInventory.Count;

        private bool _match3RewardGranted;
        private int _match3CatsEarned;
        private int _highestCompletedMatch3Level;
        private int _mergePeakCatLevel = 1;

        private int _campaignMatch3Level = 1;
        private bool _campaignMatch3Won;
        private bool _campaignMatch3RewardGranted;
        private List<SavedMergeCell> _campaignMergeCells = new();
        private List<int> _mergeInventoryBaseline = new();

        public bool MergeCampaignCompleted { get; private set; }
        public int Match3CatsEarned => _match3CatsEarned;

        /// <summary>Уровень запущен из панели выбора — без наград-котиков и без записи в кампанию.</summary>
        public bool IsLevelSelectPractice { get; private set; }

        public int NextPlacementCatLevel =>
            _catInventory.Count == 0 ? 1 : _catInventory.Min(cat => cat.Level);

        public int HighestCompletedMatch3Level => _highestCompletedMatch3Level;

        /// <summary>Следующий уровень основной игры «Три в ряд» (только по порядку).</summary>
        public int CampaignMatch3Level
        {
            get
            {
                if (_highestCompletedMatch3Level >= Match3LevelDatabase.MaxLevel)
                {
                    return Match3LevelDatabase.MaxLevel;
                }

                return _highestCompletedMatch3Level + 1;
            }
        }

        public bool IsMatch3LevelCompleted(int level) =>
            level >= 1 &&
            level <= Match3LevelDatabase.MaxLevel &&
            level <= _highestCompletedMatch3Level;

        /// <summary>На дорожке можно играть только в уже пройденные уровни (перепрохождение).</summary>
        public bool CanReplayMatch3LevelOnTrack(int level) => IsMatch3LevelCompleted(level);

        public bool IsMatch3LevelLockedOnTrack(int level) =>
            level >= 1 &&
            level <= Match3LevelDatabase.MaxLevel &&
            level > CampaignMatch3Level;

        private void SnapshotCampaignMatch3()
        {
            _campaignMatch3Level = Match3.CurrentLevel;
            _campaignMatch3Won = Match3.IsLevelWon();
            _campaignMatch3RewardGranted = _match3RewardGranted;
        }

        private void RestoreCampaignMatch3()
        {
            Match3.RestoreFromSave(_campaignMatch3Level, _campaignMatch3Won);
            _match3RewardGranted = _campaignMatch3RewardGranted;
        }

        private void SnapshotCampaignMerge()
        {
            _campaignMergeCells = MergeBoardPersistence.Capture(Merge.Board);
        }

        private void RestoreCampaignMerge()
        {
            if (_campaignMergeCells.Count > 0)
            {
                Merge.RestoreBoardFromSave(_campaignMergeCells);
            }
        }

        public GameController()
        {
            Match3 = new Match3Controller();
            Merge = new MergeController();
            CurrentMode = GameMode.Menu;
        }

        public void Initialize()
        {
            ApplyFreshStart(loadSave: true);
        }

        private void ApplyFreshStart(bool loadSave)
        {
            Match3.Initialize();
            Merge.Initialize();
            _catInventory.Clear();
            HasCatReward = false;
            _match3RewardGranted = false;
            _match3CatsEarned = 0;
            _highestCompletedMatch3Level = 0;
            MergeCampaignCompleted = false;
            _mergePeakCatLevel = 1;
            ResetMatch3OnNextReturn = false;
            ShowMatch3Instruction = false;
            ShowMergeInstruction = false;
            IsPaused = false;
            ClearSelection();

            if (loadSave && GameProgressStorage.TryLoad(out var save))
            {
                ApplySave(save);
            }

            SnapshotCampaignMatch3();
            SnapshotCampaignMerge();
        }

        public void SwitchMode()
        {
            if (CurrentMode == GameMode.Match3)
            {
                CurrentMode = GameMode.Merge;
                CaptureMergeInventoryBaseline();
            }
            else if (CurrentMode == GameMode.Merge)
            {
                CurrentMode = GameMode.Match3;
            }
            else
            {
                CurrentMode = GameMode.Menu;
            }

            ClearSelection();
        }

        public void Update(GameTime gameTime)
        {
            Match3.Update(gameTime);
            if (CurrentMode == GameMode.Merge)
            {
                Merge.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                ApplySpawnRewardToInventory();
            }

            if (Match3.IsLevelWon() && !_match3RewardGranted)
            {
                if (IsLevelSelectPractice)
                {
                    _match3RewardGranted = true;
                }
                else
                {
                    var wonLevel = Match3.CurrentLevel;
                    if (wonLevel == CampaignMatch3Level)
                    {
                        GrantCatToInventoryPanel();
                        RegisterMatch3CampaignWin();
                    }

                    _match3RewardGranted = true;
                    SaveProgress();
                }
            }

            if (!IsLevelSelectPractice &&
                CurrentMode == GameMode.Merge &&
                Merge.IsLevelComplete() &&
                !MergeCampaignCompleted)
            {
                MergeCampaignCompleted = true;
            }

            Notify(ModelChangeKind.GameSession);
        }

        private void RegisterMatch3CampaignWin()
        {
            if (Match3.CurrentLevel != CampaignMatch3Level)
            {
                return;
            }

            _highestCompletedMatch3Level = Match3.CurrentLevel;
            _match3CatsEarned = System.Math.Min(
                CampaignConstants.Match3LevelsForSand,
                System.Math.Max(_match3CatsEarned, _highestCompletedMatch3Level));
        }

        private void GrantCatToInventoryPanel()
        {
            if (IsLevelSelectPractice)
            {
                return;
            }

            if (_match3CatsEarned >= CampaignConstants.Match3LevelsForSand)
            {
                return;
            }

            if (!MergeCampaignPower.CanAddLevel1Cats(Merge.Board, _catInventory, 1))
            {
                return;
            }

            _catInventory.Add(new Cat(1));
            _match3CatsEarned++;
            HasCatReward = true;
        }

        public void SaveProgress()
        {
            if (IsLevelSelectPractice)
            {
                return;
            }

            GameProgressStorage.Save(CaptureSave());
        }

        public void StartPracticeMatch3Level(int level)
        {
            var clamped = System.Math.Clamp(level, 1, Match3LevelDatabase.MaxLevel);
            if (!CanReplayMatch3LevelOnTrack(clamped))
            {
                return;
            }

            SnapshotCampaignMatch3();
            IsLevelSelectPractice = true;
            IsPaused = false;
            ResetMatch3OnNextReturn = false;
            ShowMatch3Instruction = false;
            Match3.LoadLevel(clamped);
            _match3RewardGranted = false;
            CurrentMode = GameMode.Match3;
            ClearSelection();
        }

        public void StartPracticeMergeLevel()
        {
            SnapshotCampaignMerge();
            IsLevelSelectPractice = true;
            IsPaused = false;
            ShowMergeInstruction = false;
            Merge.Initialize();
            CurrentMode = GameMode.Merge;
            ClearSelection();
        }

        private GameSaveData CaptureSave() => new()
        {
            Match3Level = Match3.CurrentLevel,
            Match3LevelWon = Match3.IsLevelWon(),
            Match3RewardGranted = _match3RewardGranted,
            Match3CatsEarned = _match3CatsEarned,
            HighestCompletedMatch3Level = _highestCompletedMatch3Level,
            SavedGameMode = (int)CurrentMode,
            MergeCampaignCompleted = MergeCampaignCompleted,
            MergeLevel = Merge.CurrentLevel,
            HasCatReward = HasCatReward && _catInventory.Count > 0,
            InventoryCatLevels = _catInventory.Select(cat => cat.Level).ToList(),
            MergeCells = MergeCampaignCompleted
                ? new List<SavedMergeCell>()
                : MergeBoardPersistence.Capture(Merge.Board),
            MergePeakCatLevel = _mergePeakCatLevel,
        };

        private void ApplySave(GameSaveData save)
        {
            _match3CatsEarned = System.Math.Clamp(
                save.Match3CatsEarned,
                0,
                CampaignConstants.Match3LevelsForSand);
            _match3RewardGranted = save.Match3RewardGranted;
            MergeCampaignCompleted = save.MergeCampaignCompleted;
            _mergePeakCatLevel = System.Math.Max(1, save.MergePeakCatLevel);
            _highestCompletedMatch3Level = System.Math.Clamp(save.HighestCompletedMatch3Level, 0, Match3LevelDatabase.MaxLevel);

            if (_highestCompletedMatch3Level <= 0)
            {
                var fromProgress = save.Match3LevelWon
                    ? save.Match3Level
                    : System.Math.Max(0, save.Match3Level - 1);
                _highestCompletedMatch3Level = System.Math.Clamp(
                    System.Math.Max(fromProgress, save.Match3CatsEarned),
                    0,
                    Match3LevelDatabase.MaxLevel);
            }

            RestoreCampaignMatch3FromSave(save);

            _catInventory.Clear();
            foreach (var level in save.InventoryCatLevels)
            {
                _catInventory.Add(new Cat(System.Math.Clamp(level, 1, Merge.TargetCatLevel - 1)));
            }

            HasCatReward = save.HasCatReward && _catInventory.Count > 0;

            if (!MergeCampaignCompleted && save.MergeCells.Count > 0)
            {
                Merge.RestoreBoardFromSave(save.MergeCells);
            }

            Merge.RefreshLevelBaseline();
            CaptureMergeInventoryBaseline();

            SnapshotCampaignMatch3();
            SnapshotCampaignMerge();

            if (System.Enum.IsDefined(typeof(GameMode), save.SavedGameMode))
            {
                CurrentMode = (GameMode)save.SavedGameMode;
            }
        }

        /// <summary>Поле и запас — как в начале попытки на этом уровне (без смердженных в «Котики»).</summary>
        public bool ResetMergeCatsToInventory()
        {
            if (CurrentMode != GameMode.Merge || Merge.IsLevelComplete())
            {
                return false;
            }

            var changed = MergeBoardDiffersFromBaseline() || InventoryDiffersFromBaseline();

            ClearSelection();
            Merge.ClearSpawnAnimations();
            RestoreMergeInventoryBaseline();
            Merge.RestoreBoardToBaseline();
            RecalculateMergePeakFromBoard();

            Notify(ModelChangeKind.GameSession);
            Merge.NotifyBoardChanged();
            SaveProgress();
            return changed;
        }

        private void CaptureMergeInventoryBaseline() =>
            _mergeInventoryBaseline = _catInventory.Select(cat => cat.Level).ToList();

        private void RestoreMergeInventoryBaseline()
        {
            _catInventory.Clear();
            foreach (var level in _mergeInventoryBaseline)
            {
                _catInventory.Add(new Cat(level));
            }

            HasCatReward = _catInventory.Count > 0;
        }

        private bool InventoryDiffersFromBaseline()
        {
            if (_catInventory.Count != _mergeInventoryBaseline.Count)
            {
                return true;
            }

            var current = _catInventory.Select(cat => cat.Level).OrderBy(level => level).ToList();
            var baseline = _mergeInventoryBaseline.OrderBy(level => level).ToList();
            for (var i = 0; i < current.Count; i++)
            {
                if (current[i] != baseline[i])
                {
                    return true;
                }
            }

            return false;
        }

        private bool MergeBoardDiffersFromBaseline()
        {
            var board = Merge.Board;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cat = board.Cats[x, y];
                    if (cat != null && cat.Level >= Merge.TargetCatLevel)
                    {
                        continue;
                    }

                    if (MergeBoardSnapshot.DiffersFromBaseline(board, x, y, Merge.GetCellBaseline(x, y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void RecalculateMergePeakFromBoard()
        {
            _mergePeakCatLevel = 1;
            var board = Merge.Board;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var cat = board.Cats[x, y];
                    if (cat != null && cat.Level > _mergePeakCatLevel && cat.Level < Merge.TargetCatLevel)
                    {
                        _mergePeakCatLevel = cat.Level;
                    }
                }
            }
        }

        public bool TryPlaceNextInventoryCat()
        {
            if (Merge.IsLevelComplete() || Merge.IsSpawnAnimating)
            {
                return false;
            }

            if (_catInventory.Count == 0)
            {
                return false;
            }

            var spot = FindFirstEmptyBrownCell(Merge.Board);
            if (!spot.HasValue)
            {
                return false;
            }

            var index = FindNextPlacementIndex();
            var cat = _catInventory[index];
            Merge.Board.Cats[spot.Value.X, spot.Value.Y] = cat;
            _catInventory.RemoveAt(index);
            HasCatReward = _catInventory.Count > 0;
            return true;
        }

        private int FindNextPlacementIndex()
        {
            var minLevel = _catInventory.Min(cat => cat.Level);
            for (var i = 0; i < _catInventory.Count; i++)
            {
                if (_catInventory[i].Level == minLevel)
                {
                    return i;
                }
            }

            return 0;
        }

        public void HandleClick(Point cell)
        {
            if (CurrentMode == GameMode.Match3)
            {
                HandleMatchClick(cell);
            }
            else if (CurrentMode == GameMode.Merge)
            {
                HandleMergeClick(cell);
            }

            Notify(ModelChangeKind.GameSession);
        }

        public void GoToMatch3()
        {
            IsLevelSelectPractice = false;
            IsPaused = false;

            if (ResetMatch3OnNextReturn)
            {
                LoadCampaignMatch3Level();
                Match3.RestartCurrentLevel();
                ResetMatch3OnNextReturn = false;
            }
            else if (Match3.IsLevelWon())
            {
                RegisterMatch3CampaignWin();
                LoadCampaignMatch3Level();
            }
            else if (Match3.IsLevelLost())
            {
                LoadCampaignMatch3Level();
                Match3.RestartCurrentLevel();
            }
            else if (Match3.CurrentLevel != CampaignMatch3Level)
            {
                LoadCampaignMatch3Level();
            }

            CurrentMode = GameMode.Match3;
            ClearSelection();
        }

        private void LoadCampaignMatch3Level()
        {
            Match3.LoadLevel(CampaignMatch3Level);
            _match3RewardGranted = false;
        }

        private void RestoreCampaignMatch3FromSave(GameSaveData save)
        {
            if (save.Match3LevelWon && save.Match3Level <= _highestCompletedMatch3Level)
            {
                LoadCampaignMatch3Level();
                _match3RewardGranted = false;
                return;
            }

            if (save.Match3LevelWon &&
                save.Match3Level == CampaignMatch3Level &&
                save.Match3Level == _highestCompletedMatch3Level + 1)
            {
                Match3.RestoreFromSave(save.Match3Level, true);
                _match3RewardGranted = save.Match3RewardGranted;
                return;
            }

            LoadCampaignMatch3Level();
            _match3RewardGranted = false;
        }

        public void GoToMerge()
        {
            IsLevelSelectPractice = false;
            IsPaused = false;
            CurrentMode = GameMode.Merge;
            ClearSelection();
            CaptureMergeInventoryBaseline();
        }

        public void GoToLevelTrack()
        {
            IsPaused = false;
            CurrentMode = GameMode.LevelTrack;
            ClearSelection();
        }

        public void AdvanceMatch3Level()
        {
            if (IsLevelSelectPractice)
            {
                if (Match3.IsFinalLevel)
                {
                    return;
                }

                Match3.PrepareNextLevel();
                _match3RewardGranted = false;
                return;
            }

            if (Match3.IsLevelWon())
            {
                RegisterMatch3CampaignWin();
            }

            if (_highestCompletedMatch3Level >= Match3LevelDatabase.MaxLevel)
            {
                SaveProgress();
                return;
            }

            LoadCampaignMatch3Level();
            HasCatReward = _catInventory.Count > 0;
            SaveProgress();
        }

        public void AdvanceMergeLevel()
        {
            SalvageRemainingBoardCatsToInventory();
            EnsurePeakCatCarriedToNextLevel();
            Merge.PrepareNextLevel();
            _mergePeakCatLevel = 1;
            HasCatReward = _catInventory.Count > 0;
            CaptureMergeInventoryBaseline();
        }

        /// <summary>
        /// Лишние коты с поля (если остались) переходят в панель «Котики» на следующем уровне.
        /// </summary>
        private void SalvageRemainingBoardCatsToInventory()
        {
            var board = Merge.Board;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y))
                    {
                        continue;
                    }

                    var cat = board.Cats[x, y];
                    if (cat == null || cat.Level >= Merge.TargetCatLevel)
                    {
                        continue;
                    }

                    _catInventory.Add(new Cat(cat.Level));
                }
            }
        }

        private void EnsurePeakCatCarriedToNextLevel()
        {
            if (_mergePeakCatLevel < 2)
            {
                return;
            }

            if (_catInventory.Any(cat => cat.Level == _mergePeakCatLevel))
            {
                return;
            }

            _catInventory.Add(new Cat(_mergePeakCatLevel));
            HasCatReward = true;
        }

        private void TrackMergePeakLevel(int catLevel)
        {
            if (catLevel > _mergePeakCatLevel && catLevel < Merge.TargetCatLevel)
            {
                _mergePeakCatLevel = catLevel;
            }
        }

        public void GoToMenu()
        {
            if (IsLevelSelectPractice)
            {
                if (CurrentMode == GameMode.Match3)
                {
                    RestoreCampaignMatch3();
                }
                else if (CurrentMode == GameMode.Merge)
                {
                    RestoreCampaignMerge();
                }
            }

            IsLevelSelectPractice = false;
            IsPaused = false;
            CurrentMode = GameMode.Menu;
            ClearSelection();
            SaveProgress();
            Notify(ModelChangeKind.GameSession);
        }

        public void ReturnMatch3ToMenu()
        {
            IsPaused = false;
            ResetMatch3OnNextReturn = true;
            GoToMenu();
        }

        public void GoToSettings()
        {
            CurrentMode = GameMode.Settings;
        }

        private void HandleMatchClick(Point cell)
        {
            if (!Match3.IsPlaying || Match3.IsAnimating)
            {
                return;
            }

            if (SelectedMatchCell == null)
            {
                SelectedMatchCell = cell;
                return;
            }

            if (AreAdjacent(SelectedMatchCell.Value, cell))
            {
                Match3.TrySwap(SelectedMatchCell.Value, cell);
            }

            SelectedMatchCell = null;
        }

        private void HandleMergeClick(Point cell)
        {
            if (Merge.IsLevelComplete() || Merge.IsSpawnAnimating)
            {
                SelectedMergeCell = null;
                return;
            }

            if (!Merge.Board.IsPlayableCell(cell.X, cell.Y))
            {
                SelectedMergeCell = null;
                return;
            }

            if (!IsMergeInteractionCell(Merge.Board, cell.X, cell.Y))
            {
                SelectedMergeCell = null;
                return;
            }

            if (SelectedMergeCell == null)
            {
                if (Merge.Board.Cats[cell.X, cell.Y] != null && Merge.Board.IsOpenCell[cell.X, cell.Y])
                {
                    SelectedMergeCell = cell;
                }

                return;
            }

            if (SelectedMergeCell.Value != cell)
            {
                if (Merge.Board.Cats[cell.X, cell.Y] == null && Merge.Board.IsOpenCell[cell.X, cell.Y])
                {
                    var sourceCat = Merge.Board.Cats[SelectedMergeCell.Value.X, SelectedMergeCell.Value.Y];
                    Merge.Board.Cats[SelectedMergeCell.Value.X, SelectedMergeCell.Value.Y] = null;
                    Merge.Board.Cats[cell.X, cell.Y] = sourceCat;
                }
                else
                {
                    if (Merge.TryMerge(SelectedMergeCell.Value, cell, _catInventory))
                    {
                        var winner = Merge.Board.Cats[cell.X, cell.Y];
                        if (winner != null)
                        {
                            TrackMergePeakLevel(winner.Level);
                        }

                        ApplySpawnRewardToInventory();
                        ApplyWinSalvageToInventory();
                    }
                }
            }

            SelectedMergeCell = null;
        }

        private void ApplySpawnRewardToInventory()
        {
            foreach (var cat in Merge.DrainSpawnInventoryCats())
            {
                if (!MergeCampaignPower.CanAddLevel1Cats(Merge.Board, _catInventory, 1))
                {
                    break;
                }

                _catInventory.Add(cat);
            }

            if (_catInventory.Count > 0)
            {
                HasCatReward = true;
            }
        }

        private void ApplyWinSalvageToInventory()
        {
            // При точном бюджете силы на поле остаётся только большой кот — лишних не переносим в «Котики».
            if (Merge.LastWinSalvage.Count > 0 &&
                MergeCampaignPower.GetOwnedPower(Merge.Board, _catInventory) < MergeCampaignPower.TargetPower)
            {
                foreach (var cat in Merge.LastWinSalvage)
                {
                    var power = MergePowerBudget.CatPower(cat.Level);
                    if (MergeCampaignPower.GetOwnedPower(Merge.Board, _catInventory) + power > MergeCampaignPower.TargetPower)
                    {
                        break;
                    }

                    _catInventory.Add(new Cat(cat.Level));
                    TrackMergePeakLevel(cat.Level);
                }

                if (_catInventory.Count > 0)
                {
                    HasCatReward = true;
                }
            }

            Merge.ClearLastWinSalvage();
        }

        private static Point? FindFirstEmptyBrownCell(Board board)
        {
            for (var y = board.Height - 1; y >= 0; y--)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (!board.IsPlayableCell(x, y) || board.Cats[x, y] != null)
                    {
                        continue;
                    }

                    if (board.IsOpenCell[x, y])
                    {
                        return new Point(x, y);
                    }
                }
            }

            return null;
        }

        private static bool IsMergeInteractionCell(Board board, int x, int y) =>
            board.IsOpenCell[x, y] || board.IsLockedCatCell(x, y);

        private static bool AreAdjacent(Point a, Point b)
        {
            var dx = System.Math.Abs(a.X - b.X);
            var dy = System.Math.Abs(a.Y - b.Y);
            return dx + dy == 1;
        }

        public void ClearSelection()
        {
            SelectedMatchCell = null;
            SelectedMergeCell = null;
        }
    }
}
