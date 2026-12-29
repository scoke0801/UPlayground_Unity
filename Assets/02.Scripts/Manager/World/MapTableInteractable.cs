using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.UI.HUD.Notification;

namespace UPlayGround.Manager
{
    internal interface IMapSurveyService : IGameService
    {
        bool TryReadSurvey(out bool newlyRevealed);
    }

    /// <summary>지도대를 조사하면 그 지역의 전체 지도를 플레이어의 지도에 옮긴다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MapTableInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionLabel => "지도 옮기기";

        public bool CanInteract() => isActiveAndEnabled && Services.TryGet<IMapSurveyService>(out _);

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor || !isActiveAndEnabled
                || !Services.TryGet<IMapSurveyService>(out var survey))
                return;

            if (!survey.TryReadSurvey(out bool newlyRevealed))
            {
                UI_Scene_Notification.ShowSystemMessage("지도대", "아직 지도를 옮길 수 없습니다.");
                return;
            }

            UI_Scene_Notification.ShowSystemMessage("지도대", newlyRevealed
                ? "분지의 지형을 지도에 옮겼습니다."
                : "이미 지도에 옮긴 지형입니다.");
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }

        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data)
            where TData : IEventData
        {
        }
    }
}
