using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Combat;

namespace UPlayGround.UI.Tests
{
    public sealed class EnemyHpBarTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase("UIVisualTheme")]
        [TestCase("UIVisualTheme_Celadon")]
        public void 적_속성은_플레이어와_같은_문양을_사용한다(string themeName)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>($"Assets/10.Datas/UI/{themeName}.asset");
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/UI/HUD/UI_HUD_PlayerInfo.prefab");
            var data = new SerializedObject(player.GetComponentInChildren<UI_HUD_PlayerInfo>(true));
            var icons = data.FindProperty("_elementIcons");
            Assert.That(icons.arraySize, Is.EqualTo(System.Enum.GetValues(typeof(CombatElement)).Length));
            for (int i = 0; i < icons.arraySize; ++i)
            {
                var entry = icons.GetArrayElementAtIndex(i);
                var element = (CombatElement)entry.FindPropertyRelative("element").intValue;
                var sprite = theme.EnemyElement(element);
                Assert.That(sprite, Is.Not.Null);
                Assert.That(sprite, Is.SameAs(entry.FindPropertyRelative("sprite").objectReferenceValue));
            }
        }

        [Test]
        public void 보스와_일반을_번갈아_배치하면_상단_고정과_폭이_복원된다()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/UI/WorldSpace/UIActorHpBar.prefab");
            var parent = new GameObject("체력바 검사", typeof(RectTransform));
            parent.SetActive(false);
            try
            {
                var root = Object.Instantiate(prefab, parent.transform);
                var view = root.GetComponent("UIActorHpBar");
                var type = view.GetType();
                type.GetMethod("Awake", Private).Invoke(view, null);
                var theme = AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>("Assets/10.Datas/UI/UIVisualTheme.asset");
                type.GetField("_theme", Private).SetValue(view, theme);
                var rect = (RectTransform)root.transform;
                foreach (bool boss in new[] { false, true, false })
                {
                    type.GetField("_isBoss", Private).SetValue(view, boss);
                    type.GetMethod("Layout", Private).Invoke(view, new object[] { 26, "숲의 수호자" });
                    Assert.That(rect.anchorMin.y, Is.EqualTo(boss ? 1f : .5f));
                    Assert.That(rect.sizeDelta.x, Is.EqualTo(boss ? theme.BossWidth : theme.EnemyWidth));
                    Assert.That(rect.Find("LevelText").GetComponent<TMP_Text>().text, Does.Contain("숲의 수호자"));
                    Assert.That(rect.Find("HpPanel/HpText").gameObject.activeSelf, Is.False);
                    type.GetMethod("UpdatePoise").Invoke(view, new object[] { 100f, 100f });
                    Assert.That(rect.Find("PoisePanel").gameObject.activeSelf, Is.EqualTo(boss));
                    type.GetMethod("UpdatePoise").Invoke(view, new object[] { 50f, 100f });
                    Assert.That(rect.Find("PoisePanel").gameObject.activeSelf, Is.True);
                    type.GetMethod("RefreshElement", Private).Invoke(view, new object[] { CombatElement.Fire });
                    Assert.That(rect.Find("breakPanel/breakIcon").GetComponent<Image>().sprite,
                        Is.SameAs(theme.EnemyElement(CombatElement.Fire)));
                    var rim = rect.Find("breakPanel/BreakRim").GetComponent<Image>();
                    var frame = (RectTransform)rect.Find("breakPanel/ElementFrame");
                    var originalSize = frame.sizeDelta;
                    var setBreak = type.GetMethod("SetBreakGaugeEmptyUiActive");
                    setBreak.Invoke(view, new object[] { true });
                    Assert.That(rim.enabled, Is.True);
                    var health = (RectTransform)rect.Find("HealthFrame");
                    float right = rim.transform.parent.localPosition.x + rim.rectTransform.sizeDelta.x / Mathf.Sqrt(2f);
                    Assert.That(right, Is.LessThan(health.localPosition.x - health.sizeDelta.x * .5f));
                    setBreak.Invoke(view, new object[] { false });
                    Assert.That(rim.enabled, Is.False);
                    Assert.That(frame.sizeDelta, Is.EqualTo(originalSize));
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }
    }
}
