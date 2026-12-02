using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 맵 작업의 안내와 검증. 어떤 파이프라인과 지침을 써야 하는지 알려주고 허용 목록의 검증 도구를 실행한다.
    /// 변경 없는 미리보기를 제공하는 파이프라인이 없어 plan·apply는 지원하지 않는다.
    /// </summary>
    public static class UplayMap
    {
        private const string ProfilePath = "Tools/AgentMcp/map-profiles.json";

        public sealed class Profile
        {
            public string id;
            public string[] scenes;
            public string pipeline;
            public string[] guides;
            public string[] validators;
            public string note;
        }

        private sealed class ProfileFile
        {
            public List<Profile> profiles = new();
        }

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "inspect";
            switch (action)
            {
                case "inspect":
                    return Inspect((string)args?["profile"]);
                case "validate":
                    return Validate((string)args?["profile"], (string)args?["validator"]);
                case "plan":
                case "apply":
                    return AgentResult.Fail("UNSUPPORTED",
                        "변경 없는 미리보기와 실패 시 원상 복구를 보장하는 맵 파이프라인이 연결돼 있지 않습니다.",
                        "inspect가 알려주는 지침과 프로젝트 저작 도구를 사용하세요.");
                default:
                    return AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "inspect 또는 validate를 사용하세요.");
            }
        }

        public static List<Profile> LoadProfiles() =>
            JsonConvert.DeserializeObject<ProfileFile>(File.ReadAllText(ProfilePath)).profiles;

        private static AgentResult Inspect(string profileId)
        {
            List<Profile> profiles = LoadProfiles();
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (string.IsNullOrEmpty(profileId))
            {
                return AgentResult.Ok(new
                {
                    activeScene,
                    matched = profiles.FirstOrDefault(p => p.scenes.Contains(activeScene))?.id,
                    profiles = profiles.Select(p => p.id)
                });
            }

            Profile profile = profiles.FirstOrDefault(p => p.id == profileId);
            return profile == null
                ? AgentResult.Fail("UNKNOWN_PROFILE", "없는 프로필: " + profileId, "action=inspect를 profile 없이 호출하세요.")
                : AgentResult.Ok(new
                {
                    profile.id,
                    profile.pipeline,
                    readFirst = profile.guides,
                    profile.validators,
                    profile.note,
                    activeScene,
                    isTargetSceneOpen = profile.scenes.Contains(activeScene)
                });
        }

        private static AgentResult Validate(string profileId, string validator)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return AgentResult.Fail("EDIT_MODE_ONLY", "맵 검증은 편집 모드에서 실행합니다.", "Play를 끝낸 뒤 호출하세요.");
            Profile profile = LoadProfiles().FirstOrDefault(p => p.id == profileId);
            if (profile == null)
                return AgentResult.Fail("UNKNOWN_PROFILE", "validate에는 profile이 필요합니다: " + profileId,
                    "action=inspect를 profile 없이 호출하세요.");
            if (!profile.validators.Contains(validator))
                return AgentResult.Fail("UNKNOWN_VALIDATOR", "맵 프로필에 없는 검증 도구: " + validator,
                    "inspect profile=<id>의 validators에서 고르세요.");
            // 검증 도구는 열린 씬을 검사하므로 다른 씬에서 실행하면 대상 맵이 통과한 것처럼 보인다.
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!profile.scenes.Contains(activeScene))
                return AgentResult.Fail("TARGET_SCENE_NOT_OPEN", "대상 맵 씬이 열려 있지 않습니다: " + activeScene,
                    "저장하지 않은 변경을 확인한 뒤 대상 씬을 여세요. 이 도구는 씬을 열지 않습니다.", profile.scenes);
            // 실행 규칙(허용 목록, 빌드 차단)은 uplay_tool과 같은 경로를 쓴다.
            return UplayTool.Handle(new JObject { ["action"] = "run", ["id"] = validator });
        }
    }
}
