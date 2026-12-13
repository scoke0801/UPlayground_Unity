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
        [Test]
        public void UI입력계약을만족한다()
        {
            UIInputContractReport report = UIInputContractValidator.ValidateAll();

            Assert.IsTrue(report.IsValid, report.ToString());
        }

        [TestCase("SkillAbility", "<Mouse>/leftButton", "buttonWest")]
        [TestCase("SkillAbility2", "<Mouse>/rightButton", "buttonNorth")]
        [TestCase("SkillAbility3", "<Keyboard>/shift", "buttonEast")]
        [TestCase("SkillAbility4", "<Keyboard>/space", "buttonSouth")]
        [TestCase("SkillUltimate", "<Keyboard>/r", "rightTrigger")]
        [TestCase("ElementBuff", "<Keyboard>/t", "rightShoulder")]
        public void 스킬은_HUD_전환키와_조합으로만_실행한다(string name, string key, string pad)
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
                    Assert.That(modifier.path, Is.EqualTo(i == 0 ? "<Keyboard>/ctrl" : "<Gamepad>/leftTrigger"));
                    Assert.That(modifier.path, Is.EqualTo(modifiers[i].path));
                    Assert.That(trigger.path, Is.EqualTo(i == 0 ? key : "<Gamepad>/" + pad));
                }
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
