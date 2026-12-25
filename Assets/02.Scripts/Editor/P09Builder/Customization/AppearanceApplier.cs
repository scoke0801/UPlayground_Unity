using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using P09.Modular.Humanoid.Data;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>
    /// AvatarView의 SetActive 토글 / 머티리얼 교체 로직을 에디터에서 재현.
    /// 런타임 AvatarView는 Awake/Start 시점에 동작하므로 에디터에서는 우리가 직접 적용해야 한다.
    /// 머티리얼 교체는 sharedMaterial / sharedMaterials 사용 (에디터에서 material 사용 시 인스턴스 생성됨).
    /// </summary>
    internal static class AppearanceApplier
    {
        private const int MaleSexId = 1;
        private const int FemaleSexId = 2;
        private const string SkinMaterialPattern = @"^P09_.*_Skin.*$";
        private const string EyeMaterialPattern = @"^P09_Eye.*$";
        private static readonly Regex FacialHairNamePattern =
            new Regex(@"^(?:Male|Female|Fem)_FacialHair_(\d+)$", RegexOptions.Compiled);

        public static void Apply(GameObject prefabRoot, CharacterBuildConfig config, P09AssetCatalog catalog)
        {
            if (prefabRoot == null || config == null || catalog == null) return;
            if (config.ExternalModelPrefab != null)
            {
                // 외부 모델에서도 구매본과 같은 참조를 쓰는 P09 부품만 교체한다.
                config.ResolveToonLook().Apply(prefabRoot);
                if (config.ExternalIrisMaterial)
                {
                    var profile = catalog.FindIrisProfile(config);
                    if (!profile) throw new System.InvalidOperationException("외부 모델의 홍채 프로파일을 확인하세요.");
                    profile.ApplyIrisMaterial(prefabRoot, config.ExternalIrisMaterial);
                }
                return;
            }

            int sexId = config.Sex == BuilderSex.Male ? MaleSexId : FemaleSexId;
            var allTransforms = prefabRoot.GetComponentsInChildren<Transform>(includeInactive: true);
            var rootTransform = prefabRoot.transform;

            // 베이스 프리팹에는 성별 모드별 그룹("Male" / "Female")이 함께 들어있다.
            // 선택된 성별 그룹만 활성화하고 반대편은 비활성화. (Variant 프리팹의 경우 한쪽이 RemovedGameObjects 로 빠져 있어도 안전)
            ApplyGenderGroup(allTransforms, config.Sex, rootTransform);

            // FaceType
            if (config.FaceTypeSo != null)
                ApplyRenderer(allTransforms, ToData(catalog.FaceTypes), GetId(config.FaceTypeSo), sexId, rootTransform);

            // HairStyle
            if (config.HairStyleSo != null)
                ApplyRenderer(allTransforms, ToData(catalog.HairStyles), GetId(config.HairStyleSo), sexId, rootTransform);

            // HairColor (sharedMaterial 사용)
            if (config.HairColorSo != null && config.HairStyleSo != null)
            {
                int hairStyleId = GetId(config.HairStyleSo);
                int hairColorId = GetId(config.HairColorSo);
                ApplyHairColor(allTransforms, ToData(catalog.HairColors), hairColorId, hairStyleId);
            }

            // SkinColor
            // 공용 UV를 쓰는 교체 얼굴은 메시 적용 뒤 몸과 함께 처리한다.
            bool modularEyes = config.FaceMeshProfile && config.FaceMeshProfile.useModularEyes;
            if (!modularEyes && config.SkinColorSo != null)
            {
                // 이전 프리셋에 반대 성별의 피부가 저장돼 있어도 같은 색의 UV를 사용한다.
                ApplySkinColor(allTransforms, catalog.ResolveSkin(config.Sex, config.SkinColorSo));
            }

            // EyeColor
            if (!modularEyes && config.EyeColorSo != null)
                ApplyEyeColor(allTransforms, ToData(catalog.EyeColors), GetId(config.EyeColorSo));

            // FacialHair (Male only)
            int facialHairId = config.FacialHairId > 0 ? config.FacialHairId : GetId(config.FacialHairSo);
            ApplyAttachedFacialHair(allTransforms, config.Sex == BuilderSex.Male ? facialHairId : 0, rootTransform);

            // BustSize (Female only)
            if (config.Sex == BuilderSex.Female && config.BustSizeSo != null)
                ApplyBustSize(allTransforms, ToData(catalog.BustSizes), GetId(config.BustSizeSo));

            // Armor slots
            // so == null (None) 일 때도 슬롯에 속한 모든 메시를 꺼야 하므로 selectedId=0 으로 일괄 적용.
            foreach (var slot in System.Enum.GetValues(typeof(BuilderArmorSlot)).Cast<BuilderArmorSlot>())
            {
                var so = config.ArmorSelections?.Get(slot);
                var items = GetCatalogForSlot(slot, catalog);
                ApplyRenderer(allTransforms, ToData(items), GetId(so), sexId, rootTransform);
            }

            // 색상 선택이 끝난 뒤 적용해야 얼굴 전용 재질이 공용 피부로 덮이지 않는다.
            var standard = P09ToonLookProfileSO.LoadDefault();
            if (config.ToonLookProfile != null && config.ToonLookProfile != standard)
                config.ToonLookProfile.Apply(prefabRoot);
            if (config.FaceMeshProfile != null)
            {
                if (config.Sex != config.FaceMeshProfile.sex)
                    throw new System.InvalidOperationException("교체 얼굴과 P09 베이스의 성별이 다릅니다.");
                config.FaceMeshProfile.Apply(prefabRoot, config.EyeColorSo, config.SkinColorSo ? catalog.ResolveSkin(config.Sex, config.SkinColorSo) : null);
                if (modularEyes)
                {
                    if (config.SkinColorSo)
                        ApplySkinColor(allTransforms, catalog.ResolveSkin(config.Sex, config.SkinColorSo));
                    if (config.EyeColorSo)
                        ApplyEyeColor(allTransforms, ToData(catalog.EyeColors), GetId(config.EyeColorSo));
                }
            }
            // 전용 프로파일과 교체 얼굴이 남긴 공용 재질까지 마지막에 한 번 처리한다.
            standard.Apply(prefabRoot);
            ApplyHeadwear(allTransforms, rootTransform);
        }

        // 슬롯과 본 배열은 유지한다. 미착용 장비까지 연결하면 주민마다 모든 모자와 원단이 로드된다.
        private static void ApplyHeadwear(Transform[] transforms, Transform root)
        {
            const string folder = "Assets/08.Models/Equipment/P09Millinery/";
            const string sourceGuid = "e5da2379dc44b4e4d9a3b9a9eac5e5b9";
            foreach (var part in transforms)
            {
                if (!part || !part.gameObject.activeSelf || !part.name.EndsWith("_Head", System.StringComparison.Ordinal))
                    continue;
                var parent = part.parent;
                while (parent && parent != root && parent.gameObject.activeSelf)
                    parent = parent.parent;
                if (parent != root || !part.TryGetComponent(out SkinnedMeshRenderer renderer))
                    continue;

                var match = HeadwearName.Match(part.name);
                if (!match.Success) continue;
                string meshPath = folder + part.name + ".asset";
                string sourcePath = AssetDatabase.GetAssetPath(renderer.sharedMesh);
                if (sourcePath != meshPath && AssetDatabase.AssetPathToGUID(sourcePath) != sourceGuid)
                    continue; // 별도 제작한 외형은 보존한다.

                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                var prop = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Hat" + match.Groups[1].Value + ".prefab");
                var material = prop ? prop.GetComponent<MeshRenderer>()?.sharedMaterial : null;
                var bones = renderer.bones;
                if (!mesh || !material || !material.mainTexture || mesh.bindposeCount != bones.Length ||
                    bones.Length <= 6 || !bones[6] || bones[6].name != "Head")
                    throw new System.InvalidOperationException($"P09 머리 장비 또는 머리 본 연결 오류: {part.name}");

                renderer.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                // 기존 끈의 사전 계산 데이터는 구매 메시의 정점 번호에만 유효하다.
                var pendant = part.Find("Physics_Pend");
                if (pendant) pendant.gameObject.SetActive(false);
            }
        }

        private static readonly Regex HeadwearName =
            new Regex(@"^(?:Male|Fem)_Armor_0(0[2-9]|1[0-2])_Head$", RegexOptions.Compiled);

        // 성별 그룹 토글: 베이스 프리팹 안의 "Male" / "Female" 최상위 그룹을 선택된 성별에 맞게 활성화한다.
        // - Male 선택: "Male" 활성, "Female" 비활성. (반대편 그룹 안의 모든 자식 메시도 함께 꺼짐.)
        // - 그룹이 없으면(이미 변형 프리팹에서 RemovedGameObjects 처리된 경우) 조용히 패스.
        // - 양쪽 그룹이 모두 활성이거나 모두 비활성인 베이스 프리팹의 비정상 상태를 강제 정상화하는 역할도 겸한다.
        private static void ApplyGenderGroup(Transform[] allTransforms, BuilderSex sex, Transform root)
        {
            if (allTransforms == null) return;
            bool isMale = sex == BuilderSex.Male;
            foreach (var t in allTransforms)
            {
                if (t == null || t == root) continue;
                if (t.name == "Male")
                {
                    t.gameObject.SetActive(isMale);
                    if (isMale) EnsureAncestorsActive(t, root);
                }
                else if (t.name == "Female" || t.name == "Fem")
                {
                    t.gameObject.SetActive(!isMale);
                    if (!isMale) EnsureAncestorsActive(t, root);
                }
            }
        }

        // 활성화하려는 트랜스폼의 조상 체인을 root 직하까지 self-active 로 끌어올린다.
        // P09 베이스 프리팹은 Armor_XXX 같은 상위 그룹이 m_IsActive=0 이라
        // 자식만 SetActive(true) 해도 보이지 않는 문제를 보정.
        private static void EnsureAncestorsActive(Transform t, Transform root)
        {
            if (t == null) return;
            var p = t.parent;
            while (p != null && p != root)
            {
                if (!p.gameObject.activeSelf)
                    p.gameObject.SetActive(true);
                p = p.parent;
            }
        }

        private static List<IEditPartData> ToData(List<ScriptableObject> list)
            => list?.OfType<IEditPartData>().ToList() ?? new List<IEditPartData>();

        private static int GetId(ScriptableObject so)
            => (so as IEditPartData)?.ContentId ?? 0;

        // AvatarView.UpdateRenderer 에디터 버전.
        // 정확 일치뿐 아니라 "{베이스이름}_*" 형태의 보조 메시(예: *_Chest_Cloak)도 함께 토글한다.
        // 활성화되는 메시의 부모 체인은 EnsureAncestorsActive 로 함께 켜준다.
        private static void ApplyRenderer(Transform[] allTransforms, List<IEditPartData> dataList, int selectedId, int sexId, Transform root)
        {
            if (dataList == null || dataList.Count == 0) return;
            // 본 수백 개마다 후보 이름을 다시 조립하면 썸네일 한 장에 수백 ms가 걸린다.
            var parts = new List<PartNames>(dataList.Count);
            foreach (var data in dataList)
                if (data != null && !string.IsNullOrEmpty(data.MeshName)) parts.Add(new PartNames(data));

            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                string transformName = t.name;
                foreach (var part in parts)
                {
                    bool isSelected = part.ContentId == selectedId;
                    if (NameMatches(transformName, part.Common))
                        SetPartActive(t, isSelected, root);
                    else if (NameMatches(transformName, part.Male))
                        SetPartActive(t, isSelected && sexId == MaleSexId, root);
                    else if (NameMatches(transformName, part.Female) || NameMatches(transformName, part.Fem))
                        SetPartActive(t, isSelected && sexId == FemaleSexId, root);
                }
            }
        }

        private static void SetPartActive(Transform part, bool active, Transform root)
        {
            part.gameObject.SetActive(active);
            if (active) EnsureAncestorsActive(part, root);
        }

        /// <summary>부품 하나가 프리팹 안에서 가질 수 있는 공용·성별 메시 이름.</summary>
        private readonly struct PartNames
        {
            public readonly int ContentId;
            public readonly string Common;
            public readonly string Male;
            public readonly string Female;
            public readonly string Fem;

            public PartNames(IEditPartData data)
            {
                ContentId = data.ContentId;
                Common = data.MeshName;
                Male = TryFormat(Common, "Male");
                Female = TryFormat(Common, "Female");
                Fem = TryFormat(Common, "Fem");
            }
        }

        private static bool NameMatches(string transformName, string baseName)
        {
            if (string.IsNullOrEmpty(transformName) || string.IsNullOrEmpty(baseName)) return false;
            if (transformName == baseName) return true;
            // Cloak/Cape 등 보조 파츠: "{base}_..." 접두 매칭
            return transformName.Length > baseName.Length
                && transformName[baseName.Length] == '_'
                && transformName.StartsWith(baseName, System.StringComparison.Ordinal);
        }

        private static string TryFormat(string format, string arg)
        {
            try { return string.Format(format, arg); }
            catch (System.FormatException) { return null; }
        }

        private static void ApplyAttachedFacialHair(Transform[] allTransforms, int selectedId, Transform root)
        {
            if (allTransforms == null) return;

            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                var match = FacialHairNamePattern.Match(t.name);
                if (!match.Success) continue;

                int id = 0;
                int.TryParse(match.Groups[1].Value, out id);
                bool active = selectedId > 0 && id == selectedId;
                t.gameObject.SetActive(active);
                if (active) EnsureAncestorsActive(t, root);
            }
        }

        // AvatarView.UpdateHairColor 에디터 버전 (sharedMaterial 사용)
        private static void ApplyHairColor(Transform[] allTransforms, List<IEditPartData> dataList, int selectedColorId, int hairStyleId)
        {
            if (dataList == null || dataList.Count == 0) return;
            var currentData = dataList.FirstOrDefault(d => d.ContentId == selectedColorId);
            if (currentData == null) return;

            foreach (var data in dataList)
            {
                if (data == null || string.IsNullOrEmpty(data.MeshName)) continue;
                string targetName;
                try { targetName = string.Format(data.MeshName, hairStyleId); }
                catch { continue; }

                foreach (var t in allTransforms)
                {
                    if (t == null || t.name != targetName) continue;
                    var renderer = t.GetComponent<Renderer>();
                    if (renderer == null) continue;
                    var mat = (currentData as HairColorEditPartData)?.GetMaterial(hairStyleId);
                    if (mat != null) renderer.sharedMaterial = mat;
                }
            }
        }

        // AvatarView.UpdateSkinColor 에디터 버전 (sharedMaterials 사용)
        private static void ApplySkinColor(Transform[] allTransforms, ColorEditPartData selectedSkin)
        {
            var mat = selectedSkin?.Material;
            if (mat == null) return;

            var rx = new Regex(SkinMaterialPattern);
            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                var renderer = t.GetComponent<Renderer>();
                if (renderer == null) continue;
                var mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && rx.IsMatch(mats[i].name))
                    {
                        mats[i] = mat;
                        changed = true;
                    }
                }
                if (changed) renderer.sharedMaterials = mats;
            }
        }

        // AvatarView.UpdateEyeColor 에디터 버전
        private static void ApplyEyeColor(Transform[] allTransforms, List<IEditPartData> dataList, int selectedId)
        {
            if (dataList == null || dataList.Count == 0) return;
            var currentData = dataList.FirstOrDefault(d => d.ContentId == selectedId);
            var mat = (currentData as ColorEditPartData)?.Material;
            if (mat == null) return;
            if (string.IsNullOrEmpty(currentData?.MeshName)) return;

            var rx = new Regex(EyeMaterialPattern);
            foreach (var t in allTransforms)
            {
                if (t == null || !t.name.Contains(currentData.MeshName)) continue;
                foreach (var renderer in t.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && rx.IsMatch(mats[i].name))
                        {
                            mats[i] = mat;
                            changed = true;
                        }
                    }
                    if (changed) renderer.sharedMaterials = mats;
                }
            }
        }

        // AvatarView.UpdateBustSize 에디터 버전
        private static void ApplyBustSize(Transform[] allTransforms, List<IEditPartData> dataList, int selectedId)
        {
            if (dataList == null || dataList.Count == 0) return;
            var currentData = dataList.FirstOrDefault(d => d.ContentId == selectedId) as BustSizeEditPartData;
            if (currentData == null) return;

            string rName, lName;
            try
            {
                rName = string.Format(currentData.MeshName, "R");
                lName = string.Format(currentData.MeshName, "L");
            }
            catch { return; }

            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                if (t.name == rName || t.name == lName)
                    t.localScale = currentData.Size;
            }
        }

        private static List<ScriptableObject> GetCatalogForSlot(BuilderArmorSlot slot, P09AssetCatalog catalog)
        {
            switch (slot)
            {
                case BuilderArmorSlot.Head:  return catalog.Heads;
                case BuilderArmorSlot.Chest: return catalog.Chests;
                case BuilderArmorSlot.Arm:   return catalog.Arms;
                case BuilderArmorSlot.Waist: return catalog.Waists;
                case BuilderArmorSlot.Leg:   return catalog.Legs;
                default: return new List<ScriptableObject>();
            }
        }
    }
}
