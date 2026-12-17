using UnityEngine;

namespace UPlayGround.Manager
{
    /// <summary>
    /// 호송 대상 액터가 구현하는 계약. 흐름 그래프는 구현 모듈을 참조하지 않고 이 계약으로 호송을 시작·종료한다.
    /// 구현은 실패하지 않는 호송을 지켜야 한다: 대상이 쓰러져도 호송이 끝나지 않고, 플레이어가 멀어지면 출발 지점으로 복귀한다.
    /// </summary>
    public interface IEscortFollower
    {
        bool IsEscorting { get; }

        /// <summary>leader를 따라가기 시작한다. 출발 지점은 이 호출 시점의 위치다.</summary>
        void BeginEscort(Transform leader);

        /// <summary>호송을 끝내고 원래 행동으로 돌아간다.</summary>
        void EndEscort();
    }
}
