// 격리 Play의 execute_code 본문. PREFIX를 회차명으로 바꾼다. 전환 비교는 이름을 -transition으로 끝낸다.
// 게임 카메라와 별도 8인 카메라가 함께 도는 Editor 프레임을 집계한다. 카메라 단독 비용은 아니다.
var job = UPlayGround.Tool.Editor.AgentMcp.UplaySession.Current;
if (!Application.isPlaying || EditorApplication.isPaused || !Camera.main || job == null ||
    job.phase != UPlayGround.Tool.Editor.AgentMcp.UplaySession.Phase.Ready || string.IsNullOrEmpty(job.saveFolder))
    throw new InvalidOperationException("일시 정지하지 않은 격리 Play와 게임 카메라가 필요합니다.");
const string rootName = "CharacterNightLighting_PerformanceProbe";
if (GameObject.Find(rootName)) throw new InvalidOperationException("이미 측정 중입니다.");
const string path = "output/CharacterNightLighting/PREFIX.csv";
var clock = UPlayGround.Manager.GameTimeManager.Instance;
clock.SetTotalGameMinutes(1370);
System.IO.Directory.CreateDirectory("output/CharacterNightLighting");
var main = Camera.main;
var ids = new[] { "Bom", "Danhong", "Eunseol", "Cheongun", "Geumhwi", "Mukhwa", "Woryeong", "Seolhwa" };
var prefabs = ids.Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(
    "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_" + id + ".prefab")).ToArray();
