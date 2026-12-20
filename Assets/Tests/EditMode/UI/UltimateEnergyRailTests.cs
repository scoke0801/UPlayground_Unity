using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Ability.Core;

namespace UPlayGround.UI.Tests
{
    /// <summary>필살기 에너지 레일의 프리팹 연결, 채움 경계, 눈금 점등, 준비 표시를 검증합니다.</summary>
    public sealed class UltimateEnergyRailTests
    {
        private const string Prefab = "Assets/03.Prefabs/UI/HUD/UI_HUD_PlayerInfo.prefab";
        private GameObject _hud;
        private UIUltimateEnergyRail _rail;

        [SetUp]
        public void SetUp()
        {
            _hud = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            _rail = _hud.GetComponentInChildren<UIUltimateEnergyRail>(true);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_hud);

        [Test]
        public void 버프_행과_펫_발동_알림은_레일_위에서_겹치지_않는다()
        {
            var effects = (RectTransform)_hud.transform.Find("EffectArea");
            var rail = (RectTransform)_rail.transform;
            Assert.That(effects.anchoredPosition.y - rail.anchoredPosition.y, Is.InRange(40f, 65f));
            foreach (string name in new[] { "PetSupport", "PetSupportSecond" })
            {
                var pet = (RectTransform)_hud.transform.Find(name);
                Assert.That(pet.anchoredPosition.x - pet.rect.width * .5f,
                    Is.GreaterThan(effects.anchoredPosition.x + effects.rect.width * .5f));
                var indicator = pet.GetComponent<UIPetSupportIndicator>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(UIPetSupportIndicator).GetMethod("OnEnable", flags).Invoke(indicator, null);
                var data = new SerializedObject(indicator);
                Assert.That(((Image)data.FindProperty("_icon").objectReferenceValue).enabled, Is.False);
                Assert.That(((TMPro.TMP_Text)data.FindProperty("_status").objectReferenceValue).enabled, Is.False);
                typeof(UIPetSupportIndicator).GetMethod("Update", flags).Invoke(indicator, null);
                Assert.That(((Image)data.FindProperty("_icon").objectReferenceValue).enabled, Is.False);
                Assert.That(((TMPro.TMP_Text)data.FindProperty("_status").objectReferenceValue).enabled, Is.False);
                if (name == "PetSupport")
                {
                    typeof(UIPetSupportIndicator).GetField("_flashEnds", flags).SetValue(indicator, Time.unscaledTime + 1f);
                    typeof(UIPetSupportIndicator).GetMethod("Update", flags).Invoke(indicator, null);
                    Assert.That(((TMPro.TMP_Text)data.FindProperty("_status").objectReferenceValue).enabled, Is.True);
                    typeof(UIPetSupportIndicator).GetField("_flashEnds", flags).SetValue(indicator, 0f);
                    typeof(UIPetSupportIndicator).GetMethod("Update", flags).Invoke(indicator, null);
                    Assert.That(((TMPro.TMP_Text)data.FindProperty("_status").objectReferenceValue).enabled, Is.False);
                }
            }
        }

        [Test]
        public void HUD_레일의_필수_참조가_연결되어_있다()
        {
            Assert.That(_rail, Is.Not.Null);
            var data = new SerializedObject(_rail);
            foreach (string field in new[] { "_fillArea", "_energyFill", "_trailFill", "_head", "_readyGlow", "_group", "_sparks", "_keyPrompt", "_sealMark" })
                Assert.That(data.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            Assert.That(data.FindProperty("_glints").arraySize, Is.EqualTo(2));
            var energy = (Image)data.FindProperty("_energyFill").objectReferenceValue;
            Assert.That(energy.material.shader.name, Is.EqualTo("UPlayGround/UI/UltimateRailEnergyCanvas"));
            var sparks = (Graphic)data.FindProperty("_sparks").objectReferenceValue;
            Assert.That(sparks.material.shader.name, Is.EqualTo("UPlayGround/UI/UltimateRailSparksCanvas"));
            var prompt = ((RectTransform)data.FindProperty("_keyPrompt").objectReferenceValue)
                .GetComponentInChildren<UPlayGround.UI.InputPrompt.UIInputPromptIcon>(true);
            Assert.That(prompt, Is.Not.Null, "발동 키는 장치별 글리프 시스템으로 표시한다");
            var markers = data.FindProperty("_markers");
            Assert.That(markers.arraySize, Is.GreaterThanOrEqualTo(1));
            for (int i = 0; i < markers.arraySize; i++)
            {
                Assert.That(markers.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue, Is.Not.Null);
                Assert.That(markers.GetArrayElementAtIndex(i).FindPropertyRelative("lit").objectReferenceValue, Is.Not.Null);
            }
            var fill = (Image)data.FindProperty("_energyFill").objectReferenceValue;
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));
        }

