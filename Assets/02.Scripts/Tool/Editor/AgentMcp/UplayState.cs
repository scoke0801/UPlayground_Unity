using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Dialogue;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>고정 형식의 짧은 상태 요약과, 요청할 때만 만드는 로그·캡처.</summary>
    public static class UplayState
    {
        public const string OutputRoot = "output/AgentMcp";

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "snapshot";
            switch (action)
            {
                case "snapshot":
                    return AgentResult.Ok(Snapshot((bool?)args?["detailed"] ?? false));
                case "logs":
                    return AgentResult.Ok(AgentLogTracker.Summarize(
                        (int?)args?["since"] ?? 0, (bool?)args?["warnings"] ?? false, (int?)args?["limit"] ?? 10));
                case "capture":
                    return Capture();
                default:
                    return AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "snapshot, logs, capture 중에서 고르세요.");
            }
        }

        public static object Snapshot(bool detailed)
        {
            var data = new Dictionary<string, object>
            {
                ["mode"] = EditorApplication.isPlaying ? "play" : "edit",
                ["logMark"] = AgentLogTracker.Mark,
                ["errorsSinceReload"] = AgentLogTracker.CountErrors(0)
            };
            if (EditorApplication.isCompiling)
                data[UplaySession.ShouldWaitForCompile(true, EditorApplication.isPlaying) ? "compiling" : "compileAfterPlay"] = true;
            if (EditorUtility.scriptCompilationFailed) data["compileFailed"] = true;
            string[] dirty = DirtyScenes();
            if (dirty.Length > 0) data["dirtyScenes"] = dirty;

            if (!EditorApplication.isPlaying)
            {
                data["activeScene"] = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
                return data;
            }

            List<string> blockers = AgentPlayProbe.GetReadyBlockers();
            data["ready"] = blockers.Count == 0;
            if (blockers.Count > 0) data["blockers"] = blockers;
            data["ledger"] = AgentLedger.Summary();

            // 부팅 전에는 Instance 접근이 매니저를 만들 수 있으므로 여기서 멈춘다.
            if (!AgentPlayProbe.IsBooted)
                return data;

            data["mapId"] = UPlayGround.Manager.SceneManager.Instance.CurrentMapID;
            data["inputLayer"] = InputManager.Instance.CurrentLayer.ToString();
            data["dialogue"] = DialogueManager.Instance.IsDialogueActive;
            data["paused"] = Time.timeScale <= 0f;

            PlayerActor player = PartyManager.Instance.ActiveCharacter;
            if (player != null)
            {
                Vector3 position = player.transform.position;
                data["player"] = new
                {
                    character = PartyManager.Instance.ActiveCharacterType.ToString(),
                    position = new[] { Round(position.x), Round(position.y), Round(position.z) },
                    state = player.ActorController?.CurrentState?.StateId.ToString(),
                    hp = Round(player.CurrentHealth),
                    maxHp = Round(player.MaxHealth),
                    grounded = player.ActorController?.Motor != null
                        && player.ActorController.Motor.GroundingStatus.IsStableOnGround
                };
            }

            data["ui"] = VisibleUi(detailed);
            if (detailed)
                data["roster"] = PartyManager.Instance.Roster.Select(t => t.ToString()).ToArray();
            return data;
        }

        private static string[] VisibleUi(bool detailed)
        {
            var names = UnityEngine.Object.FindObjectsByType<UI_Base>(FindObjectsSortMode.None)
                .Where(ui => ui.IsVisible)
                .Select(ui => ui.GetType().Name)
                .Distinct()
                .OrderBy(n => n, StringComparer.Ordinal);
            // HUD와 월드 공간 표시는 항상 떠 있어 간결 응답에서는 제외한다.
            return detailed ? names.ToArray() : names.Where(n => !n.StartsWith("UI_HUD_") && n.StartsWith("UI_")).ToArray();
        }

        public static string[] DirtyScenes()
        {
            if (EditorApplication.isPlaying)
                return Array.Empty<string>();
            var dirty = new List<string>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                    dirty.Add(string.IsNullOrEmpty(scene.path) ? "(저장되지 않은 새 씬)" : scene.path);
            }

            return dirty.ToArray();
        }

        private static AgentResult Capture()
        {
            Camera camera = EditorApplication.isPlaying ? Camera.main : null;
            if (camera == null)
                return AgentResult.Fail("NO_PLAY_CAMERA", "실행 중인 게임 카메라가 없습니다.", "uplay_session start로 플레이를 준비하세요.");

            Directory.CreateDirectory(OutputRoot + "/captures");
            string path = $"{OutputRoot}/captures/{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
            RenderTexture target = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var texture = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                UnityEngine.VFX.VFXManager.PrepareCamera(camera);
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(texture);
            }

            return AgentResult.Ok(new { path, includesOverlayUi = false });
        }

        private static float Round(float value) => Mathf.Round(value * 10f) / 10f;
    }
}
