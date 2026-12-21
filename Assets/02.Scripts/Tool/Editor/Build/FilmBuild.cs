using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UPlayGround.EditorTools;

namespace UPlayGround.Tool.Editor.Build
{
    /// <summary>빌드 매니저의 기존 개발 Player로 촬영한다.</summary>
    public static class FilmBuild
    {
        /// <summary>선택한 시나리오를 기존 개발 빌드에서 촬영한다.</summary>
        [UPlaygroundTool("UPlayGround/빌드/시나리오 자동 촬영")]
        public static void SelectPlan()
        {
            string plan = EditorUtility.OpenFilePanel("기존 빌드에서 촬영할 시나리오", Path.GetFullPath("Tools/Film"), "json");
            if (string.IsNullOrEmpty(plan)) return;
            StartRecording(plan);
        }

        [UPlaygroundTool("UPlayGround/빌드/QHD 전체 연속 촬영")]
        public static void RecordAll() => StartRecording(null);

        private static void StartRecording(string plan)
        {
            const string key = "UPlayGround.Film.FFmpeg";
            string encoder = EditorPrefs.GetString(key, "");
            if (!File.Exists(encoder))
            {
                foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
                {
                    string candidate = Path.Combine(directory, "ffmpeg.exe");
                    if (!File.Exists(candidate)) continue;
                    encoder = candidate;
                    break;
                }
            }
            if (!File.Exists(encoder))
                encoder = EditorUtility.OpenFilePanel("FFmpeg 실행 파일 선택", "", "exe");
            if (string.IsNullOrEmpty(encoder)) return;
            string root = Queue(plan, encoder);
            EditorPrefs.SetString(key, encoder);
            EditorUtility.RevealInFinder(Path.Combine(root, "scenario.json"));
        }

        /// <summary>열린 Editor에서 호출할 자동 촬영 진입점.</summary>
        public static string Queue(string scenario, string ffmpeg)
        {
            var profile = BuildManagerWindow.SelectedProfile;
            if (BuildPipeline.isBuildingPlayer || !profile || !profile.developmentBuild ||
                profile.buildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("빌드가 끝난 뒤 빌드 매니저에서 Windows 개발 프로필을 선택하세요.");
            string directory = profile.GetOutputDirectory();
            string exe = BuildManagerFiles.GetExecutablePath(directory, profile.executableName);
            var manifest = BuildManagerFiles.ReadManifest(directory);
            if (!File.Exists(exe) || manifest == null || manifest.executableName != profile.executableName ||
                manifest.profileName != profile.profileName || manifest.buildTarget != profile.buildTarget.ToString() ||
                manifest.scenes == null || !System.Linq.Enumerable.SequenceEqual(manifest.scenes, profile.GetScenePaths()))
                throw new InvalidOperationException("선택한 프로필과 빌드 결과가 일치하지 않습니다. 출력 폴더와 씬 목록을 확인하세요.");
            bool all = scenario == null;
            string plan = all ? Path.GetFullPath("Tools/Film/QHD") : Path.GetFullPath(scenario);
            string script = Path.GetFullPath("Tools/Film/Record.ps1");
            ffmpeg = Path.GetFullPath(ffmpeg);
            string check = Path.GetFullPath(all ? "Tools/Film/Record-QHD.ps1" : "Tools/Film/CheckPlan.ps1");
            if (!(all ? Directory.Exists(plan) : File.Exists(plan)) || !File.Exists(ffmpeg) || !File.Exists(script) || !File.Exists(check) ||
                !File.Exists(Path.Combine(Path.GetDirectoryName(ffmpeg), "ffprobe.exe")))
                throw new FileNotFoundException("시나리오, FFmpeg, 촬영 스크립트 경로를 확인하세요.");
            string root = Path.GetFullPath("Builds/Film/" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string output = Path.Combine(root, "scenario.json");
            string options = all ? $"-CheckOnly -PlanFile \"{output}\"" : $"-Scenario \"{plan}\"";
            using (var validation = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe", UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardError = true,
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{check}\" {options} -PlayerPath \"{exe}\""
            }))
            {
                string error = validation.StandardError.ReadToEnd();
                validation.WaitForExit();
                if (validation.ExitCode != 0) throw new InvalidDataException(error);
            }
            if (!all) File.Copy(plan, output);
            Debug.Log("[Film] " + root);
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe", UseShellExecute = false, CreateNoWindow = true,
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{script}\" -Root \"{root}\" -PlayerPath \"{exe}\" -FFmpeg \"{ffmpeg}\" -TimeoutSeconds 7200"
            });
            return root;
        }
    }
}
