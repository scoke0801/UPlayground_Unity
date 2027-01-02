using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Combat.Tests
{
    public sealed class WeaponGripFingerTests
    {
        [Test]
        public void 환도_보조손을_떼면_주손만_남고_파지를_해제하면_양손이_복원된다()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var root = PrefabUtility.LoadPrefabContents("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab");
            try
            {
                var ik = root.GetComponent<WeaponIKController>();
                var type = typeof(WeaponIKController);
                type.GetMethod("Awake", flags).Invoke(ik, null);
                using var data = new SerializedObject(ik);
                var apply = type.GetMethod("ApplyGripFingers", flags);
                var bones = new Transform[30];
                var rest = new Pose[30];
                for (int i = 0; i < bones.Length; i++)
                {
                    var list = data.FindProperty(i < 15 ? "_mainGripFingers" : "_offGripFingers");
                    Assert.That(list.arraySize, Is.EqualTo(15));
                    var entry = list.GetArrayElementAtIndex(i % 15);
                    var bone = (Transform)entry.FindPropertyRelative("skin").objectReferenceValue;
                    Assert.That(bone.name, Is.EqualTo("Bind_" + bone.parent.name));
                    bones[i] = bone;
                    rest[i] = new Pose(bone.localPosition, bone.localRotation);
                }
                apply.Invoke(ik, new object[] { 1f, 1f });
                // 엄지 첫 마디처럼 회전 중심이 그대로인 관절도 있다.
                for (int i = 0; i < bones.Length; i++)
                    Assert.That(Quaternion.Angle(bones[i].localRotation, rest[i].rotation), Is.GreaterThan(.1f), bones[i].name);
                apply.Invoke(ik, new object[] { 1f, 0f });
                Assert.That(Quaternion.Angle(bones[0].localRotation, rest[0].rotation), Is.GreaterThan(.1f));
                Assert.That(Quaternion.Angle(bones[15].localRotation, rest[15].rotation), Is.LessThan(.1f));
                ik.ClearGrip();
                for (int i = 0; i < bones.Length; i++)
                {
                    Assert.That(bones[i].localPosition, Is.EqualTo(rest[i].position));
                    Assert.That(Quaternion.Angle(bones[i].localRotation, rest[i].rotation), Is.LessThan(.1f));
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    /// <summary>출전 모델의 양손 파지, 디졸브와 맨손 모션 사이의 전환을 검사한다.</summary>
    public sealed class WeaponHandPoseTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Model = "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Seolhwa.prefab";
        private GameObject _root;
        private WeaponHandPose _pose;
        private Renderer _blade;
        private DissolveController _dissolve;
        private readonly Transform[] _bones = new Transform[30];
        private readonly Quaternion[] _grip = new Quaternion[30], _relaxed = new Quaternion[30];

        [SetUp]
        public void 준비()
        {
            _root = PrefabUtility.LoadPrefabContents(Model);
            _root.SetActive(true);
            _pose = _root.GetComponent<WeaponHandPose>();
            var data = new SerializedObject(_pose);
            _blade = (Renderer)data.FindProperty("_blade").objectReferenceValue;
            _blade.enabled = true;
            var socket = (ParentConstraint)data.FindProperty("_socket").objectReferenceValue;
            _dissolve = socket.gameObject.AddComponent<DissolveController>();
            typeof(PlayerEquipment).GetField("_mainWeaponDissolve", Instance)
                .SetValue(_root.GetComponent<PlayerEquipment>(), _dissolve);
            typeof(WeaponHandPose).GetMethod("Awake", Instance).Invoke(_pose, null);
            SetMotion(MotionTags.Idle);
            for (int hand = 0; hand < 2; hand++)
            {
                var fingers = data.FindProperty(hand == 0 ? "_mainFingers" : "_supportFingers");
                Assert.That(fingers.arraySize, Is.EqualTo(15));
                for (int i = 0; i < fingers.arraySize; i++)
                {
                    int index = hand * 15 + i;
                    var entry = fingers.GetArrayElementAtIndex(i);
                    _bones[index] = (Transform)entry.FindPropertyRelative("bone").objectReferenceValue;
                    Assert.That(_bones[index].name.Contains("Thumb"), Is.EqualTo(i < 3));
                    _grip[index] = entry.FindPropertyRelative("rotation").quaternionValue;
                    _relaxed[index] = entry.FindPropertyRelative("relaxedRotation").quaternionValue;
                    Assert.That(Quaternion.Dot(_relaxed[index], _relaxed[index]), Is.EqualTo(1f).Within(.001f));
                }
            }
        }

        [TearDown]
        public void 정리()
        {
            if (_root) PrefabUtility.UnloadPrefabContents(_root);
        }

        [Test]
        public void 대검을_놓을_때_엄지가_먼저_풀리고_재공격하면_즉시_다시_쥔다()
        {
            Step(0f);
            Check(_grip);
            Step(.5f);
            for (int i = 0; i < _bones.Length; i++)
            {
                float angle = Quaternion.Angle(_relaxed[i], _bones[i].localRotation);
                float range = Quaternion.Angle(_relaxed[i], _grip[i]);
                Assert.That(angle, Is.InRange(.001f, range * (i % 15 < 3 ? .25f : .75f)), _bones[i].name);
            }
            _dissolve.ResetDissolve();
            Evaluate();
            Check(_grip);
            Step(1f);
            Check(_relaxed);
            _blade.enabled = false;
            foreach (var slot in new[] { MotionTags.Run, MotionTags.Run_B_L45, MotionTags.Walk_Slow_F_R90 })
            {
                SetMotion(slot);
                foreach (var bone in _bones) bone.localRotation = Quaternion.identity;
                Evaluate();
                Check(_relaxed);
            }
            _blade.enabled = true;
            Step(0f);
            Check(_grip);
        }

        [Test]
        public void 대검을_놓고_대기로_돌아오는_동안_양손이_허리_바깥을_돈다()
        {
            var animator = _root.GetComponent<Animator>();
            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            var map = _root.GetComponent<PlayerActorAnimator>().PlayerMotionSet;
            var idle = map.GetDefaultMotionSet().GetMotionSetAsset(MotionTags.Idle).motionSet.motions[0].motionClip;
            var armed = map.GetMotionSetAsset(UPlayGround.Data.EnumType.WeaponType.GreatSword, MotionTags.Idle)
                .motionSet.motions[0].motionClip;
            var graph = PlayableGraph.Create();
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "대검 해제", animator);
                var combat = AnimationClipPlayable.Create(graph, armed);
                var rest = AnimationClipPlayable.Create(graph, idle);
                var mixer = AnimationMixerPlayable.Create(graph, 2);
                graph.Connect(combat, 0, mixer, 0);
                graph.Connect(rest, 0, mixer, 1);
                output.SetSourcePlayable(mixer);
                graph.Play();
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                for (int i = 0; i <= 18; i++)
                {
                    float elapsed = i / 30f;
                    float blend = Mathf.Clamp01(elapsed / .1f);
                    combat.SetTime(1.7f + elapsed);
                    rest.SetTime(elapsed);
                    mixer.SetInputWeight(0, 1f - blend);
                    mixer.SetInputWeight(1, blend);
                    graph.Evaluate(0f);
                    Step(i / 18f);
                    // 착의 도포의 폭을 기준으로 손목이 몸통 안쪽을 지나는 회귀를 잡는다.
                    CheckClearance(left, i);
                    CheckClearance(right, i);
                }
                Check(_relaxed);
            }
            finally
            {
                graph.Destroy();
            }
        }

        private void CheckClearance(Transform wrist, int frame)
        {
            var local = _root.transform.InverseTransformPoint(wrist.position);
            local.y = 0;
            Assert.That(local.magnitude, Is.GreaterThan(.21f), $"{wrist.name} {frame}프레임");
        }

        [Test]
        public void 검이_사라진_뒤_대사와_물건을_드는_동작은_원래_손짓을_쓴다()
        {
            Step(0f);
            _blade.enabled = false;
            Evaluate();
            Check(_relaxed);
            foreach (var slot in new[] { MotionTags.Talk_1, MotionTags.Walk_Carry })
            {
                SetMotion(slot);
                foreach (var bone in _bones) bone.localRotation = Quaternion.identity;
                Evaluate();
                foreach (var bone in _bones) Assert.That(bone.localRotation, Is.EqualTo(Quaternion.identity));
            }
        }

        [Test]
        public void 맨손_이동은_클립의_손가락을_유지하고_같은_슬롯의_다른_모션은_기본_포즈를_쓴다()
        {
            _blade.enabled = false;
            var animator = _root.GetComponent<PlayerActorAnimator>();
            var bank = animator.PlayerMotionSet.GetDefaultMotionSet();
            var source = typeof(ActorAnimator).GetField("_currentMotionAsset", Instance);
            foreach (var slot in new[] { MotionTags.Idle, MotionTags.Walk, MotionTags.Run, MotionTags.Sprint })
            {
                SetMotion(slot);
                var motion = bank.GetMotionSetAsset(slot);
                source.SetValue(animator, motion);
                var clip = motion.motionSet.motions[0].motionClip;
                clip.SampleAnimation(_root, clip.length * .25f);
                var expected = System.Array.ConvertAll(_bones, bone => bone.localRotation);
                Evaluate();
                Check(expected);
                source.SetValue(animator, animator.PlayerMotionSet.GetMotionSetAsset(
                    UPlayGround.Data.EnumType.WeaponType.GreatSword, MotionTags.Idle));
                Evaluate();
                Check(_relaxed);
            }
        }

        private void SetMotion(GameplayTag slot)
        {
            var animator = _root.GetComponent<ActorAnimator>();
            typeof(ActorAnimator).GetField("_isPlayingMotionSet", Instance).SetValue(animator, true);
            typeof(ActorAnimator).GetField("_lastPlayedSlot", Instance).SetValue(animator, slot);
        }

        private void Step(float amount)
        {
            typeof(DissolveController).GetMethod("SetDissolveAmount", Instance).Invoke(_dissolve, new object[] { amount });
            Evaluate();
        }

        private void Evaluate() => typeof(WeaponHandPose).GetMethod("LateUpdate", Instance).Invoke(_pose, null);

        private void Check(Quaternion[] expected)
        {
            for (int i = 0; i < _bones.Length; i++)
                Assert.That(Quaternion.Angle(expected[i], _bones[i].localRotation), Is.LessThan(.1f), _bones[i].name);
        }
    }
}
