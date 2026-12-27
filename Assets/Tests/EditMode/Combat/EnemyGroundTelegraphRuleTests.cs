using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat.Tests
{
    /// <summary>기본 공격은 바닥 범위 표시 없이 몸의 준비 동작으로만 읽히게 하는 규칙을 검사한다.</summary>
    public sealed class EnemyGroundTelegraphRuleTests
    {
        [Test]
        public void 기본_공격은_표시를_켜도_바닥에_그리지_않는다()
        {
            var attack = new AbilityAttackInfo { attackCategory = AbilityAttackCategory.Basic, useTelegraph = true };
            Assert.That(attack.ShowsGroundTelegraph, Is.False);

            attack.aiRoles = AbilityAIRole.Signature;
            Assert.That(attack.ShowsGroundTelegraph, Is.True, "대표기로 지정한 돌진·급강하는 특수 공격이다");
        }

        [TestCase(AbilityAttackCategory.Heavy)]
        [TestCase(AbilityAttackCategory.Skill)]
        public void 특수_공격의_표시는_그대로_남는다(AbilityAttackCategory category)
        {
            var attack = new AbilityAttackInfo { attackCategory = category, useTelegraph = true };
            Assert.That(attack.ShowsGroundTelegraph, Is.True);
            attack.useTelegraph = false;
            Assert.That(attack.ShowsGroundTelegraph, Is.False);
        }

        [Test]
        public void 모든_공격_데이터에서_기본_공격의_바닥_표시가_꺼져_있다()
        {
            var marked = new List<string>();
            int count = 0;
            foreach (string path in AssetDatabase.FindAssets("t:UPlayGroundMotionAbilityPayloadSO", new[] { "Assets/10.Datas" })
                         .Select(AssetDatabase.GUIDToAssetPath).Distinct())
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset == null) continue;
                using var data = new SerializedObject(asset);
                SerializedProperty info = data.FindProperty("attackInfo");
                if (info == null) continue;
                count++;
                bool ordinary = info.FindPropertyRelative("attackCategory").intValue == (int)AbilityAttackCategory.Basic
                    && (info.FindPropertyRelative("aiRoles").intValue & (int)AbilityAIRole.Signature) == 0;
                if (ordinary && info.FindPropertyRelative("useTelegraph").boolValue) marked.Add($"{path} ({asset.name})");
            }
            Assert.That(count, Is.GreaterThan(100), "공격 데이터를 찾지 못했다");
            Assert.That(marked, Is.Empty, string.Join("\n", marked));
        }
    }
}
