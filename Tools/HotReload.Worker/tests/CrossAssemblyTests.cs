using Mono.Cecil;
using Newtonsoft.Json;
using UPlayGround.HotReload.Protocol;
using UPlayGround.HotReload.Worker;

/// <summary>한 어셈블리에 더하거나 뺀 메서드를 다른 어셈블리가 쓸 때의 판정. 빠른 경로와 전체 컴파일의 판정이 같은지도 함께 본다.</summary>
static class CrossAssemblyTests
{
    const string Lib = @"namespace Sample
{
    public class Api
    {
        int _seed = 3;
        public int Value(int n) { return n + _seed; }
        public int Only() { return 1; }
        public int Lonely() { return 2; }
    }
}";
    const string App = @"namespace Sample
{
    public class User
    {
        readonly Api _api = new Api();
        public int Call() { return _api.Value(1); }
        public int Calm() { return 5; }
    }
}";
    const string Bystander = "namespace Sample { public class Other { public int Use(Api a) { return a.Only(); } } }";

    // (이름, Lib에서 바꿀 글자, 새 글자, App에서 바꿀 글자, 새 글자, 기대 판정, 바뀐 메서드 수, 거부 이유에 나와야 할 글자)
    static readonly (string name, string lf, string lt, string? af, string? at, string outcome, int changed, string? why)[] s_cases =
    {
        ("새 메서드를 다른 어셈블리에서 호출", "public int Lonely()", "public int Fresh(int n) { return n * _seed; } public int Lonely()", "return 5;", "return _api.Fresh(5);", ResultCodes.Patchable, 2, null),
        ("이름을 두 어셈블리에서 함께 변경", "public int Value(", "public int Amount(", "_api.Value(1)", "_api.Amount(1)", ResultCodes.Patchable, 2, null),
        ("매개변수를 두 어셈블리에서 함께 추가", "public int Value(int n)", "public int Value(int n, int extra)", "_api.Value(1)", "_api.Value(1, 2)", ResultCodes.Patchable, 2, null),
        ("아무도 쓰지 않는 메서드 삭제", "public int Lonely() { return 2; }", "", null, null, ResultCodes.Patchable, 0, null),
        ("다른 어셈블리가 쓰는 이름의 overload 추가", "public int Lonely()", "public int Value(long n) { return 9; } public int Lonely()", null, null, ResultCodes.FullCompileRequired, 0, "App"),
        ("함께 고친 어셈블리는 새 overload로 연결", "public int Lonely()", "public int Value(long n) { return 9; } public int Lonely()", "_api.Value(1)", "_api.Value(1L)", ResultCodes.Patchable, 2, null),
        ("다른 어셈블리가 쓰는 메서드 삭제", "public int Value(int n) { return n + _seed; }", "", null, null, ResultCodes.FullCompileRequired, 0, "App"),
        ("Hot Reload 대상이 아닌 어셈블리가 쓰는 메서드 삭제", "public int Only() { return 1; }", "", null, null, ResultCodes.FullCompileRequired, 0, "Bystander"),
        ("지운 메서드를 고친 어셈블리가 계속 호출", "public int Value(int n) { return n + _seed; }", "", "return 5;", "return 6;", ResultCodes.CompileError, 0, null),
        ("원인이 되는 어셈블리의 오류만 보고", "public int Lonely()", "public int Fresh() { return x; } public int Lonely()", "return 5;", "return _api.Fresh();", ResultCodes.CompileError, 0, null),
        ("이름 문자열로는 새 메서드를 부를 수 없음", "public int Lonely()", "public int Fresh() { return 1; } public int Lonely()", "return 5;", "UnityEngine.Mono.Invoke(\"Fresh\"); return 5;", ResultCodes.FullCompileRequired, 0, "Fresh"),
    };

    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "hot-reload-cross-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var lib = Build(root, "Lib", Lib + " namespace UnityEngine { public static class Mono { public static void Invoke(string name) { } } }", new string[0]);
            var app = Build(root, "App", App, new[] { "Lib" });
            Build(root, "Bystander", Bystander, new[] { "Lib" });
            string libText = File.ReadAllText(Path.Combine(root, "Lib.cs"));

            var analyzer = new Analyzer(_ => { });
            // 쓰는 쪽을 먼저 넘겨도 참조 순서대로 판정해야 한다.
            var baseline = analyzer.PrepareBaseline(new WorkerRequest
            {
                ProjectRoot = root, Assemblies = new() { app, lib }, AllowedAssemblies = new() { "Lib", "App" },
                AllowedMethods = new() { WorkerProtocol.AllMethods }, RequireNoInlining = false,
            }, default);
            Equal(ResultCodes.Ok, baseline.ResultCode, "기준선");

