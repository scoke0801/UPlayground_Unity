using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround.Dialogue
{
    [CreateAssetMenu(menuName = "UPlayGround/대화/액션/길드 의뢰 열기")]
    public sealed class OpenGuildQuestBoardDialogueActionSO : DialogueActionSO
    {
        [SerializeField] private CameraSnapshotProfile _overview;
        [SerializeField] private UI_Scene_GuildQuestBoard _boardPrefab;

        public override void Execute()
        {
            DialogueManager.Instance?.RunAfterMainDialogue(OpenBoard);
        }

        private void OpenBoard()
        {
            var ui = UIManager.Instance;
            var camera = CameraManager.Instance;
            var quests = Svc.QuestFlow;
            if (_boardPrefab == null || ui == null || quests == null
                || ui.GetUI<UI_Scene_GuildQuestBoard>(_boardPrefab.name)?.IsVisible == true)
                return;

            var instance = ui.ShowUI(_boardPrefab.gameObject, CanvasLayer.Scene, _boardPrefab.name);
            if (instance == null || !instance.TryGetComponent(out UI_Scene_GuildQuestBoard board))
                return;

            bool restoreHud = ui.HideHudLayer();
            bool ownsOverview = false;
            var desk = Object.FindFirstObjectByType<GuildQuestDesk>();
            board.Begin(quests, desk, () =>
            {
                if (camera != null && ownsOverview)
                    camera.StopCameraSnapshotSequence(_overview);
                if (ui != null && restoreHud)
                    ui.ShowHudLayer();
            });

            if (camera != null && _overview != null && !camera.IsCameraSnapshotSequenceActive())
                ownsOverview = camera.PushCameraSnapshotSequence(_overview, board.Reveal);

            if (!ownsOverview)
                board.Reveal();
        }
    }
}
