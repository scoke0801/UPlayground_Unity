using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>
    /// 빌더에서 항목 하나를 고를 때 함께 맞춰야 하는 설정을 한 번에 바꾼다.
    /// 사용자가 검증 오류를 읽고 다른 탭의 값을 찾아 고치는 일을 막는다.
    /// </summary>
    internal static class CharacterBuildConfigEditing
    {
        private const string DefaultNpcMotionSetPath =
            "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/MotionSet_Npc_Female.asset";

        /// <summary>프리셋 에셋과 편집 중인 설정이 같은 인스턴스를 공유하지 않도록 복제한다.</summary>
        public static CharacterBuildConfig Clone(CharacterBuildConfig source)
        {
            var clone = JsonUtility.FromJson<CharacterBuildConfig>(JsonUtility.ToJson(source));
            clone.ArmorSelections ??= new ArmorSelectionMap();
            clone.Stats ??= new StatsAssignment();
            return clone;
        }

        /// <summary>교체 얼굴은 특정 성별의 본에 맞춰져 있으므로 베이스 성별도 함께 바꾼다.</summary>
        public static void SelectFaceMesh(CharacterBuildConfig config, P09FaceMeshProfileSO face)
        {
            config.FaceMeshProfile = face;
            if (face != null) config.Sex = face.sex;
        }

        /// <summary>교체 얼굴이 현재 베이스와 다른 성별용인지 확인한다.</summary>
        public static bool HasMismatchedFaceMesh(CharacterBuildConfig config) =>
            config.FaceMeshProfile != null && config.FaceMeshProfile.sex != config.Sex;

        /// <summary>외부 모델이 지원하는 NPC 구성으로 전환하고 함께 쓸 수 없는 P09 부품을 비운다.</summary>
        public static void SelectExternalModel(CharacterBuildConfig config, GameObject model)
        {
            if (config.ExternalModelPrefab != model) config.ExternalIrisMaterial = null;
            config.ExternalModelPrefab = model;
            if (model == null)
            {
                config.ExternalMotionSet = null;
                return;
            }

            config.ActorKind = BuilderActorKind.Npc;
            if (config.ExternalMotionSet == null)
                config.ExternalMotionSet = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(DefaultNpcMotionSetPath);
            config.FaceMeshProfile = null;
            ClearWeapons(config);
        }

        /// <summary>스태프는 다른 개별 무기와 함께 장착할 수 없다.</summary>
        public static void SelectStaff(CharacterBuildConfig config, ScriptableObject staff)
        {
            config.StaffSo = staff;
            if (staff == null) return;
            config.UseWeaponGroup = false;
            ClearWeaponsExceptStaff(config);
        }

        /// <summary>개별 무기를 고르면 우선 적용되던 무기 그룹과 스태프를 해제한다.</summary>
        public static void PrepareIndividualWeapon(CharacterBuildConfig config, ScriptableObject weapon)
        {
            if (weapon == null) return;
            config.UseWeaponGroup = false;
            config.StaffSo = null;
        }

        public static void ClearWeapons(CharacterBuildConfig config)
        {
            config.UseWeaponGroup = false;
            config.StaffSo = null;
            ClearWeaponsExceptStaff(config);
        }

        private static void ClearWeaponsExceptStaff(CharacterBuildConfig config)
        {
            config.SwordSo = null;
            config.SubSwordSo = null;
            config.GreatSwordSo = null;
            config.ShieldSo = null;
            config.BowSo = null;
            config.SpearSo = null;
            config.DualAxeSo = null;
            config.WhipSo = null;
        }
    }
}
