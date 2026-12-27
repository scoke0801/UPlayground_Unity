using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UPlayGround.Tool.Editor
{
    /// <summary>
    /// 플레이어 모델에 걷기를 재생해 하체는 걷기, 가슴 위는 방어 자세인 휴머노이드 클립을 굽는다.
    /// 층을 나눠 재생하면 옆걸음에서 골반이 돌 때 무기도 함께 돌아가므로, 가슴을 루트 기준으로 고정한 결과를 구워 둔다.
    /// </summary>
    public sealed class GuardWalkRig : IDisposable
    {
        /// <summary>발이 땅을 딛는 구간(x 착지, y 떼기, 정규화 시간)과 디딘 발이 뒤로 가는 속도.</summary>
        public struct Gait
        {
            public Vector2 left, right;
            public float speed;
            /// <summary>정면에서 잰 실제 진행 방향(도). 원본의 대각선 걸음은 45°에서 벗어나 있다.</summary>
            public float yaw;
        }

        private const float FrameRate = 30f;
        // 걷기 상체의 흔들림을 조금 남겨 몸이 굳어 보이지 않게 한다.
        private const float SwayShare = 0.35f;
        // 가장 빠르게 뒤로 가는 순간의 이 비율보다 빠르면 디딘 발로 본다.
        private const float PlantedSpeedShare = 0.4f;

        private static readonly MethodInfo AxisLength = typeof(Avatar).GetMethod("GetAxisLength", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo PostRotation = typeof(Avatar).GetMethod("GetPostRotation", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly (string name, HumanBodyBones bone, bool foot)[] Goals =
        {
            ("LeftFoot", HumanBodyBones.LeftFoot, true), ("RightFoot", HumanBodyBones.RightFoot, true),
            ("LeftHand", HumanBodyBones.LeftHand, false), ("RightHand", HumanBodyBones.RightHand, false),
        };

        private readonly Scene _scene;
        private readonly GameObject _body;
        private readonly Animator _animator;
        private readonly HumanPoseHandler _poses;
        private readonly Transform[] _spine;
        private readonly Transform[] _upper;
        private Quaternion[] _guardUpper;
        private Quaternion _guardChest;
        private Vector3 _guardHand;

        /// <summary>허벅지와 종아리 길이의 합(m).</summary>
        public float LegLength { get; }
        /// <summary>얹을 상체의 어깨가 정면에서 돌아간 각도(도).</summary>
        public float ShoulderYaw { get; private set; }

        public GuardWalkRig(AnimationClip guard)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FootstepAuthoring.ModelPath);
            _scene = EditorSceneManager.NewPreviewScene();
            _body = UnityEngine.Object.Instantiate(model);
            SceneManager.MoveGameObjectToScene(_body, _scene);
            _body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _animator = _body.GetComponentsInChildren<Animator>(true).FirstOrDefault(item => item.isHuman);
            if (_animator == null) throw new InvalidOperationException(model.name + "에 휴머노이드 Animator가 없습니다.");
            _poses = new HumanPoseHandler(_animator.avatar, _animator.transform);
            _spine = new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }
                .Select(_animator.GetBoneTransform).Where(bone => bone != null).ToArray();
            Transform chest = _spine[^1];
            _upper = chest.GetComponentsInChildren<Transform>(true).Where(bone => bone != chest).ToArray();
            LegLength = Distance(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg)
                + Distance(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);

            UseUpperBody(guard);
        }

        /// <summary>얹을 상체 자세를 이 클립의 첫 프레임으로 정한다.</summary>
        public void UseUpperBody(AnimationClip clip)
        {
            Sample(clip, 0f);
            _guardChest = _spine[^1].rotation;
            _guardUpper = _upper.Select(bone => bone.localRotation).ToArray();
            _guardHand = HandFromChest();
            ShoulderYaw = Yaw(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
        }

        /// <summary>한 걸음 동안 골반이 정면에서 돌아간 평균 각도(도).</summary>
        public float HipYaw(AnimationClip clip)
        {
            float sum = 0f;
            for (int i = 0; i < 16; i++)
            {
                Sample(clip, clip.length * i / 16f);
                sum += Yaw(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
            }
            return sum / 16f;
        }

        public void Dispose()
        {
            _poses.Dispose();
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        /// <summary>
        /// 걷기의 하체에 방어 상체를 얹은 반복 클립을 만든다. shift만큼 걸음을 뒤로 미뤄 시작하고(정규화 시간),
        /// 하체를 turn도 돌려 진행 방향을 바꾼다. twist는 골반과 어깨가 어긋난 최대 각도(도).
        /// </summary>
        public AnimationClip Bake(AnimationClip walk, float shift, float turn, out float twist)
        {
            twist = 0f;
            int count = Mathf.Max(2, Mathf.RoundToInt(walk.length * FrameRate));
            Transform chest = _spine[^1];
            Vector4 sum = Vector4.zero;
            for (int i = 0; i < count; i++)
            {
                Sample(walk, walk.length * i / count);
                Turn(turn);
                Quaternion q = chest.rotation;
                if (i > 0 && Vector4.Dot(sum, AsVector(q)) < 0f) q = Negate(q);
                sum += AsVector(q);
            }
            sum.Normalize();
            Quaternion restChest = Quaternion.Inverse(new Quaternion(sum.x, sum.y, sum.z, sum.w));

            var tracks = new Dictionary<string, float[]>();
            var pose = new HumanPose();
            for (int i = 0; i <= count; i++)
            {
                float phase = (float)i / count;
                Sample(walk, walk.length * (Mathf.Approximately(shift, 0f) ? phase : Mathf.Repeat(phase - shift, 1f)));
                Turn(turn);
                ApplyGuard(restChest);
                twist = Mathf.Max(twist, Mathf.Abs(Mathf.DeltaAngle(Yaw(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg),
                    Yaw(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm))));
                Record(tracks, i, count + 1, ref pose);
            }
            return BuildClip(tracks, count, walk.length);
        }

        /// <summary>원본 클립을 그대로 다시 기록했을 때 원본 곡선과의 최대 오차를 돌려준다. 굽는 계산의 자체 점검용이다.</summary>
        public string VerifyRoundTrip(AnimationClip source)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(source.length * FrameRate));
            var tracks = new Dictionary<string, float[]>();
            var pose = new HumanPose();
            for (int i = 0; i <= count; i++)
            {
                Sample(source, source.length * i / count);
                Record(tracks, i, count + 1, ref pose);
            }
            var worst = new List<(string name, float error)>();
            foreach (var pair in tracks)
            {
                var curve = AnimationUtility.GetEditorCurve(source, EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key));
                if (curve == null) { worst.Add((pair.Key + "(없음)", -1f)); continue; }
                float error = 0f;
                for (int i = 0; i <= count; i++) error = Mathf.Max(error, Mathf.Abs(curve.Evaluate(source.length * i / count) - pair.Value[i]));
                worst.Add((pair.Key, error));
            }
            return string.Join(", ", worst.OrderByDescending(item => Mathf.Abs(item.error)).Take(14).Select(item => $"{item.name}={item.error:F3}"));
        }

        /// <summary>
        /// 디딤 구간과 원속도를 잰다. 제자리 클립에서 디딘 발은 이동 속도만큼 뒤로 간다.
        /// 방어 걸음은 두 발의 속도가 달라서, 디딘 발 전체의 미끄러짐이 가장 작아지는 값 하나를 고른다.
        /// </summary>
        public Gait Measure(AnimationClip clip)
        {
            int count = Mathf.Max(8, Mathf.RoundToInt(clip.length * 60f));
            var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(_animator.GetBoneTransform).ToArray();
            var toes = new[] { HumanBodyBones.LeftToes, HumanBodyBones.RightToes }.Select(_animator.GetBoneTransform).ToArray();
            var place = new[] { new Vector3[count], new Vector3[count] };
            var height = new[] { new float[count], new float[count] };
            for (int i = 0; i < count; i++)
            {
                Sample(clip, clip.length * i / count);
                for (int foot = 0; foot < 2; foot++)
                {
                    place[foot][i] = (feet[foot].position + toes[foot].position) * 0.5f;
                    height[foot][i] = toes[foot].position.y;
                }
            }

            float step = clip.length / count;
            Vector3 back = Vector3.zero;
            for (int i = 0; i < count; i++) back += Move(place[height[0][i] <= height[1][i] ? 0 : 1], i);
            var windows = new Vector2[2];
            float sum = 0f, square = 0f;
            // 첫 바퀴의 디딘 구간으로 진행 방향을 바로잡고, 그 방향으로 다시 잰다.
            for (int pass = 0; pass < 2; pass++)
            {
                back.Normalize();
                Vector3 axis = back;
                back = Vector3.zero;
                sum = square = 0f;
                var speeds = place.Select(track => Enumerable.Range(0, count).Select(i => Vector3.Dot(Move(track, i), axis) / step).ToArray()).ToArray();
                float limit = speeds.Max(track => track.Max()) * PlantedSpeedShare;
                for (int foot = 0; foot < 2; foot++)
                {
                    var (start, length) = LongestRun(speeds[foot], limit);
                    windows[foot] = new Vector2(start / (float)count, (start + length) / (float)count);
                    // 앞뒤 끝은 발이 구르는 구간이라 가운데만 잰다.
                    for (int i = length / 6; i < length - length / 6; i++)
                    {
                        float speed = speeds[foot][(start + i) % count];
                        sum += speed;
                        square += speed * speed;
                        back += Move(place[foot], (start + i) % count);
                    }
                }
            }
            return new Gait
            {
                left = windows[0], right = windows[1], speed = sum > 0f ? square / sum : 0f,
                yaw = back == Vector3.zero ? 0f : Vector3.SignedAngle(Vector3.forward, -back, Vector3.up),
            };
        }

        private static Vector3 Move(Vector3[] track, int index)
        {
            Vector3 move = track[(index + 1) % track.Length] - track[index];
            move.y = 0f;
            return move;
        }

        private static (int start, int length) LongestRun(float[] values, float limit)
        {
            int count = values.Length, best = 0, bestStart = 0;
            for (int start = 0; start < count; start++)
            {
                if (values[start] < limit || values[(start + count - 1) % count] >= limit) continue;
                int length = 0;
                while (length < count && values[(start + length) % count] >= limit) length++;
                if (length > best) (best, bestStart) = (length, start);
            }
            return (bestStart, best);
        }

        /// <summary>방어 자세와 비교한 가슴 기준 오른손 위치 차이(m). 무기가 엉뚱한 곳에 있는지 본다.</summary>
        public float HandOffset(AnimationClip clip)
        {
            float worst = 0f;
            for (int i = 0; i < 8; i++)
            {
                Sample(clip, clip.length * i / 8f);
                worst = Mathf.Max(worst, Vector3.Distance(HandFromChest(), _guardHand));
            }
            return worst;
        }

        /// <summary>루트를 축으로 온몸을 돌린다. 이어서 상체를 다시 얹으므로 하체의 진행 방향만 바뀐다.</summary>
        private void Turn(float degrees)
        {
            if (Mathf.Approximately(degrees, 0f)) return;
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            Quaternion turn = Quaternion.Euler(0f, degrees, 0f);
            hips.SetPositionAndRotation(turn * hips.position, turn * hips.rotation);
        }

        private float Yaw(HumanBodyBones left, HumanBodyBones right)
        {
            Vector3 across = _animator.GetBoneTransform(right).position - _animator.GetBoneTransform(left).position;
            across.y = 0f;
            return Vector3.SignedAngle(Vector3.right, across, Vector3.up);
        }

        private void ApplyGuard(Quaternion restChest)
        {
            Transform chest = _spine[^1];
            Quaternion sway = Quaternion.Slerp(Quaternion.identity, chest.rotation * restChest, SwayShare);
            Quaternion turn = sway * _guardChest * Quaternion.Inverse(chest.rotation);
            var before = _spine.Select(bone => bone.rotation).ToArray();
            // 골반에서 가슴까지 나눠 돌려야 허리 한 마디가 꺾이지 않는다.
            for (int i = 0; i < _spine.Length; i++)
                _spine[i].rotation = Quaternion.Slerp(Quaternion.identity, turn, (i + 1f) / _spine.Length) * before[i];
            for (int i = 0; i < _upper.Length; i++) _upper[i].localRotation = _guardUpper[i];
        }

        private void Sample(AnimationClip clip, float time)
        {
            // 반복 클립의 끝 프레임이 처음으로 감기지 않게 아주 조금 앞을 읽는다.
            clip.SampleAnimation(_animator.gameObject, Mathf.Min(time, clip.length - 0.0001f));
            _animator.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        private void Record(Dictionary<string, float[]> tracks, int frame, int frames, ref HumanPose pose)
        {
            _poses.GetHumanPose(ref pose);
            Vector3 bodyPosition = pose.bodyPosition;
            Quaternion bodyRotation = pose.bodyRotation;
            Write(tracks, "Root", frame, frames, bodyPosition, bodyRotation);
            foreach (var (name, bone, foot) in Goals)
            {
                Transform limb = _animator.GetBoneTransform(bone);
                Quaternion rotation = limb.rotation * (Quaternion)PostRotation.Invoke(_animator.avatar, new object[] { (int)bone });
                Vector3 position = limb.position;
                if (foot) position += rotation * new Vector3((float)AxisLength.Invoke(_animator.avatar, new object[] { (int)bone }), 0f, 0f);
                Quaternion toBody = Quaternion.Inverse(bodyRotation);
                Write(tracks, name, frame, frames, toBody * (position / _animator.humanScale - bodyPosition), toBody * rotation);
            }
            for (int i = 0; i < pose.muscles.Length; i++) Track(tracks, CurveName(HumanTrait.MuscleName[i]), frames)[frame] = pose.muscles[i];
        }

        private static void Write(Dictionary<string, float[]> tracks, string name, int frame, int frames, Vector3 t, Quaternion q)
        {
            var w = Track(tracks, name + "Q.w", frames);
            var x = Track(tracks, name + "Q.x", frames);
            var y = Track(tracks, name + "Q.y", frames);
            var z = Track(tracks, name + "Q.z", frames);
            if (frame > 0 && x[frame - 1] * q.x + y[frame - 1] * q.y + z[frame - 1] * q.z + w[frame - 1] * q.w < 0f) q = Negate(q);
            (x[frame], y[frame], z[frame], w[frame]) = (q.x, q.y, q.z, q.w);
            Track(tracks, name + "T.x", frames)[frame] = t.x;
            Track(tracks, name + "T.y", frames)[frame] = t.y;
            Track(tracks, name + "T.z", frames)[frame] = t.z;
        }

        private static float[] Track(Dictionary<string, float[]> tracks, string name, int frames)
        {
            if (!tracks.TryGetValue(name, out float[] track)) tracks[name] = track = new float[frames];
            return track;
        }

        private static AnimationClip BuildClip(Dictionary<string, float[]> tracks, int count, float length)
        {
            var clip = new AnimationClip { frameRate = FrameRate };
            var bindings = new EditorCurveBinding[tracks.Count];
            var curves = new AnimationCurve[tracks.Count];
            int index = 0;
            foreach (var pair in tracks)
            {
                bindings[index] = EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key);
                curves[index++] = BuildCurve(pair.Value, count, length);
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static AnimationCurve BuildCurve(float[] values, int count, float length)
        {
            // 원본의 처음과 끝이 조금 다르면 한 주기에 나눠 펴서 이음매에서 튀지 않게 한다.
            float drift = values[count] - values[0];
            for (int i = 1; i <= count; i++) values[i] -= drift * i / count;
            if (values.Max() - values.Min() < 0.0005f)
                return new AnimationCurve(new Keyframe(0f, values[0], 0f, 0f), new Keyframe(length, values[0], 0f, 0f));
            float step = length / count;
            var keys = new Keyframe[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float next = i == count ? values[1] : values[i + 1];
                float last = i == 0 ? values[count - 1] : values[i - 1];
                float slope = (next - last) / (2f * step);
                keys[i] = new Keyframe(step * i, values[i], slope, slope);
            }
            return new AnimationCurve(keys);
        }

        private static string CurveName(string muscle)
            => Regex.Replace(muscle, "^(Left|Right) (Thumb|Index|Middle|Ring|Little) ", "$1Hand.$2.");

        private Vector3 HandFromChest()
        {
            Transform chest = _spine[^1];
            Transform hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            return hand.position - chest.position;
        }

        private float Distance(HumanBodyBones from, HumanBodyBones to)
            => Vector3.Distance(_animator.GetBoneTransform(from).position, _animator.GetBoneTransform(to).position);

        private static Vector4 AsVector(Quaternion q) => new(q.x, q.y, q.z, q.w);
        private static Quaternion Negate(Quaternion q) => new(-q.x, -q.y, -q.z, -q.w);
    }
}
