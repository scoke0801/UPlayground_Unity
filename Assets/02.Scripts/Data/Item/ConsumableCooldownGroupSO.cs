using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Data.Item
{
    /// <summary>같은 에셋을 참조하는 소모품이 재사용 대기시간을 공유한다.</summary>
    [CreateAssetMenu(fileName = "ConsumableCooldownGroup", menuName = "UPlayGround/아이템/소모품 대기시간 계열")]
    public sealed class ConsumableCooldownGroupSO : ScriptableObject
    {
        [Min(0f)] public float duration;
    }

    /// <summary>인벤토리별 대기 상태. 에셋에는 실행 중인 타이머를 쓰지 않는다.</summary>
    public sealed class ConsumableCooldowns
    {
        private readonly Dictionary<(ConsumableCooldownGroupSO group, int itemId), (float end, float duration)> _active = new();

        private static (ConsumableCooldownGroupSO, int) Key(ConsumableSO item) =>
            item.cooldownGroup != null ? (item.cooldownGroup, 0) : (null, item.itemId);

        /// <summary>효과 적용과 차감이 모두 성공한 시각부터 대기를 시작한다.</summary>
        public void Start(ConsumableSO item, float now)
        {
            float duration = item.cooldownGroup != null ? item.cooldownGroup.duration : item.cooldownDuration;
            var key = Key(item);
            if (duration > 0f)
                _active[key] = (now + duration, duration);
            else
                _active.Remove(key);
        }

        /// <summary>사용 판정과 표시가 같은 종료 시각을 사용한다.</summary>
        public bool TryGet(ConsumableSO item, float now, out float remaining, out float duration)
        {
            remaining = duration = 0f;
            if (item == null || _active.Count == 0) return false;
            var key = Key(item);
            if (!_active.TryGetValue(key, out var state)) return false;
            if (state.end <= now)
            {
                _active.Remove(key);
                return false;
            }

            remaining = state.end - now;
            duration = state.duration;
            return true;
        }

        /// <summary>인벤토리 초기화 시 모든 계열의 대기를 해제한다.</summary>
        public void Clear() => _active.Clear();
    }
}
