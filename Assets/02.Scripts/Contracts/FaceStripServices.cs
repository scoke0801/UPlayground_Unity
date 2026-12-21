using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>궁극기 얼굴 패널의 실시간 표현값. 전투 시계에는 관여하지 않는다.</summary>
    public readonly struct FaceStripRequest
    {
        public readonly Sprite Face, Second, Third, Fourth;
        public int FaceCount => Fourth != null ? 4 : Third != null ? 3 : Second != null ? 2 : 1;
        public readonly Color Accent;
        public readonly float InDuration, HoldDuration, OutDuration;
        public readonly float FaceDelay, BreathScale, FlashDuration;
        /// <summary>처음부터 자리를 잡고 있는 앞쪽 얼굴 수. 연쇄 합류처럼 새 얼굴만 들어올 때 쓴다.</summary>
        public readonly int SettledFaces;

        public FaceStripRequest(Sprite face, Color accent, float inDuration, float holdDuration,
            float outDuration, float faceDelay, float breathScale, float flashDuration,
            Sprite second = null, Sprite third = null, Sprite fourth = null, int settledFaces = 0)
        {
            Face = face;
            Second = second;
            Third = second != null ? third : null;
            Fourth = Third != null ? fourth : null;
            Accent = accent;
            InDuration = Mathf.Max(0f, inDuration);
            HoldDuration = Mathf.Max(0f, holdDuration);
            OutDuration = Mathf.Max(0f, outDuration);
            FaceDelay = Mathf.Clamp(faceDelay, 0f, InDuration);
            BreathScale = Mathf.Clamp(breathScale, 0f, 0.02f);
            FlashDuration = Mathf.Clamp(flashDuration, 0f, HoldDuration);
            SettledFaces = 0;
            SettledFaces = Mathf.Clamp(settledFaces, 0, FaceCount - 1);
        }

        /// <summary>얼굴 칸이 들어오기 시작하는 시각. 자리 잡은 얼굴은 0, 새 얼굴은 한 박자씩 늦게 들어온다.</summary>
        public float EntryDelay(int index) => SettledFaces > 0
            ? (index < SettledFaces ? 0f : (index - SettledFaces + 1) * FaceDelay)
            : index * FaceDelay;

        public float LastEntryDelay => EntryDelay(FaceCount - 1);
    }

    /// <summary>표시 전용 패널을 교체하고 발급한 소유 토큰으로만 정리한다.</summary>
    public interface IFaceStripPresenter : IGameService
    {
        long Show(FaceStripRequest request);
        void Hide(long token);
    }
}
