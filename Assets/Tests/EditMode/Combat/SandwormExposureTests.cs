using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Event;

namespace UPlayGround.Combat.Tests
{
    public sealed class SandwormExposureTests
    {
        private const string Prefab = "Assets/03.Prefabs/Actor/Monster/Monster_Sandworm.prefab";
        private const string Data = "Assets/10.Datas/Actor/Enemy/Sandworm/Sandworm_";
        private GameObject _root;
        private MonsterActor _actor;
        private BurrowExposure _exposure;
        private MotionEventExecutor _executor;
        private Collider _neck;
        private GameObject _cue;
        private GameObject _sand;
        private Renderer _body;
        private GameObject _terrain;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_terrain != null) Object.DestroyImmediate(_terrain);
        }

        [TestCase("평지", true)]
        [TestCase("낭떠러지", false)]
        [TestCase("단차", false)]
        [TestCase("벽", false)]
        [TestCase("경사", true)]
        public void BreachRequiresSupportedClearFootprint(string terrain, bool valid)
        {
            CreateActor(true);
            _root.layer = LayerMask.NameToLayer("Enemy");
            _root.transform.position = new Vector3(20000f, 100f, 20000f);
            var combat = _root.AddComponent<EnemyCombat>();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(EnemyCombat).GetField("_attackOrigin", fields).SetValue(combat, _root.transform);
            typeof(EnemyCombat).GetField("_burrowExposure", fields).SetValue(combat, _exposure);
            _terrain = new GameObject("출현 지형");
            _terrain.transform.position = _root.transform.position;
            if (terrain == "낭떠러지" || terrain == "단차")
            {
                // 앞쪽 반원에서만 땅이 끊긴다. 중앙 한 점만 검사하면 통과하는 배치다.
                GroundBox(new Vector3(0f, -0.5f, -2f), new Vector3(12f, 1f, 10f));
                if (terrain == "단차")
                    GroundBox(new Vector3(0f, -2f, 5f), new Vector3(12f, 1f, 4f));
            }
            else
            {
                var floor = GroundBox(new Vector3(0f, -0.5f, 0f), new Vector3(12f, 1f, 12f));
                if (terrain == "경사") floor.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                if (terrain == "벽") GroundBox(new Vector3(1f, 1.5f, 1.85f), new Vector3(0.15f, 3f, 1f));
            }
            Physics.SyncTransforms();
            var payload = AssetDatabase.LoadMainAssetAtPath("Assets/10.Datas/Actor/Enemy/Sandworm/Payload_Sandworm_Breach.asset");
            object skill = payload.GetType().GetField("attackInfo", fields | BindingFlags.Public).GetValue(payload);
            Assert.That(Invoke(combat, "HasBreachSpace", skill, false), Is.EqualTo(valid));
            Assert.That(Invoke(combat, "HasBreachSpace", skill, true), Is.EqualTo(valid));
        }

        private GameObject GroundBox(Vector3 position, Vector3 size)
        {
            var box = new GameObject("검사 바닥");
            box.layer = LayerMask.NameToLayer("Ground");
            box.transform.SetParent(_terrain.transform, false);
            box.transform.localPosition = position;
            box.AddComponent<BoxCollider>().size = size;
            return box;
        }

        [TestCase(45, true, false)]
        [TestCase(92, false, false)]
        [TestCase(92, true, true)]
        public void OnlyLateStrongHitHoldsBaseUntilStaggerFinishes(int frame, bool strong, bool hold)
        {
            CreateActor(true);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var model = Object.Instantiate(prefab, _root.transform);
            var animator = model.GetComponent<ActorAnimator>();
            Invoke(animator, "Awake");
            animator.Init(_actor);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameActor).GetField("_animator", fields).SetValue(_actor, animator);
            typeof(ActorAnimator).GetField("_eventExecutor", fields).SetValue(animator, null);
            var cycle = AssetDatabase.LoadAssetAtPath<MotionSetAsset>($"{Data}Breach_Cycle.asset");
            var play = typeof(ActorAnimator).GetMethod("PlayMotion", new[] { typeof(MotionSetAsset), typeof(float), typeof(int) });
            Assert.That(play.Invoke(animator, new object[] { cycle, 0f, 0 }), Is.Not.Null);
            Invoke(animator, "SeekCurrentMotionSetTime", frame / 30f, 0);
            PlayWindows("Breach_Cycle");
            CheckExposureAt(frame, true);
            Invoke(_exposure, "PlayReaction", strong);
            Assert.That(animator.CaptureDebugSnapshot().IsFrozen, Is.EqualTo(hold));
            if (hold)
            {
                float duration = AssetDatabase.LoadAssetAtPath<MotionSetAsset>($"{Data}Stagger_Exposed.asset").motionSet.TotalDuration;
                Assert.That(duration, Is.GreaterThanOrEqualTo(20f / 30f - 0.001f));
                var timer = typeof(ActorAnimator).GetField("_freezeTimer", fields);
                Assert.That((float)timer.GetValue(animator), Is.EqualTo(duration - 1f / 30f).Within(0.001f));
                timer.SetValue(animator, 0.1f);
                Invoke(_exposure, "PlayReaction", true);
                Assert.That((float)timer.GetValue(animator), Is.EqualTo(0.1f));
            }
            _executor.Stop();
            Assert.That(_neck.enabled, Is.False);
            Assert.That(animator.CaptureDebugSnapshot().IsFrozen, Is.False);
        }

        [Test]
        public void PrefabBindsNeckCueAndBody()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            Assert.That(prefab, Is.Not.Null);
            var exposure = prefab.GetComponent<BurrowExposure>();
            Assert.That(exposure, Is.Not.Null);
            using var fields = new SerializedObject(exposure);
            var neck = (Collider)fields.FindProperty("_neckHurtbox").objectReferenceValue;
            var cue = (GameObject)fields.FindProperty("_travelCue").objectReferenceValue;
            Assert.That(neck, Is.Not.Null);
            Assert.That(neck.transform.IsChildOf(prefab.transform), Is.True);
            Assert.That(neck.transform, Is.Not.EqualTo(prefab.transform));
            Assert.That(neck.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Enemy")));
            Assert.That(neck.isTrigger, Is.True);
            Assert.That(cue, Is.Not.Null);
            Assert.That(cue.transform.IsChildOf(prefab.transform), Is.True);
            var bodies = fields.FindProperty("_bodyRenderers");
            Assert.That(bodies.arraySize, Is.Positive);
            for (int i = 0; i < bodies.arraySize; i++)
            {
                var body = (Renderer)bodies.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(body, Is.Not.Null);
                Assert.That(body.transform.IsChildOf(cue.transform), Is.False);
            }
        }

        [Test]
        public void RecoveryStartsAt45AndClosesAt93()
        {
            CreateActor(true);
            PlayWindows("Breach_Cycle");
            Assert.That(CombatHitDetector.ResolveDamageable(_root.GetComponent<Collider>()), Is.Null);
            Assert.That(CombatHitDetector.ResolveDamageable(_neck), Is.SameAs(_actor));
            CheckExposureAt(44, false);
            CheckExposureAt(45, true);
            CheckExposureAt(92, true);
            CheckExposureAt(93, false);
        }

        [Test]
        public void InterruptClosesCueAndHurtboxBeforeNextCycle()
        {
            CreateActor(true);
            PlayWindows("Burrow_Travel");
            _executor.UpdateTime(0f);
            Assert.That(_cue.activeSelf, Is.True);
            _executor.Stop();
            Assert.That(_cue.activeSelf, Is.False);
            PlayWindows("Breach_Cycle");
            CheckExposureAt(60, true);
            Assert.That(_sand.activeSelf, Is.True);
            _executor.Stop();
            Assert.That(_sand.activeSelf, Is.False);
            Assert.That(_actor.CanTakeDamage(), Is.False);
            Assert.That(_neck.enabled, Is.False);
            PlayWindows("Breach_Cycle");
            CheckExposureAt(0, false);
            CheckExposureAt(45, true);
        }

        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        [TestCase(20, false)]
        [TestCase(60, false)]
        public void DeathVisibilityFollowsSurfaceAtInterruption(int frame, bool hidden)
        {
            CreateActor(true);
            PlayWindows("Breach_Cycle");
            _executor.UpdateTime(frame / 30f);
            Assert.That(_sand.activeSelf, Is.True);
            // 보상·월드 기록이 없는 EditMode에서 사망 전환 직전의 컴포넌트 진입점을 호출한다.
            Invoke(_exposure, "HandleDeath");
            _executor.Stop();
            Assert.That(_body.forceRenderingOff, Is.EqualTo(hidden));
            Assert.That(_neck.enabled, Is.False);
            Assert.That(_cue.activeSelf, Is.False);
            Assert.That(_sand.activeSelf, Is.False);
            Invoke(_exposure, "OnEnable");
            Assert.That(_body.forceRenderingOff, Is.False);
            Assert.That(_actor.CanTakeDamage(), Is.False);
        }

        [Test]
        public void SandStartsBeforeSurfaceAndRestoresAuthoredPoseOnReuse()
        {
            CreateActor(true);
            _root.layer = LayerMask.NameToLayer("Enemy");
            _root.transform.position = new Vector3(20000f, 100f, 20000f);
            _terrain = new GameObject("모래 효과 지면");
            _terrain.transform.position = _root.transform.position;
            var floor = GroundBox(Vector3.down * 0.5f, new Vector3(12f, 1f, 12f));
            floor.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            Vector3 local = new Vector3(0.2f, 0.7f, 1.85f);
            Quaternion rotation = Quaternion.Euler(0f, 15f, 0f);
            Transform sand = _sand.transform;
            sand.SetLocalPositionAndRotation(local, rotation);
            Physics.SyncTransforms();
            for (int cycle = 0; cycle < 2; cycle++)
            {
                PlayWindows("Breach_Cycle");
                Assert.That(_sand.activeSelf, Is.False);
                _executor.UpdateTime(0f);
                Assert.That(_sand.activeSelf, Is.True);
                _executor.UpdateTime(6f / 30f);
                Assert.That(_sand.activeSelf, Is.True);
                Assert.That(Vector3.Angle(sand.up, floor.transform.up), Is.LessThan(0.1f));
                Vector3 top = floor.transform.TransformPoint(Vector3.up * 0.5f);
                Assert.That(Mathf.Abs(Vector3.Dot(sand.position - top, floor.transform.up)), Is.LessThan(0.01f));
                if (cycle == 0)
                {
                    _executor.UpdateTime(105f / 30f);
                    Assert.That(_sand.activeSelf, Is.True);
                    _executor.UpdateTime(106f / 30f);
                }
                else Invoke(_exposure, "OnDisable");
                Assert.That(_sand.activeSelf, Is.False);
                Assert.That(sand.parent, Is.EqualTo(_root.transform));
                Assert.That(Vector3.Distance(sand.localPosition, local), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(sand.localRotation, rotation), Is.LessThan(0.01f));
                _executor.Stop();
                Invoke(_exposure, "OnEnable");
            }
        }

        [Test]
        public void OrdinaryMonsterStillReceivesHitsOnRoot()
        {
            CreateActor(false);
            Assert.That(CombatHitDetector.ResolveDamageable(_root.GetComponent<Collider>()), Is.SameAs(_actor));
            Assert.That(_actor.CanTakeDamage(), Is.True);
            _actor.SetInvincible(true);
            Assert.That(_actor.CanTakeDamage(), Is.False);
        }

        private void CheckExposureAt(int frame, bool expected)
        {
            _executor.UpdateTime(frame / 30f);
            Assert.That(_neck.enabled, Is.EqualTo(expected), $"F{frame} 목");
            Assert.That(_actor.CanTakeDamage(), Is.EqualTo(expected), $"F{frame} 피해");
        }

        private void CreateActor(bool burrows)
        {
            _root = new GameObject("피격 검사");
            _root.AddComponent<CapsuleCollider>();
            _actor = _root.AddComponent<MonsterActor>();
            if (burrows)
            {
                _exposure = _root.AddComponent<BurrowExposure>();
                _neck = Child("목").AddComponent<SphereCollider>();
                _neck.isTrigger = true;
                _body = Child("몸통").AddComponent<MeshRenderer>();
                _cue = Child("모래");
                _sand = Child("출현 모래");
                using var fields = new SerializedObject(_exposure);
                fields.FindProperty("_neckHurtbox").objectReferenceValue = _neck;
                fields.FindProperty("_travelCue").objectReferenceValue = _cue;
                fields.FindProperty("_breachSand").objectReferenceValue = _sand;
                var bodies = fields.FindProperty("_bodyRenderers");
                bodies.arraySize = 1;
                bodies.GetArrayElementAtIndex(0).objectReferenceValue = _body;
                fields.ApplyModifiedPropertiesWithoutUndo();
                _executor = _root.AddComponent<MotionEventExecutor>();
                _executor.SetTargetObject(_root);
            }
            Invoke(_actor, "Awake");
            if (!burrows) return;
            Invoke(_exposure, "Awake");
            Invoke(_exposure, "OnEnable");
            Assert.That(_actor.IsAlive(), Is.True);
        }

        private GameObject Child(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(_root.transform);
            return child;
        }

        private void PlayWindows(string motion)
        {
            var asset = AssetDatabase.LoadAssetAtPath<MotionSetAsset>($"{Data}{motion}.asset");
            Assert.That(asset, Is.Not.Null);
            // 원본의 이벤트 시각을 사용하되 예고음·공격·이펙트는 테스트 씬에서 발생시키지 않는다.
            var windows = asset.motionSet.globalEvents.OfType<BurrowWindowEvent>().ToArray();
            Assert.That(windows, Is.Not.Empty);
            var set = new MotionSet();
            foreach (var window in windows)
                set.globalEvents.Add(JsonUtility.FromJson<BurrowWindowEvent>(JsonUtility.ToJson(window)));
            _executor.PlayMotionSet(set);
        }

        private static object Invoke(MonoBehaviour component, string name, params object[] args)
        {
            var method = component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, name);
            return method.Invoke(component, args);
        }
    }
}
