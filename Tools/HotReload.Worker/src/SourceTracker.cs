using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using UPlayGround.HotReload.Protocol;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>한 시점의 추적 소스 전체. 불변이라 분석하는 동안 새 저장이 들어와도 섞이지 않는다.</summary>
    public sealed class SourceState
    {
        public sealed record File(long Length, DateTime Mtime, string Sha, byte[] Bytes);

        public readonly long Version;
        readonly ImmutableDictionary<string, File> _files;

        public SourceState(long version, ImmutableDictionary<string, File> files) { Version = version; _files = files; }

        public File Find(string path) => _files.GetValueOrDefault(UnityCompileContext.Norm(path));

        public File Get(string path) => Find(path)
            ?? throw new UnsupportedException(ResultCodes.ContextChanged, "추적 중인 소스가 삭제되었습니다: " + path);

        public byte[] Read(string path) => Get(path).Bytes;

        /// <summary>paths만 지금 내용이고 나머지는 rest의 내용인 상태.</summary>
        public SourceState Only(IEnumerable<string> paths, SourceState rest)
        {
            var files = rest._files;
            foreach (var p in paths.Select(UnityCompileContext.Norm))
                files = _files.TryGetValue(p, out var f) ? files.SetItem(p, f) : files.Remove(p);
            return new SourceState(Version, files);
        }

        /// <summary>경로와 내용 해시 전체의 지문. Worker를 다시 시작했을 때 소스가 그대로인지 비교한다.</summary>
        public string Hash => "sha256:" + ShapeModel.Hash(Encoding.UTF8.GetBytes(string.Join("\n", _files.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Key + "=" + f.Value.Sha))));
    }

    /// <summary>
    /// 소스 상태(Sr)의 단일 소유자. Editor의 Mono FileSystemWatcher는 폴더 전체를 반복해서 훑는 폴링 방식이라,
    /// OS 변경 알림을 쓰는 이 프로세스가 감시와 읽기를 맡는다. 알림은 "바뀌었을 수 있음" 신호일 뿐이며,
    /// 내용 해시가 실제로 달라졌을 때만 Version을 올리고 알린다. 알림이 유실되면(버퍼 초과) 전체를 다시 확인한다.
    /// </summary>
    public sealed class SourceTracker : IDisposable
    {
        static readonly string[] s_relevantExtensions = { ".cs", ".asmdef", ".asmref", ".rsp" };
        /// <summary>한 번의 저장이 만드는 여러 알림을 묶는 시간. 사용자 debounce는 Editor가 따로 적용한다.</summary>
        const int CoalesceMs = 15;
        const int ReplaceGraceMs = 200;
        const int QuietMs = 50;

        readonly object _gate = new();
        /// <summary>확인과 반영을 한 번에 하나씩 해서, 먼저 읽은 옛 내용이 나중에 읽은 새 내용을 덮지 않게 한다.</summary>
        readonly object _updating = new();
        readonly string _root;
        readonly ImmutableHashSet<string> _tracked;
        readonly Action<long, List<string>> _changed;
        readonly List<FileSystemWatcher> _watchers = new();
        readonly Channel<(string path, bool directory, bool rescan)> _events = Channel.CreateUnbounded<(string, bool, bool)>();
        readonly List<string> _excluded = new();
        ImmutableDictionary<string, SourceState.File> _disk = Empty, _overrides = Empty;
        Timer _polling;
        long _version;
        bool _disposed;

        static ImmutableDictionary<string, SourceState.File> Empty => ImmutableDictionary.Create<string, SourceState.File>(StringComparer.OrdinalIgnoreCase);

        /// <summary>"native", "polling" 또는 감시하지 않으면 null.</summary>
        public string WatchMode { get; private set; }

        /// <param name="startVersion">같은 프로세스의 이전 추적기가 남긴 늦은 알림과 섞이지 않도록 번호를 이어 간다.</param>
        /// <param name="changed">(새 버전, 추적 밖 관련 파일 경로). 버전 순서가 지켜지도록 잠금 안에서 부른다.</param>
        public SourceTracker(string projectRoot, IEnumerable<string> relativePaths, long startVersion, Action<long, List<string>> changed)
        {
            _version = startVersion;
            _root = UnityCompileContext.Norm(Path.GetFullPath(projectRoot)).TrimEnd('/');
            _tracked = relativePaths.Select(Abs).ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
            _changed = changed;
        }

        string Abs(string relative) => UnityCompileContext.Norm(Path.GetFullPath(Path.Combine(_root, relative)));
        public string Relative(string full) => full.StartsWith(_root + "/", StringComparison.OrdinalIgnoreCase) ? full.Substring(_root.Length + 1) : full;

        public SourceState Current { get { lock (_gate) return new SourceState(_version, _disk.SetItems(_overrides)); } }

        /// <summary>추적 소스 전체의 길이·수정시각을 확인하고 달라진 파일만 다시 읽는다. 반환한 상태는 호출 시점까지의 저장을 포함한다.</summary>
        public SourceState Refresh() { Update(_tracked, force: false); return Current; }

        /// <summary>디스크 대신 쓸 텍스트를 통째로 바꾼다(테스트 전용). 빠진 경로는 디스크 내용으로 돌아간다.</summary>
        public void SetOverrides(IReadOnlyDictionary<string, string> texts)
        {
            var next = Empty;
            foreach (var kv in texts)
            {
                string path = Abs(kv.Key);
                var bytes = Encoding.UTF8.GetBytes(kv.Value);
                if (HasBom(path)) bytes = Encoding.UTF8.GetPreamble().Concat(bytes).ToArray();
                next = next.SetItem(path, new SourceState.File(bytes.Length, default, Sha(bytes), bytes));
            }
            lock (_gate) Commit(_disk, next, null);
        }

        bool HasBom(string path)
        {
            lock (_gate) return _disk.TryGetValue(path, out var f) && f.Bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble());
        }

        void Update(IReadOnlyCollection<string> paths, bool force, List<string> untracked = null)
        {
            lock (_updating)
            {
                ImmutableDictionary<string, SourceState.File> known;
                lock (_gate) known = _disk;
                var suspects = paths.Where(p => force || !Same(new FileInfo(p), known.GetValueOrDefault(p))).ToList();
                // 편집기는 임시 파일로 바꿔치기하며 저장하므로 잠깐 사라질 수 있다. 한 번 기다린 뒤에도 없으면 삭제로 본다.
                if (suspects.Any(p => known.ContainsKey(p) && !File.Exists(p))) Thread.Sleep(ReplaceGraceMs);
                var read = new ConcurrentDictionary<string, SourceState.File>(StringComparer.OrdinalIgnoreCase);
                Parallel.ForEach(suspects, p => read[p] = ReadStable(p));
                lock (_gate)
                {
                    var next = _disk;
                    foreach (var kv in read) next = kv.Value == null ? next.Remove(kv.Key) : next.SetItem(kv.Key, kv.Value);
                    Commit(next, _overrides, untracked);
                }
            }
        }

        static bool Same(FileInfo info, SourceState.File known) =>
            known == null ? !info.Exists : info.Exists && info.Length == known.Length && info.LastWriteTimeUtc == known.Mtime;

        /// <summary>실제로 쓰이는 내용이 달라졌을 때만 버전을 올린다. 호출자가 잠금을 쥔다.</summary>
        void Commit(ImmutableDictionary<string, SourceState.File> disk, ImmutableDictionary<string, SourceState.File> overrides, List<string> untracked)
        {
            if (_disposed) return;
            string Before(string p) => (_overrides.GetValueOrDefault(p) ?? _disk.GetValueOrDefault(p))?.Sha;
            string After(string p) => (overrides.GetValueOrDefault(p) ?? disk.GetValueOrDefault(p))?.Sha;
            bool changed = _tracked.Any(p => Before(p) != After(p));
            (_disk, _overrides) = (disk, overrides);
            if (changed) _version++;
            if (changed || untracked?.Count > 0) _changed?.Invoke(_version, untracked);
        }

        /// <summary>
        /// 저장이 끝난 내용만 확정한다. 파일이 없으면 null. 편집기의 저장을 막지 않도록 쓰기·삭제를 허용한 채로 읽고,
        /// 대신 수정이 잠시 멈춘 뒤에 읽어 반만 쓴 내용을 피한다. 이 간격은 시각 눈금(약 16ms)보다 길어서,
        /// 읽은 뒤의 저장은 길이가 같아도 수정시각이 반드시 달라진다.
        /// </summary>
        static SourceState.File ReadStable(string path)
        {
            Exception last = null;
            for (var clock = Stopwatch.StartNew(); clock.ElapsedMilliseconds < 1000; Thread.Sleep(10))
            {
                try
                {
                    var before = new FileInfo(path);
                    if (!before.Exists) return null;
                    if ((DateTime.UtcNow - before.LastWriteTimeUtc).Duration() < TimeSpan.FromMilliseconds(QuietMs)) continue;
                    var bytes = ReadShared(path);
                    var after = new FileInfo(path);
                    if (after.Exists && after.Length == bytes.Length && after.LastWriteTimeUtc == before.LastWriteTimeUtc)
                        return new SourceState.File(after.Length, after.LastWriteTimeUtc, Sha(bytes), bytes);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { last = e; } // 삭제가 끝나지 않은 파일은 접근 거부로 나온다.
            }
            throw new UnsupportedException(ResultCodes.StaleRevision, $"파일 내용이 안정되지 않습니다(저장 중이거나 잠김): {path} {last?.Message}");
        }

        static byte[] ReadShared(string path)
        {
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bytes = new byte[f.Length];
            f.ReadExactly(bytes);
            return bytes;
        }

        public static string Sha(byte[] bytes) => "sha256:" + ShapeModel.Hash(bytes);

        // ── 감시 ─────────────────────────────────────────────────────────────

        public void Watch(IEnumerable<string> relativeRoots, IEnumerable<string> excludedRoots, int pollingIntervalMs, bool forcePolling = false)
        {
            _excluded.AddRange((excludedRoots ?? Array.Empty<string>()).Select(r => _root + "/" + UnityCompileContext.Norm(r).Trim('/') + "/"));
            new Thread(ProcessEvents) { IsBackground = true, Name = "source-events" }.Start();
            if (forcePolling) { StartPolling(pollingIntervalMs); return; }
            try
            {
                foreach (var dir in relativeRoots.Select(Abs).Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
                {
                    var files = new FileSystemWatcher(dir) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
                    foreach (var ext in s_relevantExtensions) files.Filters.Add("*" + ext);
                    // 폴더를 옮기거나 지우면 안에 든 파일의 알림은 오지 않으므로 폴더 이름 변화를 따로 본다.
                    var folders = new FileSystemWatcher(dir) { NotifyFilter = NotifyFilters.DirectoryName };
                    Attach(files, directory: false, pollingIntervalMs);
                    Attach(folders, directory: true, pollingIntervalMs);
                }
                WatchMode = "native";
            }
            catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                Console.Error.WriteLine("변경 알림을 쓸 수 없어 폴링으로 전환: " + e.Message);
                DisposeWatchers();
                StartPolling(pollingIntervalMs);
            }
        }

        void Attach(FileSystemWatcher w, bool directory, int pollingIntervalMs)
        {
            w.IncludeSubdirectories = true;
            w.InternalBufferSize = 64 * 1024;
            w.Changed += (_, e) => { if (!directory) Enqueue(e.FullPath, false); };
            w.Created += (_, e) => Enqueue(e.FullPath, directory);
            w.Deleted += (_, e) => Enqueue(e.FullPath, directory);
            w.Renamed += (_, e) => { Enqueue(e.OldFullPath, directory); Enqueue(e.FullPath, directory); };
            w.Error += (_, e) =>
            {
                RequestRescan();
                if (e.GetException() is InternalBufferOverflowException) return;
                Console.Error.WriteLine("변경 알림 중단, 폴링으로 전환: " + e.GetException().Message);
                StartPolling(pollingIntervalMs);
            };
            _watchers.Add(w);
            w.EnableRaisingEvents = true;
        }

        void StartPolling(int intervalMs)
        {
            WatchMode = "polling";
            _polling ??= new Timer(_ => { if (_events.Reader.Count == 0) RequestRescan(); }, null, intervalMs, intervalMs);
        }

        void Enqueue(string path, bool directory)
        {
            path = UnityCompileContext.Norm(path);
            if (!_excluded.Any(e => path.StartsWith(e, StringComparison.OrdinalIgnoreCase))) _events.Writer.TryWrite((path, directory, false));
        }

        /// <summary>알림을 믿을 수 없을 때(버퍼 초과·폴링) 추적 소스 전체를 다시 확인하게 한다.</summary>
        public void RequestRescan() => _events.Writer.TryWrite((null, false, true));

        void ProcessEvents()
        {
            while (_events.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                Thread.Sleep(CoalesceMs);
                var batch = new List<(string path, bool directory, bool rescan)>();
                while (_events.Reader.TryRead(out var e)) batch.Add(e);
                try { Process(batch); }
                catch (Exception e) when (UnsupportedException.Find(e) is { } unstable)
                {
                    // 오래 잠긴 파일. 잠금이 풀릴 때 새 알림이 오지 않을 수 있으므로, 함께 온 다른 알림까지 다시 처리한다.
                    Console.Error.WriteLine(unstable.Message);
                    Thread.Sleep(200);
                    foreach (var e2 in batch) _events.Writer.TryWrite(e2);
                }
                catch (Exception e) { Console.Error.WriteLine(e); }
            }
        }

        void Process(List<(string path, bool directory, bool rescan)> batch)
        {
            bool rescan = batch.Any(e => e.rescan || e.directory);
            var paths = batch.Where(e => e.path != null && !e.directory).Select(e => e.path)
                .Concat(batch.Where(e => e.directory && Directory.Exists(e.path)).SelectMany(e => Directory.EnumerateFiles(e.path, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 })).Select(UnityCompileContext.Norm))
                .Where(p => s_relevantExtensions.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var tracked = paths.Where(_tracked.Contains).ToList();
            var untracked = paths.Where(p => !_tracked.Contains(p)).Select(Relative).ToList();
            // 수정시각을 보존하는 저장도 놓치지 않도록 알림을 받은 파일은 항상 다시 읽는다.
            if (tracked.Count > 0 || untracked.Count > 0) Update(tracked, force: true, untracked);
            if (rescan) Update(_tracked, force: false);
        }

        void DisposeWatchers()
        {
            foreach (var w in _watchers) w.Dispose();
            _watchers.Clear();
        }

        public void Dispose()
        {
            lock (_gate) _disposed = true;
            DisposeWatchers();
            _polling?.Dispose();
            _events.Writer.TryComplete();
        }
    }

    /// <summary>
    /// 기준선 소스를 내용 주소(sha256)로 보관한다. Worker가 비정상 종료해도 세션 중 고친 디스크 소스가 아니라
    /// 원래 기준선으로 W0를 다시 만들 수 있게 한다.
    /// </summary>
    public static class BlobStore
    {
        static string PathOf(string directory, string sha) => Path.Combine(directory, sha.Substring("sha256:".Length) + ".blob");

        public static void Save(string directory, SourceState.File file)
        {
            string blob = PathOf(directory, file.Sha);
            if (File.Exists(blob)) return;
            string tmp = blob + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(tmp, file.Bytes);
            File.Move(tmp, blob, overwrite: true);
        }

        public static SourceState.File Load(string directory, string sha)
        {
            string blob = PathOf(directory, sha);
            if (!File.Exists(blob)) throw new UnsupportedException(ResultCodes.BaselineMissing, "기준선 소스 보관본이 없습니다: " + sha);
            var bytes = File.ReadAllBytes(blob);
            if (SourceTracker.Sha(bytes) != sha) throw new UnsupportedException(ResultCodes.BaselineMissing, "기준선 소스 보관본이 손상되었습니다: " + sha);
            return new SourceState.File(bytes.Length, default, sha, bytes);
        }
    }
}
