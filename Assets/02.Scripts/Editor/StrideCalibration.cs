using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using Set = UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet;

namespace UPlayGround.Animation.Editor
{
    /// <summary>표본 분석 계획을 현재 슬롯·클립과 대조하고 선택한 보행 설정만 한 번에 적용한다.</summary>
    public static class StrideCalibration
    {
        public const string DefaultPath = "output/stride/plan.json";

        [Serializable]
        public sealed class Plan
        {
            public int version;
            public Entry[] entries;
        }

        [Serializable]
        public sealed class Entry
        {
            public string guid, path, sha256, reason, left, right;
            public bool enabled, faceTravel;
            public float rate, leg, limit, walkBack, runStart, runBack, sprintStart, acceleration, brake;
            public Slot[] slots;
        }

        [Serializable]
        public sealed class Slot
        {
            public string tag, motion, clip;
            public string fileId;
            public float speed, period, l, dl, r, dr;
            public int cycles;
            public Window[] extra;
        }

        [Serializable]
        public sealed class Window
        {
            public float l, dl, r, dr;
        }

        static bool Positive(float f) => !float.IsInfinity(f) && f > 0f;
        static bool Unit(float f) => f >= 0 && f < 1;
        // 클립 경계를 걸치는 발은 이전·다음 주기 기준으로 표시하여 중복 착지를 막는다.
        static bool Onset(float f) => f >= -.5f && f < 1.5f;

        /// <summary>읽을 수 없거나 중복된 항목이 포함된 계획은 적용 후보가 되지 않는다.</summary>
        public static Entry[] Read(string path = DefaultPath)
        {
            if (path == DefaultPath && File.GetLastWriteTimeUtc("output/stride/survey.txt") > File.GetLastWriteTimeUtc(path))
                throw new InvalidDataException("새로 내보낸 표본으로 보정 계획을 다시 생성하세요.");
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(path));
            if (plan == null || plan.version != 1 || plan.entries == null ||
                plan.entries.Any(e => e == null || string.IsNullOrEmpty(e.guid)) ||
                plan.entries.Select(e => e.guid).Distinct().Count() != plan.entries.Length)
                throw new InvalidDataException("보행 계획의 버전, 식별자 또는 중복 항목을 확인하세요.");
            return plan.entries;
        }

        static string Hash(string path)
        {
            using var sha = SHA256.Create();
            using var file = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
        }

        internal static bool HasSettings(Set set) =>
            set.faceTravel || set.sprintSpeed != 0 || set.sprintThresholds != Vector2.zero ||
            set.maxStrideRate != 0 || set.walkStride.speed != 0 || set.runStride.speed != 0 ||
            set.walkStride.stance != Vector2.zero || set.runStride.stance != Vector2.zero ||
            set.walkStride.leftStance != Vector2.zero || set.runStride.leftStance != Vector2.zero ||
            set.walkStride.cycles != 0 || set.runStride.cycles != 0 || set.gaitThresholds != Vector2.zero ||
            set.walkStride.extra?.Length > 0 || set.runStride.extra?.Length > 0 ||
            set.strideAcceleration != 0 || set.strideBraking != 0 || set.maxPlantCorrection != 0 ||
            set.referenceLegLength != 0 || set.slotStrides?.Length > 0 || set.measuredWalkClip || set.measuredRunClip ||
            !string.IsNullOrEmpty(set.leftToePath) || !string.IsNullOrEmpty(set.rightToePath);

        static Set Resolve(Entry entry)
        {
            string path = AssetDatabase.GUIDToAssetPath(entry.guid);
            if (string.IsNullOrEmpty(path) || path != entry.path || !path.StartsWith("Assets/10.Datas/", StringComparison.Ordinal))
                throw new InvalidDataException($"모션셋 GUID와 경로 불일치 {entry.guid} / {entry.path}");
            var set = AssetDatabase.LoadAssetAtPath<Set>(path);
            if (!set || EditorUtility.IsDirty(set)) throw new InvalidOperationException($"미저장 또는 다른 형식 {path}");
            return set;
        }

