using NUnit.Framework;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.UI.EditorTools;

namespace UPlayGround.UI.Tests
{
    public sealed class InputContractTests
    {
        [TestCase("<Gamepad>/start", "MenuPanel")]
        [TestCase("<Gamepad>/select", "Map")]
        [TestCase("<Keyboard>/q", "MainTabPrevious")]
        [TestCase("<Keyboard>/e", "MainTabNext")]
        [TestCase("<Keyboard>/z", "SubTabPrevious")]
        [TestCase("<Keyboard>/c", "SubTabNext")]
        public void 메뉴와_지도는_각각_한_액션만_실행한다(string path, string action)
        {
            var asset = InputActionAsset.FromJson(File.ReadAllText(
                "Assets/Resources/Input/PlayerInputActions.inputactions"));
            try
            {
                int count = 0;
                foreach (var binding in asset.FindActionMap("UI", true).bindings)
                {
                    if (binding.path != path) continue;
                    Assert.That(binding.action, Is.EqualTo(action));
                    count++;
                }
                Assert.That(count, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(asset); }
        }

        [Test]
        public void 메뉴_정지는_중첩_요청과_기존_감속을_보존한다()
        {
            float original = Time.timeScale;
            var host = new GameObject("MenuPauseTest");
            host.SetActive(false);
            try
            {
                var type = System.Type.GetType("UPlayGround.Manager.GameTimeManager, Assembly-CSharp", true);
                var clock = (UPlayGround.Manager.IGameTimeService)host.AddComponent(type);
                int slow = clock.Request(0.5f);
                int menu = clock.RequestPause();
                int other = clock.RequestPause();
                clock.SetPause(true);
                clock.ReleasePause(menu);
                clock.ReleasePause(menu);
                Assert.That(Time.timeScale, Is.Zero);
                clock.ReleasePause(other);
                Assert.That(clock.IsPaused, Is.True);
                clock.SetPause(false);
                Assert.That(Time.timeScale, Is.EqualTo(0.5f));
                clock.Release(slow);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Time.timeScale = original;
            }
        }

        [Test]
        public void UI입력계약을만족한다()
        {
            UIInputContractReport report = UIInputContractValidator.ValidateAll();

            Assert.IsTrue(report.IsValid, report.ToString());
        }

        [TestCase("SkillAbility", "<Keyboard>/1", "buttonWest")]
        [TestCase("SkillAbility2", "<Keyboard>/2", "buttonNorth")]
        [TestCase("SkillAbility3", "<Keyboard>/3", "buttonEast")]
        [TestCase("SkillAbility4", "<Keyboard>/4", "buttonSouth")]
        [TestCase("SkillUltimate", "<Keyboard>/r", "rightTrigger")]
        [TestCase("ElementBuff", "<Keyboard>/t", "rightShoulder")]
        public void 장착_기술만_키보드_전환키를_쓰고_패드는_LT를_공유한다(string name, string key, string pad)
        {
            var asset = InputActionAsset.FromJson(File.ReadAllText(
                "Assets/Resources/Input/PlayerInputActions.inputactions"));
            try
            {
                var map = asset.FindActionMap("PlayerAction", true);
                var modifiers = map.FindAction("SkillModifier", true).bindings;
                var bindings = map.FindAction(name, true).bindings;
                Assert.That(modifiers.Count, Is.EqualTo(2));
                Assert.That(bindings.Count, Is.EqualTo(6));
                for (int i = 0; i < 2; i++)
                {
                    int start = i * 3;
                    Assert.That(bindings[start].isComposite, Is.True);
                    Assert.That(bindings[start].path, Is.EqualTo("OneModifier"));
                    var modifier = bindings[start + 1];
                    var trigger = bindings[start + 2];
                    Assert.That(modifier.isPartOfComposite && trigger.isPartOfComposite, Is.True);
                    bool dedicated = i == 0 && (name == "SkillUltimate" || name == "ElementBuff");
                    Assert.That(modifiers[i].path, Is.EqualTo(i == 0 ? "<Keyboard>/t" : "<Gamepad>/leftTrigger"));
                    Assert.That(modifier.path, Is.EqualTo(dedicated ? "<Keyboard>/ctrl" : modifiers[i].path));
                    Assert.That(trigger.path, Is.EqualTo(i == 0 ? key : "<Gamepad>/" + pad));
                }
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void 폐지한_키는_비우고_슈퍼점프와_줍기는_두_장치를_지원한다()
        {
            var asset = InputActionAsset.FromJson(File.ReadAllText(
                "Assets/Resources/Input/PlayerInputActions.inputactions"));
            try
            {
                var map = asset.FindActionMap("PlayerAction", true);
                foreach (string name in new[] { "Dodge", "Equip", "Crouching" })
                    Assert.That(map.FindAction(name, true).bindings.Count, Is.Zero, name);
                var jump = map.FindAction("SuperJump", true).bindings;
                Assert.That(jump.Count, Is.EqualTo(2));
                Assert.That(jump[0].path, Is.EqualTo("<Keyboard>/b"));
                Assert.That(jump[1].path, Is.EqualTo("<Gamepad>/rightShoulder"));
                Assert.IsFalse(jump[1].isPartOfComposite);
                var pickup = map.FindAction("Pickup", true).bindings;
                Assert.That(pickup.Count, Is.EqualTo(4));
                Assert.That(pickup[0].isComposite, Is.True);
                Assert.That(pickup[0].path, Is.EqualTo("OneModifier"));
                Assert.That(pickup[1].path, Is.EqualTo("<Gamepad>/leftShoulder"));
                Assert.That(pickup[2].path, Is.EqualTo("<Gamepad>/rightShoulder"));
                Assert.That(pickup[3].path, Is.EqualTo("<Keyboard>/n"));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [TestCase("UI", "Cancel", "<Gamepad>/buttonSouth")]
        [TestCase("UI", "Cancel", "<Gamepad>/select")]
        [TestCase("PlayerAction", "SuperJump", "<Gamepad>/buttonSouth")]
        public void 실제_기본_키맵의_중복은_계속_실패한다(string map, string action, string path)
        {
            var asset = InputActionAsset.FromJson(File.ReadAllText(
                "Assets/Resources/Input/PlayerInputActions.inputactions"));
            try
            {
                asset.FindActionMap(map, true).FindAction(action, true).AddBinding(path, groups: "Gamepad");
                var report = new UIInputContractReport();
                typeof(UIInputContractValidator).GetMethod("ValidateInputActionAsset",
                    BindingFlags.Static | BindingFlags.NonPublic, null,
                    new[] { typeof(InputActionAsset), typeof(UIInputContractReport) }, null)
                    .Invoke(null, new object[] { asset, report });
                Assert.That(report.IsValid, Is.False);
                Assert.That(report.ToString(), Does.Contain($"{map}/{path}"));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