        [TestCase(70f, 100f, .7f)]
        [TestCase(-5f, 100f, 0f)]
        [TestCase(250f, 100f, 1f)]
        [TestCase(50f, 0f, 0f)]
        [TestCase(float.NaN, 100f, 0f)]
        public void 채움은_정규화된_자원량을_따른다(float current, float maximum, float expected)
        {
            _rail.SetResource(current, maximum, immediate: true);
            Assert.That(EnergyFill().fillAmount, Is.EqualTo(expected).Within(.0001f));
        }

        [Test]
        public void 속성_색은_레일과_불티에_적용되고_기존_투명도는_유지된다()
        {
            var data = new SerializedObject(_rail);
            var energy = (Graphic)data.FindProperty("_energyFill").objectReferenceValue;
            var sparks = (Graphic)data.FindProperty("_sparks").objectReferenceValue;
            float energyAlpha = energy.color.a;
            float sparksAlpha = sparks.color.a;
            _rail.SetElementColor(Color.cyan);
            Assert.That(energy.color, Is.EqualTo(new Color(0f, 1f, 1f, energyAlpha)));
            Assert.That(sparks.color, Is.EqualTo(new Color(0f, 1f, 1f, sparksAlpha)));
            _rail.SetElementColor(Color.red);
            Assert.That(energy.color, Is.EqualTo(new Color(1f, 0f, 0f, energyAlpha)));
        }

        [Test]
        public void 잔량과_같은_잔상은_에너지_윤곽을_덮지_않는다()
        {
            var trail = (Image)new SerializedObject(_rail).FindProperty("_trailFill").objectReferenceValue;
            _rail.SetResource(35f, 100f, immediate: true);
            Assert.That(trail.enabled, Is.False);
            _rail.SetResource(100f, 100f, immediate: true);
            Assert.That(trail.enabled, Is.False);
        }

        [Test]
        public void 눈금은_넘어선_구간만_점등한다()
        {
            var markers = new SerializedObject(_rail).FindProperty("_markers");
            int count = markers.arraySize;
            float firstRatio = 1f / (count + 1);
            _rail.SetResource(firstRatio * 100f - 1f, 100f, immediate: true);
            for (int i = 0; i < count; i++)
                Assert.That(Lit(markers, i).activeSelf, Is.False, $"marker {i}");
            _rail.SetResource(100f, 100f, immediate: true);
            for (int i = 0; i < count; i++)
                Assert.That(Lit(markers, i).activeSelf, Is.True, $"marker {i}");
            _rail.SetResource(firstRatio * 100f + 1f, 100f, immediate: true);
            Assert.That(Lit(markers, 0).activeSelf, Is.True);
            if (count > 1) Assert.That(Lit(markers, 1).activeSelf, Is.False);
        }

        [Test]
        public void 준비_연출은_일시_제한에_유지되고_자원_소비시_꺼진다()
        {
            var data = new SerializedObject(_rail);
            var glow = ((Graphic)data.FindProperty("_readyGlow").objectReferenceValue).gameObject;
            var group = (CanvasGroup)data.FindProperty("_group").objectReferenceValue;
            var prompt = ((RectTransform)data.FindProperty("_keyPrompt").objectReferenceValue).gameObject;
            _rail.SetResource(100f, 100f, immediate: true);
            _rail.SetAbilityState(true, State(true, AbilityActivationResult.Success));
            Assert.That(glow.activeSelf, Is.True);
            Assert.That(prompt.activeSelf, Is.True, "준비 완료 시 레일 끝에 발동 키를 안내한다");
            Assert.That(group.alpha, Is.EqualTo(1f));
            _rail.SetAbilityState(true, State(false, AbilityActivationResult.BlockedByTag));
            Assert.That(glow.activeSelf, Is.True);
            Assert.That(prompt.activeSelf, Is.True);
            Assert.That(group.alpha, Is.EqualTo(1f));
            _rail.SetResource(50f, 100f, immediate: true);
            _rail.SetAbilityState(true, State(false, AbilityActivationResult.InsufficientResource));
            Assert.That(glow.activeSelf, Is.False);
            Assert.That(prompt.activeSelf, Is.False, "발동 후에는 키 안내가 즉시 사라진다");
            Assert.That(group.alpha, Is.EqualTo(1f), "자원 부족은 채움량으로 전달한다");
            _rail.SetAbilityState(true, State(false, AbilityActivationResult.BlockedByTag));
            Assert.That(group.alpha, Is.LessThan(1f));
        }

