using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Editor.P09Builder
{
    /// <summary>썸네일 한 장을 굽는 데 필요한 원본과 외형.</summary>
    internal sealed class ThumbnailJob
    {
        public string Key;
        public string SourcePath;
        public bool IsHeadFocused;
        public Func<CharacterBuildConfig> CreateConfig;
    }

    /// <summary>
    /// 사용자가 요청한 썸네일을 한 장씩 나눠 굽는다. 수 분이 걸려도 Editor가 멈추지 않고,
    /// 중간에 그만둬도 완성된 이미지는 남아 다음 베이크에서 건너뛴다.
    /// </summary>
    internal sealed class P09ThumbnailBaker : IDisposable
    {
        // 외형 적용이나 촬영 구도의 코드를 바꾸면 올려서 기존 이미지를 모두 다시 굽게 한다.
        private const int BakeVersion = 1;
        private const int JobsPerMemoryCleanup = 100;

        private readonly P09ThumbnailCache _cache;
        private readonly P09AssetCatalog _catalog;
        private readonly Queue<ThumbnailJob> _jobs;
        private readonly Dictionary<string, string> _stamps = new();
        private readonly PreviewSceneController _scene = new();
        private readonly string _commonStamp;

        public int TotalCount { get; }
        public int CompletedCount { get; private set; }
        public int RenderedCount { get; private set; }
        public List<string> Failures { get; } = new();
        public bool IsFinished => _jobs.Count == 0;

        public P09ThumbnailBaker(P09ThumbnailCache cache, P09AssetCatalog catalog, IEnumerable<ThumbnailJob> jobs)
        {
            _cache = cache;
            _catalog = catalog;
            _jobs = new Queue<ThumbnailJob>(jobs);
            TotalCount = _jobs.Count;
            _commonStamp = CreateCommonStamp();
        }

        /// <summary>한 장을 굽거나, 최신 이미지는 정해진 시간만큼 이어서 건너뛴다.</summary>
        public void Step()
        {
            const double SkipBudgetSeconds = 0.1d;
            double deadline = EditorApplication.timeSinceStartup + SkipBudgetSeconds;
            while (_jobs.Count > 0 && EditorApplication.timeSinceStartup < deadline)
            {
                var job = _jobs.Dequeue();
                CompletedCount++;
                string stamp = GetStamp(job.SourcePath);
                if (_cache.IsUpToDate(job.Key, stamp)) continue;
                Bake(job, stamp);
                return;
            }
        }

        public void Dispose() => _scene.Dispose();

        private void Bake(ThumbnailJob job, string stamp)
        {
            Texture2D image = null;
            try
            {
                var config = job.CreateConfig();
                if (job.IsHeadFocused)
                {
                    // 무기를 들면 몸을 돌린 자세가 적용돼 얼굴을 같은 각도로 비교할 수 없다.
                    config = CharacterBuildConfigEditing.Clone(config);
                    CharacterBuildConfigEditing.ClearWeapons(config);
                }
                // 같은 외형의 전신·얼굴이 이어지면 이전 인스턴스를 그대로 쓴다.
                _scene.Rebuild(config, _catalog);
                image = _scene.RenderThumbnail(P09ThumbnailCache.Width, P09ThumbnailCache.Height, job.IsHeadFocused);
                if (image == null) throw new InvalidOperationException(_scene.LastError ?? "이미지를 만들지 못했습니다.");
                _cache.Save(job.Key, image, stamp);
                RenderedCount++;
            }
            catch (Exception exception)
            {
                // 한 항목의 연결 오류로 나머지 베이크를 중단하지 않고 끝난 뒤 목록으로 알린다.
                _scene.ClearInstance();
                Failures.Add($"{job.SourcePath}: {exception.Message}");
            }
            finally
            {
                if (image != null) UnityEngine.Object.DestroyImmediate(image);
            }
            if (RenderedCount % JobsPerMemoryCleanup == 0) EditorUtility.UnloadUnusedAssetsImmediate();
        }

        private string GetStamp(string sourcePath)
        {
            if (_stamps.TryGetValue(sourcePath, out string stamp)) return stamp;
            stamp = Hash128.Compute(_commonStamp + HashDependencies(sourcePath)).ToString();
            _stamps.Add(sourcePath, stamp);
            return stamp;
        }

        private static string CreateCommonStamp()
        {
            string stamp = BakeVersion.ToString();
            foreach (BuilderSex sex in Enum.GetValues(typeof(BuilderSex)))
                foreach (bool usesMagicaCloth in new[] { false, true })
                    stamp += AssetDatabase.GetAssetDependencyHash(PathConfig.GetBasePrefabPath(sex, usesMagicaCloth));
            return stamp + HashDependencies(AssetDatabase.GetAssetPath(P09ToonLookProfileSO.LoadDefault()));
        }

        /// <summary>프리셋 파일이 그대로여도 얼굴 메시나 재질을 고쳤다면 다시 굽도록 참조 에셋까지 포함한다.</summary>
        private static string HashDependencies(string path)
        {
            string[] dependencies = AssetDatabase.GetDependencies(path, true);
            Array.Sort(dependencies, StringComparer.Ordinal);
            var hash = new Hash128();
            foreach (string dependency in dependencies)
            {
                if (dependency.EndsWith(".cs", StringComparison.Ordinal)) continue;
                hash.Append(dependency);
                hash.Append(AssetDatabase.GetAssetDependencyHash(dependency).ToString());
            }
            return hash.ToString();
        }
    }
}
