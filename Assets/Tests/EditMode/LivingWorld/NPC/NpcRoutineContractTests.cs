using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace UPlayGround.Core.Tests
{
    /// <summary>공용 asmdef를 변경하지 않고 실제 C 컴포넌트의 점유·중단·환경 입력 계약을 검사한다.</summary>
    public sealed class NpcRoutineContractTests
    {
        private readonly List<object> _objects = new();
        private readonly List<object> _points = new();
        private static Type GameObjectType => Type.GetType("UnityEngine.GameObject, UnityEngine.CoreModule", true);
        private static Type ObjectType => Type.GetType("UnityEngine.Object, UnityEngine.CoreModule", true);
        private static Type ActorType(string name) => Type.GetType("UPlayGround.Components.LivingWorld." + name + ", UPlayGround.Actor", true);
        private static object Call(object target, string method, params object[] args)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(target, args);
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(target, value);
        private static object Get(object target, string field)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

        private object CreateObject()
        {
            object go = Activator.CreateInstance(GameObjectType, new object[] { "C 계약 검사" });
            _objects.Add(go);
            return go;
        }

        private object Add(string name, out object go)
        {
            go = CreateObject();
            object component = GameObjectType.GetMethod("AddComponent", new[] { typeof(Type) }).Invoke(go, new object[] { ActorType(name) });
            // ExecuteAlways가 아닌 런타임 수명주기는 EditMode에서 명시 호출한다. 실제 호출은 PlayMode 회귀로 구별한다.
            if (name == "NpcWorkPoint") { Call(component, "OnEnable"); _points.Add(component); }
            return component;
        }

        private object Point(string map = "test.map", string id = "test.point")
        {
            object point = Add("NpcWorkPoint", out _);
            Set(point, "_mapId", map);
            Set(point, "_pointId", id);
            return point;
        }

        private object Routine()
        {
            object routine = Add("NpcRoutine", out _);
            Set(routine, "_mapId", "test.map");
            return routine;
        }

        private static bool Reserve(object point, object owner, out ulong token)
        {
            object[] args = { owner, 0UL };
            bool success = (bool)Call(point, "TryReserve", args);
            token = (ulong)args[1];
            return success;
        }

        [TearDown]
        public void TearDown()
        {
            MethodInfo destroy = ObjectType.GetMethod("DestroyImmediate", new[] { ObjectType, typeof(bool) });
            for (int i = 0; i < _points.Count; i++) Call(_points[i], "OnDisable");
            _points.Clear();
            for (int i = _objects.Count - 1; i >= 0; i--) destroy.Invoke(null, new[] { _objects[i], (object)false });
            _objects.Clear();
        }

        [Test]
        public void 같은_근무시각으로_다음날_건너뛰어도_이전_예약을_해제한다()
        {
            object routine = Routine(), point = Point();
            Call(routine, "OnMinuteChanged", 3, 600f);
            Assert.IsTrue(Reserve(point, routine, out ulong token));
            var step = Activator.CreateInstance(ActorType("NpcRoutine+Step"));
            Set(step, "point", point);
            Set(routine, "_activeStep", step);
            Set(routine, "_reservation", token);
            Call(routine, "OnMinuteChanged", 4, 600f);
            Assert.IsTrue(Reserve(point, CreateObject(), out _));
        }

        [Test]
        public void 같은_근무시간대_건너뛰기는_경과_재계산을_예약한다()
        {
            object routine = Routine();
            Call(routine, "OnMinuteChanged", 3, 600f);
            Call(routine, "OnMinuteChanged", 3, 601f);
            Assert.IsFalse((bool)Get(routine, "_resumePending"));
            Call(routine, "OnMinuteChanged", 3, 860f);
            Assert.IsTrue((bool)Get(routine, "_resumePending"));
        }

        [Test]
        public void 식사_시각은_가구마다_일관되고_근무_안에_있다()
        {
            var method = ActorType("NpcRoutine").GetMethod("BreakStart", BindingFlags.Static | BindingFlags.NonPublic);
            int Start(string key) => (int)method.Invoke(null, new object[] { 360, 1080, 30, key });
            var slots = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                string key = "house." + i;
                int minute = Start(key);
                Assert.That(minute, Is.InRange(690, 750));
                Assert.AreEqual(minute, Start(key));
                slots.Add(minute);
            }
            Assert.Greater(slots.Count, 30);
        }

        [Test]
        public void 최초_위험_대피는_기존_근무_재시도와_중복_상태종료를_기다리지_않는다()
        {
            object routine = Routine();
            Set(routine, "_retryAt", float.MaxValue);
            Call(routine, "SetLocalAlarm", true);
            Call(routine, "CancelRoutine");
            Assert.Zero((float)routine.GetType().GetProperty("RetryIn").GetValue(routine));
            Set(routine, "_retryAt", float.MaxValue);
            Call(routine, "SetLocalAlarm", true);
            Assert.AreEqual(float.MaxValue, Get(routine, "_retryAt"));
        }

        [TestCase(600, 603, true, 2.2f, false)]
        [TestCase(600, 604, true, 2.2f, true)]
        [TestCase(600, 599, true, 2.2f, true)]
        [TestCase(1439, 0, false, 1f, true)]
        public void 프레임_경과와_시각_도약을_구분한다(int before, int now, bool sameDay, float elapsed, bool expected)
        {
            var method = ActorType("NpcRoutine").GetMethod("IsClockJump", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { before, now, sameDay, elapsed }));
        }

        [Test]
        public void 국소_전투가_끝나도_별도_위험은_유지한다()
        {
            object routine = Routine();
            Call(routine, "SetLocalAlarm", true);
            Call(routine, "SetRiskActive", true);
            Call(routine, "SetLocalAlarm", false);
            Assert.IsTrue((bool)Get(routine, "_isRiskActive"));
            Call(routine, "SetRiskActive", false);
            Assert.IsFalse((bool)Get(routine, "_isRiskActive"));
        }

        [Test]
        public void 휴식점_접근에_실패하면_근무_재시도를_허용한다()
        {
            object routine = Routine();
            Set(routine, "_useRest", true);
            Set(routine, "_activeStep", Get(routine, "_rest"));
            Call(routine, "ReportBlocked");
            Assert.IsFalse((bool)Get(routine, "_useRest"));
        }

        [Test]
        public void 미준비_일과는_배회를_막지_않고_준비된_일과는_재시도_중에도_소유한다()
        {
            object routine = Routine();
            var hasMovementControl = routine.GetType().GetProperty("HasMovementControl");
            Assert.IsFalse((bool)hasMovementControl.GetValue(routine));
            Call(routine, "SetPlacementReady", true);
            Assert.IsTrue((bool)hasMovementControl.GetValue(routine));
            // 서비스 미연결이나 예약 재시도로 CanRun이 false여도 배회가 일과를 가로채면 안 된다.
            Assert.IsFalse((bool)routine.GetType().GetProperty("CanRun").GetValue(routine));
            Call(routine, "CancelRoutine");
            Assert.IsTrue((bool)hasMovementControl.GetValue(routine));
            Call(routine, "SetPlacementReady", false);
            Assert.IsFalse((bool)hasMovementControl.GetValue(routine));
        }

        [Test]
        public void 비활성_일과는_준비되어_있어도_배회를_막지_않는다()
        {
            object routine = Routine();
            Call(routine, "SetPlacementReady", true);
            routine.GetType().GetProperty("enabled").SetValue(routine, false);
            Assert.IsFalse((bool)routine.GetType().GetProperty("HasMovementControl").GetValue(routine));
        }

        [Test]
        public void 자리_경쟁과_다른_소유자의_해제를_거부한다()
        {
            object point = Point(), first = CreateObject(), second = CreateObject();
            Assert.IsTrue(Reserve(point, first, out ulong token));
            Assert.IsFalse(Reserve(point, second, out _));
            Call(point, "Release", second, token);
            Assert.IsTrue((bool)Call(point, "IsOwnedBy", first, token));
        }

        [Test]
        public void 늦은_해제와_완료는_다음_실행을_건드리지_못한다()
        {
            object point = Point(), owner = CreateObject();
            Assert.IsTrue(Reserve(point, owner, out ulong oldToken));
            Call(point, "Release", owner, oldToken);
            Assert.IsTrue(Reserve(point, owner, out ulong newToken));
            Call(point, "Release", owner, oldToken);
            Assert.IsFalse((bool)Call(point, "IsOwnedBy", owner, oldToken));
            Assert.IsTrue((bool)Call(point, "IsOwnedBy", owner, newToken));
        }

        [Test]
        public void 같은_맵의_중복_ID는_양쪽_예약을_막고_다른_맵은_허용한다()
        {
            object first = Point(), duplicate = Point(), otherMap = Point("other.map"), owner = CreateObject();
            Assert.IsFalse(Reserve(first, owner, out _));
            Assert.IsFalse(Reserve(duplicate, owner, out _));
            Assert.IsTrue(Reserve(otherMap, owner, out _));
        }

        [Test]
        public void 작업점_비활성화와_재활성화는_옛_토큰을_무효화한다()
        {
            object point = Add("NpcWorkPoint", out object go), owner = CreateObject();
            Set(point, "_mapId", "test.map"); Set(point, "_pointId", "test.point");
            Assert.IsTrue(Reserve(point, owner, out ulong token));
            Call(go, "SetActive", false);
            Call(point, "OnDisable");
            Call(go, "SetActive", true);
            Call(point, "OnEnable");
            Assert.IsFalse((bool)Call(point, "IsOwnedBy", owner, token));
            Assert.IsTrue(Reserve(point, owner, out _));
        }

        [Test]
        public void 일과_취소와_비활성화는_예약을_멱등_해제한다()
        {
            object routine = Routine(), point = Point();
            object step = Activator.CreateInstance(ActorType("NpcRoutine").GetNestedType("Step"));
            Set(step, "point", point);
            Assert.IsTrue((bool)Call(routine, "TryReserve", step));
            Call(routine, "CancelRoutine"); Call(routine, "CancelRoutine");
            Assert.IsTrue(Reserve(point, CreateObject(), out _));
        }

        [Test]
        public void 필요한_소품_소켓이_없으면_예약하기_전에_실패한다()
        {
            object routine = Routine(), point = Point();
            Set(point, "_heldPropPrefab", CreateObject());
            object step = Activator.CreateInstance(ActorType("NpcRoutine").GetNestedType("Step"));
            Set(step, "point", point);
            Assert.IsFalse((bool)Call(routine, "TryReserve", step));
            Assert.IsTrue(Reserve(point, CreateObject(), out _));
        }

        [Test]
        public void 다른_맵과_이전_환경_생산자의_늦은_입력을_무시한다()
        {
            object routine = Routine(), first = new object(), second = new object();
            Call(routine, "BindEnvironment", first);
            Assert.IsFalse((bool)Call(routine, "ApplyEnvironment", first, "other.map", 1L, true, true));
            Assert.IsTrue((bool)Call(routine, "ApplyEnvironment", first, "test.map", 100L, true, true));
            Call(routine, "BindEnvironment", second);
            Assert.IsFalse((bool)Call(routine, "ApplyEnvironment", first, "test.map", 101L, true, false));
            Call(routine, "ReleaseEnvironment", first);
            Assert.IsTrue((bool)Call(routine, "ApplyEnvironment", second, "test.map", 1L, true, false));
            Assert.IsFalse((bool)Get(routine, "_needsShelter"));
        }

        [Test]
        public void 환경_미준비와_과거_revision은_현재_안전_상태를_유지한다()
        {
            object routine = Routine(), producer = new object();
            Call(routine, "BindEnvironment", producer);
            Call(routine, "ApplyEnvironment", producer, "test.map", 1L, true, true);
            Assert.IsTrue((bool)Call(routine, "ApplyEnvironment", producer, "test.map", 2L, false, false));
            Assert.IsTrue((bool)Get(routine, "_needsShelter"));
            Assert.IsFalse((bool)Call(routine, "ApplyEnvironment", producer, "test.map", 1L, true, false));
            Assert.IsTrue((bool)Call(routine, "ApplyEnvironment", producer, "test.map", 3L, true, false));
        }

        [TestCase(359f, 3)] [TestCase(360f, 0)] [TestCase(540f, 1)]
        [TestCase(1080f, 2)] [TestCase(1320f, 3)]
        public void 시간대_변경은_일과_커서를_재평가한다(float minute, int period)
        {
            object routine = Routine();
            Set(routine, "_cursor", 1);
            Call(routine, "OnMinuteChanged", 1, minute);
            Assert.AreEqual(period, Get(routine, "_period"));
            Assert.AreEqual(0, Get(routine, "_cursor"));
        }

        [Test]
        public void 로드는_예약을_비우고_환경_생산자의_최신_상태를_보존한다()
        {
            object routine = Routine(), point = Point(), producer = new object();
            object step = Activator.CreateInstance(ActorType("NpcRoutine").GetNestedType("Step"));
            Set(step, "point", point);
            Call(routine, "BindEnvironment", producer);
            Call(routine, "ApplyEnvironment", producer, "test.map", 4L, true, true);
            Assert.IsTrue((bool)Call(routine, "TryReserve", step));
            Call(routine, "OnFlagsReloaded");
            Assert.IsTrue((bool)Get(routine, "_needsShelter"));
            Assert.IsTrue(Reserve(point, CreateObject(), out _));
            Assert.AreEqual(0, Get(routine, "_cursor"));
        }
    }
}
