using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI.Tests
{
    public sealed class WeaponResourceHudTests
    {
        [TestCase("UIVisualTheme")]
        [TestCase("UIVisualTheme_Celadon")]
        [TestCase("UIVisualTheme_Ink")]
        public void 테마별_무기_자원과_효과가_독립적으로_연결된다(string themeName)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>($"Assets/10.Datas/UI/{themeName}.asset");
            var style = theme.WeaponResource;
            Assert.That(style, Is.Not.Null);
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
                Assert.That(entry.icon, Is.Not.Null);
                Assert.That(textures.Add(entry.icon), Is.True);
            }
            CollectionAssert.IsSubsetOf(new[] { WeaponType.Katana, WeaponType.GreatSword, WeaponType.SwordShield,
                WeaponType.Bow, WeaponType.DualBlade, WeaponType.Spear, WeaponType.Staff }, weapons);
            Assert.That(style.riseSeconds, Is.Positive);
            Assert.That(style.riseDistance, Is.Positive);
        }
    }
}
