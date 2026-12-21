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
        public void 전투_패널과_강조_링이_연결되고_FPS_먹선은_유지된다(string themeName)
        {
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>(
                $"Assets/10.Datas/UI/{themeName}.asset");
            var fps = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/HUD/UIFrameRateDisplay.prefab").transform.Find("Panel").GetComponent<Image>();
            Assert.That(theme.CombatPanel, Is.Not.Null);
            Assert.That(theme.ModifierRing, Is.Not.Null);
            Assert.That(theme.BreakIcon, Is.Not.Null);
            Assert.That(theme.ChainUltimateIcon, Is.Not.Null);
            Assert.That(theme.BreakIcon.name, Is.EqualTo("HudBreak"));
            Assert.That(theme.ChainUltimateIcon.name, Is.EqualTo("HudChainUltimate"));
            Assert.That(theme.SkillLandscape, Is.Not.Null);
            Assert.That(theme.SkillLandscape, Is.Not.SameAs(theme.CombatPanel));
            Assert.That(theme.PaintBloom, Is.Not.Null);
            Assert.That(theme.RevivalRing, Is.Not.Null);
            Assert.That(theme.RescueInk, Is.Not.Null);
            Assert.That(theme.RescueInk, Is.Not.SameAs(theme.HudInkHeader));
            Assert.That(theme.HudInkHeader, Is.Not.Null);
            Assert.That(theme.HudInkHeader, Is.SameAs(fps.sprite));
            Assert.That(theme.HudInkOpacity, Is.EqualTo(fps.color.a).Within(.001f));
            Assert.That(theme.HudInkHeader.border, Is.Not.EqualTo(Vector4.zero));
        }

        [Test]
        public void 파티_선택과_각자_스킬_완충은_독립적으로_표시된다()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/HUD/Party/UIHudPartyEntry.prefab");
            var root = new GameObject("파티 표시 검사", typeof(RectTransform));
            try
            {
                var main = Object.Instantiate(prefab, root.transform).GetComponent<UIHudPartyEntry>();
                var ally = Object.Instantiate(prefab, root.transform).GetComponent<UIHudPartyEntry>();
                var ring = main.transform.Find("SelectionCirlcle/Circle_fx_1").GetComponent<Image>();
                var flow = main.transform.Find("SkillGaugeFlow").GetComponent<Image>();
                var other = ally.transform.Find("SkillGaugeFlow").gameObject;
                Assert.That(ring.sprite.name, Is.EqualTo("HudPartyInkRing"));
                Assert.That(flow.sprite, Is.SameAs(ring.sprite));
                Assert.That(flow.material.shader.name, Is.EqualTo("UPlayGround/UI/PartyGaugeWater"));
                Assert.That(UnityEditor.ShaderUtil.ShaderHasError(flow.material.shader), Is.False);
                Assert.That(flow.rectTransform.rect.width, Is.EqualTo(flow.rectTransform.rect.height));
                var frame = (RectTransform)ring.rectTransform.parent;
                Assert.That(flow.rectTransform.anchoredPosition, Is.EqualTo(frame.anchoredPosition));
                Assert.That(flow.rectTransform.rect.size, Is.EqualTo(frame.rect.size));
                Assert.That(flow.raycastTarget, Is.False);
                main.SetSelected(true);
                ally.SetSelected(false);
                main.SetSkillGauge(99, 100);
                ally.SetSkillGauge(100, 100);
                Assert.That(ring.gameObject.activeInHierarchy, Is.True);
                Assert.That(flow.gameObject.activeSelf, Is.False);
                Assert.That(other.activeInHierarchy, Is.True);
                main.SetSkillGauge(100, 100);
                main.SetSelected(false);
                Assert.That(ring.gameObject.activeInHierarchy, Is.False);
                Assert.That(flow.gameObject.activeInHierarchy, Is.True);
                ally.SetDead(true);
                Assert.That(other.activeSelf, Is.False);
                ally.SetDead(false);
                Assert.That(other.activeSelf, Is.True);
                main.SetSkillGauge(0, 0);
                Assert.That(flow.gameObject.activeSelf, Is.False);
                ally.Unbind();
                Assert.That(other.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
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
                var ink = root.transform.Find("CombatInk").GetComponent<Image>();
                Assert.That(ink.sprite, Is.SameAs(theme.CombatPanel));
                Assert.That(ink.raycastTarget, Is.False);
                Assert.That(ink.transform.GetSiblingIndex(), Is.Zero);
                var landscape = root.transform.Find("SkillLandscape").GetComponent<Image>();
                Assert.That(landscape.sprite, Is.SameAs(theme.SkillLandscape));
                Assert.That(landscape.raycastTarget, Is.False);
                Assert.That(landscape.transform.GetSiblingIndex(), Is.EqualTo(1));
                var blend = typeof(UI_HUD_Skill).GetMethod("SetLandscapeBlend", flags);
                foreach (float t in new[] { 1f, .5f, 0f })
                {
                    blend.Invoke(hud, new object[] { t });
                    Assert.That(landscape.canvasRenderer.GetAlpha(), Is.EqualTo(t).Within(.001f));
                    float back = ink.canvasRenderer.GetAlpha() * theme.HudInkOpacity;
                    Assert.That(t * theme.HudInkOpacity + back * (1f - t * theme.HudInkOpacity),
                        Is.EqualTo(theme.HudInkOpacity).Within(.001f));
                }
                Assert.That(center.GetComponent<Image>().sprite, Is.SameAs(theme.ModifierRing));
                var bounds = new Rect(center.anchoredPosition - center.sizeDelta * .5f, center.sizeDelta);
                foreach (var slot in root.GetComponentsInChildren<UISkillSlot>(true))
                {
                    var position = UI_HUD_Skill.SlotPosition(slot.Token);
                    var bloom = slot.transform.Find("PaintBloom").GetComponent<Image>();
                    Assert.That(bloom.sprite, Is.SameAs(theme.PaintBloom));
                    Assert.That(bloom.raycastTarget, Is.False);
                    Assert.That(bloom.transform.GetSiblingIndex(), Is.Zero);
                    var key = (RectTransform)slot.transform.Find("KeyCap");
                    var label = (RectTransform)slot.transform.Find("LabelRibbon");
                    var frame = (RectTransform)slot.transform.Find("Diamond");
                    var icon = (RectTransform)frame.Find("Icon");
                    var data = new UnityEditor.SerializedObject(slot);
                    Assert.That(data.FindProperty("_enableTween").boolValue, Is.True);
                    Assert.That(data.FindProperty("_tweenTarget").objectReferenceValue, Is.SameAs(frame));
                    Assert.That(frame.GetComponent<Image>().color.a, Is.Zero);
                    Assert.That(label.GetComponent<Image>().enabled, Is.False);
                    Assert.That(key.anchoredPosition.y + key.rect.yMin, Is.GreaterThanOrEqualTo(icon.rect.yMax));
                    Assert.That(label.anchoredPosition.y + label.rect.yMax, Is.LessThanOrEqualTo(icon.rect.yMin));
                    foreach (var element in new[] { key, label, icon })
                    {
                        var rect = new Rect(position + element.anchoredPosition + element.rect.min, element.rect.size);
                        Assert.IsFalse(bounds.Overlaps(rect), $"{slot.name}/{element.name}");
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void 대기_중에도_브레이크_방패와_키와_이름이_함께_흐리게_남는다()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/HUD/Skill/UI_HUD_Skill.prefab");
            var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>(
                "Assets/10.Datas/UI/UIVisualTheme.asset");
            var parent = new GameObject("연쇄 안내 검사", typeof(RectTransform));
            parent.SetActive(false);
            try
            {
                var root = Object.Instantiate(prefab, parent.transform);
                var slot = System.Array.Find(root.GetComponentsInChildren<UISkillSlot>(true),
                    item => item.Token == ComboInputToken.Jump);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var idle = typeof(UISkillSlot).GetMethod("SetContextIdle", flags);
                var group = (CanvasGroup)typeof(UISkillSlot).GetField("_dimGroup", flags).GetValue(slot);
                var key = slot.transform.Find("KeyCap").gameObject;
                var hud = root.GetComponent<UI_HUD_Skill>();
                typeof(UI_HUD_Skill).GetField("_contextSlot", flags).SetValue(hud, slot);
                typeof(UI_HUD_Skill).GetMethod("SetContextPrompt", flags).Invoke(hud, new object[] { null, theme });
                typeof(UISkillSlot).GetMethod("SetStateAlpha", flags).Invoke(slot, new object[] { 1f });
                slot.SetLayerVisible(false);
                Assert.That(group.alpha, Is.Zero);
                slot.SetLayerVisible(true);
                Assert.That(group.alpha, Is.EqualTo(theme.ChainIdleAlpha).And.InRange(.01f, .99f));
                var icon = (Image)typeof(UISkillSlot).GetField("_iconImage", flags).GetValue(slot);
                Assert.That(icon.sprite, Is.SameAs(theme.BreakIcon));
                Assert.That(group.blocksRaycasts, Is.False);
                Assert.That(key.activeSelf, Is.True);
                var prompt = key.GetComponent<UIInputPromptIcon>();
                Assert.That(typeof(UIInputPromptIcon).GetField("_actionName", flags).GetValue(prompt),
                    Is.EqualTo(UPlayGround.InputDefine.PlayerAction.Interact));
                var label = (TMPro.TextMeshProUGUI)typeof(UISkillSlot).GetField("_labelText", flags).GetValue(slot);
                Assert.That(label.enabled, Is.True);
                Assert.That(label.text, Is.EqualTo("브레이크"));
                Assert.That(key.transform.IsChildOf(group.transform), Is.True);
                Assert.That(label.transform.IsChildOf(group.transform), Is.True);
                idle.Invoke(slot, new object[] { false, theme });
                Assert.That(group.alpha, Is.EqualTo(1f));
                Assert.That(group.blocksRaycasts, Is.True);
                Assert.That(key.activeSelf, Is.True);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void 대시는_아래에_상황별_안내는_오른쪽에_둔다()
        {
            var center = Vector2.Scale(UI_HUD_Skill.CombatHudSize, new Vector2(-.5f, .5f));
            var dash = UI_HUD_Skill.SlotPosition(ComboInputToken.Dash) - center;
            var prompt = UI_HUD_Skill.SlotPosition(ComboInputToken.Jump) - center;
            Assert.That(dash.x, Is.Zero);
            Assert.That(dash.y, Is.LessThan(0));
            Assert.That(prompt.x, Is.GreaterThan(0));
            Assert.That(prompt.y, Is.Zero);
        }

        [Test]
        public void 연쇄_대기와_완주_인원별_보상은_파티_설정을_따른다()
        {
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<UPlayGround.Data.Party.PartyConfigSO>(
                "Assets/10.Datas/Party/PartyConfig.asset").companions;
            Assert.That(rules.chainWindowSeconds, Is.Positive);
            Assert.That(rules.chainTimeScale, Is.InRange(.001f, .999f));
            Assert.That(rules.burstRadius, Is.Positive);
            Assert.That(rules.BurstMultiplier(1), Is.Zero);
            for (int count = 2; count <= 4; count++)
                Assert.That(rules.BurstMultiplier(count), Is.GreaterThan(rules.BurstMultiplier(count - 1)));
        }

        [TestCase(ComboInputToken.LightAttack, ComboInputToken.Skill1)]
        [TestCase(ComboInputToken.HeavyAttack, ComboInputToken.Equipped2)]
        [TestCase(ComboInputToken.Dash, ComboInputToken.Equipped4)]
        [TestCase(ComboInputToken.Jump, ComboInputToken.Equipped3)]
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
