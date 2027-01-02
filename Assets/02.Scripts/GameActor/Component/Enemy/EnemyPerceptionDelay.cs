using System;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>적이 읽는 플레이어의 즉시 행동.</summary>
    [Flags]
    public enum PlayerReadFlags
    {
        None = 0,
        Attacking = 1 << 0,
        Guarding = 1 << 1,
        Staggered = 1 << 2,
        Recovering = 1 << 3,
        CastingOrCharging = 1 << 4
    }

    /// <summary>
    /// 플레이어의 행동 변화를 정해진 시간 뒤에 알아차리게 한다.
    /// 변화마다 따로 늦추고 순서를 지키므로, 반응 시간보다 짧은 행동도 사라지지 않는다.
    /// </summary>
    public sealed class EnemyPerceptionDelay
    {
        private const int Capacity = 8;
        private readonly PlayerReadFlags[] _flags = new PlayerReadFlags[Capacity];
        private readonly float[] _dueTimes = new float[Capacity];
        private int _head;
        private int _count;
        private PlayerReadFlags _latest;

        /// <summary>지금 알아차리고 있는 행동.</summary>
        public PlayerReadFlags Perceived { get; private set; }

        /// <summary>대상이 바뀌면 지난 대상의 기록을 버리고 현재 모습부터 읽는다.</summary>
        public void Reset(PlayerReadFlags current = PlayerReadFlags.None)
        {
            _head = _count = 0;
            _latest = Perceived = current;
        }

        /// <summary>실제 행동을 관찰하고, 알아차릴 시각이 된 변화를 반영한다.</summary>
        public void Observe(PlayerReadFlags actual, float now, float delay)
        {
            if (actual != _latest)
            {
                _latest = actual;
                float due = now + Mathf.Max(0f, delay);
                if (_count > 0) due = Mathf.Max(due, _dueTimes[IndexOf(_count - 1)]);
                // 가득 차면 가장 최근 기록을 지금 모습으로 바꿔 마지막 상태만은 놓치지 않는다.
                if (_count < Capacity) _count++;
                int index = IndexOf(_count - 1);
                _flags[index] = actual;
                _dueTimes[index] = due;
            }

            while (_count > 0 && _dueTimes[_head] <= now)
            {
                Perceived = _flags[_head];
                _head = (_head + 1) % Capacity;
                _count--;
            }
        }

        private int IndexOf(int offset) => (_head + offset) % Capacity;
    }
}
