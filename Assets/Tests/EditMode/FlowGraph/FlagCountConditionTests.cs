using System;
using System.Collections.Generic;
using NUnit.Framework;
using UPlayGround.Manager;

namespace UPlayGround.FlowGraph.Tests
{
    /// <summary>여러 지역 공적 플래그 중 일정 수 이상이 켜졌는지 판정하는 조건을 검사한다.</summary>
    public sealed class FlagCountConditionTests
    {
        private FlagStub _flags;
        private IGlobalFlagService _previous;

        [SetUp]
        public void SetUp()
        {
            // 이미 등록된 실제 서비스가 있으면 잠시 내리고, 테스트가 끝나면 되돌린다.
            _previous = Svc.Flags;
            if (_previous != null)
                Services.Unregister(_previous);
            _flags = new FlagStub();
            Services.Register(_flags);
        }

        [TearDown]
        public void TearDown()
        {
            Services.Unregister(_flags);
            if (_previous != null)
                Services.Register(_previous);
        }

        private static FlagCountCondition Condition(int min, params string[] keys)
            => new FlagCountCondition { flagKeys = keys, minCount = min };

        [Test]
        public void 켜진_플래그가_최소_개수_이상일_때만_참이다()
        {
            FlagCountCondition twoOfFour = Condition(2, "fame.a", "fame.b", "fame.c", "fame.d");

            Assert.IsFalse(twoOfFour.Evaluate(null));
            _flags.SetFlag("fame.a", true);
            Assert.IsFalse(twoOfFour.Evaluate(null), "한 곳");
            _flags.SetFlag("fame.c", true);
            Assert.IsTrue(twoOfFour.Evaluate(null), "두 곳");
            _flags.SetFlag("fame.d", true);
            Assert.IsTrue(twoOfFour.Evaluate(null), "세 곳도 참");
        }

        [Test]
        public void 같은_키를_중복해도_한_번만_센다()
        {
            _flags.SetFlag("fame.a", true);

            Assert.IsFalse(Condition(2, "fame.a", "fame.a").Evaluate(null));
            Assert.IsTrue(Condition(1, "fame.a", "fame.a").Evaluate(null));
        }

        [Test]
        public void 키가_없거나_빈_문자열이면_세지_않고_거짓이다()
        {
            _flags.SetFlag("fame.a", true);

            Assert.IsFalse(Condition(1).Evaluate(null));
            Assert.IsFalse(Condition(1, "", null).Evaluate(null));
            Assert.IsTrue(Condition(1, "", "fame.a").Evaluate(null));
        }

        private sealed class FlagStub : IGlobalFlagService
        {
            private readonly Dictionary<string, bool> _values = new();
            public event Action<string, bool> OnFlagChanged;
            public event Action OnFlagsReloaded { add { } remove { } }
            public bool GetFlag(string key) => key != null && _values.TryGetValue(key, out bool value) && value;
            public void SetFlag(string key, bool value) { _values[key] = value; OnFlagChanged?.Invoke(key, value); }
        }
    }
}
