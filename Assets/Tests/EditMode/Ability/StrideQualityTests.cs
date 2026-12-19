using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Ability.Tests
{
    /// <summary>실측 이동 설정의 슬롯, 제동 거리, 급반전과 양발 지지의 경계 조건을 검사한다.</summary>
    public sealed class StrideQualityTests
    {
        [Test]
        public void 등록된_몬스터의_회피는_클립_방향과_진행률이_일치한다()
        {
            var actors = AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Actor.ActorDatabase>(
                "Assets/10.Datas/Actor/DataBase/ActorDatabase.asset");
            var seen = new System.Collections.Generic.HashSet<ActorAnimationMotionSet>();
            var slots = new[]
            {
                MotionTags.Dodge_F, MotionTags.Dodge_B, MotionTags.Dodge_L, MotionTags.Dodge_R,
                MotionTags.Dash_F, MotionTags.Dash_B, MotionTags.Dash_L, MotionTags.Dash_R
            };
            var axes = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            int clips = 0;
            foreach (var def in actors.All)
            {
                if (!def || !def.prefab || (def.actorType & global::UPlayGround.Data.EnumType.ActorType.Monster) == 0) continue;
                var animator = def.prefab.GetComponentInChildren<ActorAnimator>(true);
                if (!animator || !animator.MotionSet || !seen.Add(animator.MotionSet)) continue;
                var set = animator.MotionSet;
                bool rolls = set.GetMotionSetAsset(MotionTags.Dodge) || set.GetMotionSetAsset(MotionTags.Dodge_B);
                for (int i = 0; i < slots.Length; i++)
                {
                    var motion = set.GetMotionSet(slots[i]);
                    if (motion == null && (i >= axes.Length || !rolls)) continue;
                    string context = set.name + " " + slots[i];
                    Assert.That(motion, Is.Not.Null, context);
                    Assert.That(motion.motions.Count, Is.EqualTo(1), context);
                    var source = motion.motions[0].motionClip;
                    Assert.That(Vector3.Dot(Vector3.ProjectOnPlane(source.averageSpeed, Vector3.up).normalized, axes[i % axes.Length]), Is.GreaterThan(.95f), context);
                    var track = motion.curves.Find(t => t.channel == MotionCurveChannel.TravelProgress && t.enabled);
                    Assert.That(track, Is.Not.Null, context);
                    Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long fileId));
                    Assert.That(track.id, Is.EqualTo($"evade_{guid}_{fileId}"), context);
                    Assert.That(track.Evaluate(0f), Is.Zero.Within(.0001f), context);
                    float prev = 0f;
                    for (int j = 1; j <= 240; j++)
                    {
                        float progress = track.Evaluate(j / 240f);
                        Assert.That(progress, Is.GreaterThanOrEqualTo(prev - .00001f), context);
                        prev = progress;
                    }
                    Assert.That(prev, Is.EqualTo(1f).Within(.0001f), context);
                    clips++;
                }
            }
            Assert.That(clips, Is.GreaterThan(0));
        }

        [Test]
        public void 휴머노이드_보행과_지상_회피의_파생_클립은_양발_IK_위치와_회전이_있다()
        {
            // SampleAnimation에서는 발 목표가 없어도 자연스럽다. 실시간 발 IK가 켜지면 발목이 몸 중심으로 끌려간다.
            var checkedClips = new System.Collections.Generic.HashSet<AnimationClip>();
            var slots = new[]
            {
                MotionTags.Walk, MotionTags.Run, MotionTags.Sprint, MotionTags.Idle,
                MotionTags.Dodge_F, MotionTags.Dodge_B, MotionTags.Dodge_L, MotionTags.Dodge_R,
                MotionTags.Dash_F, MotionTags.Dash_B, MotionTags.Dash_L, MotionTags.Dash_R
            };
            foreach (string guid in AssetDatabase.FindAssets("t:ActorAnimationMotionSet", new[] { "Assets/10.Datas" }))
            {
                var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || !set.UsesStrideLimits) continue;
                foreach (var slot in slots)
                {
                    if (!set.groundRetreat && set.GetStride(slot).speed <= 0f) continue;
                    var motions = set.GetMotionSet(slot)?.motions;
                    if (motions == null || motions.Count == 0) continue;
                    var clip = motions[0].motionClip;
                    if (!clip || !clip.humanMotion ||
                        !AssetDatabase.GetAssetPath(clip).EndsWith(".anim", StringComparison.OrdinalIgnoreCase) ||
                        !checkedClips.Add(clip)) continue;

                    var targets = new System.Collections.Generic.HashSet<string>();
                    foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                        if (binding.type == typeof(Animator) && string.IsNullOrEmpty(binding.path))
                            targets.Add(binding.propertyName);
                    foreach (string foot in new[] { "LeftFoot", "RightFoot" })
                    foreach (string axis in new[] { "T.x", "T.y", "T.z", "Q.x", "Q.y", "Q.z", "Q.w" })
                        Assert.That(targets.Contains(foot + axis), Is.True, $"{set.name} {clip.name} {foot}{axis}");
                }
            }
            Assert.That(checkedClips, Is.Not.Empty);
        }

        [TestCase(2.32f, 2.149f, true, 2.149f)]
        [TestCase(1.76f, 2.149f, true, 0f)]
        [TestCase(1.76f, 1.144f, true, 1.144f)]
        [TestCase(.8f, 1.144f, true, 0f)]
        [TestCase(1.76f, 0f, true, 0f)]
        [TestCase(1.76f, 2.149f, false, 1.76f)]
        public void 전용_지상_회피는_착지할_거리가_모자라면_짧은_동작에_양보한다(
            float available, float distance, bool full, float expected)
        {
            var type = typeof(global::UPlayGround.State.EnemyDodgeState).Assembly
                .GetType("UPlayGround.State.EnemyEvadeMotion", true);
            var method = type.GetMethod("TravelDistance", BindingFlags.Static | BindingFlags.NonPublic);
            var result = method.Invoke(null, new object[] { available, distance, full });
            Assert.AreEqual(expected, (float)result, .0001f);
        }

        private const string Sword = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Skeleton/Skeleton_Sword_MotionAsset.asset";

        [Test]
        public void 정지형은_자발적_이동만_제한하고_공격과_피격은_보존한다()
        {
            var method = typeof(global::UPlayGround.MovementController.EnemyMovementController)
                .GetMethod("RequiresTravel", BindingFlags.NonPublic | BindingFlags.Static);
            bool Moves(global::UPlayGround.State.ActorStateId id) => (bool)method.Invoke(null, new object[] { id });
            foreach (var state in new[] { "Chase", "Circle", "JumpBack", "Retreat", "ReturnHome", "Dodge", "Dash", "Patrol" })
                Assert.IsTrue(Moves(Enum.Parse<global::UPlayGround.State.ActorStateId>(state)), state);
            foreach (var state in new[] { "Idle", "Hit", "Land", "Attack", "Death", "StageApproach" })
                Assert.IsFalse(Moves(Enum.Parse<global::UPlayGround.State.ActorStateId>(state)), state);
            foreach (var key in new[] { "MainPlant", "PlantRoot", "ChildPlant" })
            {
                var behavior = AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Enemy.EnemyBehaviorSO>(
                    $"Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_{key}.asset");
                Assert.AreEqual(key != "ChildPlant", behavior.stationary, key);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 짧은_공격_접근은_달리기_한_발을_끼우지_않는다(int fps)
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var dt = 1f / fps;
            var velocity = Vector3.zero;
            float distance = 1.05f;
            bool running = false;
            for (int frame = 0; frame < 2 * fps; frame++)
            {
                float desired = set.LimitApproach(7.8f, distance, velocity.magnitude, running);
                Vector3 before = velocity;
                velocity = set.AdvanceStride(velocity, Vector3.forward * desired, dt);
                float change = velocity.magnitude - before.magnitude;
                Assert.LessOrEqual(Mathf.Abs(change), dt * (change < 0f ? set.strideBraking : set.strideAcceleration) + .0001f);
                running = set.ShouldRun(velocity.magnitude, running);
                Assert.IsFalse(running, $"프레임 {frame}");
                distance -= velocity.z * dt;
            }
            Assert.That(velocity, Is.EqualTo(Vector3.zero));
            Assert.That(distance, Is.InRange(-set.gaitThresholds.x * dt * 2f, .001f));
            Assert.Greater(set.LimitApproach(7.8f, 7f, 0f, false), set.gaitThresholds.y);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 전진_전용은_뒤를_본_상태에서_가속하지_않고_선회하면_즉시_따라붙는다(int fps)
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var desired = Vector3.forward * set.LimitTravelSpeed(7.8f, true);
            var v = Vector3.zero;
            var rotation = Quaternion.Euler(0, 150, 0);
            float dt = 1f / fps;
            for (int i = 0; i < fps; i++)
            {
                rotation = Quaternion.Slerp(rotation, Quaternion.identity, 1 - Mathf.Exp(-10f * dt));
                var heading = rotation * Vector3.forward;
                var request = set.AlignTravel(heading, desired);
                v = set.AdvanceStride(v, request, dt);
                if (Vector3.Dot(heading, desired) <= 0f) Assert.AreEqual(0f, v.magnitude);
                if (v.sqrMagnitude > .01f)
                    Assert.LessOrEqual(Vector3.Angle(heading, v), ActorAnimationMotionSet.ForwardCone);
                Assert.GreaterOrEqual(Vector3.Dot(heading, v), 0f);
                if (i == fps / 2) Assert.Greater(v.magnitude, desired.magnitude * .9f);
            }
            Assert.That(v.z, Is.EqualTo(desired.z).Within(.001f));
        }

        [Test]
        public void 방향만_검증된_리그도_후진을_전진으로_재생하며_밀리지_않는다()
        {
            var set = ScriptableObject.CreateInstance<ActorAnimationMotionSet>();
            try
            {
                var desired = Vector3.back * 7.65f;
                Assert.IsFalse(set.UsesStrideLimits);
                Assert.AreEqual(desired, set.AlignTravel(Vector3.forward, desired));
                set.faceTravel = true;
                Assert.AreEqual(Vector3.zero, set.AlignTravel(Vector3.forward, desired));
                Assert.AreEqual(Vector3.zero, set.AlignTravel(Vector3.right, desired));
                Assert.AreEqual(desired, set.AlignTravel(Vector3.back, desired));
                Assert.AreEqual(desired.magnitude, set.LimitTravelSpeed(desired.magnitude, true));
            }
            finally { UnityEngine.Object.DestroyImmediate(set); }
        }

        [Test]
        public void 전용_왼발_착지와_기존_반주기_계약을_구분한다()
        {
            var stride = new ActorAnimationMotionSet.Stride { stance = new Vector2(.28f, .37f) };
            Assert.That(stride.Left.x, Is.EqualTo(.78f).Within(.0001f));
            Assert.That(stride.Left.y, Is.EqualTo(.37f));
            Assert.That(stride.Cycles, Is.EqualTo(1));
            stride.leftStance = new Vector2(.91f, .21f);
            stride.cycles = 2;
            Assert.That(stride.Left, Is.EqualTo(stride.leftStance));
            Assert.That(stride.Cycles, Is.EqualTo(2));
        }

        [Test]
        public void 지지_중_수평만_고정하고_발을_들면_부드럽게_해제한다()
        {
            var type = typeof(ActorAnimator).Assembly.GetType("UPlayGround.Animation.StrideFoot", true);
            object foot = Activator.CreateInstance(type);
            var offset = type.GetMethod("Horizontal", BindingFlags.Public | BindingFlags.Instance);
            Vector3 At(float phase, Vector3 pos) => (Vector3)offset.Invoke(foot, new object[] { pos, phase, .4f, .1f });
            Assert.AreEqual(Vector3.zero, At(.01f, Vector3.zero));
            var v = new Vector3(.03f, .15f, .04f);
            Vector3 lockOffset = At(.3f, v);
            Assert.That(lockOffset.y, Is.Zero);
            Assert.That(lockOffset.magnitude, Is.EqualTo(.05f).Within(.00001f));
            Assert.That(At(.39f, v * 10f).magnitude, Is.EqualTo(.1f).Within(.00001f));
            Assert.That(At(.55f, v * 10f).magnitude, Is.EqualTo(.05f).Within(.00001f));
            Assert.AreEqual(Vector3.zero, At(.85f, v));
            Assert.AreEqual(Vector3.zero, At(1.05f, v * 3f));
        }

        [Test]
        public void 두_번째_걸음의_착지와_해제는_첫_걸음과_다를_수_있다()
        {
            var stride = new ActorAnimationMotionSet.Stride
            {
                stance = new Vector2(.25f, .20f), leftStance = new Vector2(.8f, .33f), cycles = 2,
                extra = new[] { new ActorAnimationMotionSet.Footfall
                    { left = new Vector2(.7f, .24f), right = new Vector2(.4f, .16f) } }
            };
            bool Planted(float time, bool left)
            {
                var c = stride.Contact(time, left);
                return Mathf.Repeat(c.x, 1) < c.y;
            }
            Assert.IsTrue(Planted(.26f, false));
            Assert.IsFalse(Planted(1.26f, false));
            Assert.IsTrue(Planted(1.55f, false));
            Assert.IsFalse(Planted(1.57f, false));
            Assert.IsTrue(Planted(1.12f, true));
            Assert.IsFalse(Planted(2.12f, true));
            Assert.IsTrue(Planted(2.26f, false));
            for (int i = 1; i < 20; i++)
            {
                float phase = i / 20f;
                float clip = stride.StartAtPhase(phase);
                Assert.That(stride.Contact(clip * 2, false).x, Is.EqualTo(phase).Within(.00001f));
            }
        }

        [Test]
        public void 보행_루프_이외의_슬롯과_공격_타임라인은_이어재생하지_않는다()
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var motion = set.GetMotionSet(MotionTags.Run);
            var method = typeof(ActorAnimator).GetMethod("CanContinueGait", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);
            Assert.IsFalse((bool)method.Invoke(null, new object[] { MotionTags.Idle, motion }));
            Assert.IsFalse((bool)method.Invoke(null, new object[] { MotionTags.Run, null }));
            Assert.IsTrue((bool)method.Invoke(null, new object[] { MotionTags.Run, motion }));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 짧은_속도_이탈은_같은_걸음을_유지하고_지속_변화만_수용한다(int fps)
        {
            var root = new GameObject("걸음 경계 검사");
            root.SetActive(false);
            try
            {
                var animator = root.AddComponent<ActorAnimator>();
                var method = typeof(ActorAnimator).GetMethod("ConfirmGaitChange", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(method);
                bool Change(bool active, float time) =>
                    (bool)method.Invoke(animator, new object[] { active, .11f, time });
                Assert.IsFalse(Change(true, 0f));
                Assert.IsFalse(Change(false, 1f / fps));
                Assert.IsFalse(Change(true, 1f));
                for (int i = 1; i <= fps / 10; i++)
                    Assert.IsFalse(Change(true, 1f + i / (float)fps));
                Assert.IsFalse(Change(false, 1.15f));
                Assert.IsFalse(Change(true, 1.16f));
                Assert.IsTrue(Change(true, 1.28f));
                Assert.IsFalse(Change(true, .01f));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase(-.075f, .05f)]
        [TestCase(.09f, -.06f)]
        [TestCase(.00f, .07f)]
        public void 펴진_무릎에서_발끝_높이와_뼈_길이를_유지하며_뒤꿈치만_굴린다(float x, float z)
        {
            var root = new GameObject("접지 검사");
            try
            {
                Transform Add(Transform parent, string name, Vector3 offset)
                {
                    var child = new GameObject(name).transform;
                    child.SetParent(parent, false);
                    child.localPosition = offset;
                    return child;
                }
                var hip = Add(root.transform, "허벅지", Vector3.up);
                var knee = Add(hip, "무릎", new Vector3(0, -.42f, .032f));
                var ankle = Add(knee, "발목", new Vector3(0, -.42f, -.032f));
                var toe = Add(ankle, "발끝", new Vector3(0, -.075f, .145f));
                var solver = new StrideFoot();
                solver.Bind(root.transform, "허벅지/무릎/발목/발끝");
                var anchor = toe.position;
                float y = ankle.position.y;
                float original = Vector3.Distance(knee.position, hip.position);
                solver.Apply(0f, .38f, .12f);
                root.transform.position = new Vector3(x, 0, z);
                solver.Apply(.17f, .38f, .12f);
                Assert.That(Vector3.Distance(anchor, toe.position), Is.LessThan(.002f));
                Assert.That(Mathf.Abs(toe.position.y - anchor.y), Is.LessThan(.0002f));
                Assert.That(ankle.position.y, Is.InRange(y, y + .021f));
                Assert.That(Quaternion.Angle(Quaternion.identity, ankle.rotation), Is.LessThanOrEqualTo(8.01f));
                Assert.That(Vector3.Distance(knee.position, hip.position), Is.EqualTo(original).Within(1e-5f));
                Assert.That(Vector3.Distance(ankle.position, knee.position), Is.EqualTo(original).Within(1e-5f));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void 폴백의_전용_질주와_아바타별_보폭은_실행_클립을_따른다()
        {
            int models = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ActorAnimationMotionSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || set.maxStrideRate <= 0f) continue;
                if (set.sprintThresholds.y > 0f)
                    Assert.IsTrue(set.HasSprintStride, set.name);
                if (set.rigStrides == null) continue;
                foreach (var rig in set.rigStrides)
                {
                    var entry = rig.measured;
                    Assert.IsTrue(rig.avatar && entry.clip, set.name);
                    Assert.AreEqual(set.GetMotionSet(entry.slot).motions[0].motionClip, entry.clip, set.name);
                    var resolved = set.GetModelStride(entry.slot, rig.avatar);
                    Assert.AreEqual(entry.stride.stance, resolved.stance, set.name);
                    Assert.AreEqual(entry.stride.Left, resolved.Left, set.name);
                    Assert.AreEqual(entry.stride.speed, resolved.speed, set.name);
                    models++;
                }
            }
            TestContext.WriteLine($"아바타별 보폭 {models}건");
        }

        [Test]
        public void 보행_슬롯의_클립과_보폭은_현재_원본과_일치한다()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ActorAnimationMotionSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || set.slotStrides == null) continue;
                foreach (var value in set.slotStrides)
                {
                    var stride = set.GetStride(value.slot);
                    Assert.That(stride.speed, Is.GreaterThan(0f), set.name);
                    Assert.That(set.GetMotionSet(value.slot).motions[0].motionClip, Is.EqualTo(value.clip), set.name);
                    Assert.That(stride.stance.y, Is.InRange(0f, .7f), set.name);
                    Assert.That(stride.Left.y, Is.InRange(0f, .7f), set.name);
                    count++;
                }
            }
            TestContext.WriteLine($"슬롯별 보폭 {count}건");
        }
    }
}
