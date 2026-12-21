using System;

namespace UPlayGround.Core.Input
{
    /// <summary>상호작용 버튼 하나를 두고 경쟁하는 행동 종류.</summary>
    public enum ContextActionKind
    {
        None,
        Break,
        Revive,
        Pickup,
        Interact,
        LinkBreak,
    }

    /// <summary>행동 순서와 예외 수치. 파티 설정에서 조정한다.</summary>
    [Serializable]
    public sealed class ContextActionRules
    {
        /// <summary>앞에 있을수록 우선한다.</summary>
        public ContextActionKind[] order =
        {
            ContextActionKind.Break, ContextActionKind.Revive, ContextActionKind.LinkBreak, ContextActionKind.Interact, ContextActionKind.Pickup,
        };
        /// <summary>전멸 유예 잔량(0~1)이 이 값보다 적으면 구조가 가장 앞선다.</summary>
        public float crisisReviveThreshold = .35f;
        /// <summary>보이던 행동이 사라진 뒤 낮은 순위로 바꾸기까지 기다리는 시간(초).</summary>
        public float fallbackDelay = .15f;
    }

    /// <summary>
    /// 후보 중 하나를 고른다. 누른 순간 보이던 행동이 버튼을 뗄 때까지 소유해
    /// 한 번의 입력이 두 행동에 쓰이지 않게 한다.
    /// </summary>
    public sealed class ContextActionSelector
    {
        private ContextActionKind _owner;
        private bool _wasHeld;
        private float _missingTime;

        public ContextActionKind Current { get; private set; }

        public static int Bit(ContextActionKind kind) => 1 << (int)kind;

        public void Reset()
        {
            Current = _owner = ContextActionKind.None;
            _wasHeld = false;
            _missingTime = 0f;
        }

        public ContextActionKind Update(int available, bool held, float crisisRemaining, float deltaTime,
            ContextActionRules rules)
        {
            if (!held) _owner = ContextActionKind.None;
            else if (!_wasHeld) _owner = Current;
            _wasHeld = held;

            if (_owner != ContextActionKind.None)
                return Current = Has(available, _owner) ? _owner : ContextActionKind.None;

            ContextActionKind pick = Pick(available, crisisRemaining, rules);
            bool lost = Current != ContextActionKind.None && !Has(available, Current);
            if (lost && Rank(pick, rules) > Rank(Current, rules))
            {
                _missingTime += deltaTime;
                if (_missingTime < rules.fallbackDelay) return Current;
            }
            _missingTime = 0f;
            // 누른 채 다가가 생긴 행동도 뗄 때까지 지킨다.
            if (held) _owner = pick;
            return Current = pick;
        }

        private static bool Has(int available, ContextActionKind kind) => (available & Bit(kind)) != 0;

        private static ContextActionKind Pick(int available, float crisisRemaining, ContextActionRules rules)
        {
            if (crisisRemaining < rules.crisisReviveThreshold && Has(available, ContextActionKind.Revive))
                return ContextActionKind.Revive;
            foreach (ContextActionKind kind in rules.order)
                if (Has(available, kind)) return kind;
            return ContextActionKind.None;
        }

        private static int Rank(ContextActionKind kind, ContextActionRules rules)
        {
            int rank = Array.IndexOf(rules.order, kind);
            return rank < 0 ? int.MaxValue : rank;
        }
    }
}
