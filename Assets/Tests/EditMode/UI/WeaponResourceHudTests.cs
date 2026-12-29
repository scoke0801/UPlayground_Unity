using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI.Tests
{
    public sealed class WeaponResourceHudTests
    {
        [Test]
        public void 무기_전환과_연속_소모에서_칸_위치와_채움_경계를_유지한다()
        {
            var style = AssetDatabase.LoadAssetAtPath<WeaponResourceStyleSO>("Assets/10.Datas/UI/WeaponResourceStyle.asset");
            var host = new GameObject("무기 HUD 검증", typeof(RectTransform));
            try
            {
                var type = typeof(WeaponResourceStyleSO).Assembly.GetType("UPlayGround.UI.InputPrompt.WeaponResourceHud", true);
                var hud = System.Activator.CreateInstance(type, host.transform, style);
                var present = type.GetMethod("Present", BindingFlags.NonPublic | BindingFlags.Instance);
                var root = (RectTransform)host.transform.Find("WeaponResource");
                var icon = root.Find("무기").GetComponent<RawImage>();
                int children = 0;
                foreach (var entry in style.weapons)
                {
                    void Set(int value, float partial = 0) =>
                        present.Invoke(hud, new object[] { entry.weapon, 3, value, partial });

                    Set(0);
                    Assert.That(root.anchoredPosition, Is.EqualTo(style.offset));
                    bool corner = entry.weapon is not (WeaponType.DoubleAxe or WeaponType.GreatSword or WeaponType.Bow);
                    Assert.That(root.gameObject.activeSelf, Is.EqualTo(corner), entry.weapon.ToString());
                    if (!corner)
                    {
                        Set(3);
                        Assert.That(root.gameObject.activeSelf, Is.False);
                        continue;
                    }
                    Assert.That(icon.texture, Is.SameAs(entry.icon));
                    if (children == 0) children = root.childCount;
                    var fills = new List<RawImage>();
                    foreach (Transform child in root)
                        if (child.name == "충전") fills.Add(child.GetComponent<RawImage>());
                    Assert.That(fills.Count, Is.EqualTo(3));
                    Set(3);
                    Assert.That(icon.material, Is.SameAs(style.readyMaterial));
                    float bottom = fills[1].rectTransform.anchoredPosition.y - fills[1].rectTransform.rect.height * .5f;
                    foreach (var fill in fills)
                    {
                        Assert.That(fill.texture, Is.SameAs(entry.cellMasks));
                        Assert.That(fill.enabled, Is.True);
                        Assert.That(fill.uvRect.height, Is.EqualTo(1));
                    }
                    Set(1, .6f);
                    Assert.That(icon.material, Is.SameAs(icon.defaultMaterial));
                    Assert.That(fills[1].uvRect.height, Is.EqualTo(.6f));
                    Assert.That(fills[1].rectTransform.anchoredPosition.y - fills[1].rectTransform.rect.height * .5f,
                        Is.EqualTo(bottom).Within(.001f));
                    Assert.That(fills[2].enabled, Is.False);
                    Set(3);
                    Set(0);
                    Assert.That(fills.TrueForAll(fill => !fill.enabled), Is.True);
                    Assert.That(root.childCount, Is.EqualTo(children));
                }
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void 창은_두칸에서도_타오름을_구분하고_쌍검은_마지막칸만_식는다()
        {
            var style = AssetDatabase.LoadAssetAtPath<WeaponResourceStyleSO>("Assets/10.Datas/UI/WeaponResourceStyle.asset");
            var host = new GameObject("자원 변화", typeof(RectTransform));
            try
            {
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var type = typeof(WeaponResourceStyleSO).Assembly.GetType("UPlayGround.UI.InputPrompt.WeaponResourceHud", true);
                var hud = System.Activator.CreateInstance(type, host.transform, style);
                var present = type.GetMethod("Present", flags);
                void Draw(WeaponType weapon, int cells, bool lit, float fill)
                {
                    type.GetField("_lit", flags).SetValue(hud, lit);
                    type.GetField("_coolFill", flags).SetValue(hud, fill);
                    present.Invoke(hud, new object[] { weapon, 3, cells, 0f });
                }
                var root = host.transform.Find("WeaponResource");
                var flame = root.Find("타오름 위").GetComponent<RawImage>();
                Draw(WeaponType.Spear, 2, false, 1);
                Assert.IsFalse(flame.enabled);
                Draw(WeaponType.Spear, 2, true, 1);
                Assert.IsTrue(flame.enabled);
                Draw(WeaponType.Spear, 1, true, 1);
                Assert.IsTrue(flame.enabled);
                Draw(WeaponType.Spear, 0, false, 1);
                Assert.IsFalse(flame.enabled);
                Draw(WeaponType.DualBlade, 3, false, 1);
                Draw(WeaponType.DualBlade, 3, false, .5f);
                var heights = new List<float>();
                foreach (Transform child in root)
                    if (child.name == "충전") heights.Add(child.GetComponent<RawImage>().uvRect.height);
                CollectionAssert.AreEqual(new[] { 1f, 1f, .5f }, heights);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void 활_당기기는_끝점과_별도로_호를_그릴_렌더러와_메시를_가진다()
        {
            var style = AssetDatabase.LoadAssetAtPath<WeaponResourceStyleSO>("Assets/10.Datas/UI/WeaponResourceStyle.asset");
            var host = new GameObject("월드 HUD", typeof(RectTransform), typeof(Canvas));
            try
            {
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var type = typeof(WeaponResourceStyleSO).Assembly.GetType("UPlayGround.UI.WeaponWorldHud+Waist", true);
                System.Activator.CreateInstance(type, flags, null, new object[] { host.transform, style }, null);
                var ring = host.transform.Find("허리 옆/당기기");
                Assert.IsNotNull(ring.GetComponent<CanvasRenderer>());
                var graphic = ring.GetComponent<Graphic>();
                graphic.GetType().GetMethod("Set", flags).Invoke(graphic, new object[] { style, .7f, -1f, false });
                using var mesh = new VertexHelper();
                graphic.GetType().GetMethod("OnPopulateMesh", flags, null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(graphic, new object[] { mesh });
                Assert.That(mesh.currentIndexCount, Is.GreaterThan(0));
                Assert.IsFalse(graphic.raycastTarget);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase("UIVisualTheme")]
        [TestCase("UIVisualTheme_Celadon")]
        [TestCase("UIVisualTheme_Ink")]
        public void 테마별_무기_자원과_효과가_독립적으로_연결된다(string themeName)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>($"Assets/10.Datas/UI/{themeName}.asset");
            var style = theme.WeaponResource;
            Assert.That(style, Is.Not.Null);
            Assert.That(style.readyMaterial, Is.Not.Null);
            Assert.That(style.readyMaterial.shader.isSupported, Is.True);
            var textures = new HashSet<Texture2D>();
            foreach (var layer in new[] { style.background, style.glow, style.glint, style.stroke })
            {
                Assert.That(layer, Is.Not.Null);
                Assert.That(textures.Add(layer), Is.True);
            }
            var weapons = new HashSet<WeaponType>();
            foreach (var entry in style.weapons)
            {
                Assert.That(weapons.Add(entry.weapon), Is.True);
                var placement = entry.weapon switch
                {
                    WeaponType.Bow => WeaponResourceStyleSO.Placement.Beside | WeaponResourceStyleSO.Placement.Target,
                    WeaponType.Staff => WeaponResourceStyleSO.Placement.Corner | WeaponResourceStyleSO.Placement.Beside,
                    WeaponType.GreatSword or WeaponType.DoubleAxe => WeaponResourceStyleSO.Placement.Beside,
                    _ => WeaponResourceStyleSO.Placement.Corner
                };
                Assert.That(entry.placement, Is.EqualTo(placement), entry.weapon.ToString());
                Assert.That(entry.icon, Is.Not.Null);
                Assert.That(textures.Add(entry.icon), Is.True);
                Assert.That(entry.cellMasks, Is.Not.Null, entry.weapon.ToString());
                Assert.That(textures.Add(entry.cellMasks), Is.True);
                Assert.That(entry.cellMasks.width, Is.EqualTo(entry.cellMasks.height * 3));
                Assert.That(entry.iconScale, Is.Positive);
                Assert.That(entry.tint.grayscale, Is.GreaterThan(entry.empty.grayscale));
                Assert.That(entry.highlight.a, Is.Positive);
            }
            CollectionAssert.IsSubsetOf(new[] { WeaponType.Katana, WeaponType.GreatSword, WeaponType.SwordShield,
                WeaponType.DoubleAxe, WeaponType.Bow, WeaponType.DualBlade, WeaponType.Spear, WeaponType.Staff }, weapons);
            Assert.That(style.riseSeconds, Is.Positive);
            Assert.That(style.spendSeconds, Is.Positive);
        }
    }
}
