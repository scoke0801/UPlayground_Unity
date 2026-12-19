using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using System.Linq;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Animation.Editor
{
    /// <summary>등록 몬스터가 실제로 참조하는 단일 회피 클립의 수평 진행률을 MotionSet에 기록한다.</summary>
    public static class EnemyEvadeAuthoring
    {
        private const string Database = "Assets/10.Datas/Actor/DataBase/ActorDatabase.asset";
        private const int Samples = 120;
        private const float Tolerance = 0.005f;

        // 검증과 저장 모두 같은 후보를 읽는다. 다른 채널·수동 트랙·공유 클립 원본은 보존한다.
        public static int Bake(bool apply, out int inspected)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("회피 곡선 검사는 편집 모드에서만 실행합니다.");
            var assets = RegisteredClips();
            inspected = assets.Count;
            var changes = new Dictionary<MotionSetAsset, MotionCurveTrack>();
            foreach (var asset in assets)
            {
                var set = asset.motionSet;
                if (set.motions?.Count != 1 || !set.motions[0].motionClip)
                    throw new InvalidOperationException($"회피 클립 구간 확인 필요 {asset.name}");
                var source = set.motions[0];
                var existing = set.curves?.Find(x => x?.channel == MotionCurveChannel.TravelProgress);
                if (existing != null && (existing.id == null || !existing.id.StartsWith("evade_", StringComparison.Ordinal)))
                    throw new InvalidOperationException($"수동 진행률 트랙을 보존합니다. {asset.name}");
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source.motionClip, out string guid, out long fileId))
                    throw new InvalidOperationException($"클립 식별 실패 {asset.name}");
                var track = new MotionCurveTrack
                {
                    id = $"evade_{guid}_{fileId}",
                    displayName = "지상 회피 진행률",
                    channel = MotionCurveChannel.TravelProgress,
                    curve = BuildCurve(source)
                };
                if (existing != null && Same(existing, track)) continue;
                if (apply && EditorUtility.IsDirty(asset)) throw new InvalidOperationException($"미저장 변경 {asset.name}");
                changes.Add(asset, track);
            }
            if (!apply || changes.Count == 0) return changes.Count;

            return StrideCalibration.WriteAssets(changes.Keys.ToArray(), asset =>
            {
                var tracks = asset.motionSet.curves ??= new List<MotionCurveTrack>();
                int index = tracks.FindIndex(t => t?.channel == MotionCurveChannel.TravelProgress);
                if (index < 0) tracks.Add(changes[asset]);
                else tracks[index] = changes[asset];
            });
        }

        private static HashSet<MotionSetAsset> RegisteredClips()
        {
            var database = AssetDatabase.LoadAssetAtPath<ActorDatabase>(Database);
            if (!database) throw new InvalidOperationException($"액터 목록 누락 {Database}");
            var result = new HashSet<MotionSetAsset>();
            var tables = new HashSet<ActorAnimationMotionSet>();
            var directions = new[]
            {
                MotionTags.Dodge_F, MotionTags.Dodge_B, MotionTags.Dodge_L, MotionTags.Dodge_R,
                MotionTags.Dash_F, MotionTags.Dash_B, MotionTags.Dash_L, MotionTags.Dash_R
            };
            foreach (var actor in database.All)
            {
                if (!actor || !actor.prefab || (actor.actorType & ActorType.Monster) == 0) continue;
                var animator = actor.prefab.GetComponentInChildren<ActorAnimator>(true);
                var table = animator ? animator.MotionSet : null;
                if (!table || !tables.Add(table)) continue;
                foreach (var key in directions)
                {
                    var asset = table.GetMotionSetAsset(key);
                    if (asset) result.Add(asset);
                }
            }
            return result;
        }

        private static bool Same(MotionCurveTrack a, MotionCurveTrack b)
        {
            if (!a.enabled || !string.IsNullOrEmpty(a.targetId) || a.id != b.id || a.curve?.length != b.curve.length)
                return false;
            for (int i = 0; i <= Samples; i++)
            {
                float t = (float)i / Samples;
                if (Mathf.Abs(a.curve.Evaluate(t) - b.curve.Evaluate(t)) > 0.00001f) return false;
            }
            return true;
        }

        private static AnimationCurve BuildCurve(UPlayGround.Animation.Motion motion)
        {
            var clip = motion.motionClip;
            AnimationCurve x = null, z = null;
            // 가져오기에서 추출한 루트가 있으면 골반의 흔들림보다 우선한다.
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                switch (binding.propertyName)
                {
                    case "MotionT.x": x = AnimationUtility.GetEditorCurve(clip, binding); break;
                    case "MotionT.z": z = AnimationUtility.GetEditorCurve(clip, binding); break;
                    case "RootT.x": x ??= AnimationUtility.GetEditorCurve(clip, binding); break;
                    case "RootT.z": z ??= AnimationUtility.GetEditorCurve(clip, binding); break;
                }
            }
            if (x == null || z == null) throw new InvalidOperationException($"수평 루트 곡선 누락 {clip.name}");
            Vector2 Position(float t) => new Vector2(x.Evaluate(t), z.Evaluate(t));
            var start = Position(motion.ClipStartTime);
            var axis = (Position(motion.ClipEndTime) - start).normalized;
            var samples = new float[Samples + 1];
            for (int i = 1; i <= Samples; i++)
            {
                float t = Mathf.Lerp(motion.ClipStartTime, motion.ClipEndTime, (float)i / Samples);
                float distance = Vector2.Dot(Position(t) - start, axis);
                samples[i] = Mathf.Max(samples[i - 1], distance);
            }
            if (samples[Samples] < 0.01f) throw new InvalidOperationException($"제자리 클립 확인 {clip.name}");
            for (int i = 1; i <= Samples; i++) samples[i] /= samples[Samples];

            // 단조 보간 오차가 가장 큰 표본만 추가해 제동과 착지 구간을 보존한다.
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            for (int iteration = 0; iteration < Samples; iteration++)
            {
                float worst = Tolerance;
                int next = -1;
                for (int i = 1; i < Samples; i++)
                {
                    float error = Mathf.Abs(samples[i] - curve.Evaluate((float)i / Samples));
                    if (error <= worst) continue;
                    next = i;
                    worst = error;
                }
                if (next < 0) return curve;
                if (curve.AddKey((float)next / Samples, samples[next]) < 0) break;
                for (int j = 0; j < curve.length; j++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, j, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curve, j, AnimationUtility.TangentMode.ClampedAuto);
                }
            }
            throw new InvalidOperationException($"진행률 보간 실패 {clip.name}");
        }
    }
}