        [Test]
        public void 미습득_필살기도_공용_스킬_게이지는_표시한다()
        {
            var data = new SerializedObject(_rail);
            var fillArea = ((RectTransform)data.FindProperty("_fillArea").objectReferenceValue).gameObject;
            var seal = (GameObject)data.FindProperty("_sealMark").objectReferenceValue;
            var prompt = ((RectTransform)data.FindProperty("_keyPrompt").objectReferenceValue).gameObject;
            _rail.SetResource(100f, 100f, immediate: true);
            _rail.SetAbilityState(true, State(false, AbilityActivationResult.Locked));
            Assert.That(fillArea.activeSelf, Is.True, "T/E가 사용하는 공용 게이지는 R 잠금 중에도 표시한다");
            Assert.That(seal.activeSelf, Is.False);
            Assert.That(prompt.activeSelf, Is.False);
            _rail.SetAbilityState(true, State(true, AbilityActivationResult.Success));
            Assert.That(fillArea.activeSelf, Is.True, "습득하면 쌓아 둔 충전량이 바로 보인다");
            Assert.That(seal.activeSelf, Is.False);
            Assert.That(prompt.activeSelf, Is.True);
        }

        [Test]
        public void 공용_게이지는_한_칸마다_점등하고_완충하면_양끝을_밝힌다()
        {
            var data = new SerializedObject(_rail);
            var markers = data.FindProperty("_markers");
            Assert.That(markers.arraySize, Is.EqualTo(2));
            for (int i = 0; i < markers.arraySize; i++)
            {
                var root = (RectTransform)markers.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue;
                Assert.That(root.gameObject.activeSelf, Is.True);
                Assert.That(root.anchoredPosition.x, Is.EqualTo((i - .5f) * root.parent.GetComponent<RectTransform>().rect.width / 3f).Within(.01f));
            }
            _rail.SetResource(1f, 3f, true);
            Assert.That(Lit(markers, 0).activeSelf, Is.True);
            Assert.That(Lit(markers, 1).activeSelf, Is.False);
            _rail.SetResource(2f, 3f, true);
            Assert.That(Lit(markers, 1).activeSelf, Is.True);
            var sparks = ((Graphic)data.FindProperty("_sparks").objectReferenceValue).gameObject;
            _rail.Tick(1f, false);
            Assert.That(sparks.activeSelf, Is.False);
            _rail.SetResource(3f, 3f, true);
            _rail.SetAbilityState(true, State(false, AbilityActivationResult.Locked));
            _rail.Tick(2f, false);
            Assert.That(sparks.activeSelf, Is.True);
            _rail.Tick(3f, true);
            Assert.That(sparks.activeSelf, Is.False);
            foreach (string name in new[] { "Glint_L", "Glint_R" })
                Assert.That(_rail.transform.Find(name).gameObject.activeSelf, Is.True);
            _rail.SetResource(2f, 3f, true);
            _rail.Tick(4f, false);
            Assert.That(sparks.activeSelf, Is.False);
            foreach (string name in new[] { "Glint_L", "Glint_R" })
                Assert.That(_rail.transform.Find(name).gameObject.activeSelf, Is.False);
        }

        [Test]
        public void 구름_눈금은_각_칸의_충전과_소비에_따라_별빛과_불티를_전환한다()
        {
            var data = new SerializedObject(_rail);
            var markers = data.FindProperty("_markers");
            var ends = (Graphic)data.FindProperty("_sparks").objectReferenceValue;
            for (int i = 0; i < markers.arraySize; i++)
            {
                var marker = markers.GetArrayElementAtIndex(i);
                var root = (RectTransform)marker.FindPropertyRelative("root").objectReferenceValue;
                var fx = (Graphic)marker.FindPropertyRelative("sparks").objectReferenceValue;
                Assert.That(root.GetComponent<Image>().sprite.name, Is.EqualTo("Rail_CloudSeal"));
                Assert.That(fx.material.shader, Is.EqualTo(ends.material.shader));
                Assert.That(fx.transform.parent, Is.EqualTo(root));
                _rail.SetResource(i + 1, 3f, true);
                _rail.Tick(1f, false);
                Assert.That(fx.gameObject.activeSelf, Is.True);
                _rail.Tick(2f, true);
                Assert.That(fx.gameObject.activeSelf, Is.False);
                Assert.That(Lit(markers, i).activeSelf, Is.True);
                _rail.SetResource(i, 3f, true);
                _rail.Tick(3f, false);
                Assert.That(fx.gameObject.activeSelf, Is.False);
                Assert.That(Lit(markers, i).activeSelf, Is.False);
                Assert.That(root.gameObject.activeSelf, Is.True);
            }
        }

        private Image EnergyFill() =>
            (Image)new SerializedObject(_rail).FindProperty("_energyFill").objectReferenceValue;

        private static GameObject Lit(SerializedProperty markers, int index) =>
            ((Graphic)markers.GetArrayElementAtIndex(index).FindPropertyRelative("lit").objectReferenceValue).gameObject;

        private static AbilitySlotViewState State(bool ready, AbilityActivationResult reason) =>
            new AbilitySlotViewState("test", true, true, ready, reason, 100f, 100f, 0f, 5f, string.Empty);
    }
}
