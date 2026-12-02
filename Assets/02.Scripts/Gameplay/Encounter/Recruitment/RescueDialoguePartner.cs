using UnityEngine;

namespace UPlayGround.Gameplay.Encounter
{
    /// <summary>회복 포즈를 재생하는 모델의 흉곽 위치를 대화 상대와 카메라에 전달한다.</summary>
    [DisallowMultipleComponent]
    public sealed class RescueDialoguePartner : GameActor
    {
        // 전투·이동 컴포넌트는 붙이지 않는다. 씬 스캔으로 등록된 경우의 해제는 기반 OnDestroy가 맡는다.
        protected override void Awake() => _socketDict ??= new();
        protected override void Start() { }
    }
}