            var failures = new List<string>();
            foreach (var c in s_cases)
            {
                try
                {
                    var overrides = new Dictionary<string, string> { ["Lib.cs"] = Replace(libText, c.lf, c.lt) };
                    if (c.af != null) overrides["App.cs"] = Replace(App, c.af, c.at!);
                    analyzer.CompileBodiesOnly = true;
                    var fast = analyzer.Analyze(new WorkerRequest { Overrides = overrides }, default);
                    analyzer.CompileBodiesOnly = false;
                    var full = analyzer.Analyze(new WorkerRequest { Overrides = overrides }, default);
                    string reasons = string.Join(" / ", fast.Diagnostics.Select(d => d.Message));
                    Equal(Describe(full), Describe(fast), c.name + ": 두 경로의 판정");
                    Equal(c.outcome, fast.Outcome, c.name + ": 판정 " + reasons);
                    Equal(c.changed, fast.ChangedTargets.Count, c.name + ": 바뀐 메서드 수");
                    if (c.why != null && !reasons.Contains(c.why)) throw new InvalidOperationException($"{c.name}: 이유에 {c.why}이 없음: {reasons}");
                    if (c.outcome == ResultCodes.CompileError && fast.Diagnostics.Any(d => d.File.EndsWith("App.cs")) == c.name.StartsWith("원인")) throw new InvalidOperationException($"{c.name}: 오류 위치 {reasons}");
                    Console.WriteLine($"PASS: {c.name} → {fast.Outcome}, 메서드 {fast.ChangedTargets.Count}개");
                }
                catch (InvalidOperationException e) { failures.Add(e.Message); }
            }
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n\n", failures));

            // 메서드를 더해 둔 채 쓰는 쪽만 다시 저장하면 그쪽만 컴파일한다.
            analyzer.CompileBodiesOnly = true;
            var kept = new Dictionary<string, string> { ["Lib.cs"] = Replace(libText, s_cases[0].lf, s_cases[0].lt), ["App.cs"] = Replace(App, "return 5;", "return _api.Fresh(5);") };
            analyzer.Analyze(new WorkerRequest { Overrides = kept }, default);
            kept["App.cs"] = Replace(App, "return 5;", "return _api.Fresh(6);");
            var again = analyzer.Analyze(new WorkerRequest { Overrides = kept }, default);
            Equal("bodies:App,sources", string.Join(",", again.TimingsMs.Keys.OrderBy(k => k, StringComparer.Ordinal)), "다시 컴파일한 어셈블리");
            Equal(2, again.ChangedTargets.Count, "그대로 둔 새 메서드도 결과에 남음");
            var call = again.ChangedTargets.Single(t => t.Method.AddedKey == null).Instructions.Single(i => i.Member?.Name == "Fresh");
            Equal(again.ChangedTargets.Single(t => t.Method.AddedKey != null).MethodKey, call.Member.AddedKey, "호출과 새 메서드의 연결");
            Console.WriteLine($"어셈블리 사이 변경 검사 {s_cases.Length + 1}/{s_cases.Length + 1} 통과");
        }
        finally { Directory.Delete(root, true); }
    }

    /// <param name="more">같은 어셈블리의 두 번째 파일. 이름은 "이름2.cs"다.</param>
    public static AssemblyInput Build(string root, string name, string source, string[] uses, string? more = null)
    {
        var files = new List<string> { name + ".cs" };
        File.WriteAllText(Path.Combine(root, files[0]), source);
        if (more != null) { files.Add(name + "2.cs"); File.WriteAllText(Path.Combine(root, files[1]), more); }
        string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        // Unity가 넘기는 것과 같이 프로젝트 어셈블리는 "이름.ref.dll"로 참조한다.
        var references = new[] { "System.Private.CoreLib", "System.Runtime" }.Select(n => $"-r:\"{Path.Combine(runtime, n + ".dll")}\"").Concat(uses.Select(u => $"-r:\"{u}.ref.dll\""));
        File.WriteAllLines(Path.Combine(root, name + ".rsp"), new[] { "-target:library", $"-out:\"{name}.dll\"", "-langversion:9.0", "-optimize-", "-debug:portable", "-deterministic", "-nostdlib+" }.Concat(references).Concat(files.Select(f => $"\"{f}\"")));
        var input = new AssemblyInput { Name = name, RspPath = name + ".rsp", SourceFiles = files, LoadedDllPath = name + ".dll" };
        var built = UnityCompileContext.Create(input, root, null).Compile(p => File.ReadAllBytes(Path.Combine(root, p)), default);
        if (!built.Success) throw new InvalidOperationException($"{name} 컴파일 실패: {built.Errors[0].Message}");
        File.WriteAllBytes(Path.Combine(root, name + ".dll"), built.Pe);
        File.WriteAllBytes(Path.Combine(root, name + ".ref.dll"), built.Pe);
        using (var m = ModuleDefinition.ReadModule(new MemoryStream(built.Pe))) input.LoadedMvid = m.Mvid.ToString();
        return input;
    }

    public static string Replace(string text, string from, string to) =>
        text.Split(from).Length == 2 ? text.Replace(from, to) : throw new InvalidOperationException("바꿀 글자가 한 번만 나와야 함: " + from);

    public static string Describe(WorkerResponse r) => JsonConvert.SerializeObject(new
    {
        r.ResultCode, r.Outcome, Changed = r.ChangedTargets.OrderBy(t => t.MethodKey, StringComparer.Ordinal),
        Diagnostics = r.Diagnostics.OrderBy(d => d.Code + d.MethodKey + d.Message + d.Line, StringComparer.Ordinal),
    }, Formatting.Indented);

    static void Equal<T>(T expected, T actual, string what)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"{what}\n기대: {expected}\n실제: {actual}");
    }
}
