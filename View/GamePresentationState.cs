using CatMergeRowPaw.Controller;
using CatMergeRowPaw.Model.Match3;
using CatMergeRowPaw.View.Match3;
using CatMergeRowPaw.View.Merge;
using Microsoft.Xna.Framework;

namespace CatMergeRowPaw.View
{
    /// <summary>Снимок данных для отрисовки, обновляется по уведомлениям модели (Observer).</summary>
    public sealed class GamePresentationState
    {
        public GameMode Mode { get; private set; }
        public bool IsPaused { get; private set; }
        public bool HasCatReward { get; private set; }
        public bool IsFullscreen { get; private set; }
        public Point? SelectedMatchCell { get; private set; }
        public Point? SelectedMergeCell { get; private set; }
        public int UnplacedCatCount { get; private set; }
        public int HighestCompletedMatch3Level { get; private set; }
        public int CampaignMatch3Level { get; private set; }
        public bool MergeCampaignCompleted { get; private set; }
        public bool ShowMatch3Instruction { get; private set; }
        public bool ShowMergeInstruction { get; private set; }

        public Match3Board Match3Board { get; private set; } = null!;
        public Match3UILayout Match3Layout { get; private set; } = null!;
        public int Match3Score { get; private set; }
        public int Match3MovesUsed { get; private set; }
        public int Match3MaxMoves { get; private set; }
        public int Match3CurrentLevel { get; private set; }
        public int Match3MatchesMade { get; private set; }
        public int Match3MatchesRequired { get; private set; }
        public Match3LevelState Match3LevelState { get; private set; }
        public IReadOnlyList<LevelObjective> Match3Objectives { get; private set; } = Array.Empty<LevelObjective>();
        public bool Match3IsFinalLevel { get; private set; }
        public bool Match3HasStartedPlaying { get; private set; }
        public IReadOnlyList<TileAnimation> Match3AnimatingTiles { get; private set; } = Array.Empty<TileAnimation>();
        public bool Match3LevelWon { get; private set; }

        public Board MergeBoard { get; private set; } = null!;
        public MergeBoardLayout? MergeLayout { get; private set; }
        public int MergeCurrentLevel { get; private set; }
        public int MergeTargetCatLevel { get; private set; }
        public bool MergeIsFinalLevel { get; private set; }
        public bool MergeLevelComplete { get; private set; }
        public IReadOnlyList<MergeCatSpawnAnimation> MergeSpawnAnimations { get; private set; } = Array.Empty<MergeCatSpawnAnimation>();

        public void RefreshSession(GameController controller, bool isFullscreen)
        {
            Mode = controller.CurrentMode;
            IsPaused = controller.IsPaused;
            HasCatReward = controller.HasCatReward;
            IsFullscreen = isFullscreen;
            SelectedMatchCell = controller.SelectedMatchCell;
            SelectedMergeCell = controller.SelectedMergeCell;
            UnplacedCatCount = controller.UnplacedCatCount;
            HighestCompletedMatch3Level = controller.HighestCompletedMatch3Level;
            CampaignMatch3Level = controller.CampaignMatch3Level;
            MergeCampaignCompleted = controller.MergeCampaignCompleted;
            ShowMatch3Instruction = controller.ShowMatch3Instruction;
            ShowMergeInstruction = controller.ShowMergeInstruction;
        }

        public void RefreshMatch3(Match3Controller match3)
        {
            Match3Board = match3.Board;
            Match3Layout = Match3UILayout.Compute(match3.Board);
            Match3Score = match3.Score;
            Match3MovesUsed = match3.MovesUsed;
            Match3MaxMoves = match3.MaxMoves;
            Match3CurrentLevel = match3.CurrentLevel;
            Match3MatchesMade = match3.MatchesMade;
            Match3MatchesRequired = match3.MatchesRequired;
            Match3LevelState = match3.LevelState;
            Match3Objectives = match3.Objectives.ToList();
            Match3IsFinalLevel = match3.IsFinalLevel;
            Match3HasStartedPlaying = match3.HasStartedPlaying;
            Match3AnimatingTiles = match3.GetAnimatingTiles().ToList();
            Match3LevelWon = match3.IsLevelWon();
        }

        public void RefreshMerge(MergeController merge, Rectangle mergeBoardArea)
        {
            MergeBoard = merge.Board;
            MergeLayout = MergeBoardLayout.Compute(merge.Board, mergeBoardArea);
            MergeCurrentLevel = merge.CurrentLevel;
            MergeTargetCatLevel = merge.TargetCatLevel;
            MergeIsFinalLevel = merge.IsFinalLevel;
            MergeLevelComplete = merge.IsLevelComplete();
            MergeSpawnAnimations = merge.SpawnAnimations.ToList();
        }
    }
}
