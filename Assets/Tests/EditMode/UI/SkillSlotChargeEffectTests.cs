using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Combat;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI.Tests
{
    /// <summary>충전 효과가 행동 제한과 무관하게 게이지 충족 상태를 표시하는지 검증한다.</summary>
    public sealed class SkillSlotChargeEffectTests
    {
        [TestCase("UIVisualTheme")]
        [TestCase("UIVisualTheme_Celadon")]
        public void 전투_이름표는_FPS와_같은_먹선과_투명도를_쓴다(string themeName)
        {
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>(
                $"Assets/10.Datas/UI/{themeName}.asset");
            var fps = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/HUD/UIFrameRateDisplay.prefab").transform.Find("Panel").GetComponent<Image>();
            Assert.That(theme.HudInkHeader, Is.Not.Null);
            Assert.That(theme.HudInkHeader, Is.SameAs(fps.sprite));
            Assert.That(theme.HudInkOpacity, Is.EqualTo(fps.color.a).Within(.001f));
            Assert.That(theme.HudInkHeader.border, Is.Not.EqualTo(Vector4.zero));
        }

        [Test]
        public void 전투_키와_이름표가_중앙_안내를_가리지_않는다()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/HUD/Skill/UI_HUD_Skill.prefab");
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>(
                "Assets/10.Datas/UI/UIVisualTheme.asset");
            var parent = new GameObject("HUD 정렬 검사", typeof(RectTransform));
            parent.SetActive(false);
            try
            {
                var root = Object.Instantiate(prefab, parent.transform);
                var hud = root.GetComponent<UI_HUD_Skill>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(UI_HUD_Skill).GetMethod("EnsureModifierPrompt", flags).Invoke(hud, new object[] { theme });
                var center = (RectTransform)root.transform.Find("SkillModifier");
                var bounds = new Rect(center.anchoredPosition - center.sizeDelta * .5f, center.sizeDelta);
                foreach (var slot in root.GetComponentsInChildren<UISkillSlot>(true))
                {
                    var position = UI_HUD_Skill.SlotPosition(slot.Token);
                    var key = (RectTransform)slot.transform.Find("KeyCap");
                    var label = (RectTransform)slot.transform.Find("LabelRibbon");
                    var frame = (RectTransform)slot.transform.Find("Diamond");
                    Assert.That(key.anchoredPosition.y + key.rect.yMin, Is.GreaterThanOrEqualTo(frame.rect.yMax));
                    foreach (var element in new[] { key, label, frame })
                    {
                        var rect = new Rect(position + element.anchoredPosition + element.rect.min, element.rect.size);
                        Assert.IsFalse(bounds.Overlaps(rect), $"{slot.name}/{element.name}");
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [TestCase(ComboInputToken.LightAttack, ComboInputToken.Skill1)]
        [TestCase(ComboInputToken.HeavyAttack, ComboInputToken.Equipped2)]
        [TestCase(ComboInputToken.Dash, ComboInputToken.Equipped3)]
        [TestCase(ComboInputToken.Jump, ComboInputToken.Equipped4)]
        public void 조합키를_눌러도_슬롯이_이동하지_않는다(ComboInputToken normal, ComboInputToken skill)
        {
            Assert.That(UI_HUD_Skill.SlotPosition(normal), Is.Not.EqualTo(Vector2.zero));
            Assert.That(UI_HUD_Skill.SlotPosition(skill), Is.EqualTo(UI_HUD_Skill.SlotPosition(normal)));
            Assert.That(UI_HUD_Skill.IsSkillSlot(normal), Is.False);
            Assert.That(UI_HUD_Skill.IsSkillSlot(skill), Is.True);
        }

        [Test]
        public void 숨긴_동안_충전된_슬롯은_다시_보일_때_준비_강조를_반복하지_않는다()
        {
            var root = new GameObject("slot", typeof(RectTransform));
            var slot = root.AddComponent<UISkillSlot>();
            try
            {
                slot.SetAbilityState(State(0f, 10f, true, AbilityActivationResult.InsufficientResource));
                slot.SetLayerVisible(false);
                var ready = State(10f, 10f, true, AbilityActivationResult.Success);
                slot.SetAbilityState(ready);
                slot.SetLayerVisible(true);
                slot.SetAbilityState(ready);
                Assert.IsNull(typeof(UISkillSlot).GetField("_slotTween", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(slot));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 충전_효과는_필요_자원과_잠금에만_반응한다()
        {
            var root = new GameObject("slot", typeof(RectTransform));
            var effect = new GameObject("effect", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            effect.transform.SetParent(root.transform);
            var slot = root.AddComponent<UISkillSlot>();
            typeof(UISkillSlot).GetField("_availableEffect", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(slot, effect.GetComponent<Image>());
            typeof(UISkillSlot).GetField("_enableTween", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(slot, false);
            try
            {
                slot.SetAbilityState(State(9f, 10f, true, AbilityActivationResult.InsufficientResource));
                Assert.That(effect.activeSelf, Is.False);
                slot.SetAbilityState(State(10f, 10f, true, AbilityActivationResult.Success));
                Assert.That(effect.activeSelf, Is.True);
                slot.SetAbilityState(State(10f, 10f, true, AbilityActivationResult.InvalidGroundState));
                Assert.That(effect.activeSelf, Is.True);
                slot.SetAbilityState(State(10f, 10f, true, AbilityActivationResult.CooldownActive));
                Assert.That(effect.activeSelf, Is.True);
                slot.SetAbilityState(State(10f, 10f, false, AbilityActivationResult.Locked));
                Assert.That(effect.activeSelf, Is.False);
                slot.SetAbilityState(State(10f, 0f, true, AbilityActivationResult.Success));
                Assert.That(effect.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AbilitySlotViewState State(float current, float required, bool unlocked, AbilityActivationResult reason)
        {
            return new AbilitySlotViewState("test", true, unlocked, reason == AbilityActivationResult.Success,
                reason, current, required, 0f, 0f, null);
        }
    }
}
