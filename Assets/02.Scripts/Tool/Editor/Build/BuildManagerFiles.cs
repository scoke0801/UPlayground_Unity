using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace UPlayGround.Tool.Editor.Build
{
    /// <summary>빌드 산출물 경로 규칙과 지문 파일 입출력.</summary>
    public static class BuildManagerFiles
    {
        public const string ManifestFileName = "BuildManager.manifest.json";
        private const string AddressablesLinkFolder = "AddressablesLink";

        public static string GetOutputDirectory(string outputRoot, string profileName)
        {
            return Path.GetFullPath(Path.Combine(outputRoot, profileName));
        }

        public static string GetExecutablePath(string outputDirectory, string executableName)
        {
            if (string.IsNullOrWhiteSpace(executableName) || executableName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || executableName == "." || executableName == ".." || executableName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("exe 이름은 경로와 .exe 확장자 없이 입력하세요.", nameof(executableName));
            return Path.Combine(outputDirectory, executableName + ".exe");
        }

        /// <summary>플레이어 실행 파일 기준의 번들 폴더(StreamingAssets/aa). Unity는 데이터 폴더를 실행 파일 이름으로 만든다.</summary>
        public static string GetPlayerAaDirectory(string executablePath)
        {
            string directory = Path.GetDirectoryName(executablePath) ?? string.Empty;
            string dataFolder = Path.GetFileNameWithoutExtension(executablePath) + "_Data";
            return Path.Combine(directory, dataFolder, "StreamingAssets", "aa");
        }

        public static string GetManifestPath(string outputDirectory)
        {
            return Path.Combine(outputDirectory, ManifestFileName);
        }

        public static BuildManifest ReadManifest(string outputDirectory)
        {
            string path = GetManifestPath(outputDirectory);
            if (!File.Exists(path))
                return null;
            try
            {
                return JsonUtility.FromJson<BuildManifest>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void WriteManifest(string outputDirectory, BuildManifest manifest)
        {
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(GetManifestPath(outputDirectory), JsonUtility.ToJson(manifest, true));
        }

        /// <summary>파일 이름 순으로 이름과 내용을 함께 해시한다. 파일이 없으면 빈 문자열이 아니라 'missing' 표식으로 반영한다.</summary>
        public static string ComputeFilesHash(IEnumerable<string> filePaths)
        {
            var sorted = new List<string>(filePaths);
            sorted.Sort(StringComparer.Ordinal);
            using var sha = SHA256.Create();
            foreach (string path in sorted)
            {
                byte[] name = Encoding.UTF8.GetBytes(Path.GetFileName(path));
                sha.TransformBlock(name, 0, name.Length, null, 0);
                byte[] content = File.Exists(path) ? File.ReadAllBytes(path) : Encoding.UTF8.GetBytes("missing");
                sha.TransformBlock(content, 0, content.Length, null, 0);
            }

            sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return BitConverter.ToString(sha.Hash).Replace("-", string.Empty);
        }

        /// <summary>
        /// 콘텐츠 빌드 결과를 플레이어의 aa 폴더에 반영한다.
        /// 번들을 먼저 복사하고 카탈로그·설정을 마지막에 덮어써, 중간에 실패해도 새 카탈로그가 없는 번들을 가리키지 않게 한다.
        /// </summary>
        public static Deployment DeployContent(string sourceDirectory, string destinationAaDirectory, bool trustedDestination = false)
        {
            if (!Directory.Exists(sourceDirectory))
                throw new DirectoryNotFoundException("콘텐츠 빌드 결과 폴더가 없습니다: " + sourceDirectory);
            var result = new Deployment();
            Directory.CreateDirectory(destinationAaDirectory);
            foreach (string file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(sourceDirectory, file);
                if (relative.StartsWith(AddressablesLinkFolder + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                    || IsCatalogOrSettings(relative)) continue;
                string target = Path.Combine(destinationAaDirectory, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (relative.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                {
                    var source = new FileInfo(file);
                    var existing = new FileInfo(target);
                    // 직전 배포 기록이 유효하고 콘텐츠 해시가 파일명에 포함된 경우에만 본문 비교를 생략한다.
                    bool hashed = trustedDestination && System.Text.RegularExpressions.Regex.IsMatch(source.Name, @"_[0-9a-fA-F]{32}\.bundle$");
                    if (existing.Exists && existing.Length == source.Length && (hashed || SameContent(file, target)))
                    {
                        result.Reused++;
                        continue;
                    }
                    result.Copied++;
                    result.Bytes += source.Length;
                }
                File.Copy(file, target, true);
            }

            foreach (string file in Directory.GetFiles(sourceDirectory, "catalog*"))
                File.Copy(file, Path.Combine(destinationAaDirectory, Path.GetFileName(file)), true);
            string settings = Path.Combine(sourceDirectory, "settings.json");
            if (File.Exists(settings))
                File.Copy(settings, Path.Combine(destinationAaDirectory, "settings.json"), true);

            // 새 카탈로그와 설정이 모두 반영된 뒤에만 이전 파일을 지운다.
            foreach (string existing in Directory.GetFiles(destinationAaDirectory, "*.bundle", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(destinationAaDirectory, existing);
                if (!File.Exists(Path.Combine(sourceDirectory, relative)))
                {
                    File.Delete(existing);
                    result.Removed++;
                }
            }
            foreach (string name in new[] { "catalog.bin", "catalog.json", "catalog.hash" })
                if (!File.Exists(Path.Combine(sourceDirectory, name)))
                    File.Delete(Path.Combine(destinationAaDirectory, name));
            return result;
        }

        public sealed class Deployment
        {
            public int Copied, Reused, Removed;
            public long Bytes;
            public override string ToString() =>
                $"배포 번들 복사 {Copied}개 ({Bytes / 1048576d:F1} MiB), 유지 {Reused}개, 정리 {Removed}개";
        }

        private static bool SameContent(string first, string second)
        {
            using var left = File.OpenRead(first);
            using var right = File.OpenRead(second);
            var a = new byte[131072];
            var b = new byte[a.Length];
            int count;
            while ((count = left.Read(a, 0, a.Length)) > 0)
                if (right.Read(b, 0, count) != count || !a.AsSpan(0, count).SequenceEqual(b.AsSpan(0, count)))
                    return false;
            return true;
        }

        public static string[] BundleNames(string directory) =>
            Directory.GetFiles(directory, "*.bundle", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(directory, path)).OrderBy(path => path, StringComparer.Ordinal).ToArray();

        // 상태 조회에서는 대형 번들을 읽지 않고 상대 경로·크기·수정 시각과 런타임 설정을 확인한다.
        public static string OutputStamp(string directory)
        {
            string settings = Path.Combine(directory, "settings.json");
            if (!File.Exists(settings) || !(File.Exists(Path.Combine(directory, "catalog.bin"))
                || File.Exists(Path.Combine(directory, "catalog.json")))) return string.Empty;
            var rows = new List<string>();
            foreach (string path in BundleNames(directory))
            {
                var file = new FileInfo(Path.Combine(directory, path));
                if (file.Length == 0) return string.Empty;
                rows.Add($"{path}|{file.Length}|{file.LastWriteTimeUtc.Ticks}");
            }
            if (rows.Count == 0) return string.Empty;
            rows.Add(ComputeFilesHash(new[] { settings, Path.Combine(directory, AddressablesLinkFolder, "link.xml") }));
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", rows))));
        }

        public static string ComputeCatalogHash(string directory)
        {
            if (!Directory.Exists(directory))
                return string.Empty;
            var catalogs = new List<string>();
            foreach (string file in Directory.GetFiles(directory))
            {
                if (Path.GetFileName(file).StartsWith("catalog", StringComparison.OrdinalIgnoreCase))
                    catalogs.Add(file);
            }

            return catalogs.Count == 0 ? string.Empty : ComputeFilesHash(catalogs);
        }

        public static string BuildStatistics(string[] previous, string[] current, DateTime started, int builtCount)
        {
            string summary = $"출력 번들 {current.Length}개";
            if (previous != null)
            {
                var added = current.Except(previous).ToArray();
                summary += $", 파일명 유지 {current.Length - added.Length}개, 신규·변경 {added.Length}개, 이전 파일 제외 {previous.Except(current).Count()}개";
                if (added.Length > 0)
                    summary += "\n신규·변경 파일 · " + string.Join(", ", added.GroupBy(BundleGroup).Select(g => $"{g.Key} {g.Count()}개"));
            }

            // 파일명 변화와 실제 재압축은 다르므로 이번 실행의 SBP 기록만 따로 읽는다.
            const string path = "Library/com.unity.addressables/AddressablesBuildTEP.json";
            try
            {
                if (File.GetLastWriteTimeUtc(path) >= started)
                {
                    var events = JsonUtility.FromJson<Trace>(File.ReadAllText(path))?.traceEvents;
                    if (events != null && events.Count(e => e.name == "ArchiveAndCompressBundles") == 1
                        && builtCount == current.Length && events.Count(e => e.name == "ArchiveItems") == 1)
                    {
                        int count = events.Count(e => e.name == "ArchiveSingleItem");
                        if (count <= current.Length)
                            return summary + $"\n압축 캐시 재사용 {current.Length - count}개, 재압축 {count}개";
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning("압축 통계를 읽지 못했습니다. " + e.Message);
            }
            return summary + "\n압축 캐시 통계 확인 불가";
        }

        [Serializable]
        private sealed class Trace { public TraceEvent[] traceEvents = null; }
        [Serializable]
        private sealed class TraceEvent { public string name = null; }

        private static string BundleGroup(string path)
        {
            string name = Path.GetFileName(path);
            int split = name.IndexOf("_assets_", StringComparison.Ordinal);
            if (split < 0) split = name.IndexOf("_scenes_", StringComparison.Ordinal);
            return split < 0 ? "공통" : name.Substring(0, split);
        }

        private static bool IsCatalogOrSettings(string fileName)
        {
            return fileName.StartsWith("catalog", StringComparison.OrdinalIgnoreCase) || fileName == "settings.json";
        }


    }
}
