using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

namespace UPlayGround.Components
{
    /// <summary>
    /// 애니메이션 자세 위에 상체 회전을 겹치는 컴포넌트가 함께 쓰는 본 묶음.
    /// 척추·머리 본을 모으고, 겹쳐 쓴 뒤 ParentConstraint로 붙은 머리카락 등을 새 자세에 다시 맞춘다.
    /// </summary>
    public sealed class SpinePoseRig
    {
        private readonly ParentConstraint[] _followConstraints;

        public Transform[] Spine { get; }
        public Transform Head { get; }

        private SpinePoseRig(Transform root, Transform[] spine, Transform head)
        {
            Spine = spine;
            Head = head;
            _followConstraints = root.GetComponentsInChildren<ParentConstraint>(true);
        }

        /// <summary>휴머노이드 Animator의 척추로 묶음을 만든다. 휴머노이드가 아니거나 척추가 없으면 null.</summary>
        public static SpinePoseRig FromHumanoid(Animator animator)
        {
            if (animator == null || !animator.isHuman) return null;
            var spine = new List<Transform>(3);
            AddIfPresent(spine, animator.GetBoneTransform(HumanBodyBones.Spine));
            AddIfPresent(spine, animator.GetBoneTransform(HumanBodyBones.Chest));
            AddIfPresent(spine, animator.GetBoneTransform(HumanBodyBones.UpperChest));
            return spine.Count == 0 ? null
                : new SpinePoseRig(animator.transform, spine.ToArray(), animator.GetBoneTransform(HumanBodyBones.Head));
        }

        /// <summary>직접 지정한 본으로 묶음을 만든다. 빈 칸은 건너뛰고 남는 본이 없으면 null.</summary>
        public static SpinePoseRig FromBones(Transform root, IReadOnlyList<Transform> bones, Transform head)
        {
            if (root == null || bones == null) return null;
            var spine = new List<Transform>(bones.Count);
            for (int i = 0; i < bones.Count; i++) AddIfPresent(spine, bones[i]);
            return spine.Count == 0 ? null : new SpinePoseRig(root, spine.ToArray(), head);
        }

        /// <summary>
        /// 머리카락 등 ParentConstraint로 본에 붙은 오브젝트를 겹쳐 쓴 포즈에 맞춰 다시 붙인다.
        /// 제약은 LateUpdate보다 먼저 계산되므로 여기서 본을 바꾸면 머리카락만 원래 자세에 남는다.
        /// </summary>
        public void SyncFollowConstraints()
        {
            for (int i = 0; i < _followConstraints.Length; i++)
            {
                ParentConstraint constraint = _followConstraints[i];
                if (!CanSync(constraint)) continue;

                Transform source = constraint.GetSource(0).sourceTransform;
                constraint.transform.SetPositionAndRotation(
                    source.position + source.rotation * constraint.GetTranslationOffset(0),
                    source.rotation * Quaternion.Euler(constraint.GetRotationOffset(0)));
            }
        }

        /// <summary>단일 소스에 완전히 붙는 제약만 직접 계산한다. 축 고정이나 블렌딩이 있으면 식이 달라서 건드리지 않는다.</summary>
        private static bool CanSync(ParentConstraint constraint)
            => constraint != null
               && constraint.constraintActive
               && constraint.sourceCount == 1
               && constraint.GetSource(0).sourceTransform != null
               && Mathf.Approximately(constraint.weight, 1f)
               && Mathf.Approximately(constraint.GetSource(0).weight, 1f)
               && constraint.translationAxis == (Axis.X | Axis.Y | Axis.Z)
               && constraint.rotationAxis == (Axis.X | Axis.Y | Axis.Z);

        private static void AddIfPresent(List<Transform> bones, Transform bone)
        {
            if (bone != null) bones.Add(bone);
        }
    }
}
