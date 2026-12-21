#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UPlayGround.EditorTools
{
/// <summary>
/// 격리 Play 검수용. 오버레이 UI를 포함한 게임 화면을 실시간 속도로 저장한다.
/// 고정 프레임 캡처는 실시간 시계(연출 UI 트윈, 실시간 대기 시간)를 압축하므로, 프레임마다 실제 경과 시간을 기록해 그대로 재생한다.
/// Editor 어셈블리의 컴포넌트는 런타임 오브젝트에 붙지 않으므로 호출자가 넘긴 런타임 MonoBehaviour에서 코루틴을 돌린다.
/// MCP execute_code에서 Begin/End/Status를 호출한다. 툴 런처에는 등록하지 않는다.
/// D3D 화면 캡처는 위아래가 뒤집혀 저장되므로 인코딩 때 뒤집는다:
/// ffmpeg -f concat -safe 0 -i frames.ffconcat -vf "vflip,fps=30,format=yuv420p" out.mp4
/// </summary>
public static class UiFilmCapture
{
    private const int MaxPendingReadbacks = 6;

    private static MonoBehaviour s_host;
    private static Coroutine s_routine;
    private static string s_directory;
    private static RenderTexture s_target;
    private static float s_startTime;
    private static int s_frame, s_pending, s_written, s_dropped, s_limit, s_session;
    private static readonly List<KeyValuePair<int, float>> s_stamps = new();

    public static string Status => s_host == null
        ? "대기"
        : $"촬영 중 frames={s_frame} written={s_written} dropped={s_dropped} pending={s_pending}";

    /// <summary>빈 폴더에 촬영을 시작한다. limit 프레임에 도달하면 저장을 멈춘다.</summary>
    public static string Begin(string directory, int limit, MonoBehaviour host)
    {
        if (!Application.isPlaying) return "Play 중이 아님";
        if (host == null || !host.isActiveAndEnabled) return "활성 런타임 호스트 없음";
        if (s_host != null) return "이미 촬영 중";
        Directory.CreateDirectory(directory);
        s_host = host;
        s_directory = directory;
        s_limit = Mathf.Max(1, limit);
        s_frame = s_pending = s_written = s_dropped = 0;
        s_stamps.Clear();
        s_startTime = Time.realtimeSinceStartup;
        s_session++;
        s_routine = host.StartCoroutine(CaptureLoop(s_session));
        return $"시작 {Screen.width}x{Screen.height}";
    }

    /// <summary>촬영을 끝내고 실제 경과 시간을 담은 ffconcat 목록을 쓴다.</summary>
    public static string End()
    {
        if (s_host == null) return "촬영 중 아님";
        if (s_routine != null) s_host.StopCoroutine(s_routine);
        s_host = null;
        s_routine = null;
        s_session++;
        AsyncGPUReadback.WaitAllRequests();
        string summary = WriteConcatList();
        if (s_target != null) s_target.Release();
        s_target = null;
        return summary;
    }

    private static IEnumerator CaptureLoop(int session)
    {
        var endOfFrame = new WaitForEndOfFrame();
        while (session == s_session && s_frame < s_limit)
        {
            yield return endOfFrame;
            CaptureFrame(session);
        }
    }

    private static void CaptureFrame(int session)
    {
        if (s_pending >= MaxPendingReadbacks)
        {
            s_dropped++;
            return;
        }
        int width = Screen.width, height = Screen.height;
        if (s_target == null || s_target.width != width || s_target.height != height)
        {
            if (s_target != null) s_target.Release();
            s_target = new RenderTexture(width, height, 0, GraphicsFormat.R8G8B8A8_UNorm);
        }
        ScreenCapture.CaptureScreenshotIntoRenderTexture(s_target);
        int index = s_frame++;
        float stamp = Time.realtimeSinceStartup - s_startTime;
        string path = Path.Combine(s_directory, index.ToString("D05", CultureInfo.InvariantCulture) + ".jpg");
        s_pending++;
        AsyncGPUReadback.Request(s_target, 0, TextureFormat.RGBA32, request =>
        {
            s_pending--;
            if (session != s_session && s_host != null) return;
            if (request.hasError) { s_dropped++; return; }
            var bytes = ImageConversion.EncodeNativeArrayToJPG(request.GetData<byte>(),
                GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height, 0, 88);
            File.WriteAllBytes(path, bytes.ToArray());
            bytes.Dispose();
            s_stamps.Add(new KeyValuePair<int, float>(index, stamp));
            s_written++;
        });
    }

    private static string WriteConcatList()
    {
        s_stamps.Sort((a, b) => a.Key.CompareTo(b.Key));
        var list = new StringBuilder("ffconcat version 1.0\n");
        for (int i = 0; i < s_stamps.Count; i++)
        {
            float next = i + 1 < s_stamps.Count ? s_stamps[i + 1].Value : s_stamps[i].Value + 1f / 30f;
            float duration = Mathf.Max(.001f, next - s_stamps[i].Value);
            list.Append("file '").Append(s_stamps[i].Key.ToString("D05", CultureInfo.InvariantCulture)).Append(".jpg'\n");
            list.Append("duration ").Append(duration.ToString("F4", CultureInfo.InvariantCulture)).Append('\n');
        }
        File.WriteAllText(Path.Combine(s_directory, "frames.ffconcat"), list.ToString());
        float seconds = s_stamps.Count > 0 ? s_stamps[^1].Value : 0f;
        return $"written={s_written} dropped={s_dropped} seconds={seconds:F2} fps={(seconds > 0 ? s_written / seconds : 0):F1}";
    }
}
}
#endif
