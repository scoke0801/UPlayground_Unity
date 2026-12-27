using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Event;
using UPlayGround.EditorTools;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Tool.Editor
{
    /// <summary>
    /// 플레이어 무기 세트의 방어 걷기 여덟 방향을 만들고 연결한다.
    /// 구매 팩에 방어 걷기가 있으면 복제하고, 없으면 걷기의 하체에 그 무기의 방어 상체를 얹어 굽는다.
    /// 다시 실행하면 기존 에셋의 GUID를 유지한 채 내용만 갱신한다.
    /// </summary>
    public static class GuardWalkAuthoring
    {
        private const string SetRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/";
        private const string FrankRoot = "Assets/ExternalAssets/AnimationOnly/Frank_Slash_Pack/Assets/Animations/";
        private const string Template = SetRoot + "Katana/GuardWalk/Katana_GuardWalk_F.asset";

        private const string GreatSwordWalk = FrankRoot + "Frank_SlashPack_GreatSword/FBX_Animation/Frank_RPG@GreatSword_8Way_Walk_{0}.FBX";
        private const string SpearWalk = FrankRoot + "Frank_SlashPack_Spear/FBX_Animation/Frank_RPG_Spear_8Way_Walk_{0}.FBX";
        private const string WarriorWalk = FrankRoot + "Frank_SlashPack_Warrior/FBX Animation/In_Place/Frank_RPG_Warrior_8Way_Walk_{0}.FBX";
        private const string WarriorGuardWalk = FrankRoot + "Frank_SlashPack_Warrior/FBX Animation/In_Place/Frank_RPG_Warrior_4Way_Guard_Walk_{0}.FBX";

        private static readonly (string id, float angle, GameplayTag tag)[] Directions =
        {
            ("F", 0f, MotionTags.Guard_Walk), ("FL", -45f, MotionTags.Guard_Walk_F_L45), ("FR", 45f, MotionTags.Guard_Walk_F_R45),
            ("L", -90f, MotionTags.Guard_Walk_F_L90), ("R", 90f, MotionTags.Guard_Walk_F_R90), ("B", 180f, MotionTags.Guard_Walk_B),
            ("BL", -135f, MotionTags.Guard_Walk_B_L45), ("BR", 135f, MotionTags.Guard_Walk_B_R45),
        };

        /// <summary>
        /// dedicated는 그대로 쓰는 방어 걷기와 그 방향, walk는 하체만 빌려 오는 걷기.
        /// 채찍 팩의 방어 걷기는 서 있는 방어와 몸 방향이 35° 다르고 앞 대각선 보폭도 40% 짧아 쓰지 않는다.
        /// </summary>
        private static readonly Dictionary<string, (string dedicated, string directions, string walk)> Weapons = new()
        {
            ["DoubleAxe"] = (null, "", GreatSwordWalk),
            ["DualBlade"] = (null, "", WarriorWalk),
            ["GreatSword"] = (null, "", GreatSwordWalk),
            ["Spear"] = (null, "", SpearWalk),
            ["Staff"] = (null, "", SpearWalk),
            ["SwordShield"] = (WarriorGuardWalk, "F,L,R,B", WarriorWalk),
            ["Whip"] = (null, "", WarriorWalk),
        };

        public static IEnumerable<string> WeaponNames => Weapons.Keys;

        [UPlaygroundTool("애니메이션/무기별 방어 걷기 제작")]
        public static void BuildAll()
        {
            foreach (string weapon in Weapons.Keys) Debug.Log(Build(weapon));
        }

        /// <summary>한 무기의 방어 걷기를 만들어 무기 기본 세트에 연결하고 방향별 실측을 문자열로 돌려준다.</summary>
        public static string Build(string weapon)
        {
            var (dedicated, directions, walk) = Weapons[weapon];
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>($"{SetRoot}Humanoid_Player_{weapon}AnimationSet.asset");
            AnimationClip guard = set != null ? set.GetMotionSet(MotionTags.Guard)?.motions[0].motionClip : null;
            if (guard == null) throw new InvalidOperationException(weapon + " 세트에 방어 모션이 없습니다.");

            string folder = $"{SetRoot}{weapon}/GuardWalk";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var report = new StringBuilder(weapon).Append(" guard=").Append(guard.name).AppendLine();
            using var rig = new GuardWalkRig(guard);
            var entries = new List<(GameplayTag tag, MotionSetAsset asset, AnimationClip clip, float speed)>();
            if (dedicated != null) rig.UseUpperBody(LoadClip(dedicated, "F"));
            var steps = new List<(AnimationClip clip, float angle, float hips, float contact)>();
            foreach (var (id, _, _) in Directions)
            {
                if (LoadClip(walk, id) is not { } step) continue;
                // 이름의 방향이 아니라 발이 실제로 나아가는 방향을 기준으로 돌린다. 어긋난 만큼 발이 옆으로 끌린다.
                GuardWalkRig.Gait source = rig.Measure(step);
                steps.Add((step, source.yaw, rig.HipYaw(step), source.left.x));
            }
            // 앞뒤 어느 쪽으로 방향을 바꿔도 같은 발이 나가게 한다. 전용 클립과 섞는 무기는 그 클립의 순서를 따른다.
            float StepStart(string id) => dedicated == null || id.StartsWith("F", StringComparison.Ordinal) ? 0f : 0.5f;
            foreach (var (id, angle, tag) in Directions)
            {
                bool bake = !directions.Split(',').Contains(id);
                // 몸을 비스듬히 둔 걸음은 방향마다 골반이 33~86°로 달라진다. 이웃 방향의 걸음을 돌려 써서 허리가 덜 비틀리는 쪽을 고른다.
                var best = steps.OrderBy(step => Mathf.Abs(Mathf.DeltaAngle(step.hips + angle - step.angle, rig.ShoulderYaw))).First();
                AnimationClip source = bake ? best.clip : LoadClip(dedicated, id);
                if (source == null) throw new InvalidOperationException($"{weapon} {id} 방향의 원본 클립이 없습니다.");

                string path = $"{folder}/{weapon}_GuardWalk_{id}";
                float twist = 0f;
                AnimationClip made = bake ? rig.Bake(source, StepStart(id) - best.contact, angle - best.angle, out twist) : Duplicate(source);
                made.name = Path.GetFileName(path);
                AnimationClip clip = SaveClip(made, path + ".anim");
                GuardWalkRig.Gait gait = rig.Measure(clip);
                float speed = gait.speed * (set.referenceLegLength > 0f ? set.referenceLegLength / rig.LegLength : 1f);
                MotionSetAsset asset = SaveMotion(clip, gait, path + ".asset");
                entries.Add((tag, asset, clip, speed));
                report.AppendLine($"  {id}: {(bake ? $"굽기({best.angle:F0}°를 {angle - best.angle:F0}° 돌림)" : "복제")} {clip.length:F2}s 보폭속도={speed:F3} 진행={gait.yaw:F0}° " +
                    $"왼발={gait.left.x:F2}~{gait.left.y:F2} 오른발={gait.right.x:F2}~{gait.right.y:F2} 허리비틀림={twist:F0} 손차이={rig.HandOffset(clip):F2}m");
            }
            Connect(set, entries);
            return report.ToString();
        }

        private static AnimationClip LoadClip(string pattern, string direction)
        {
            if (pattern == null) return null;
            string[] parts = pattern.Split('|');
            string path = parts[0].Replace("{0}", direction);
            if (AssetImporter.GetAtPath(path) == null) return null;
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
            string name = parts.Length > 1 ? parts[1].Replace("{0}", direction) : null;
            return name == null ? clips.FirstOrDefault() : clips.FirstOrDefault(clip => clip.name.Trim() == name);
        }

        private static AnimationClip Duplicate(AnimationClip source)
        {
            var copy = UnityEngine.Object.Instantiate(source);
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            return copy;
        }

        private static AnimationClip SaveClip(AnimationClip clip, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }
            EditorUtility.CopySerialized(clip, existing);
            UnityEngine.Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        private static MotionSetAsset SaveMotion(AnimationClip clip, GuardWalkRig.Gait gait, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<MotionSetAsset>(path);
            if (asset == null)
            {
                asset = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<MotionSetAsset>(Template));
                asset.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(asset, path);
                asset.motionSet.sections[0].id = "section_" + AssetDatabase.AssetPathToGUID(path);
            }
            var motion = asset.motionSet.motions[0];
            motion.motionClip = clip;
            foreach (FootstepEvent step in motion.events.Cast<FootstepEvent>())
            {
                Vector2 contact = step.foot == FootstepEvent.Foot.Left ? gait.left : gait.right;
                step.startTime = step.endTime = Mathf.Repeat(step.releaseOnly ? contact.y : contact.x, 1f) * clip.length;
            }
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        private static void Connect(ActorAnimationMotionSet set,
            List<(GameplayTag tag, MotionSetAsset asset, AnimationClip clip, float speed)> entries)
        {
            var strides = (set.slotStrides ?? Array.Empty<ActorAnimationMotionSet.SlotStride>())
                .Where(stride => entries.All(entry => entry.tag != stride.slot)).ToList();
            foreach (var entry in entries)
                strides.Add(new ActorAnimationMotionSet.SlotStride
                {
                    slot = entry.tag, clip = entry.clip,
                    stride = new ActorAnimationMotionSet.Stride
                    {
                        speed = entry.speed, cycles = 1, extra = Array.Empty<ActorAnimationMotionSet.Footfall>(),
                    },
                });
            set.slotStrides = strides.ToArray();
            EditorUtility.SetDirty(set);

            var serialized = new SerializedObject(set);
            SerializedProperty list = serialized.FindProperty("motionSlots").FindPropertyRelative("_serializedList");
            foreach (var entry in entries)
            {
                SerializedProperty slot = null;
                for (int i = 0; i < list.arraySize && slot == null; i++)
                {
                    var item = list.GetArrayElementAtIndex(i);
                    if (item.FindPropertyRelative("Key._tagName").stringValue == entry.tag.ToString()) slot = item;
                }
                if (slot == null)
                {
                    list.arraySize++;
                    slot = list.GetArrayElementAtIndex(list.arraySize - 1);
                    slot.FindPropertyRelative("Key._tagName").stringValue = entry.tag.ToString();
                }
                slot.FindPropertyRelative("Value").objectReferenceValue = entry.asset;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
        }
    }
}
