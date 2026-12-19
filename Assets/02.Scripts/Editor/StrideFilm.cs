// Unity 편집기 측정 전용. 복제한 프리팹에 쌍을 이룬 이동 조건을 재생한다.
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using Set = UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet;

public static class StrideFilm
{
    const int Width = 800, Height = 900;

    public static string Run(string table)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return "편집 모드에서 실행";
        using var log = File.CreateText(table + ".log");
        log.AutoFlush = true;
        try
        {
            foreach (var line in File.ReadLines(table).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var row = line.Split('\t');
                if (File.Exists(row[0] + "/완료.txt")) continue;
                log.WriteLine(line);
                Shoot(row);
            }
            log.WriteLine("완료");
            return "완료";
        }
        catch (Exception ex)
        {
            log.WriteLine(ex);
            return ex.Message;
        }
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    static void Shoot(string[] r)
    {
        string folder = r[0];
        Directory.CreateDirectory(folder);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(r[1]);
        var set = AssetDatabase.LoadAssetAtPath<Set>(AssetDatabase.GUIDToAssetPath(r[2]));
        var key = UPlayGround.Animation.Editor.StrideMotionSurvey.MovementKeys(set, null)
            .First(s => s.TagName == r[3]);
        var motion = set.GetMotionSet(key).motions[0];
        var clip = r[4] == "" ? motion.motionClip :
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(r[4])).OfType<AnimationClip>()
                .First(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out _, out long localId) &&
                    localId == long.Parse(r[5]));
        bool calibrated = r[6] == "1";
        float speed = F(r[7]), rate = F(r[8]), h = F(r[9]), yaw = F(r[10]);
        float zoom = F(r[11]);
        int fps = int.Parse(r[12]), frames = int.Parse(r[13]);

        float period = clip == motion.motionClip ? motion.Duration : clip.length;
        var util = new PreviewRenderUtility();
        var pixel = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(.29f, .38f, .46f) };
        var ground = new Material(mat) { color = new Color(.145f, .20f, .26f) };
        Mesh[] baked = Array.Empty<Mesh>();
        try
        {
            var obj = util.InstantiatePrefabInScene(prefab);
            var actor = obj.GetComponentInChildren<ActorAnimator>(true);
            var rig = actor.GetComponentInChildren<Animator>(true);
            var stride = set.GetModelStride(key, rig.avatar);
            var model = rig.transform;
            var origin = model.position - actor.transform.position;
            var orientation = model.rotation;
            rig.applyRootMotion = true;
            var feet = new StrideFoot[2];
            for (int i = 0; i < 2; i++)
            {
                feet[i].Bind(actor.transform, i == 0 ? set.leftToePath : set.rightToePath);
                if (!feet[i].IsBound && rig.isHuman) feet[i].Bind(rig, i == 0);
            }
            float size = 1f;
            if (rig.isHuman && set.referenceLegLength > 0f)
            {
                var hip = rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var knee = rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var ankle = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                size = (Vector3.Distance(hip.position, knee.position) +
                    Vector3.Distance(knee.position, ankle.position)) / set.referenceLegLength;
            }
            if (calibrated)
            {
                if (clip != motion.motionClip || stride.speed <= 0f) throw new Exception("클립과 측정값 불일치");
                rate = Mathf.Clamp(speed / (stride.speed * size), .1f, set.maxStrideRate);
            }
            var equipment = obj.GetComponentInChildren<UPlayGround.Components.PlayerEquipment>(true);
            if (equipment)
            {
                using var props = new SerializedObject(equipment);
                foreach (string field in new[] { "_pickaxeObject", "_fishingRodObject", "_axeObject" })
                {
                    var item = props.FindProperty(field)?.objectReferenceValue as GameObject;
                    if (item && item.transform.IsChildOf(obj.transform)) item.SetActive(false);
                }
            }
            var mounts = obj.GetComponentsInChildren<ParentConstraint>();
            // 모델 프리팹만 열면 장비 컴포넌트가 없을 수 있다. 맨손 촬영은 두 종류의 장착 렌더러를 모두 제외한다.
            bool unarmed = r.Length > 14 && r[14].Trim() == "unarmed";
            var skin = obj.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.sharedMesh &&
                !(unarmed && s.GetComponentInParent<ParentConstraint>())).ToArray();
            var mesh = obj.GetComponentsInChildren<MeshRenderer>().Where(m => m.enabled && m.GetComponent<MeshFilter>() &&
                !(unarmed && m.GetComponentInParent<ParentConstraint>())).ToArray();
            baked = skin.Select(s => new Mesh()).ToArray();
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            var grid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            util.AddSingleGO(grid);
            grid.SetActive(false);
            var box = grid.GetComponent<MeshFilter>().sharedMesh;
            var camera = util.camera;
            camera.backgroundColor = new Color(.07f,.11f,.16f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 100;
            camera.fieldOfView = 27f;
            util.lights[0].intensity = 2.4f;
            util.lights[0].transform.rotation = Quaternion.Euler(33, -111, 0);
            util.lights[1].intensity = 1.2f;
            var focus = new Vector3(0, h * (.45f / zoom), 0);
            camera.transform.position = focus + Quaternion.Euler(0, yaw, 0) * new Vector3(2.86f, .32f, 0f) * (h / zoom);
            camera.transform.LookAt(focus);
            using var writer = File.CreateText(folder + "/feet.tsv");
            writer.WriteLine("frame\tfoot\tphase\tduration\tx\ty\tz");
            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)fps;
                float z = speed * t;
                float time = Mathf.Repeat(t * rate / period, 1f);
                float cycle = t * rate / period * stride.Cycles;
                clip.SampleAnimation(model.gameObject, time * clip.length);
                model.SetPositionAndRotation(origin + Vector3.forward * z, orientation);
                for (int j = 0; j < 2; j++)
                {
                    if (!feet[j].IsBound) continue;
                    var contact = stride.Contact(cycle, j == 0);
                    if (calibrated && stride.stance.y > 0)
                        feet[j].Apply(contact.x, contact.y, set.maxPlantCorrection * size);
                    var p = feet[j].Toe.position;
                    writer.WriteLine(FormattableString.Invariant($"{i}\t{j}\t{contact.x:F5}\t{contact.y:F5}\t{p.x:F5}\t{p.y:F5}\t{p.z:F5}"));
                }
                // SampleAnimation은 런타임 제약을 평가하지 않는다. 단독 소스의 머리와 무기 부착점만 갱신한다.
                foreach (var mount in mounts)
                {
                    if (!mount.enabled || !mount.constraintActive || !Mathf.Approximately(mount.weight, 1f) ||
                        mount.translationAxis != (Axis.X | Axis.Y | Axis.Z) ||
                        mount.rotationAxis != (Axis.X | Axis.Y | Axis.Z)) continue;
                    int index = -1;
                    for (int k = 0; k < mount.sourceCount; k++)
                    {
                        if (mount.GetSource(k).weight <= 0) continue;
                        if (index != -1) { index = -1; break; }
                        index = k;
                    }
                    if (index < 0) continue;
                    var source = mount.GetSource(index).sourceTransform;
                    if (!source || !source.IsChildOf(obj.transform)) continue;
                    mount.transform.SetPositionAndRotation(source.position + source.rotation * mount.GetTranslationOffset(index),
                        source.rotation * Quaternion.Euler(mount.GetRotationOffset(index)));
                }
                var offset = Matrix4x4.Translate(Vector3.back * z);
                util.BeginPreview(new Rect(0, 0, Width, Height), GUIStyle.none);
                util.DrawMesh(box, Matrix4x4.TRS(new Vector3(0, -.025f, 0), Quaternion.identity,
                    new Vector3(8, .045f, 12)), ground, 0);
                for (int k = -10; k < 11; k++)
                {
                    float line = k * .5f - Mathf.Repeat(z, .5f);
                    util.DrawMesh(box, Matrix4x4.TRS(new Vector3(0, -.003f, line), Quaternion.identity,
                        new Vector3(8, .005f, .012f)), mat, 0);
                }
                for (int k = -3; k <= 3; k++)
                    util.DrawMesh(box, Matrix4x4.TRS(new Vector3(.5f * k,-.003f,0), Quaternion.identity,
                        new Vector3(.009f, .005f, 12)), mat, 0);
                for (int j = 0; j < skin.Length; j++)
                {
                    skin[j].BakeMesh(baked[j]);
                    Draw(util, baked[j], skin[j], offset);
                }
                foreach (var m in mesh) Draw(util, m.GetComponent<MeshFilter>().sharedMesh, m, offset);
                util.Render(true);
                var texture = (RenderTexture)util.EndPreview();
                var old = RenderTexture.active;
                try
                {
                    RenderTexture.active = texture;
                    pixel.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                    File.WriteAllBytes(Path.Combine(folder, $"{i:D04}.jpg"),pixel.EncodeToJPG(94));
                }
                finally { RenderTexture.active = old; }
            }
            File.WriteAllText(folder + "/완료.txt", FormattableString.Invariant($"{clip.name} {speed:F3}m/s {rate:F3}x {frames}프레임 {fps}fps {skin.Length}스킨 {mesh.Length}메시"));
        }
        finally
        {
            util.Cleanup();
            foreach (var item in baked) UnityEngine.Object.DestroyImmediate(item);
            UnityEngine.Object.DestroyImmediate(mat);
            UnityEngine.Object.DestroyImmediate(ground);
            UnityEngine.Object.DestroyImmediate(pixel);
        }
    }

    static void Draw(PreviewRenderUtility util, Mesh mesh, Renderer renderer, Matrix4x4 offset)
    {
        if (!mesh) return;
        var materials = renderer.sharedMaterials;
        for (int i = 0; i < materials.Length && i < mesh.subMeshCount; i++)
            if (materials[i]) util.DrawMesh(mesh, offset * renderer.localToWorldMatrix, materials[i], i);
    }
}
