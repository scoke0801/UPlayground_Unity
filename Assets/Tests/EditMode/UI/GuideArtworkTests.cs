using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;
using UPlayGround.Data.UI;
using UPlayGround.InputDefine;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI.Tests
{
    public sealed class GuideArtworkTests
    {
        private static GuidePopupDataSO Load(string name) =>
            AssetDatabase.LoadAssetAtPath<GuidePopupDataSO>(
                "Assets/10.Datas/Guide/GuidePopupData_" + name + ".asset");

        [TestCase("FirstCombat")]
        [TestCase("FirstCompanion")]
        [TestCase("FirstEquipment")]
        [TestCase("RiverBasinFlight")]
        [TestCase("RiverBasinBasicAttack")]
        [TestCase("RiverBasinSkillPoints")]
        [TestCase("RiverBasinLakesideLife")]
        public void 조작_안내에_두_장치의_실제_아이콘이_연결된다(string name)
        {
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/Resources/Input/PlayerInputActions.inputactions");
            var glyphs = AssetDatabase.LoadAssetAtPath<InputGlyphDataSO>(
                "Assets/10.Datas/UI/Input/InputGlyphData.asset");
            foreach (var page in Load(name).Pages)
            {
                Assert.That(page.Controls, Is.Not.Empty);
                if (page.MediaType == GuidePopupMediaType.Video)
                {
                    Assert.That(page.Video, Is.Not.Null);
                    Assert.That(page.LoopVideo, Is.True);
                }
                foreach (var control in page.Controls)
                {
                    var action = input.FindAction(control.map + "/" + control.action, true);
                    foreach (var device in new[] { ActiveInputDevice.KeyboardMouse, ActiveInputDevice.Gamepad })
                    {
                        var result = InputGlyphResolver.ResolveAction(action, device, GamepadBrand.Generic, glyphs);
                        string key = page.Title + " " + action.name + " " + device;
                        Assert.That(result.IsValid, Is.True, key);
                        for (int i = 0; i < result.Count; ++i)
                            Assert.That(result.Parts[i].HasSprite, Is.True, key + " " + i);
                    }
                }
            }
        }

        [Test]
        public void 장작_안내는_퀘스트_이름을_보존하고_지원하지_않는_겹낫표를_쓰지_않는다()
        {
            var body = Load("RiverBasinLakesideLife").Pages[0].Body;
            Assert.That(body, Does.Contain("호숫가에서 사는 법"));
            Assert.That(body, Does.Not.Contain("「").And.Not.Contain("」"));
        }
    }
}
