using System;
using UnityEngine;
using UnityEngine.Animations;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>P09 본과 목 경계에 맞춰 저작한 얼굴을 헤어·의상 선택과 독립적으로 적용한다.</summary>
    public sealed class P09FaceMeshProfileSO : ScriptableObject
    {
        /// <summary>원본 리그를 유지하며 두상에 맞춰 조형한 헤어·두피 메시를 연결한다.</summary>
        [Serializable]
        public sealed class FittedMesh
        {
            public string rendererPath;
            public Mesh sourceMesh;
            public Mesh mesh;
        }

        /// <summary>두피를 변형하지 않고 헤어 리그의 머리 기준 부착 위치를 지정한다.</summary>
        [Serializable]
        public sealed class HairAttachment
        {
            public string constraintPath;
            [Tooltip("머리 본 로컬 좌표의 절대 위치 오프셋(m). 반복 적용해도 누적되지 않습니다.")]
            public Vector3 positionOffset;
            [Tooltip("헤어 부착 본의 로컬 배율. P09에서는 X가 앞뒤 폭이며 얼굴·두피에는 적용하지 않습니다.")]
            public Vector3 localScale = Vector3.one;
        }

        public BuilderSex sex = BuilderSex.Female;
        public Mesh mesh;
        public Material[] materials = Array.Empty<Material>();
        [Tooltip("피부와 홍채를 별도 슬롯에 두고 좌우 눈 본을 사용하는 얼굴")]
        public bool useModularEyes;
        [Serializable]
        public sealed class SkinVariant
        {
            public ScriptableObject skinColor;
            public Material skinMaterial;
        }

        public SkinVariant[] skinVariants = Array.Empty<SkinVariant>();
        [Serializable]
        public sealed class IrisVariant
        {
            public ScriptableObject eyeColor;
            public Material faceMaterial;
        }

        public IrisVariant[] irisVariants = Array.Empty<IrisVariant>();
        public UPlayGround.Dialogue.DialogueFaceProfileSO blinkProfile;
        public string[] boneNames = Array.Empty<string>();
        public string[] rendererPaths = Array.Empty<string>();
        public HairAttachment[] hairAttachments = Array.Empty<HairAttachment>();
        public FittedMesh[] fittedMeshes = Array.Empty<FittedMesh>();

        /// <summary>조립된 모델의 모든 얼굴 슬롯이 이 프로파일의 메시를 사용하는지 검사한다.</summary>
        internal bool MatchesFace(GameObject root)
        {
            if (!mesh || rendererPaths == null || rendererPaths.Length == 0) return false;
            foreach (string path in rendererPaths)
            {
                var target = root.transform.Find(path);
                if (!target || !target.TryGetComponent<SkinnedMeshRenderer>(out var skin)
                    || skin.sharedMesh != mesh || !skin.sharedMaterial) return false;
            }
            return true;
        }

        /// <summary>외부 모델의 목 재질과 표정, 본을 유지하며 얼굴 첫 슬롯만 바꾼다.</summary>
        internal void ApplyIrisMaterial(GameObject root, Material material)
        {
            if (!MatchesFace(root) || materials == null || materials.Length == 0 || !material
                || (material != materials[useModularEyes ? 1 : 0] && !Array.Exists(irisVariants, v => v?.faceMaterial == material)))
                throw new InvalidOperationException("선택한 홍채 재질이 외부 모델 얼굴과 맞지 않습니다.");
            foreach (string path in rendererPaths)
            {
                var renderer = root.transform.Find(path).GetComponent<SkinnedMeshRenderer>();
                var slots = renderer.sharedMaterials;
                slots[useModularEyes ? 1 : 0] = material;
                renderer.sharedMaterials = slots;
            }
        }

        /// <summary>메시와 스킨 계약을 저장 전에 검사한다.</summary>
        public void ValidateProfile()
        {
            if (mesh == null || materials == null || materials.Length != mesh.subMeshCount)
                throw new InvalidOperationException("교체 얼굴의 메시·재질 슬롯이 일치하지 않습니다.");
            if (blinkProfile && mesh.GetBlendShapeIndex("Eye_Blink") < 0)
                throw new InvalidOperationException("깜빡임에 필요한 Eye_Blink가 없습니다.");
            if (useModularEyes && (!blinkProfile || materials.Length != 2 || boneNames == null ||
                !Array.Exists(boneNames, n => n == "Head") || !Array.Exists(boneNames, n => n == "eye_L") ||
                !Array.Exists(boneNames, n => n == "eye_R")))
                throw new InvalidOperationException("분리 홍채의 재질·본·시선 설정을 확인하세요.");
            var colors = new System.Collections.Generic.HashSet<ScriptableObject>();
            foreach (var variant in skinVariants)
                if (variant == null || !variant.skinColor || !variant.skinMaterial || !colors.Add(variant.skinColor))
                    throw new InvalidOperationException("얼굴 피부색 설정이 중복되거나 누락되었습니다.");
            colors.Clear();
            foreach (var variant in irisVariants)
                if (variant == null || !variant.eyeColor || !variant.faceMaterial || !colors.Add(variant.eyeColor))
                    throw new InvalidOperationException("홍채 색상 설정이 중복되거나 누락되었습니다.");
            foreach (var material in materials)
                if (material == null) throw new InvalidOperationException("교체 얼굴 재질이 누락되었습니다.");
            if (boneNames == null || boneNames.Length != mesh.bindposes.Length || boneNames.Length == 0)
                throw new InvalidOperationException("교체 얼굴의 본·바인드 포즈가 일치하지 않습니다.");
            if (rendererPaths == null || rendererPaths.Length == 0)
                throw new InvalidOperationException("교체할 P09 얼굴 경로가 없습니다.");
            if (hairAttachments == null)
                throw new InvalidOperationException("헤어 부착 설정이 없습니다.");
            foreach (var attachment in hairAttachments)
                if (attachment == null || string.IsNullOrWhiteSpace(attachment.constraintPath)
                    || float.IsNaN(attachment.positionOffset.sqrMagnitude)
                    || float.IsInfinity(attachment.positionOffset.sqrMagnitude)
                    || float.IsNaN(attachment.localScale.sqrMagnitude)
                    || float.IsInfinity(attachment.localScale.sqrMagnitude)
                    || attachment.localScale.x <= 0 || attachment.localScale.y <= 0 || attachment.localScale.z <= 0)
                    throw new InvalidOperationException("헤어 부착 경로·위치·배율이 유효하지 않습니다.");
            if (fittedMeshes == null)
                throw new InvalidOperationException("피팅 메시 설정이 없습니다.");
            var paths = new System.Collections.Generic.HashSet<string>(rendererPaths);
            foreach (var fitted in fittedMeshes)
            {
                if (fitted == null || string.IsNullOrWhiteSpace(fitted.rendererPath)
                    || !paths.Add(fitted.rendererPath) || fitted.sourceMesh == null || fitted.mesh == null
                    || fitted.sourceMesh == fitted.mesh || fitted.mesh.vertexCount != fitted.sourceMesh.vertexCount
                    || fitted.mesh.subMeshCount != fitted.sourceMesh.subMeshCount)
                    throw new InvalidOperationException("피팅 메시 경로·원본·정점·재질 계약이 유효하지 않습니다.");
                var sourceBindposes = fitted.sourceMesh.bindposes;
                var bindposes = fitted.mesh.bindposes;
                if (sourceBindposes.Length == 0 || sourceBindposes.Length != bindposes.Length)
                    throw new InvalidOperationException("피팅 메시 본 수가 원본과 다릅니다.");
                for (int i = 0; i < bindposes.Length; i++)
                    if (bindposes[i] != sourceBindposes[i])
                        throw new InvalidOperationException("피팅 메시 바인드 포즈가 원본과 다릅니다.");
            }
        }

        /// <summary>모든 대상의 본 순서를 확인한 뒤 얼굴 메시와 재질을 함께 교체한다.</summary>
        public void Apply(GameObject root, ScriptableObject eyeColor = null)
            => Apply(root, eyeColor, null);

        /// <summary>공용 몸 피부에 대응하는 얼굴 전용 재질과 홍채를 함께 선택한다.</summary>
        internal void Apply(GameObject root, ScriptableObject eyeColor, ScriptableObject skinColor)
        {
            ValidateProfile();
            if (root == null) throw new ArgumentNullException(nameof(root));
            var targets = new SkinnedMeshRenderer[rendererPaths.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                var target = root.transform.Find(rendererPaths[i]);
                var skin = target != null ? target.GetComponent<SkinnedMeshRenderer>() : null;
                if (skin == null || skin.bones.Length != boneNames.Length)
                    throw new InvalidOperationException("교체 얼굴의 P09 렌더러·본 수 불일치: " + rendererPaths[i]);
                for (int bone = 0; bone < boneNames.Length; bone++)
                    if (skin.bones[bone] == null || skin.bones[bone].name != boneNames[bone])
                        throw new InvalidOperationException("교체 얼굴의 P09 본 순서 불일치: " + rendererPaths[i]);
                targets[i] = skin;
            }
            var constraints = new ParentConstraint[hairAttachments.Length];
            for (int i = 0; i < constraints.Length; i++)
            {
                var target = root.transform.Find(hairAttachments[i].constraintPath);
                var constraint = target != null ? target.GetComponent<ParentConstraint>() : null;
                if (constraint == null || constraint.sourceCount != 1
                    || constraint.GetSource(0).sourceTransform == null)
                    throw new InvalidOperationException("헤어 부착 제약·본 불일치: " + hairAttachments[i].constraintPath);
                constraints[i] = constraint;
            }
            var fittedTargets = new SkinnedMeshRenderer[fittedMeshes.Length];
            for (int i = 0; i < fittedTargets.Length; i++)
            {
                var fitted = fittedMeshes[i];
                var target = root.transform.Find(fitted.rendererPath);
                var skin = target != null ? target.GetComponent<SkinnedMeshRenderer>() : null;
                if (skin == null || skin.bones.Length != fitted.mesh.bindposes.Length
                    || (skin.sharedMesh != fitted.sourceMesh && skin.sharedMesh != fitted.mesh))
                    throw new InvalidOperationException("피팅 메시의 대상·원본 리그 불일치: " + fitted.rendererPath);
                fittedTargets[i] = skin;
            }
            // 하나라도 잘못된 연결이면 앞쪽 얼굴만 교체되는 부분 적용을 막는다.
            var selected = materials;
            foreach (var variant in irisVariants)
                if (variant.eyeColor == eyeColor)
                {
                    selected = (Material[])materials.Clone();
                    selected[useModularEyes ? 1 : 0] = variant.faceMaterial;
                    break;
                }
            foreach (var variant in skinVariants)
                if (variant.skinColor == skinColor)
                {
                    if (selected == materials) selected = (Material[])materials.Clone();
                    selected[0] = variant.skinMaterial;
                    break;
                }
            foreach (var skin in targets)
            {
                skin.sharedMesh = mesh;
                skin.sharedMaterials = selected;
                var blink = skin.GetComponent<UPlayGround.Components.FaceAutoBlink>();
                if (blinkProfile)
                {
                    if (!blink) blink = skin.gameObject.AddComponent<UPlayGround.Components.FaceAutoBlink>();
                    blink.Configure(skin, blinkProfile);
                    blink.enabled = true;
                }
                else if (blink) blink.enabled = false;
                var gaze = skin.GetComponent<UPlayGround.Components.FaceEyeGaze>();
                if (useModularEyes)
                {
                    if (!gaze) gaze = skin.gameObject.AddComponent<UPlayGround.Components.FaceEyeGaze>();
                    var bones = skin.bones;
                    gaze.Configure(blinkProfile, bones[Array.IndexOf(boneNames, "Head")],
                        bones[Array.IndexOf(boneNames, "eye_L")], bones[Array.IndexOf(boneNames, "eye_R")], root.transform);
                    gaze.enabled = true;
                }
                else if (gaze) gaze.enabled = false;
                for (int i = 0; i < mesh.blendShapeCount; i++) skin.SetBlendShapeWeight(i, 0);
            }
            for (int i = 0; i < fittedTargets.Length; i++)
                fittedTargets[i].sharedMesh = fittedMeshes[i].mesh;
            for (int i = 0; i < constraints.Length; i++)
            {
                var constraint = constraints[i];
                constraint.SetTranslationOffset(0, hairAttachments[i].positionOffset);
                constraint.transform.localScale = hairAttachments[i].localScale;
                constraint.locked = true;
                // Editor 미리보기에서도 다음 PlayerLoop 평가를 기다리지 않고 같은 위치를 보여준다.
                constraint.transform.position = constraint.GetSource(0).sourceTransform
                    .TransformPoint(hairAttachments[i].positionOffset);
            }
        }
    }
}
