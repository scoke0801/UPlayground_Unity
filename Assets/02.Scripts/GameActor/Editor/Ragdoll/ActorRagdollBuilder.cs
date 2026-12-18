using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;

namespace UPlayGround.Actor.Editor
{
    /// <summary>
    /// 액터 프리팹에 렉돌 프록시(Rigidbody·콜라이더·조인트)와 <see cref="ActorRagdoll"/>을 배치하는 빌더.
    /// Humanoid 아바타가 있으면 표준 본 12~15개를, 없으면 스킨 본에서 주요 본을 골라 만든다.
    /// 기존 프록시는 지우고 다시 만들며, 이미 붙은 ActorRagdoll의 튜닝 값은 유지한다.
    /// </summary>
    public static class ActorRagdollBuilder
    {
        public const string ProxyRootName = "RagdollProxy";
        public const string RagdollLayerName = "Ragdoll";

        private static readonly Regex GenericExclude = new Regex(
            "finger|thumb|index|middle|ring|pinky|twist|ik_|_ik|_fk|^mch-|^org-|toe|ball|eye|jaw|weapon|socket|hpbar|vfx|helper|prop|hair|cloth|cape|skirt|cloak|leaf|petal|chain|^rag[0-9]|sword|shield|armor|tail_0[2-9]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        [Serializable]
        public sealed class Settings
        {
            [Min(1f)] public float totalMass = 55f;
            [Range(0.3f, 2f)] public float limitScale = 1f;
            [Range(0.5f, 1.5f)] public float radiusScale = 1f;
        }

        public readonly struct BuildResult
        {
            public readonly bool Success;
            public readonly string Message;
            public readonly int BoneCount;

            public BuildResult(bool success, string message, int boneCount = 0)
            {
                Success = success;
                Message = message;
                BoneCount = boneCount;
            }
        }

        private sealed class Candidate
        {
            public Transform transform;
            public string id;
            public RagdollRegion region;
            public int parent = -1;
            public int depth;
            public readonly List<int> children = new List<int>();
        }

        // ── 진입점 ──────────────────────────────────────────────────

        public static BuildResult Build(string prefabPath, Settings settings)
        {
            settings ??= new Settings();
            EnsureRagdollLayer();
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                RemoveProxy(root);
                Animator animator = FindRigAnimator(root);
                if (animator == null)
                    return new BuildResult(false, "Animator를 찾지 못했습니다.");

                List<Candidate> candidates = animator.isHuman
                    ? CollectHumanoid(animator)
                    : CollectGeneric(root, animator);
                // 잠복 자세의 지하 꼬리까지 동적으로 만들면 노출된 머리도 지면 아래로 끌려간다.
                var burrow = root.GetComponent<BurrowExposure>();
                if (burrow != null)
                {
                    Transform exposed = burrow.ExposedBone;
                    if (exposed == null || !candidates.Exists(c => c.transform == exposed))
                        return new BuildResult(false, "잠복 액터의 노출 피격 본을 찾지 못했습니다.");
                    candidates.RemoveAll(c => c.transform != exposed.parent && !c.transform.IsChildOf(exposed));
                }
                if (candidates.Count < 3)
                    return new BuildResult(false, $"렉돌에 쓸 본이 {candidates.Count}개뿐입니다.");

                LinkCandidates(candidates);
                float height = EstimateHeight(candidates);

                var proxyRoot = new GameObject(ProxyRootName).transform;
                proxyRoot.SetParent(root.transform, false);
                var bones = new List<RagdollBone>(candidates.Count);
                float massWeightSum = ComputeMassWeightSum(candidates);
                for (int i = 0; i < candidates.Count; i++)
                    bones.Add(CreateBone(root.transform, proxyRoot, candidates, i, bones, height, massWeightSum, settings));

                ActorRagdoll ragdoll = root.GetComponent<ActorRagdoll>();
                if (ragdoll == null)
                    ragdoll = root.AddComponent<ActorRagdoll>();
                ragdoll.EditorAssignProxy(proxyRoot, bones, burrow != null);
                EditorUtility.SetDirty(ragdoll);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return new BuildResult(true, $"본 {bones.Count}개 배치 (기준 키 {height:0.00}m)", bones.Count);
            }
            catch (Exception exception)
            {
                return new BuildResult(false, exception.Message);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static BuildResult Remove(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool removed = RemoveProxy(root);
                ActorRagdoll ragdoll = root.GetComponent<ActorRagdoll>();
                if (ragdoll != null)
                {
                    UnityEngine.Object.DestroyImmediate(ragdoll);
                    removed = true;
                }

                if (removed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return new BuildResult(true, removed ? "제거했습니다." : "제거할 렉돌이 없습니다.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool RemoveProxy(GameObject root)
        {
            bool removed = false;
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (child.name != ProxyRootName)
                    continue;

                UnityEngine.Object.DestroyImmediate(child.gameObject);
                removed = true;
            }
            return removed;
        }

        // ── 본 수집 ─────────────────────────────────────────────────

        private static Animator FindRigAnimator(GameObject root)
        {
            Animator best = null;
            foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (animator.avatar == null)
                    continue;
                if (animator.isHuman)
                    return animator;
                best ??= animator;
            }
            return best ?? root.GetComponentInChildren<Animator>(true);
        }

        private static List<Candidate> CollectHumanoid(Animator animator)
        {
            var map = new (HumanBodyBones bone, RagdollRegion region)[]
            {
                (HumanBodyBones.Hips, RagdollRegion.Root),
                (HumanBodyBones.Spine, RagdollRegion.Spine),
                (HumanBodyBones.Chest, RagdollRegion.Spine),
                (HumanBodyBones.UpperChest, RagdollRegion.Spine),
                (HumanBodyBones.Head, RagdollRegion.Head),
                (HumanBodyBones.LeftUpperArm, RagdollRegion.Arm),
                (HumanBodyBones.LeftLowerArm, RagdollRegion.Arm),
                (HumanBodyBones.LeftHand, RagdollRegion.Arm),
                (HumanBodyBones.RightUpperArm, RagdollRegion.Arm),
                (HumanBodyBones.RightLowerArm, RagdollRegion.Arm),
                (HumanBodyBones.RightHand, RagdollRegion.Arm),
                (HumanBodyBones.LeftUpperLeg, RagdollRegion.Leg),
                (HumanBodyBones.LeftLowerLeg, RagdollRegion.Leg),
                (HumanBodyBones.LeftFoot, RagdollRegion.Leg),
                (HumanBodyBones.RightUpperLeg, RagdollRegion.Leg),
                (HumanBodyBones.RightLowerLeg, RagdollRegion.Leg),
                (HumanBodyBones.RightFoot, RagdollRegion.Leg),
            };

            var list = new List<Candidate>();
            foreach ((HumanBodyBones bone, RagdollRegion region) in map)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t == null)
                    continue;
                list.Add(new Candidate { transform = t, id = bone.ToString(), region = region });
            }
            return list;
        }

        private static List<Candidate> CollectGeneric(GameObject root, Animator animator)
        {
            var seen = new HashSet<Transform>();
            var list = new List<Candidate>();
            foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                foreach (Transform bone in renderer.bones)
                {
                    if (bone == null || !seen.Add(bone) || GenericExclude.IsMatch(bone.name))
                        continue;
                    list.Add(new Candidate
                    {
                        transform = bone,
                        id = bone.name,
                        region = GuessRegion(bone.name),
                    });
                }
            }

            // Rigify의 조작 본과 변형 본을 동시에 물리화하면 같은 관절에 중복 충격이 걸린다.
            if (list.FindAll(c => c.id.StartsWith("DEF-", StringComparison.OrdinalIgnoreCase)).Count >= 3)
                list.RemoveAll(c => !c.id.StartsWith("DEF-", StringComparison.OrdinalIgnoreCase));

            // 바닥의 이동 기준점과 골반이 모두 스킨에 포함되면 골반을 물리 루트로 쓴다.
            Candidate pelvis = list.Find(c => string.Equals(c.id, "pelvis", StringComparison.OrdinalIgnoreCase));
            if (pelvis != null && list.Count > 3 && list.TrueForAll(c =>
                    c.transform.IsChildOf(pelvis.transform) || c.transform == pelvis.transform.parent))
                list.RemoveAll(c => c.transform == pelvis.transform.parent);

            // 긴 꼬리나 날개가 머리·몸통보다 얕은 리그도 있다. 물리 본을 추린 뒤 부모 순서는 다시 정렬한다.
            const int MaxGenericBones = 22;
            if (list.Count > MaxGenericBones)
            {
                int rootDepth = int.MaxValue;
                foreach (Candidate c in list)
                {
                    c.depth = Depth(c.transform);
                    rootDepth = Mathf.Min(rootDepth, c.depth);
                }
                list.Sort((a, b) =>
                {
                    int priority = GenericPriority(a, rootDepth).CompareTo(GenericPriority(b, rootDepth));
                    return priority != 0 ? priority : a.depth.CompareTo(b.depth);
                });
                list.RemoveRange(MaxGenericBones, list.Count - MaxGenericBones);
            }

            return list;
        }