if (prefabs.Any(p => p == null)) throw new InvalidOperationException("모델 프리팹을 찾지 못했습니다.");
const int warmup = 16, frames = 30;
var samples = new long[frames, 14];
var timings = new FrameTiming[1];
var counters = new Unity.Profiling.ProfilerRecorder[6];
var stage = new GameObject(rootName);
stage.SetActive(false);
stage.hideFlags = HideFlags.DontSave;
Camera probe = null;
RenderTexture target = null;
EditorApplication.CallbackFunction tick = null;
System.Action cleanup = () =>
{
    if (tick != null) EditorApplication.update -= tick;
    for (int i = 0; i < counters.Length; i++) if (counters[i].Valid) counters[i].Dispose();
    if (probe) { probe.enabled = false; probe.targetTexture = null; }
    if (stage) UnityEngine.Object.DestroyImmediate(stage);
    if (target) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
};
try
{
    // 원본 카메라 뒤쪽에 배치해 게임 화면과 겹치지 않게 하고, 복제 카메라는 모델 전용 레이어만 본다.
    int layer = LayerMask.NameToLayer("CharacterPreview");
    if (layer < 0) throw new InvalidOperationException("CharacterPreview 레이어가 없습니다.");
    var eye = new GameObject("8인 동시 렌더");
    eye.transform.SetParent(stage.transform, false);
    probe = eye.AddComponent<Camera>();
    probe.CopyFrom(main);
    probe.enabled = true;
    probe.useOcclusionCulling = false;
    probe.cullingMask = 1 << layer;
    probe.orthographic = false;
    probe.nearClipPlane = 0.05f;
    probe.farClipPlane = 10f;
    probe.clearFlags = CameraClearFlags.SolidColor;
    probe.rect = new Rect(0, 0, 1, 1);
    probe.aspect = 16f / 9;
    probe.fieldOfView = 46;
    probe.ResetProjectionMatrix();
    probe.ResetWorldToCameraMatrix();
    probe.ResetCullingMatrix();
    target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.DefaultHDR);
    target.Create();
    probe.targetTexture = target;
    Vector3 forward = Vector3.ProjectOnPlane(main.transform.forward, Vector3.up).normalized;
    if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
    eye.transform.SetPositionAndRotation(main.transform.position, Quaternion.LookRotation(-forward));
    var groups = new Renderer[ids.Length][];
    for (int i = 0; i < ids.Length; i++)
    {
        var model = UnityEngine.Object.Instantiate(prefabs[i], stage.transform, false);
        // 복제본의 전투·입력·의상 시뮬레이션이 등록되기 전에 정지한다. 원본 참조와 재질은 유지한다.
        foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true))
            if (script) script.enabled = false;
        foreach (var anim in model.GetComponentsInChildren<Animator>(true)) anim.enabled = false;
        foreach (var col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        model.transform.SetPositionAndRotation(eye.transform.TransformPoint(
            new Vector3((i % 4 - 1.5f) * 1.95f, i < 4 ? 0.12f : -2.02f, 5.35f)), Quaternion.LookRotation(forward));
        model.SetActive(true);
        groups[i] = model.GetComponentsInChildren<Renderer>(true);
    }
    stage.SetActive(true);
    System.Func<Material[]> materials = () => groups.SelectMany(g => g)
        .Where(r => r && r.enabled && r.gameObject.activeInHierarchy)
        .SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
    var initial = materials();
    var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    var variants = typeof(ShaderUtil).GetMethod("GetVariantCount", flags, null, new[] { typeof(Shader), typeof(bool) }, null);
    var srp = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", flags, null, new[] { typeof(Shader), typeof(int) }, null);
    var shaders = new List<string>();
    foreach (var shader in initial.Select(m => m.shader).Where(s => s).Distinct().OrderBy(s => s.name))
    {
        string count = "", code = "";
        if (variants != null && AssetDatabase.GetAssetPath(shader).StartsWith("Assets/06.Shaders/"))
            count = variants.Invoke(null, new object[] { shader, false }).ToString();
        if (srp != null) code = srp.Invoke(null, new object[] { shader, 0 }).ToString();
        shaders.Add(shader.name.Replace(',', ' ') + "|" + count + "|" + code);
    }
    string shaderInfo = string.Join(" / ", shaders.ToArray());
    bool batcher = UnityEngine.Rendering.GraphicsSettings.useScriptableRenderPipelineBatching;
    var names = new[] { "Draw Calls Count", "SetPass Calls Count", "Batches Count", "GC Allocated In Frame", "Main Thread", "Render Thread" };
    for (int i = 0; i < names.Length; i++)
    {
        var category = i < 3 ? Unity.Profiling.ProfilerCategory.Render : i == 3
            ? Unity.Profiling.ProfilerCategory.Memory : Unity.Profiling.ProfilerCategory.Internal;
        counters[i] = Unity.Profiling.ProfilerRecorder.StartNew(category, names[i], 1);
    }
    long stamp = -1;
    int frame = Time.frameCount, row = -warmup;
    double start = EditorApplication.timeSinceStartup;
    tick = () =>
    {
        bool done = false;
        try
        {
            if (!Application.isPlaying || !probe || EditorApplication.timeSinceStartup - start > 120)
                throw new InvalidOperationException("측정 중 Play 종료 또는 시간 초과");
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            if (path.EndsWith("-transition.csv"))
                clock.SetTotalGameMinutes(1080 + Mathf.Max(0, row) * 8);
            FrameTimingManager.CaptureFrameTimings();
            if (row < 0) { row++; return; }
            samples[row, 0] = frame;
            samples[row, 1] = (long)(Time.unscaledDeltaTime * 1000000);
            for (int i = 0; i < counters.Length; i++)
                samples[row, 2+i] = counters[i].Valid && counters[i].Count != 0 ? counters[i].LastValue : -1;
            samples[row, 8] = UnityStats.drawCalls;
            samples[row, 9] = UnityStats.setPassCalls;
            samples[row, 10] = UnityStats.triangles;
            samples[row, 11] = samples[row, 12] = -1;
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                var ft = timings[0];
                if (ft.frameStartTimestamp == 0 || (long)ft.frameStartTimestamp != stamp)
                {
                    stamp = (long)ft.frameStartTimestamp;
                    if (ft.cpuFrameTime > 0) samples[row, 11] = (long)(ft.cpuFrameTime * 1000);
                    if (ft.gpuFrameTime > 0) samples[row, 12] = (long)(ft.gpuFrameTime * 1000);
                }
            }
            for (int i = 0; i < groups.Length; i++)
                foreach (var r in groups[i])
                    if (r && r.enabled && r.isVisible) { samples[row, 13]++; break; }
            if (++row < frames) return;
            var final = materials();
            int added = final.Except(initial).Count();
            var log = new System.Text.StringBuilder();
            log.AppendLine("frame,delta_us,draw,setpass,batches,gc_bytes,main_ns,render_ns,stats_draw,stats_setpass,stats_triangles,cpu_us,gpu_us,visible_models,materials_before,materials_after,materials_added,srp_enabled,shader|variants|srp_code");
            for (int i = 0; i < frames; i++)
            {
                for (int j = 0; j < samples.GetLength(1); j++) log.Append(samples[i, j]).Append(',');
                log.Append(initial.Length).Append(',').Append(final.Length).Append(',').Append(added).Append(',').Append(batcher).Append(',');
                log.AppendLine(i == 0 ? shaderInfo : "");
            }
            System.IO.File.WriteAllText(path, log.ToString());
            done = true;
        }
        catch (Exception ex)
        {
            done = true;
            Debug.LogException(ex);
        }
        finally { if (done) cleanup(); }
    };
    EditorApplication.update += tick;
    return path + " / 예열 16 + 측정 30 프레임";
}
catch { cleanup(); throw; }
