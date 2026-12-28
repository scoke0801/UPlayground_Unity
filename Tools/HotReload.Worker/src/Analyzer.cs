using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Mono.Cecil;
using UPlayGround.HotReload.Protocol;
using Accessibility = Microsoft.CodeAnalysis.Accessibility;
using Compilation = Microsoft.CodeAnalysis.Compilation;
using INamedTypeSymbol = Microsoft.CodeAnalysis.INamedTypeSymbol;
using MetadataReference = Microsoft.CodeAnalysis.MetadataReference;
using SymbolEqualityComparer = Microsoft.CodeAnalysis.SymbolEqualityComparer;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// W0(현재 원본 소스의 Worker 컴파일)를 보관하고, 새 스냅샷(Sr)을 W0·A0와 비교해 본문 교체 가능 여부를 판정한다.
    /// 구조/연결 가능성은 A0 기준, 본문 변경은 W0 기준으로 계산하며 Eg와의 차이는 Editor 계획기가 계산한다.
    /// </summary>
    public sealed partial class Analyzer
    {
        sealed class AssemblyState
        {
            public AssemblyInput Input;
            public UnityCompileContext Ctx;
            public Dictionary<string, string> FileHashes;
            public ShapeModel W0;
            /// <summary>기준선 소스. 본문만 바뀐 파일을 비교할 때 다시 파싱한다.</summary>
            public SourceState Baseline;
            public BodyCompiler Bodies;
            public bool Allowed;
            public bool RequireNoInlining;
            /// <summary>직전 저장의 판정. 이 어셈블리에 영향을 주는 입력이 그대로면 다시 컴파일하지 않는다.</summary>
            public (string key, AssemblyOutcome outcome) Last;
            public ExternalUses Uses;
            public HashSet<string> AllowedMethods;
            public bool AllMethods;
            public HashSet<string> TargetKeys = new(StringComparer.Ordinal);
            public Dictionary<string, (string code, string why)> Ineligible = new(StringComparer.Ordinal);
            public AssemblyBaselineReport Report;
        }

        readonly List<AssemblyState> _assemblies = new();
        readonly Action<WorkerResponse> _push;
        string _projectRoot;
        SourceTracker _tracker;
        /// <summary>분석이 본 소스 묶음. 0은 기준선이다. 바뀌지 않은 파일은 서로 공유하므로 여러 개를 쥐어도 가볍다.</summary>
        readonly Dictionary<long, SourceState> _views = new();
        const int MaxViews = 64;
        /// <summary>Worker를 다시 시작해도 이전 번호와 겹치지 않게 시각에서 시작한다.</summary>
        long _nextView = DateTime.UtcNow.Ticks;
        public bool HasBaseline => _assemblies.Count > 0;
        /// <summary>끄면 저장할 때마다 어셈블리 전체를 컴파일한다. 두 경로의 결과가 같은지 비교하는 검사에서 쓴다.</summary>
        public bool CompileBodiesOnly = true;

        /// <param name="push">요청과 무관하게 보내는 알림 출력.</param>
        public Analyzer(Action<WorkerResponse> push) { _push = push; }

        SourceTracker StartTracking(WorkerRequest req)
        {
            var tracker = new SourceTracker(req.ProjectRoot, req.Assemblies.SelectMany(a => a.SourceFiles), _tracker?.Current.Version ?? 0,
                (version, other) => _push(new WorkerResponse { Event = WorkerProtocol.SourcesEvent, SourceVersion = version, OtherPaths = other }));
            // 감시를 먼저 켜고 읽어야 그 사이의 저장을 놓치지 않는다.
            if (req.WatchRoots != null) tracker.Watch(req.WatchRoots, req.ExcludedRoots, req.PollingIntervalMs, req.ForcePolling);
            tracker.Refresh();
            return tracker;
        }

        SourceState CurrentSources(WorkerRequest req)
        {
            if (req.Overrides != null) _tracker.SetOverrides(req.Overrides);
            return _tracker.Refresh();
        }

        /// <summary>현재 소스 버전과 기준선에서 달라진 파일 수. 컴파일하지 않는다.</summary>
        public WorkerResponse Sync(WorkerRequest req)
        {
            if (!HasBaseline) return new WorkerResponse { ResultCode = ResultCodes.BaselineMissing };
            var sources = CurrentSources(req);
            return new WorkerResponse
            {
                ResultCode = ResultCodes.Ok, SourceVersion = sources.Version, SourceHash = sources.Hash, WatchMode = _tracker.WatchMode,
                ChangedFromBaseline = _assemblies.SelectMany(a => a.FileHashes).Where(kv => sources.Find(kv.Key)?.Sha != kv.Value).Select(kv => kv.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            };
        }

        public WorkerResponse PrepareBaseline(WorkerRequest req, CancellationToken ct)
        {
            _assemblies.Clear();
            _projectRoot = req.ProjectRoot;
            var resp = new WorkerResponse { ResultCode = ResultCodes.Ok };
            var clock = Stopwatch.StartNew();
            _tracker?.Dispose();
            _tracker = StartTracking(req);
            var current = CurrentSources(req);
            (resp.SourceVersion, resp.SourceHash, resp.WatchMode) = (current.Version, current.Hash, _tracker.WatchMode);
            var paths = req.Assemblies.SelectMany(a => a.SourceFiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var sources = current;
            if (req.BaselineSources != null)
            {
                var restored = req.BaselineSources.AsParallel().Select(f => KeyValuePair.Create(UnityCompileContext.Norm(Path.GetFullPath(Abs(f.Path))), BlobStore.Load(req.BlobDirectory, f.Sha256)));
                sources = new SourceState(0, restored.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase));
            }
            else if (req.BlobDirectory != null)
            {
                Directory.CreateDirectory(req.BlobDirectory);
                Parallel.ForEach(paths, p => BlobStore.Save(req.BlobDirectory, sources.Get(Path.GetFullPath(Abs(p)))));
            }
            _views.Clear();
            _views[0] = sources;
            resp.Sources = paths.Select(p => new SnapshotFile { Path = p, Sha256 = sources.Get(Path.GetFullPath(Abs(p))).Sha }).ToList();
            resp.TimingsMs["sources"] = clock.ElapsedMilliseconds;
            var allowAsm = new HashSet<string>(req.AllowedAssemblies ?? new List<string>(), StringComparer.Ordinal);
            var allowMethods = new HashSet<string>(req.AllowedMethods ?? new List<string>(), StringComparer.Ordinal);

            // 어셈블리끼리는 서로 의존하지 않으므로(참조는 디스크 DLL) 병렬로 준비하고, 결과는 요청 순서대로 합친다.
            // 가장 오래 걸리는 어셈블리가 전체 시간을 정하므로 소스가 많은 것부터 시작한다.
            var results = new BaselineResult[req.Assemblies.Count];
            Parallel.ForEach(
                Partitioner.Create(Enumerable.Range(0, results.Length).OrderByDescending(i => req.Assemblies[i].SourceFiles.Count).ToList(), loadBalance: true),
                new ParallelOptions { CancellationToken = ct },
                i =>
                {
                    try { results[i] = PrepareAssembly(req.Assemblies[i], req, sources, allowAsm, allowMethods, ct); }
                    catch (UnsupportedException e) { results[i] = new BaselineResult { Error = e }; }
                });

            var contextParts = new List<string>();
            foreach (var r in results)
            {
                if (r.Error != null) throw r.Error;
                resp.Diagnostics.AddRange(r.Diagnostics);
                foreach (var kv in r.TimingsMs) resp.TimingsMs[kv.Key] = kv.Value;
                if (!r.Compiled)
                {
                    resp.ResultCode = ResultCodes.BaselineMissing;
                    _assemblies.Clear();
                    return resp;
                }
                resp.Baseline.Add(r.State.Report);
                resp.AllTargets.AddRange(r.State.TargetKeys);
                contextParts.Add(r.State.Ctx.ContextHash);
                _assemblies.Add(r.State);
            }
            resp.ContextHash = "sha256:" + ShapeModel.Hash(System.Text.Encoding.UTF8.GetBytes(string.Join("|", contextParts)));
            // 새 선언을 쓰는 쪽이 나중에 컴파일되도록 참조되는 어셈블리를 앞에 둔다.
            var ordered = new List<AssemblyState>();
            void Visit(AssemblyState st)
            {
                if (ordered.Contains(st)) return;
                foreach (var d in _assemblies.Where(d => d != st && st.Ctx.DependsOn(d.Input.Name))) Visit(d);
                ordered.Add(st);
            }
            foreach (var st in _assemblies) Visit(st);
            _assemblies.Clear();
            _assemblies.AddRange(ordered);
            return resp;
        }

        sealed class BaselineResult
        {
            public AssemblyState State;
            public bool Compiled;
            public UnsupportedException Error;
            public readonly List<Diagnostic> Diagnostics = new();
            public readonly Dictionary<string, long> TimingsMs = new();
        }

        BaselineResult PrepareAssembly(AssemblyInput input, WorkerRequest req, SourceState sources, HashSet<string> allowAsm, HashSet<string> allowMethods, CancellationToken ct)
        {
            var result = new BaselineResult();
            var sw = Stopwatch.StartNew();
            var st = new AssemblyState { Input = input, Allowed = allowAsm.Contains(input.Name) };
            result.State = st;
            st.Ctx = UnityCompileContext.Create(input, req.ProjectRoot, req.TrustedAnalyzerRoot);
            // 어셈블리별 csc.rsp가 최적화를 켰다면 Editor 판정과 무관하게 NoInlining을 요구한다.
            st.RequireNoInlining = req.RequireNoInlining || st.Ctx.Args.CompilationOptions.OptimizationLevel != Microsoft.CodeAnalysis.OptimizationLevel.Debug;
            st.FileHashes = HashesFor(st.Ctx, sources);
            result.TimingsMs["context:" + input.Name] = sw.ElapsedMilliseconds;

            // 로드된 원본(A0) 분석은 W0 컴파일과 독립적이라 동시에 진행한다.
            var a0Task = Task.Run(() =>
            {
                using var a0 = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Abs(input.LoadedDllPath))));
                if (!string.Equals(a0.Mvid.ToString(), input.LoadedMvid, StringComparison.OrdinalIgnoreCase))
                    throw new UnsupportedException(ResultCodes.ContextChanged, $"{input.Name}: 디스크 DLL MVID({a0.Mvid})와 로드된 모듈 MVID({input.LoadedMvid})가 다릅니다.");
                return ShapeModel.Build(a0);
            }, ct);

            var compiled = st.Ctx.Compile(sources.Read, ct);
            result.TimingsMs["compile:" + input.Name] = sw.ElapsedMilliseconds;
            if (!compiled.Success)
            {
                result.Diagnostics.AddRange(compiled.Errors);
                try { a0Task.Wait(ct); } catch (AggregateException) { } // 컴파일 오류가 우선이다.
                return result;
            }
            result.Compiled = true;
            using var w0 = ModuleDefinition.ReadModule(new MemoryStream(compiled.Pe));
            st.W0 = ShapeModel.Build(w0);
            var a0Shape = a0Task.GetAwaiter().GetResult();

            var report = new AssemblyBaselineReport { Name = input.Name, ContextHash = st.Ctx.ContextHash, W0Mvid = w0.Mvid.ToString(), LoadedMvid = input.LoadedMvid, Generators = st.Ctx.GeneratorNames };
            var surfaceDiffs = st.W0.Surface.Keys.Union(a0Shape.Surface.Keys)
                .Where(k => st.W0.Surface.GetValueOrDefault(k) != a0Shape.Surface.GetValueOrDefault(k)).ToList();
            var bodyDiffs = st.W0.BodyFingerprints.Where(kv => a0Shape.BodyFingerprints.GetValueOrDefault(kv.Key) != kv.Value).Select(kv => kv.Key).ToHashSet();
            if (!string.IsNullOrEmpty(input.PreIlppDllPath) && File.Exists(Abs(input.PreIlppDllPath)))
            {
                using var pre = ModuleDefinition.ReadModule(Abs(input.PreIlppDllPath));
                report.PreIlppMvid = pre.Mvid.ToString();
                report.W0MatchesUnityCompile = pre.Mvid == w0.Mvid;
                // 로드된 모듈과 같은 빌드의 후처리 전 DLL이 W0와 같다면, 그 차이는 소스가 아니라 Unity IL 후처리(RenderGraph, Burst/Jobs 등록)가 만든 것이다.
                // 세션을 막지 않되 해당 메서드는 아래 parity 검사로 대상에서 빠진다.
                if (surfaceDiffs.Count + bodyDiffs.Count > 0 && string.Equals(report.PreIlppMvid, input.LoadedMvid, StringComparison.OrdinalIgnoreCase))
                {
                    var preShape = ShapeModel.Build(pre, bodyDiffs.Contains);
                    report.IlppDiffs += surfaceDiffs.RemoveAll(k => st.W0.Surface.GetValueOrDefault(k) == preShape.Surface.GetValueOrDefault(k));
                    report.IlppDiffs += bodyDiffs.RemoveWhere(k => st.W0.BodyFingerprints[k] == preShape.BodyFingerprints.GetValueOrDefault(k));
                }
            }
            report.SurfaceDiffs = surfaceDiffs.Count;
            report.BodyDiffs = bodyDiffs.Count;
            report.DiffSamples.AddRange(surfaceDiffs.Select(k => "surface " + k).Concat(bodyDiffs.Select(k => "body " + k)).Take(10));

            if (st.Allowed)
            {
                (st.AllowedMethods, st.AllMethods) = (allowMethods, allowMethods.Contains(WorkerProtocol.AllMethods));
                foreach (var kv in st.W0.Methods)
                {
                    var m = kv.Value;
                    bool listed = IsAllowlisted(m, allowMethods);
                    if (!listed && !st.AllMethods) continue;
                    if (!listed && (m.IsConstructor || IsGeneratedMethod(m) || !m.HasBody)) continue;
                    var (code, why) = CheckEligibility(m, st.RequireNoInlining);
                    if (code == null)
                    {
                        if (!a0Shape.BodyFingerprints.TryGetValue(kv.Key, out var a0Fp))
                            (code, why) = (ResultCodes.BaselineParityFailed, "마지막 정상 컴파일 뒤 추가된 메서드입니다. 정상 컴파일 후 교체할 수 있습니다.");
                        else if (a0Fp != st.W0.BodyFingerprints[kv.Key])
                            (code, why) = (ResultCodes.BaselineParityFailed, bodyDiffs.Contains(kv.Key)
                                ? "마지막 정상 컴파일 뒤 소스가 바뀐 메서드입니다. 정상 컴파일 후 교체할 수 있습니다."
                                : "Unity IL 후처리가 본문을 바꾸는 메서드라 교체하면 그 처리가 사라집니다.");
                    }
                    if (code == null) { st.TargetKeys.Add(kv.Key); continue; }
                    st.Ineligible[kv.Key] = (code, why);
                    if (code == ResultCodes.BaselineParityFailed) report.ParityFailedTargets.Add(kv.Key);
                    // 전체 허용이면 지원 밖 메서드가 수천 개다. 이름으로 등록한 대상만 개별로 알리고 나머지는 실제로 고쳤을 때 알린다.
                    if (listed || code == ResultCodes.BaselineParityFailed)
                        result.Diagnostics.Add(new Diagnostic { Code = code, Message = why, MethodKey = kv.Key });
                }
            }
            report.TargetCount = st.TargetKeys.Count;
            report.IneligibleCount = st.Ineligible.Count;
            st.Report = report;
            st.W0.KeepFingerprintsOnly();
            if (st.Allowed) (st.Baseline, st.Bodies) = (sources, new BodyCompiler(st.Ctx, compiled.Trees, st.W0));
            result.TimingsMs["baseline:" + input.Name] = sw.ElapsedMilliseconds;
            return result;
        }

        /// <summary>첫 저장을 기다리게 하지 않도록 빠른 컴파일 경로를 뒤에서 한 번 실행해 둔다.</summary>
        public void WarmUpInBackground()
        {
            var bodies = _assemblies.Where(a => a.Bodies != null).OrderByDescending(a => a.Ctx.SourcePaths.Count).Select(a => a.Bodies).ToList();
            new Thread(() =>
            {
                try { foreach (var b in bodies) b.WarmUp(CancellationToken.None); }
                catch (Exception e) { Console.Error.WriteLine("빠른 컴파일 준비 실패(첫 저장이 느릴 수 있음): " + e); }
            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "body-compiler-warm-up" }.Start();
        }

        /// <summary>한 어셈블리의 변경을 판정한 결과.</summary>
        sealed class AssemblyOutcome
        {
            public readonly List<Diagnostic> Errors = new(), Blocking = new();
            public readonly List<MethodBodyIr> Changed = new();
            /// <summary>새로 생긴 메서드와 필드. 키 → 이름.</summary>
            public readonly Dictionary<string, string> Added = new(StringComparer.Ordinal);
            /// <summary>새로 생긴 필드(const 제외)와 없어진 필드. <see cref="ConstructorShape.FieldId"/>로 찾는다.</summary>
            public readonly Dictionary<string, MemberRef> NewFields = new(StringComparer.Ordinal);
            public readonly HashSet<string> GoneFields = new(StringComparer.Ordinal);
            /// <summary>선언이 바뀐 어셈블리의 새 이미지. 이 어셈블리를 쓰는 쪽을 컴파일할 때 디스크의 DLL 대신 참조한다.</summary>
            public MetadataReference Updated;
            /// <summary>다른 어셈블리의 기존 호출이 깨지거나 다른 메서드로 연결될 수 있다. 쓰는 쪽은 전체를 컴파일해 확인한다.</summary>
            public bool AffectsCallers;
        }

        public WorkerResponse Analyze(WorkerRequest req, CancellationToken ct)
        {
            var resp = new WorkerResponse { ResultCode = ResultCodes.Ok };
            if (!HasBaseline) { resp.ResultCode = ResultCodes.BaselineMissing; return resp; }
            var clock = Stopwatch.StartNew();
            var sources = CurrentSources(req);
            (resp.SourceVersion, resp.SourceHash) = (sources.Version, sources.Hash);
            // 이전 묶음을 잃었으면(Worker 재시작) 저장된 내용 전부를 본다. 기준선으로 되돌리면 적용해 둔 다른 코드가 조용히 사라진다.
            if (req.OnlyPaths != null && _views.TryGetValue(req.BaseView, out var rest))
                sources = sources.Only(req.OnlyPaths.Select(p => Path.GetFullPath(Abs(p))), rest);
            resp.View = Remember(sources, req.BaseView);
            resp.TimingsMs["sources"] = clock.ElapsedMilliseconds;

            var changes = _assemblies.ToDictionary(st => st, st => HashesFor(st.Ctx, sources).Where(kv => st.FileHashes[kv.Key] != kv.Value).OrderBy(kv => kv.Key, StringComparer.Ordinal).ToList());
            var changedAssemblies = changes.Where(kv => kv.Value.Count > 0).Select(kv => kv.Key.Input.Name).ToHashSet(StringComparer.Ordinal);
            var outcomes = new Dictionary<string, AssemblyOutcome>(StringComparer.Ordinal);
            foreach (var st in _assemblies)
            {
                if (changes[st].Count == 0) continue;
                var upstream = outcomes.Where(kv => st.Ctx.DependsOn(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
                if (upstream.Values.Any(u => u.Errors.Count > 0)) continue; // 참조하는 쪽의 오류는 원인이 아니라 결과다.

                string key = string.Join("|", changes[st].Select(kv => kv.Key + "=" + kv.Value)) + "#" + CompileBodiesOnly + "#" + string.Join(",", changedAssemblies.OrderBy(a => a, StringComparer.Ordinal))
                    + "#" + string.Join(",", upstream.Where(kv => kv.Value.Updated != null).Select(kv => kv.Key + ":" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(kv.Value.Updated)));
                if (st.Last.key != key) st.Last = (key, AnalyzeAssembly(st, changes[st].Select(kv => kv.Key).ToList(), sources, upstream, changedAssemblies, resp.TimingsMs, ct));
                outcomes[st.Input.Name] = st.Last.outcome;
            }

            var errors = outcomes.Values.SelectMany(o => o.Errors).ToList();
            var blocking = outcomes.Values.SelectMany(o => o.Blocking).ToList();
            resp.Outcome = errors.Count > 0 ? ResultCodes.CompileError : blocking.Count > 0 ? ResultCodes.FullCompileRequired : ResultCodes.Patchable;
            if (errors.Count > 0) resp.Diagnostics.AddRange(errors);
            else if (blocking.Count > 0) resp.Diagnostics.AddRange(blocking);
            else resp.ChangedTargets = outcomes.Values.SelectMany(o => o.Changed).ToList();
            return resp;
        }

        long Remember(SourceState sources, long inUse)
        {
            if (_views.Count >= MaxViews) _views.Remove(_views.Keys.Where(k => k != 0 && k != inUse).Min());
            _views[++_nextView] = sources;
            return _nextView;
        }

        AssemblyOutcome AnalyzeAssembly(AssemblyState st, List<string> changedFiles, SourceState sources, Dictionary<string, AssemblyOutcome> upstream, ISet<string> changedAssemblies, Dictionary<string, long> timings, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            var outcome = new AssemblyOutcome();
            if (!st.Allowed)
            {
                outcome.Blocking.AddRange(changedFiles.Select(f => new Diagnostic { Code = ResultCodes.TargetNotAllowlisted, File = f, Message = $"허용되지 않은 어셈블리 {st.Input.Name}의 소스 변경" }));
                return outcome;
            }
            var updated = upstream.Where(kv => kv.Value.Updated != null).ToDictionary(kv => kv.Key, kv => kv.Value.Updated, StringComparer.Ordinal);
            var added = upstream.Values.SelectMany(u => u.Added).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);

            if (CompileBodiesOnly && !upstream.Values.Any(u => u.AffectsCallers))
            {
                var quick = AnalyzeChangedFiles(st, changedFiles, sources, updated, added, changedAssemblies, ct);
                timings["bodies:" + st.Input.Name] = sw.ElapsedMilliseconds;
                if (quick != null) return quick;
            }

            var compiled = st.Ctx.Compile(sources.Read, ct, updated);
            timings["compile:" + st.Input.Name] = sw.ElapsedMilliseconds;
            if (!compiled.Success)
            {
                outcome.Errors.AddRange(compiled.Errors);
                return outcome;
            }
            using var sr = ModuleDefinition.ReadModule(new MemoryStream(compiled.Pe));
            var types = changedFiles.SelectMany(f => BodyCompiler.TopLevelTypes(st.Ctx.Parse(f, sources.Read(f), ct)));
            GeneratedNames.Align(sr, st.Bodies.Declarations, compiled.Compilation, types);
            Diff(st, st.W0, ShapeModel.Build(sr), compiled.Compilation, compiled.Pe, added, changedAssemblies, outcome);
            timings["analyze:" + st.Input.Name] = sw.ElapsedMilliseconds;
            return outcome;
        }

        /// <summary>
        /// 바뀐 파일만 컴파일해 판정한다. 적용할 수 있거나 컴파일 오류인 경우만 여기서 끝낸다.
        /// 거부할 변경이면 null을 돌려주고, 이유는 전체 컴파일이 정한다.
        /// </summary>
        AssemblyOutcome AnalyzeChangedFiles(AssemblyState st, List<string> changedFiles, SourceState sources, IReadOnlyDictionary<string, MetadataReference> updated, IReadOnlyDictionary<string, string> upstreamAdded, ISet<string> changedAssemblies, CancellationToken ct)
        {
            BodyCompiler.Result result;
            try { result = st.Bodies.Compile(changedFiles, st.Baseline.Read, sources.Read, ct, updated); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // 빠른 경로는 없어도 되는 최적화다. 결함이 있어도 저장이 막히지 않게 전체 컴파일로 넘기고 기록만 남긴다.
                Console.Error.WriteLine($"바뀐 파일만 컴파일 실패, 전체 컴파일을 쓴다: {st.Input.Name} · {e}");
                return null;
            }
            if (result == null) return null;
            var outcome = new AssemblyOutcome();
            if (result.Errors != null) outcome.Errors.AddRange(result.Errors);
            else Diff(st, result.Old, result.New, result.Compilation, result.Pe, upstreamAdded, changedAssemblies, outcome);
            return outcome.Blocking.Count > 0 ? null : outcome;
        }

        void Diff(AssemblyState st, ShapeModel before, ShapeModel after, Compilation compilation, byte[] pe, IReadOnlyDictionary<string, string> upstreamAdded, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            DiffShape(st, before, after, compilation, changedAssemblies, outcome);
            if (!before.Surface.SequenceEqual(after.Surface)) outcome.Updated = MetadataReference.CreateFromImage(pe, filePath: st.Input.Name + ".dll");
            var added = upstreamAdded.Concat(outcome.Added).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
            DiffConstructors(before, after, added, outcome);
            DiffBodies(st, after, added, outcome);
        }

        void DiffShape(AssemblyState st, ShapeModel before, ShapeModel after, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            // 새 타입은 딸린 멤버도 모두 "추가"로 잡힌다. 이유를 읽는 사람이 타입부터 보게 한다.
            foreach (var key in before.Surface.Keys.Union(after.Surface.Keys).OrderBy(k => k.StartsWith("T:", StringComparison.Ordinal) ? 0 : 1))
            {
                before.Surface.TryGetValue(key, out var a);
                after.Surface.TryGetValue(key, out var b);
                if (a == b) continue;
                string what = a == null ? "추가" : b == null ? "삭제" : "변경";
                string code = GeneratedNames.IsGeneratedKey(key) ? ResultCodes.UnsupportedGeneratedCode : ResultCodes.UnsupportedShapeChange;
                string method = key.StartsWith("M:", StringComparison.Ordinal) ? key.Substring(2) : null;
                string why = null;
                if (key.StartsWith("F:", StringComparison.Ordinal)) (code, why) = DiffField(st, key, a, b, after, compilation, changedAssemblies, outcome);
                else if (method != null && code == ResultCodes.UnsupportedShapeChange)
                {
                    if ((a == null || b == null) && IsStaticConstructor(method)) continue; // DiffConstructors가 판정한다.
                    if (a == null) (code, why) = AddMethod(st, method, after.Methods[method], b, compilation, changedAssemblies, outcome);
                    else if (b == null) (code, why) = RemoveMethod(st, method, a, changedAssemblies, outcome);
                    else if (ShapeChange.OnlyAccessDiffers(a, b)) code = null;
                    else why = "virtual 같은 지정이나 attribute가 바뀜";
                }
                else if (key.StartsWith("P:", StringComparison.Ordinal) || key.StartsWith("E:", StringComparison.Ordinal))
                {
                    // 프로퍼티와 event 자체는 실행되지 않는다. 접근자는 메서드로, 값의 저장소는 필드로 따로 검사한다.
                    if (a == null || b == null) { why = ShapeChange.EngineAttribute(a ?? b); if (why == null) code = null; }
                    else if (ShapeChange.OnlyAccessorsDiffer(a, b)) code = null;
                }
                if (code != null) outcome.Blocking.Add(new Diagnostic { Code = code, Message = $"{what}: {Readable(key)}" + (why == null ? "" : " · " + why), MethodKey = method });
            }
        }

        /// <summary>표면 key를 "메서드 Outer.Inner.Name"처럼 읽을 수 있는 말로 바꾼다. 정확한 식별자는 MethodKey에 따로 싣는다.</summary>
        static string Readable(string key)
        {
            string kind = key[0] switch { 'T' => "타입", 'F' => "필드", 'P' => "프로퍼티", 'E' => "이벤트", _ => "메서드" };
            int split = key.IndexOf("::", StringComparison.Ordinal);
            string type = (split < 0 ? key : key.Substring(0, split)).Split('.', ':', ']')[^1].Replace('/', '.').Replace('+', '.');
            return $"{kind} {type}" + (split < 0 ? "" : "." + key.Substring(split + 2).Split('(')[0]);
        }

        /// <summary>받아들이면 (null, null).</summary>
        (string code, string why) AddMethod(AssemblyState st, string key, MethodDefinition m, string surface, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            if (!st.AllMethods && !IsAllowlisted(m, st.AllowedMethods)) return (ResultCodes.TargetNotAllowlisted, "allowlist에 없는 타입");
            string typeName = GeneratedNames.MetadataName(m.DeclaringType);
            var type = compilation.Assembly.GetTypeByMetadataName(typeName);
            string why = ShapeChange.WhyNotAdded(m, surface, type);
            if (why != null) return (ResultCodes.UnsupportedShapeChange, why);
            var (code, reason) = CheckEligibility(m, requireNoInlining: false); // 대신할 메서드에 NoInlining을 붙인다.
            if (code != null) return (code, reason);
            if (!ShapeChange.IsPrivate(surface) && HiddenUse(st, type, m.Name, compilation, changedAssemblies, outcome) is { } user)
                return (ResultCodes.UnsupportedShapeChange, $"{user}이 같은 이름의 메서드를 쓰고 있어 정상 컴파일하면 호출 대상이 바뀔 수 있음");
            outcome.Added[key] = m.Name;
            return (null, null);
        }

        /// <summary>새 멤버가 이 타입이나 기반 타입의 같은 이름을 가리거나 오버로드가 되는데, 다시 컴파일하지 않는 어셈블리가 그 이름을 쓰고 있으면 그 어셈블리의 이름.</summary>
        string HiddenUse(AssemblyState st, INamedTypeSymbol type, string name, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            for (var t = type; t != null; t = t.BaseType)
            {
                if (!SymbolEqualityComparer.Default.Equals(t.ContainingAssembly, compilation.Assembly)) break;
                string owner = Reflection(t);
                if (st.Bodies.Declarations.Assembly.GetTypeByMetadataName(owner)?.GetMembers(name).Any(x => x.DeclaredAccessibility != Accessibility.Private) != true) continue;
                outcome.AffectsCallers = true;
                if (UsesOf(st).Find(owner + "::" + name, changedAssemblies) is { } user) return user;
            }
            return null;
        }

        (string code, string why) RemoveMethod(AssemblyState st, string key, string surface, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            var (typeName, name) = SplitKey(key);
            string why = ShapeChange.WhyNotRemoved(name, surface, st.Bodies.Declarations.Assembly.GetTypeByMetadataName(typeName));
            if (why != null) return (ResultCodes.UnsupportedShapeChange, why);
            if (ShapeChange.IsPrivate(surface)) return (null, null);
            outcome.AffectsCallers = true;
            string user = UsesOf(st).Find(key, changedAssemblies);
            return user == null ? (null, null) : (ResultCodes.UnsupportedShapeChange, $"{user}이 쓰고 있는 메서드");
        }

        ExternalUses UsesOf(AssemblyState st) => st.Uses ??= new ExternalUses(Path.GetDirectoryName(Abs(st.Input.LoadedDllPath)), st.Input.Name);

        /// <summary>"M:[어셈블리]Ns.Outer+Type::Name(...)->..."에서 타입과 메서드 이름을 얻는다.</summary>
        static (string type, string name) SplitKey(string key)
        {
            int start = key.IndexOf(']') + 1, colon = key.IndexOf("::", start, StringComparison.Ordinal), end = key.IndexOfAny(new[] { '(', '`', '<' }, colon + 2);
            return (key.Substring(start, colon - start), key.Substring(colon + 2, end - colon - 2));
        }

        static string Reflection(INamedTypeSymbol t) =>
            t.ContainingType != null ? Reflection(t.ContainingType) + "+" + t.MetadataName : t.ContainingNamespace.IsGlobalNamespace ? t.MetadataName : t.ContainingNamespace.ToDisplayString() + "." + t.MetadataName;

        void DiffBodies(AssemblyState st, ShapeModel after, IReadOnlyDictionary<string, string> added, AssemblyOutcome outcome)
        {
            var blocking = outcome.Blocking;
            foreach (var kv in after.BodyFingerprints)
            {
                bool isNew = outcome.Added.ContainsKey(kv.Key);
                if (!isNew && (!st.W0.BodyFingerprints.TryGetValue(kv.Key, out var w0Fp) || w0Fp == kv.Value)) continue;
                var m = after.Methods[kv.Key];
                if (IsGeneratedMethod(m))
                {
                    blocking.Add(new Diagnostic { Code = ResultCodes.UnsupportedGeneratedCode, MethodKey = kv.Key, Message = "컴파일러 생성 코드(람다·로컬 함수·async/iterator 상태 머신) 본문 변경" });
                    continue;
                }
                if (m.IsConstructor) continue; // DiffConstructors가 판정한다.
                if (!isNew && !st.TargetKeys.Contains(kv.Key))
                {
                    if (st.Ineligible.TryGetValue(kv.Key, out var why))
                        blocking.Add(new Diagnostic { Code = why.code, MethodKey = kv.Key, Message = why.why });
                    else
                        blocking.Add(new Diagnostic { Code = ResultCodes.TargetNotAllowlisted, MethodKey = kv.Key, Message = "allowlist에 없는 메서드 본문 변경" });
                    continue;
                }
                try
                {
                    var ir = IlExtractor.Extract(m);
                    string gen = IlExtractor.FindGeneratedReference(ir);
                    if (gen != null) throw new UnsupportedException(ResultCodes.UnsupportedGeneratedCode, "컴파일러 생성 코드 참조: " + gen);
                    if (!isNew && st.RequireNoInlining && (m.ImplAttributes & MethodImplAttributes.NoInlining) == 0)
                        throw new UnsupportedException(ResultCodes.InliningRisk, "NoInlining이 없는 대상");
                    StackValidator.Validate(m);
                    ShapeChange.LinkAdded(ir, added);
                    if (isNew) ir.Method.AddedKey = kv.Key;
                    outcome.Changed.Add(ir);
                }
                catch (UnsupportedException e)
                {
                    blocking.Add(new Diagnostic { Code = e.Code, MethodKey = kv.Key, Message = e.Message });
                }
            }
        }

        static bool IsGeneratedMethod(MethodDefinition m) => m.Name.Contains('<') || m.DeclaringType.FullName.Contains('<');

        static (string code, string why) CheckEligibility(MethodDefinition m, bool requireNoInlining)
        {
            if (IsGeneratedMethod(m)) return (ResultCodes.UnsupportedGeneratedCode, "컴파일러 생성 메서드");
            if (m.IsConstructor) return (ResultCodes.UnsupportedTarget, "생성자/정적 생성자는 대상이 아닙니다.");
            if (!m.HasBody || m.IsAbstract || m.IsPInvokeImpl || m.IsInternalCall) return (ResultCodes.UnsupportedTarget, "IL 본문이 없는 메서드");
            if (m.HasGenericParameters) return (ResultCodes.UnsupportedTarget, "제네릭 메서드");
            for (var t = m.DeclaringType; t != null; t = t.DeclaringType)
                if (t.HasGenericParameters) return (ResultCodes.UnsupportedTarget, "제네릭 선언 타입의 메서드");
            if (m.DeclaringType.IsValueType && !m.IsStatic) return (ResultCodes.UnsupportedTarget, "struct 인스턴스 메서드");
            if (m.ReturnType is ByReferenceType) return (ResultCodes.UnsupportedTarget, "ref 반환");
            if (m.Parameters.Any(p => p.ParameterType is ByReferenceType)) return (ResultCodes.UnsupportedTarget, "ref/out/in 매개변수");
            if (m.CustomAttributes.Any(a => a.AttributeType.Name is "AsyncStateMachineAttribute" or "IteratorStateMachineAttribute"))
                return (ResultCodes.UnsupportedGeneratedCode, "async/iterator 메서드");
            if (requireNoInlining && (m.ImplAttributes & MethodImplAttributes.NoInlining) == 0)
                return (ResultCodes.InliningRisk, "사전 컴파일된 NoInlining이 없습니다. Editor 조건부 [MethodImpl(NoInlining)]을 추가하고 정상 컴파일하세요.");
            try
            {
                var ir = IlExtractor.Extract(m);
                string gen = IlExtractor.FindGeneratedReference(ir);
                if (gen != null) return (ResultCodes.UnsupportedGeneratedCode, "본문이 컴파일러 생성 코드를 포함: " + gen);
                StackValidator.Validate(m);
            }
            catch (UnsupportedException e) { return (e.Code, e.Message); }
            return (null, null);
        }

        static bool IsAllowlisted(MethodDefinition m, HashSet<string> allow)
        {
            string type = ReflectionTypeName(m.DeclaringType);
            return allow.Contains(type + "::" + m.Name) || allow.Contains(type + "::*");
        }

        static string ReflectionTypeName(TypeReference t) =>
            t.DeclaringType != null ? ReflectionTypeName(t.DeclaringType) + "+" + t.Name : (string.IsNullOrEmpty(t.Namespace) ? t.Name : t.Namespace + "." + t.Name);

        string Abs(string p) => Path.GetFullPath(Path.Combine(_projectRoot, p));

        static Dictionary<string, string> HashesFor(UnityCompileContext ctx, SourceState sources) =>
            ctx.SourcePaths.ToDictionary(UnityCompileContext.Norm, p => sources.Get(p).Sha, StringComparer.OrdinalIgnoreCase);
    }
}
