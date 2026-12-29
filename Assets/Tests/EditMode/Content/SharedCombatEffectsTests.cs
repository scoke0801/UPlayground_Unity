using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Content.Tests
{
    /// <summary>공유 모델의 클립 오염 방지와 성장 효과 등록을 검사한다.</summary>
    public sealed class SharedCombatEffectsTests
    {
        [Test]
        public void 플레이어와_교체_무기는_비활성_자식에도_기존_궤적을_포함하지_않는다()
        {
            var roots = new[] { "Assets/03.Prefabs/Actor/Player/Models", "Assets/03.Prefabs/Weapon" };
            foreach (var root in roots)
            {
                var ids = AssetDatabase.FindAssets("t:Prefab", new[] { root });
                Assert.IsNotEmpty(ids, root);
                foreach (var id in ids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(id);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert.IsNotNull(model, path);
                    foreach (var component in model.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (!component) continue;
                        string type = component.GetType().FullName;
                        Assert.AreNotEqual("INab.Common.WeaponTrailEffect", type, path);
                        Assert.AreNotEqual("UPlayGround.Components.ActorWeaponTrailController", type, path);
                    }
                }
            }
        }

        [Test]
        public void 레벨업은_회복과_구분되는_단발_효과를_갖는다()
        {
            var database = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/10.Datas/Path/FXPrefabDatabase.asset");
            var settings = new SerializedObject(database);
            var entries = settings.FindProperty("prefabs");
            Assert.That(entries, Is.Not.Null);
            GameObject levelUp = null;
            GameObject heal = null;
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                string key = entry.FindPropertyRelative("key").stringValue;
                var prefab = entry.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (key == "LevelUp") levelUp = prefab;
                if (key == "PlayerHeal") heal = prefab;
            }
            Assert.That(levelUp, Is.Not.Null);
            Assert.That(levelUp, Is.Not.EqualTo(heal));
            var particles = levelUp.GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(particles.Length, Is.GreaterThan(0));
            foreach (var particle in particles) Assert.That(particle.main.loop, Is.False, particle.name);
        }
    }
}
