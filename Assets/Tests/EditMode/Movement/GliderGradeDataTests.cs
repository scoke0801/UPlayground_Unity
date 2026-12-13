using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;
using UPlayGround.Data.Path;
using UPlayGround.Data.UI;
using UPlayGround.MovementController;

namespace UPlayGround.Movement.Tests
{
    /// <summary>저장된 행글라이더 등급·장비·지급 데이터가 설계 계약을 지키는지 확인한다.</summary>
    public sealed class GliderGradeDataTests
    {
        private const string EquipmentPath = "Assets/10.Datas/Item/Equipment/Glider_00{0}.asset";

        private static EquipmentSO LoadGlider(int grade)
        {
            string path = string.Format(EquipmentPath, grade);
            var item = AssetDatabase.LoadAssetAtPath<EquipmentSO>(path);
            Assert.That(item, Is.Not.Null, path);
            Assert.That(item.equipSlot, Is.EqualTo(EquipPosition.Glider), path);
            Assert.That(item.itemId, Is.EqualTo(600 + grade), path);
            Assert.That(item.grantRandomGrowthAttributes, Is.False, path);
            Assert.That(item.gliderProfile, Is.Not.Null, path);
            Assert.That(item.gliderProfile.HasValidValues, Is.True, path);
            return item;
        }

        // 수평·스태미나는 장비 도입 전 값을 유지하고, 상승·하강 폭만 W/S 체감을 위해 키운 값이다.
        [Test]
        public void 삼등급은_기준_비행수치를_유지한다()
        {
            GliderGradeProfileSO glider = LoadGlider(3).gliderProfile;
            Assert.That(glider.cruiseSpeed, Is.EqualTo(10f));
            Assert.That(glider.turnSpeed, Is.EqualTo(110f));
            Assert.That(glider.idleSinkSpeed, Is.Zero);
            Assert.That(glider.descentSpeed, Is.EqualTo(7f));
            Assert.That(glider.verticalBlendTime, Is.EqualTo(.18f));
            Assert.That(glider.canClimb && glider.canBoost && glider.canAirRelaunch, Is.True);
            Assert.That(glider.climbSpeed, Is.EqualTo(5.5f));
            Assert.That(glider.boostSpeed, Is.EqualTo(18f));
            Assert.That(glider.cruiseStaminaPerSecond, Is.EqualTo(5f));
            Assert.That(glider.boostStaminaPerSecond, Is.EqualTo(15f));
            Assert.That(glider.airRelaunchStaminaCost, Is.EqualTo(20f));
            foreach (float input in new[] { -1f, -.3f, 0f, .3f, 1f })
                Assert.That(PlayerGlidingMovement.ResolveVerticalCommand(input, glider),
                    Is.EqualTo(input * (input >= 0f ? 5.5f : 7f)).Within(.0001f), "입력 " + input);
        }

        [TestCase(-1f, -6f)]
        [TestCase(-.5f, -4.25f)]
        [TestCase(0f, -2.5f)]
        [TestCase(1f, 1.8f)]
        public void 일등급은_가라앉지만_약하게_오를수있다(float input, float expected)
        {
            GliderGradeProfileSO glider = LoadGlider(1).gliderProfile;
            Assert.That(glider.canClimb, Is.True);
            Assert.That(glider.canBoost || glider.canAirRelaunch, Is.False);
            Assert.That(PlayerGlidingMovement.ResolveVerticalCommand(input, glider),
                Is.EqualTo(expected).Within(.0001f));
            var settings = ScriptableObject.CreateInstance<UPlayGround.Data.Actor.PlayerGlidingSettingsSO>();
            try
            {
                Assert.That(PlayerGlidingMovement.IntegrateCruiseSpeed(glider.cruiseSpeed, settings, glider, 1f,
                    isBoosting: true), Is.EqualTo(glider.cruiseSpeed), "가속 불가 등급은 가속 요청을 무시한다.");
            }
            finally { Object.DestroyImmediate(settings); }
        }

        // 설계의 도약 높이 12m·최대 스태미나 100 가정에서 낙차 9m 단구까지 30% 여유를 남겨야 한다.
        [Test]
        public void 일등급은_스태미나여유를남기고_첫단구에_닿는다()
        {
            GliderGradeProfileSO glider = LoadGlider(1).gliderProfile;
            float descentSeconds = (12f + 9f) / glider.idleSinkSpeed;
            Assert.That(descentSeconds, Is.LessThanOrEqualTo(100f / glider.cruiseStaminaPerSecond * .7f));
        }

        [Test]
        public void 상위등급일수록_더_빠르게_오른다()
        {
            for (int grade = 2; grade <= 4; grade++)
                Assert.That(LoadGlider(grade).gliderProfile.climbSpeed,
                    Is.GreaterThan(LoadGlider(grade - 1).gliderProfile.climbSpeed), grade + "등급");
        }

        [Test]
        public void 네등급은_아이템데이터베이스에_등록되어_있다()
        {
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ItemDatabase")[0]));
            for (int grade = 1; grade <= 4; grade++)
                Assert.That(database.AllItems, Does.Contain(LoadGlider(grade)), grade + "등급");
        }

        [Test]
        public void 지급데이터는_강유역새게임만_빈손이고_나머지는_삼등급이다()
        {
            EquipmentSO third = LoadGlider(3);
            var starting = AssetDatabase.LoadAssetAtPath<StartingInventorySO>(
                "Assets/10.Datas/Item/StartingInventory.asset");
            Assert.That(starting.fallbackGlider, Is.SameAs(third), "기존 저장·씬 직접 실행 지급");
            var maps = AssetDatabase.LoadAssetAtPath<MapConfigDatabaseSO>(
                "Assets/10.Datas/Map/MapConfigDatabase.asset");
            foreach (var entry in maps.Entries)
                Assert.That(entry.newGameStartingGlider,
                    entry.mapId == "RiverBasin4km" ? Is.Null : (NUnit.Framework.Constraints.IResolveConstraint)Is.SameAs(third),
                    entry.mapId);
        }
    }
}