        private static int GenericPriority(Candidate bone, int rootDepth)
        {
            if (bone.depth == rootDepth || bone.region == RagdollRegion.Spine || bone.region == RagdollRegion.Head)
                return 0;
            if (bone.id.IndexOf("tail", StringComparison.OrdinalIgnoreCase) >= 0
                || bone.id.IndexOf("wing", StringComparison.OrdinalIgnoreCase) >= 0)
                return 2;
            return 1;
        }

        private static RagdollRegion GuessRegion(string boneName)
        {
            string n = boneName.ToLowerInvariant();
            if (Regex.IsMatch(n, "head|neck|skull")) return RagdollRegion.Head;
            if (Regex.IsMatch(n, "pelvis|hips|spine|chest|torso|body|trunk")) return RagdollRegion.Spine;
            if (Regex.IsMatch(n, "arm|hand|clav|shoulder|wing|claw|elbow|wrist|scapula")) return RagdollRegion.Arm;
            if (Regex.IsMatch(n, "leg|thigh|calf|knee|foot|shin|paw|tail")) return RagdollRegion.Leg;
            return RagdollRegion.Other;
        }

        private static int Depth(Transform t)
        {
            int depth = 0;
            for (Transform p = t.parent; p != null; p = p.parent)
                depth++;
            return depth;
        }