        // 단일 손 자세를 유지하는 마스크는 다리 궤적에 영향을 주지 않는다. 움직이는 보조 트랙은 별도로 측정한다.
        internal static bool CanSampleBase(MotionSet timeline)
        {
            if (timeline?.motions?.Count != 1) return false;
            if (!timeline.HasPlaybackLayers) return true;
            foreach (var layer in timeline.layers)
            {
                if (layer == null || !layer.IsValid()) continue;
                var mask = layer.avatarMask;
                if (!mask || !layer.holdLastFrame || layer.motions?.Count != 1 || layer.globalEvents?.Count > 0 ||
                    layer.motions[0]?.events?.Count > 0 || layer.motions[0]?.Duration > .04f ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root) ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body) ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg) ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg) ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK) ||
                    mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK)) return false;
            }
            return true;
        }

        static Set.SlotStride ResolveSlot(Set set, Slot data)
        {
            if (data == null || string.IsNullOrEmpty(data.tag) || !Positive(data.speed) ||
                !Positive(data.period) || data.cycles < 1 || data.cycles > 8 ||
                !Onset(data.l) || !Onset(data.r) || !Unit(data.dl) || !Unit(data.dr) ||
                data.dl > 0.7f || data.dr > 0.7f || (data.dl == 0) != (data.dr == 0))
                throw new InvalidDataException($"보폭·지지 구간 오류 {set.name}");
            if (data.extra?.Length > 0)
            {
                if (data.extra.Length != data.cycles - 1 || data.dl == 0)
                    throw new InvalidDataException($"주기별 지지 구간 누락 {set.name}");
                float l = data.l, dl = data.dl, r = data.r, dr = data.dr;
                for (int i = 0; i <= data.extra.Length; i++)
                {
                    var w = i == data.extra.Length
                        ? new Window { l = data.l, dl = data.dl, r = data.r, dr = data.dr } : data.extra[i];
                    if (w == null || !Onset(w.l) || !Onset(w.r) || !Positive(w.dl) || !Positive(w.dr) ||
                        Mathf.Abs(l - w.l) > .30f || Mathf.Abs(r - w.r) > .30f ||
                        dl > .75f * (1 + w.l - l) || dr > .75f * (1 + w.r - r))
                        throw new InvalidDataException($"겹치거나 잘못된 지지 구간 {set.name} {data.tag}");
                    l = w.l; r = w.r; dl = w.dl; dr = w.dr;
                }
            }
            var owner = set;
            GameplayTag slot = default;
            if (data.tag == MotionTags.Run.TagName && set.runOverride) slot = MotionTags.Run;
            if (data.tag == MotionTags.Sprint.TagName && set.sprintOverride) slot = MotionTags.Sprint;
            for (int i = 0; owner && i <= 8 && slot == default; i++, owner = owner.fallbackMotionSet)
            {
                if (owner.motionSlots == null) continue;
                foreach (var key in owner.motionSlots.Keys)
                {
                    if (key.TagName != data.tag) continue;
                    slot = key;
                    break;
                }
            }
            if (slot == default || !(slot == MotionTags.Walk || slot == MotionTags.Run || slot == MotionTags.Sprint ||
                slot.IsChildOf(MotionTags.Walk) || slot.IsChildOf(MotionTags.Run)))
                throw new InvalidDataException($"지상 이동 슬롯 아님 {set.name} / {data.tag}");
            var asset = set.GetMotionSetAsset(slot);
            var timeline = asset?.motionSet;
            var motion = timeline?.motions?.FirstOrDefault();
            var clip = motion?.motionClip;
            if (!clip || !CanSampleBase(timeline) || timeline.HasPlaybackLayers && !clip.humanMotion ||
                motion.playbackSpeed <= 0f || motion.ClipStartTime > 0.0001f ||
                Mathf.Abs(motion.ClipEndTime - clip.length) > 0.0001f ||
                Mathf.Abs(clip.length / motion.playbackSpeed - data.period) > 0.0001f ||
                AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)) != data.motion ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out var guid, out long localId) ||
                guid != data.clip || localId.ToString(CultureInfo.InvariantCulture) != data.fileId)
                throw new InvalidDataException($"측정 후 클립 또는 구간 변경 {set.name} / {data.tag}");
            return new Set.SlotStride
            {
                clip = clip, slot = slot,
                stride = new Set.Stride
                {
                    speed = data.speed, cycles = data.cycles,
                    extra = data.extra?.Select(w => new Set.Footfall
                        { left = new Vector2(w.l, w.dl), right = new Vector2(w.r, w.dr) }).ToArray(),
                    stance = new Vector2(data.r, data.dr), leftStance = new Vector2(data.l, data.dl)
                }
            };
        }

        static void Write(Set set, Entry e)
        {
            if (!Positive(e.rate) || e.rate > 2f || !(e.leg >= 0f) || e.leg > 10f ||
                !(e.limit >= 0f) || e.limit > .5f || e.slots == null || e.slots.Length == 0 ||
                e.slots.Select(s => s?.tag).Distinct().Count() != e.slots.Length)
                throw new InvalidDataException($"설정 범위 또는 중복 슬롯 오류 {set.name}");
            var measured = e.slots.Select(s => ResolveSlot(set, s)).ToArray();
            var walk = measured.FirstOrDefault(s => s.slot == MotionTags.Walk);
            var run = measured.FirstOrDefault(s => s.slot == MotionTags.Run);
            var sprint = measured.FirstOrDefault(s => s.slot == MotionTags.Sprint);
            if (e.limit > 0f && (e.leg == 0 && (string.IsNullOrEmpty(e.left) || string.IsNullOrEmpty(e.right))
                || e.leg > 0f && e.limit > e.leg * .25f))
                throw new InvalidDataException($"발 경로 또는 관절 보정 범위 오류 {set.name}");
            set.walkStride = walk.stride;
            set.runStride = run.stride;
            set.measuredWalkClip = walk.clip;
            set.measuredRunClip = run.clip;
            set.sprintSpeed = sprint.stride.speed;
            set.slotStrides = measured.Where(s => s.slot != MotionTags.Walk && s.slot != MotionTags.Run).ToArray();
            set.maxStrideRate = e.rate;
            set.referenceLegLength = e.leg;
            set.maxPlantCorrection = e.limit;
            set.leftToePath = e.left ?? "";
            set.rightToePath = e.right ?? "";
            set.faceTravel = e.faceTravel;
            set.gaitThresholds = new Vector2(e.walkBack, e.runStart);
            set.sprintThresholds = new Vector2(e.runBack, e.sprintStart);
            set.strideAcceleration = e.acceleration;
            set.strideBraking = e.brake;
            if ((e.acceleration != 0 || e.brake != 0 || e.walkBack != 0 || e.runStart != 0) &&
                (!set.UsesStrideLimits || e.runStart > e.rate * set.walkStride.speed ||
                 set.runStride.speed * e.rate <= e.runStart ||
                 !Positive(e.acceleration) || !Positive(e.brake)))
                throw new InvalidDataException($"전환 또는 제동 설정 오류 {set.name}");
            if ((e.runBack != 0 || e.sprintStart != 0) && !set.HasSprintStride)
                throw new InvalidDataException($"질주 전환 오류 {set.name}");
        }

        /// <summary>다른 설정이 있는 셋, 선택하지 않은 항목, 저신뢰 항목을 건드리지 않는다.</summary>
        public static int Apply(string path, string[] guids)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("유휴 편집 모드 전용");
            var entries = Read(path).ToDictionary(e => e.guid);
            var changes = new Dictionary<Set, Entry>();
            foreach (string guid in guids.Distinct())
            {
                if (!entries.TryGetValue(guid, out var e)) throw new InvalidDataException($"계획에 없는 GUID {guid}");
                if (!e.enabled) continue;
                var set = Resolve(e);
                if (HasSettings(set)) continue;
                if (Hash(e.path) != e.sha256) throw new InvalidDataException($"검사 후 데이터 변경 {e.path}");
                changes.Add(set, e);
            }
            return WriteGroup(changes.Keys.ToArray(), s => Write(s, changes[s]));
        }

        // Undo는 메모리 객체를 복원한다. 구버전 SO는 Unity가 빈 필드를 추가로 직렬화할 수 있어 파일도 복원한다.
        internal static int WriteGroup(Set[] targets, Action<Set> write)
        {
            if (targets.Length == 0) return 0;
            var original = targets.ToDictionary(AssetDatabase.GetAssetPath, s => File.ReadAllBytes(AssetDatabase.GetAssetPath(s)));
            var saving = new HashSet<string>();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("장비·방향별 보폭 적용");
            try
            {
                foreach (var set in targets)
                {
                    Undo.RegisterCompleteObjectUndo(set, "실측 보폭 적용");
                    write(set);
                    EditorUtility.SetDirty(set);
                }
                foreach (var set in targets)
                {
                    string path = AssetDatabase.GetAssetPath(set);
                    if (!File.ReadAllBytes(path).SequenceEqual(original[path]) || !AssetDatabase.IsOpenForEdit(set))
                        throw new IOException($"적용 중 변경되었거나 쓰기 불가능한 셋 {path}");
                    saving.Add(path);
                    AssetDatabase.SaveAssetIfDirty(set);
                    if (EditorUtility.IsDirty(set)) throw new IOException($"저장 실패 {path}");
                }
                Undo.CollapseUndoOperations(group);
                return targets.Length;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                foreach (var set in targets)
                {
                    string path = AssetDatabase.GetAssetPath(set);
                    if (saving.Contains(path) && !File.ReadAllBytes(path).SequenceEqual(original[path]))
                        File.WriteAllBytes(path, original[path]);
                    EditorUtility.ClearDirty(set);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                }
                throw;
            }
        }
    }
}
