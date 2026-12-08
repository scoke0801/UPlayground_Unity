using UnityEngine;
using UPlayGround.Data.Ability;

namespace UPlayGround.Components
{
    /// <summary>
    /// 이 오브젝트와 하위의 <see cref="FootstepWaterSurface"/>에 발이 잠기면 부여할 Effect를 지정한다.
    /// 지속 시간과 수치는 Effect 에셋이 소유하며, 잠겨 있는 동안 다시 적용해 갱신한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaterSurfaceEffectSource : MonoBehaviour
    {
        [SerializeField] private GameplayEffectSO _effect;

        public GameplayEffectSO Effect => _effect;
    }
}
