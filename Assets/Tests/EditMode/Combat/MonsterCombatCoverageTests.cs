using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.Components;

namespace UPlayGround.Combat.Tests
{
    /// <summary>휘청임과 버티기가 일부 몬스터에만 연결된 채 남지 않았는지 데이터 전체를 훑는다.</summary>
    public sealed class MonsterCombatCoverageTests
    {
        private const string TreeRoot = "Assets/10.Datas/AI/BehaviorTree/";

        [Test]
        public void 휴머노이드가_아닌_몬스터는_모두_휘청일_본이_지정되어_있다()
        {
            var missing = new List<string>();
            int count = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/03.Prefabs", "Assets/10.Datas" })
                         .Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<MonsterActor>() == null) continue;
                Avatar avatar = prefab.GetComponentsInChildren<Animator>(true).Select(a => a.avatar).FirstOrDefault(a => a != null);
                if (avatar != null && avatar.isHuman) continue;
                count++;
                var recoil = prefab.GetComponent<HitRecoilPose>();
                if (recoil == null) { missing.Add(path); continue; }
                using var data = new SerializedObject(recoil);
                SerializedProperty bones = data.FindProperty("_spineBones");
                bool linked = bones.arraySize > 0;
                for (int i = 0; i < bones.arraySize; i++)
                    linked &= bones.GetArrayElementAtIndex(i).objectReferenceValue is Transform bone && bone.IsChildOf(prefab.transform);
                if (!linked) missing.Add(path + " (본 참조 없음)");
            }
            Assert.That(count, Is.GreaterThan(50), "비휴머노이드 몬스터 프리팹을 찾지 못했다");
            Assert.That(missing, Is.Empty, string.Join("\n", missing));
        }

        [Test]
        public void 지상_몬스터의_행동_트리는_모두_버틸_수_있다()
        {
            var missing = new List<string>();
            int count = 0;
            foreach (string path in Directory.GetFiles(TreeRoot + "SourceJson", "*.json", SearchOption.AllDirectories)
                         .Select(path => path.Replace('\\', '/')).Where(path => !path.Contains("/Test/") && !path.EndsWith("/example.json")))
            {
                string json = File.ReadAllText(path);
                if (json.Contains("\"actorKind\": \"Flying\"")) continue;
                count++;
                if (!json.Contains("\"BeginDefiance\"")) { missing.Add(path); continue; }
                string id = Path.GetFileNameWithoutExtension(path);
                var tree = AssetDatabase.LoadAssetAtPath<BehaviorTreeAsset>($"{TreeRoot}Generated/BT_{id}.asset")
                    ?? AssetDatabase.LoadAssetAtPath<BehaviorTreeAsset>($"{TreeRoot}Generated/{id}.asset");
                if (tree != null && !tree.Nodes.Any(node => node is BeginDefianceNode)) missing.Add($"{path} (가져오지 않음)");
            }
            Assert.That(count, Is.GreaterThan(20), "행동 데이터를 찾지 못했다");
            Assert.That(missing, Is.Empty, string.Join("\n", missing));
        }
    }
}
