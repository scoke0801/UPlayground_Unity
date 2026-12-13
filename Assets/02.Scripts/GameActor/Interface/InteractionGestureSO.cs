using UnityEngine;

namespace UPlayGround
{
    /// <summary>손이 닿는 시점에 단발 상호작용을 실행할 대상이 제공하는 연출.</summary>
    public interface IGestureInteractable : IInteractable
    {
        InteractionGestureSO Gesture { get; }
    }

    [CreateAssetMenu(menuName = "UPlayGround/Actor/Interaction Gesture")]
    public sealed class InteractionGestureSO : ScriptableObject
    {
        public AnimationClip clip;
        [Min(0)] public int contactFrame;
        [Min(0)] public float fadeSeconds;
        [Min(0)] public float standOff;
        [Min(0)] public float approachSpeed;
        [Tooltip("접촉 후 경과 초에 따른 축 회전 비율")]
        public AnimationCurve drive;
        [Tooltip("클립 시간에 따른 손별 고정 비율")]
        public AnimationCurve rightHold, leftHold;
        [Tooltip("손잡이 회전축 기준 손바닥 위치(m)")]
        public Vector3 rightGrip, leftGrip;
        [Tooltip("다시 잡을 때 바깥쪽과 몸 쪽으로 손을 빼는 거리(m)")]
        public Vector2 regripOffset = new(.045f, .09f);
        [Tooltip("손이 닿지 않을 때 쇄골과 척추가 추가로 회전할 수 있는 최대 각도")]
        [Range(0, 45)] public float shoulderLimit = 28f;
        [Range(0, 20)] public float spineLimit = 12f;
        [Tooltip("오른쪽 소매가 처지는 모델 기준 방향. 왼쪽은 좌우 반전한다.")]
        public Vector3 sleeveDirection = new(.5f, -.67f, -.77f);
        [Range(0, 110)] public float sleeveLimit = 95f;

        public bool HasDrive => drive != null && drive.length > 1;
        public float DriveDuration => HasDrive ? drive[drive.length - 1].time : 0f;
        public float ContactTime => contactFrame / clip.frameRate;
    }
}