        private static void LinkCandidates(List<Candidate> list)
        {
            foreach (Candidate c in list)
                c.depth = Depth(c.transform);
            list.Sort((a, b) => a.depth.CompareTo(b.depth));

            var indexOf = new Dictionary<Transform, int>();
            for (int i = 0; i < list.Count; i++)
                indexOf[list[i].transform] = i;

            for (int i = 0; i < list.Count; i++)
            {
                for (Transform p = list[i].transform.parent; p != null; p = p.parent)
                {
                    if (indexOf.TryGetValue(p, out int parentIndex))
                    {
                        list[i].parent = parentIndex;
                        break;
                    }
                }

                if (list[i].parent < 0 && i > 0)
                    list[i].parent = 0;
                if (list[i].parent >= 0)
                    list[list[i].parent].children.Add(i);
            }

            list[0].region = RagdollRegion.Root;
        }

        private static float EstimateHeight(List<Candidate> list)
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach (Candidate c in list)
            {
                float y = c.transform.position.y;
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
            return Mathf.Max(0.4f, (maxY - minY) * 1.15f);
        }

        // ── 프록시 본 생성 ──────────────────────────────────────────

        private static RagdollBone CreateBone(
            Transform actorRoot,
            Transform proxyRoot,
            List<Candidate> candidates,
            int index,
            List<RagdollBone> built,
            float height,
            float massWeightSum,
            Settings settings)
        {
            Candidate c = candidates[index];
            var go = new GameObject("RB_" + c.id);
            go.transform.SetParent(proxyRoot, false);
            go.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation);
            int layer = LayerMask.NameToLayer(RagdollLayerName);
            if (layer >= 0)
                go.layer = layer;

