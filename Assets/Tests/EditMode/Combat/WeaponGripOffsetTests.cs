using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Components;

namespace UPlayGround.Combat.Tests
{
    /// <summary>궁극기 파지 보정이 중단·중첩·모델 교체 뒤 일반 공격에 남지 않는지 검사한다.</summary>
    public sealed class WeaponGripOffsetTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private PlayerEquipment _equipment;
        private ParentConstraint _main;
        private ParentConstraint _sub;
        private static readonly Vector3 Baseline = new(.1f, .2f, .3f);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("파지 복구 검사");
            _root.SetActive(false);
            _equipment = _root.AddComponent<PlayerEquipment>();
            _main = CreateConstraint("주 무기");
            _sub = CreateConstraint("보조 무기");
            typeof(PlayerEquipment).GetField("_mainWeaponConstraint", PrivateInstance).SetValue(_equipment, _main);
            typeof(PlayerEquipment).GetField("_subWeaponConstraint", PrivateInstance).SetValue(_equipment, _sub);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_root);

        [Test]
        public void 파지표본은_구간밖을_고정하고_중간자세를_보간한다()
        {
            var grip = new UPlayGround.Data.Event.WeaponGripOffsetEvent
            {
                translationOffset = Vector3.up
            };
            Assert.That(grip.SampleGrip(.5f).position, Is.EqualTo(Vector3.up));
            grip.gripPoses = new[] { Pose.identity, new Pose(Vector3.right, Quaternion.Euler(0, 90, 0)) };
            Assert.That(grip.SampleGrip(-1).position, Is.EqualTo(Vector3.zero));
            Assert.That(grip.SampleGrip(2).position, Is.EqualTo(Vector3.right));
            Assert.That(grip.SampleGrip(.5f).position, Is.EqualTo(Vector3.right * .5f));
            Assert.That(Quaternion.Angle(grip.SampleGrip(.5f).rotation, Quaternion.Euler(0, 45, 0)), Is.LessThan(.1f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 겹친보정을_어느순서로끝내도_마지막에원래파지를복구한다(bool oldestFirst)
        {
            int first = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.right);
            int second = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.up);
            _equipment.RestoreWeaponGripOffset(oldestFirst ? first : second);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(oldestFirst ? Vector3.up : Vector3.right));
            _equipment.RestoreWeaponGripOffset(oldestFirst ? second : first);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
        }

        [Test]
        public void 파지전환중_위치만_덮으면_회전과_복구가_유지된다()
        {
            var original = _main.GetRotationOffset(0);
            int first = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.zero, Vector3.zero);
            int second = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.up);
            var rotation = new Vector3(25f, 40f, 10f);
            _equipment.SetGripPose(first, Vector3.forward, rotation);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Vector3.up));
            Assert.That(Quaternion.Angle(Quaternion.Euler(_main.GetRotationOffset(0)), Quaternion.Euler(rotation)), Is.LessThan(.1f));
            _equipment.RestoreWeaponGripOffset(second);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Vector3.forward));
            _equipment.RestoreWeaponGripOffset(first);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
            Assert.That(_main.GetRotationOffset(0), Is.EqualTo(original));
        }

        [Test]
        public void 길이보정은_원본비율을_기준으로_중첩과_중단을_복구한다()
        {
            var original = new Vector3(2f, .5f, 3f);
            _main.transform.localScale = original;
            int first = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.zero);
            _equipment.SetGripLengthScale(first, 2f);
            Assert.That(_main.transform.localScale, Is.EqualTo(new Vector3(2f, 1f, 3f)));
            int second = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.up);
            Assert.That(_main.transform.localScale, Is.EqualTo(original));
            _equipment.SetGripLengthScale(first, 1.5f);
            Assert.That(_main.transform.localScale, Is.EqualTo(original));
            _equipment.RestoreWeaponGripOffset(second);
            Assert.That(_main.transform.localScale.y, Is.EqualTo(.75f));
            _equipment.RestoreHiddenWeaponSlots();
            _equipment.SetGripLengthScale(first, 2f);
            Assert.That(_main.transform.localScale, Is.EqualTo(original));
        }

        [Test]
        public void 모델정리뒤_이전토큰은_새보정을해제하지않는다()
        {
            int old = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.right);
            _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Sub, Vector3.left);
            _equipment.RestoreHiddenWeaponSlots();
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
            Assert.That(_sub.GetTranslationOffset(0), Is.EqualTo(Baseline));
            int current = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.up);
            _equipment.RestoreWeaponGripOffset(old);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Vector3.up));
            _equipment.RestoreWeaponGripOffset(current);
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
        }

        [Test]
        public void 사망정리는_양쪽파지를복구한다()
        {
            _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.right);
            _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Sub, Vector3.left);
            typeof(PlayerEquipment).GetMethod("OnSignatureOwnerHealthChanged", PrivateInstance).Invoke(_equipment, new object[] { 0f, 100f });
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
            Assert.That(_sub.GetTranslationOffset(0), Is.EqualTo(Baseline));
        }

        [Test]
        public void 회전보정은_위치전용요청과_독립적으로_중단복구한다()
        {
            _main.SetRotationOffset(0, Vector3.up * 25f);
            int first = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.left, Vector3.up * 80f);
            int next = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.right, Vector3.zero);
            _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.forward);
            Assert.That(_main.GetRotationOffset(0).y, Is.EqualTo(0f).Within(.001f));
            _equipment.RestoreWeaponGripOffset(next);
            Assert.That(_main.GetRotationOffset(0).y, Is.EqualTo(80f).Within(.001f));
            _equipment.RestoreHiddenWeaponSlots();
            _equipment.RestoreWeaponGripOffset(first);
            Assert.That(_main.GetRotationOffset(0).y, Is.EqualTo(25f).Within(.001f));
            Assert.That(_main.GetTranslationOffset(0), Is.EqualTo(Baseline));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 파지표본은_완전한_손고정에서만_같은프레임에_적용된다(bool fixedGrip)
        {
            var source = new GameObject("파지 기준");
            try
            {
                _main.transform.SetParent(source.transform);
                _main.SetSource(0, new ConstraintSource { sourceTransform = source.transform, weight = 1f });
                _main.AddSource(new ConstraintSource { sourceTransform = _root.transform, weight = fixedGrip ? 0f : .3f });
                _main.constraintActive = true;
                source.transform.SetPositionAndRotation(new Vector3(1, 2, 3), Quaternion.Euler(20, 80, 10));
                int token = _equipment.OverrideWeaponGripOffset(WeaponVisibilitySlot.Main, Vector3.zero, Vector3.zero);
                var before = _main.transform.localPosition;
                var rotation = _main.transform.localRotation;
                var angles = new Vector3(30, 60, 90);
                _equipment.SetGripPose(token, Vector3.forward, angles);
                Assert.That(Vector3.Distance(_main.transform.localPosition, fixedGrip ? Vector3.forward : before), Is.LessThan(.001f));
                Assert.That(Quaternion.Angle(_main.transform.localRotation, fixedGrip ? Quaternion.Euler(angles) : rotation), Is.LessThan(.1f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private ParentConstraint CreateConstraint(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            var constraint = child.AddComponent<ParentConstraint>();
            constraint.AddSource(new ConstraintSource { sourceTransform = _root.transform, weight = 1 });
            constraint.SetTranslationOffset(0, Baseline);
            return constraint;
        }
    }
}
