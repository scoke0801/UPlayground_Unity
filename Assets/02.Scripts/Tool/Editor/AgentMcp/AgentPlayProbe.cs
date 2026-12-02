using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Manager;
using UPlayGround.Manager.World;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 실행 중인 게임을 읽기만 하는 조회 모음.
    /// BaseManager.Instance는 없는 매니저를 생성하므로 부팅 완료를 확인한 뒤에만 접근한다.
    /// </summary>
    internal static class AgentPlayProbe
    {
        public static GameManager FindGameManager() =>
            Object.FindFirstObjectByType<GameManager>();

        public static bool IsBooted
        {
            get
            {
                if (!EditorApplication.isPlaying)
                    return false;
                GameManager manager = FindGameManager();
                return manager != null && manager.BootState == GameBootState.Ready;
            }
        }

        /// <summary>플레이어가 조작할 수 있는 상태가 되기까지 남은 조건. 비어 있으면 준비 완료다.</summary>
        public static List<string> GetReadyBlockers()
        {
            var blockers = new List<string>();
            if (!IsBooted)
            {
                blockers.Add("boot");
                return blockers;
            }

            var scenes = UPlayGround.Manager.SceneManager.Instance;
            if (scenes.LoadState != SceneLoadState.Completed)
                blockers.Add("sceneLoad:" + scenes.LoadState);
            if (string.IsNullOrEmpty(scenes.CurrentMapID))
                blockers.Add("mapId");
            if (Object.FindObjectsByType<RuntimePlacementLoader>(FindObjectsSortMode.None).Any(l => !l.IsSpawnComplete))
                blockers.Add("placementSpawn");

            PlayerActor player = PartyManager.Instance.ActiveCharacter;
            if (player == null || player.ActorController?.Motor == null)
                blockers.Add("player");
            if (PartyManager.Instance.HasPendingSceneRestore)
                blockers.Add("partyRestore");
            if (Object.FindFirstObjectByType<LoadingSceneController>() != null)
                blockers.Add("loadingScreen");
            if (!CameraManager.Instance.IsSceneCameraReady)
                blockers.Add("camera");
            return blockers;
        }
    }
}
