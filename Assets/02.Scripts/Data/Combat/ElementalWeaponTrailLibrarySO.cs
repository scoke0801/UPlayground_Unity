using UnityEngine;

namespace UPlayGround.Data.Combat
{
    /// <summary>플레이어 검광의 부여색과 적 무기의 속성별 INab 효과.</summary>
    [CreateAssetMenu(
        fileName = "ElementalWeaponTrailLibrary",
        menuName = "UPlayGround/전투/속성 Weapon Trail 라이브러리")]
    public sealed class ElementalWeaponTrailLibrarySO : ScriptableObject
    {
        public const string ResourcesPath =
            "Combat/ElementalWeaponTrailLibrary";

        [SerializeField] private GameObject _fire;
        [SerializeField] private GameObject _water;
        [SerializeField] private GameObject _nature;
        [SerializeField] private GameObject _light;
        [SerializeField] private GameObject _dark;

        [SerializeField] private Color[] elementTints;

        /// <summary>무기 주효과에 입힐 부여색. 미지정 속성은 원래 입자 색을 유지한다.</summary>
        public Color GetTint(CombatElement element)
        {
            int index = (int)element;
            return index > 0 && elementTints != null && index < elementTints.Length
                ? elementTints[index] : default;
        }

        public GameObject GetPrefab(CombatElement element) =>
            element switch
            {
                CombatElement.Fire => _fire,
                CombatElement.Water => _water,
                CombatElement.Nature => _nature,
                CombatElement.Light => _light,
                CombatElement.Dark => _dark,
                _ => null,
            };
    }
}