            ComputeSegment(actorRoot, candidates, index, height, out Vector3 start, out Vector3 end, out bool isSphere);
            float length = Mathf.Max(0.02f, Vector3.Distance(start, end));
            float radius = Mathf.Clamp(RadiusRatio(c.region, c.id) * height * settings.radiusScale, 0.015f, length * 0.6f + 0.03f);
            Vector3 center = (start + end) * 0.5f;
            float worldToLocal = 1f / Mathf.Max(0.0001f, go.transform.lossyScale.x);
            Vector3 localCenter = go.transform.InverseTransformPoint(center);

            if (isSphere)
            {
                var sphere = go.AddComponent<SphereCollider>();
                sphere.center = localCenter;
                sphere.radius = radius * worldToLocal;
            }
            else
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.center = localCenter;
                capsule.radius = radius * worldToLocal;
                capsule.height = Mathf.Max(radius * 2f, length + radius) * worldToLocal;
                Vector3 localDir = go.transform.InverseTransformDirection((end - start).normalized);
                capsule.direction = DominantAxis(localDir);
            }

            var body = go.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.5f, settings.totalMass * MassWeight(candidates, index) / massWeightSum);
            body.isKinematic = true;
            body.useGravity = true;

            int parentIndex = c.parent;
            Quaternion bindRelative = Quaternion.identity;
            ConfigurableJoint joint = null;
            if (parentIndex >= 0)
            {
                Rigidbody parentBody = built[parentIndex].body;
                joint = ConfigureJoint(go, parentBody, c, settings);
                bindRelative = Quaternion.Inverse(candidates[parentIndex].transform.rotation) * c.transform.rotation;
            }

            return new RagdollBone
            {
                id = c.id,
                region = c.region,
                source = c.transform,
                body = body,
                joint = joint,
                parentIndex = parentIndex,
                bindRelativeRotation = bindRelative,
                localCenter = c.transform.InverseTransformPoint(center),
                hitRadius = radius,
                impactScale = DefaultImpactScale(c.region),
                maxBlend = 1f,
            };
        }

        private static ConfigurableJoint ConfigureJoint(GameObject go, Rigidbody parentBody, Candidate c, Settings settings)
        {
            var joint = go.AddComponent<ConfigurableJoint>();
            joint.connectedBody = parentBody;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = parentBody.transform.InverseTransformPoint(go.transform.position);
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = ConfigurableJointMotion.Limited;
            joint.angularYMotion = ConfigurableJointMotion.Limited;
            joint.angularZMotion = ConfigurableJointMotion.Limited;

            GetLimits(c.region, c.id, out float twist, out float swing);
            twist = Mathf.Clamp(twist * settings.limitScale, 1f, 170f);
            swing = Mathf.Clamp(swing * settings.limitScale, 1f, 170f);
            joint.lowAngularXLimit = new SoftJointLimit { limit = -twist };
            joint.highAngularXLimit = new SoftJointLimit { limit = twist };
            joint.angularYLimit = new SoftJointLimit { limit = swing };
            joint.angularZLimit = new SoftJointLimit { limit = swing };

            joint.rotationDriveMode = RotationDriveMode.Slerp;
            joint.slerpDrive = new JointDrive { positionSpring = 0f, positionDamper = 0f, maximumForce = float.MaxValue };
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.enableCollision = false;
            joint.enablePreprocessing = false;
            return joint;
        }

        /// <summary>본의 충돌 캡슐이 지나는 선분(시작·끝)을 월드 좌표로 구한다.</summary>
        private static void ComputeSegment(
            Transform actorRoot,
            List<Candidate> list,
            int index,
            float height,
            out Vector3 start,
            out Vector3 end,
            out bool isSphere)
        {
            Candidate c = list[index];
            start = c.transform.position;
            isSphere = false;

            int main = PickMainChild(list, index);
            if (main >= 0)
            {
                end = list[main].transform.position;
                return;
            }

            Vector3 fromParent = c.parent >= 0
                ? (c.transform.position - list[c.parent].transform.position).normalized
                : Vector3.up;
            if (c.region == RagdollRegion.Head)
            {
                float r = RadiusRatio(RagdollRegion.Head, c.id) * height;
                start = c.transform.position + fromParent * r * 0.7f;
                end = start;
                isSphere = true;
                return;
            }

            if (c.region == RagdollRegion.Leg)
            {
                Vector3 forward = Vector3.ProjectOnPlane(actorRoot.forward, Vector3.up).normalized;
                end = start + forward * (0.13f * height);
                return;
            }

            end = start + fromParent * ((c.region == RagdollRegion.Arm ? 0.1f : 0.08f) * height);
        }

        private static int PickMainChild(List<Candidate> list, int index)
        {
            Candidate c = list[index];
            if (c.children.Count == 0)
                return -1;

            if (c.region == RagdollRegion.Root || c.region == RagdollRegion.Spine)
            {
                foreach (int child in c.children)
                {
                    if (list[child].region == RagdollRegion.Spine || list[child].region == RagdollRegion.Head)
                        return child;
                }
                if (c.region == RagdollRegion.Spine)
                    return -1;
            }

            return c.children[0];
        }

        private static int DominantAxis(Vector3 v)
        {
            float ax = Mathf.Abs(v.x), ay = Mathf.Abs(v.y), az = Mathf.Abs(v.z);
            if (ax >= ay && ax >= az) return 0;
            return ay >= az ? 1 : 2;
        }

        private static float RadiusRatio(RagdollRegion region, string id)
        {
            switch (region)
            {
                case RagdollRegion.Root: return 0.07f;
                case RagdollRegion.Spine: return 0.07f;
                case RagdollRegion.Head: return 0.058f;
                case RagdollRegion.Arm: return IsLower(id) ? 0.022f : 0.026f;
                case RagdollRegion.Leg: return IsLower(id) ? 0.032f : 0.04f;
                default: return 0.03f;
            }
        }

        private static float MassWeight(List<Candidate> list, int index)
        {
            RagdollRegion region = list[index].region;
            int count = 0;
            foreach (Candidate c in list)
            {
                if (c.region == region)
                    count++;
            }
            float regionShare = region switch
            {
                RagdollRegion.Root => 14f,
                RagdollRegion.Spine => 30f,
                RagdollRegion.Head => 7f,
                RagdollRegion.Arm => 14f,
                RagdollRegion.Leg => 35f,
                _ => 5f,
            };
            return regionShare / Mathf.Max(1, count);
        }

        private static float ComputeMassWeightSum(List<Candidate> list)
        {
            float sum = 0f;
            for (int i = 0; i < list.Count; i++)
                sum += MassWeight(list, i);
            return Mathf.Max(0.001f, sum);
        }

        private static float DefaultImpactScale(RagdollRegion region)
            => region switch
            {
                RagdollRegion.Head => 1.25f,
                RagdollRegion.Arm => 1.15f,
                RagdollRegion.Leg => 0.9f,
                RagdollRegion.Root => 0.6f,
                _ => 1f,
            };

        private static bool IsLower(string id)
        {
            string n = id.ToLowerInvariant();
            return n.Contains("lower") || n.Contains("calf") || n.Contains("forearm") || n.Contains("shin");
        }

        private static void GetLimits(RagdollRegion region, string id, out float twist, out float swing)
        {
            switch (region)
            {
                case RagdollRegion.Spine: twist = 22f; swing = 22f; return;
                case RagdollRegion.Head: twist = 35f; swing = 40f; return;
                case RagdollRegion.Arm:
                    if (IsLower(id)) { twist = 15f; swing = 95f; return; }
                    twist = 50f; swing = 80f; return;
                case RagdollRegion.Leg:
                    if (IsLower(id)) { twist = 10f; swing = 90f; return; }
                    twist = 25f; swing = 75f; return;
                default: twist = 30f; swing = 45f; return;
            }
        }

        // ── 레이어 ──────────────────────────────────────────────────

        /// <summary>Ragdoll 레이어가 없으면 비어 있는 첫 사용자 레이어 슬롯에 추가한다.</summary>
        public static void EnsureRagdollLayer()
        {
            if (LayerMask.NameToLayer(RagdollLayerName) >= 0)
                return;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;

            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue))
                    continue;

                slot.stringValue = RagdollLayerName;
                tagManager.ApplyModifiedProperties();
                return;
            }
            Debug.LogWarning("[ActorRagdollBuilder] 비어 있는 레이어 슬롯이 없어 Ragdoll 레이어를 만들지 못했습니다.");
        }
    }
}
