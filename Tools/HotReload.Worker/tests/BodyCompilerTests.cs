using Mono.Cecil;
using Newtonsoft.Json;
using UPlayGround.HotReload.Protocol;
using UPlayGround.HotReload.Worker;

/// <summary>바뀐 파일만 컴파일한 판정이 어셈블리 전체를 컴파일한 판정과 글자까지 같은지, 그리고 본문 수정은 실제로 빠른 경로로 끝나는지 확인한다.</summary>
static class BodyCompilerTests
{
    const string A = @"using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Limits = Sample.Small;
namespace Sample
{
    public static class Small { public const int Max = 3; public static int Now() => 1; }
    public static class Large { public const int Max = 9; public static int Now() => 2; }
    public partial class Player
    {
        int _speed = Limits.Now();
        readonly List<int> _items = new List<int> { 1, 2 };
        public int Speed => _speed + 1;
        public int Step(int n) { if (n > 2) return n * 2; return n + _speed; }
        public string Name(string who) { switch (who) { case ""a"": return ""A""; case ""b"": return ""B""; default: return who + Tag(); } }
        string Tag([System.Runtime.CompilerServices.CallerLineNumber] int line = 0) => ""#"" + line;
        public int WithLambda(int n) { Func<int, int> f = x => x + n; return f(2); }
        public async Task<int> Wait() { await Task.Yield(); return 1; }
        public IEnumerable<int> Each() { yield return 1; yield return 2; }
        public void Fill(out int value) { value = 4; }
        class Lease { readonly Player _p; readonly int _n = 7; public Lease(Player p) { _p = p; } public int Get() { return _p._speed + _n; } }
    }
}";
    const string B = @"using System;
using System.Linq;
namespace Sample
{
    public partial class Player
    {
        readonly Func<int> _later = () => 5;
        public Player(int bonus) : this() { _speed += bonus; }
        Player() { _items.Add(3); }
        public int Sum() => _items.Where(i => i > 0).Sum() + _later();
        public object Pair() { return new { Left = 1, Right = 2 }; }
        public async Task<int> Other() { await Task.Yield(); return Step(1); }
    }
    public struct Point { public int X; public Point(int x) { X = x; } public int Twice() { return X * 2; } }
    public class Box<T> { T _v; public Box(T v) { _v = v; } public T Get() { return _v; } }
}";

    // (이름, 바꿀 글자, 새 글자, 기대 판정, 빠른 경로로 끝나야 하는지)
    static readonly (string name, string from, string to, string outcome, bool fast)[] s_cases =
    {
        ("계산식", "return n * 2;", "return n * 3;", ResultCodes.Patchable, true),
        ("식 본문 프로퍼티", "_speed + 1;", "_speed + 10;", ResultCodes.Patchable, true),
        ("지역 변수와 반복문", "if (n > 2) return", "for (int i = 0; i < 2; i++) { int k = i; n += k; } if (n > 2) return", ResultCodes.Patchable, true),
        ("중첩 클래스 본문", "return _p._speed + _n;", "return _p._speed - _n;", ResultCodes.Patchable, true),
        ("줄 이동은 줄 번호를 쓰는 본문만 바꾼다", "        public int Step(", "\n\n        public int Step(", ResultCodes.Patchable, true),
        ("using을 추가하고 본문에서 사용", "using System.Threading.Tasks;", "using System.Threading.Tasks;\nusing System.Text;", ResultCodes.Patchable, true),
        ("의미 없는 변경", "return n * 2;", "/* 설명 */ return n * 2;", ResultCodes.Patchable, true),
        ("본문의 형식 오류", "return n * 2;", "return \"x\";", ResultCodes.CompileError, true),
        ("문법 오류", "return n * 2;", "return n * ;", ResultCodes.CompileError, true),
        ("닫지 않은 중괄호", "return n * 2;", "{ return n * 2;", ResultCodes.CompileError, true),
        ("람다 수정", "x => x + n", "x => x - n", ResultCodes.FullCompileRequired, false),
        ("람다 추가", "return n * 2;", "{ Func<int, int> f = x => x; return f(n); }", ResultCodes.FullCompileRequired, false),
        ("async 본문", "await Task.Yield(); return 1;", "await Task.Yield(); return 2;", ResultCodes.FullCompileRequired, false),
        ("iterator 본문", "yield return 2;", "yield return 3;", ResultCodes.FullCompileRequired, false),
        ("out 매개변수 메서드", "value = 4;", "value = 5;", ResultCodes.FullCompileRequired, false),
        ("필드 추가", "        int _speed =", "        int _added; int _speed =", ResultCodes.Patchable, true),
        ("private 메서드 추가와 호출", "public int Step(int n) { if (n > 2) return n * 2;", "int Added(int k) { return k + _speed; } public int Step(int n) { if (n > 2) return Added(n);", ResultCodes.Patchable, true),
        ("다른 부분 클래스가 없는 타입에 private 메서드 추가", "public int Get() { return _p._speed + _n; }", "public int Get() { return Extra() + _n; } int Extra() { return _p._speed; }", ResultCodes.Patchable, true),
        ("이름이 겹치지 않는 public 메서드 추가", "        public int Speed =>", "        public int Fresh() { return 1; } public int Speed =>", ResultCodes.Patchable, true),
        ("계산 프로퍼티 추가", "        public int Speed =>", "        public int Doubled => _speed * 2; public int Speed =>", ResultCodes.Patchable, true),
        ("정적 메서드를 델리게이트로", "Func<int, int> f = x => x + n; return f(2); }", "Func<int, int> f = x => x + n; return f(2); } static int Double(int v) { return v * 2; } public Func<int, int> Pick() { return Double; }", ResultCodes.Patchable, true),
        ("매개변수 추가", "string Tag([", "string Tag(int pad = 0, [", ResultCodes.Patchable, true),
        ("async 메서드가 부르는 메서드의 매개변수 추가", "public int Step(int n) {", "public int Step(int n, int extra = 0) {", ResultCodes.FullCompileRequired, false),
        ("private 메서드 이름 변경", "who + Tag(); } }\n        string Tag(", "who + Label(); } }\n        string Label(", ResultCodes.Patchable, true),
        ("접근 수준 변경", "        string Tag(", "        internal string Tag(", ResultCodes.Patchable, true),
        ("람다가 든 메서드의 순서 바꾸기", "        public int Speed => _speed + 1;\n        public int Step(int n) { if (n > 2) return n * 2; return n + _speed; }", "        public int Step(int n) { if (n > 2) return n * 2; return n + _speed; }\n        public int Speed => _speed + 1;", ResultCodes.Patchable, true),
        ("다른 파일이 쓰는 이름의 overload 추가", "        public int Step(", "        public int Step(long n) { return 1; } public int Step(", ResultCodes.Patchable, false),
        ("새 메서드에 람다", "        public int Speed =>", "        public int WithNew() { Func<int, int> g = x => x; return g(1); } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("override 추가", "        public int Speed =>", "        public override string ToString() { return \"p\"; } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("virtual 메서드 추가", "        public int Speed =>", "        public virtual int Virt() { return 1; } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("static으로 변경", "        string Tag(", "        static string Tag(", ResultCodes.Patchable, true),
        ("제네릭 메서드 추가", "        public int Speed =>", "        public T Echo<T>(T v) { return v; } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("자동 프로퍼티 추가", "        public int Speed =>", "        public int Auto { get; set; } public int Speed =>", ResultCodes.Patchable, true),
        ("런타임이 attribute로 찾는 메서드 추가", "        public int Speed =>", "        [System.Runtime.Serialization.OnDeserialized] void Loaded(System.Runtime.Serialization.StreamingContext c) { } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("생성자 추가", "        public int Speed =>", "        public Player(string s) : this() { } public int Speed =>", ResultCodes.FullCompileRequired, false),
        ("필드 초기값", "_n = 7;", "_n = 8;", ResultCodes.FullCompileRequired, false),
        ("쓰는 곳이 없는 const의 값 변경", "Max = 3;", "Max = 4;", ResultCodes.Patchable, true),
        ("다른 파일이 쓰는 멤버의 이름 변경", "public int Step(", "public int Move(", ResultCodes.CompileError, false),
        ("using만 바꿔 다른 파일 생성자에 든 초기값이 달라짐", "Limits = Sample.Small;", "Limits = Sample.Large;", ResultCodes.FullCompileRequired, false),
    };

    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "hot-reload-bodies-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Assets"));
        try
        {
            File.WriteAllText(Path.Combine(root, "Assets/A.cs"), A);
            File.WriteAllText(Path.Combine(root, "Assets/B.cs"), B.Replace("using System.Linq;", "using System.Linq;\nusing System.Threading.Tasks;"));
            string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
            var references = new[] { "System.Private.CoreLib", "System.Runtime", "System.Collections", "System.Linq" }.Select(n => $"-r:\"{Path.Combine(runtime, n + ".dll")}\"");
            File.WriteAllLines(Path.Combine(root, "Sample.rsp"), new[] { "-target:library", "-out:\"Sample.dll\"", "-langversion:9.0", "-optimize-", "-debug:portable", "-deterministic", "-nostdlib+" }.Concat(references).Concat(new[] { "\"Assets/A.cs\"", "\"Assets/B.cs\"" }));
            var input = new AssemblyInput { Name = "Sample", RspPath = "Sample.rsp", SourceFiles = new() { "Assets/A.cs", "Assets/B.cs" }, LoadedDllPath = "Sample.dll" };
            var built = UnityCompileContext.Create(input, root, null).Compile(p => File.ReadAllBytes(Path.Combine(root, p)), default);
            if (!built.Success) throw new InvalidOperationException("시험 소스 컴파일 실패: " + built.Errors[0].Message + " " + built.Errors[0].Line);
            File.WriteAllBytes(Path.Combine(root, "Sample.dll"), built.Pe);
            using (var m = ModuleDefinition.ReadModule(new MemoryStream(built.Pe))) input.LoadedMvid = m.Mvid.ToString();

            // 예열과 첫 저장이 같은 트리를 동시에 쓴다. 나중에 채워지는 값이 남아 있으면 드물게 컴파일이 실패한다.
            var hashAlgorithm = typeof(Microsoft.CodeAnalysis.SyntaxTree).GetField("_lazyHashAlgorithm", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var skeleton = (Microsoft.CodeAnalysis.Compilation)typeof(BodyCompiler).GetField("_skeleton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(new BodyCompiler(UnityCompileContext.Create(input, root, null), built.Trees, ShapeModel.Build(ModuleDefinition.ReadModule(new MemoryStream(built.Pe)))))!;
            foreach (var tree in built.Trees.Concat(skeleton.SyntaxTrees))
                if (hashAlgorithm.GetValue(tree)!.ToString() == "None") throw new InvalidOperationException("디버그 정보가 확정되지 않은 트리: " + tree.FilePath);
            Console.WriteLine("PASS: 함께 쓰는 트리의 디버그 정보는 미리 확정한다");

            var analyzer = new Analyzer(_ => { });
            var baseline = analyzer.PrepareBaseline(new WorkerRequest
            {
                ProjectRoot = root, Assemblies = new() { input }, AllowedAssemblies = new() { "Sample" },
                AllowedMethods = new() { WorkerProtocol.AllMethods }, RequireNoInlining = false,
            }, default);
            Equal(ResultCodes.Ok, baseline.ResultCode, "기준선");
            OrdinalsMatchGeneratedNames(built);

            var failures = new List<string>();
            foreach (var c in s_cases)
            {
                try
                {
                    if (A.Split(c.from).Length != 2) throw new InvalidOperationException(c.name + ": 바꿀 글자가 한 번만 나와야 함");
                    var request = new WorkerRequest { Overrides = new() { ["Assets/A.cs"] = A.Replace(c.from, c.to) } };
                    analyzer.CompileBodiesOnly = true;
                    var fast = analyzer.Analyze(request, default);
                    analyzer.CompileBodiesOnly = false;
                    var full = analyzer.Analyze(request, default);
                    Equal(Describe(full), Describe(fast), c.name + ": 두 경로의 판정");
                    Equal(c.outcome, fast.Outcome, c.name + ": 판정 " + string.Join(" / ", fast.Diagnostics.Select(d => d.Message)));
                    Equal(c.fast, !fast.TimingsMs.ContainsKey("compile:Sample"), c.name + ": 빠른 경로로 끝남");
                    Console.WriteLine($"PASS: {c.name} → {fast.Outcome}, 메서드 {fast.ChangedTargets.Count}개");
                }
                catch (InvalidOperationException e) { failures.Add(e.Message); }
            }
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n\n", failures));
            Console.WriteLine($"본문만 컴파일 회귀 검사 {s_cases.Length + 2}/{s_cases.Length + 2} 통과");
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>생성 이름의 번호가 GetMembers()에서의 순서라는 가정을 실제 컴파일 결과로 확인한다.</summary>
    static void OrdinalsMatchGeneratedNames(UnityCompileContext.CompileResult built)
    {
        int seen = 0;
        using var module = ModuleDefinition.ReadModule(new MemoryStream(built.Pe));
        foreach (var type in module.Types.Where(t => !t.Name.Contains('<')))
            foreach (var name in type.NestedTypes.Where(n => n.Name.Contains('<')).SelectMany(n => n.Methods.Select(m => m.Name).Append(n.Name)).Concat(type.Methods.Select(m => m.Name)))
            {
                var match = System.Text.RegularExpressions.Regex.Match(name, @"^<([^<>]+)>(?:b__(\d+)_\d+|d__(\d+)|g__\w+\|(\d+)_\d+)$");
                if (!match.Success) continue;
                int ordinal = int.Parse(match.Groups.Cast<System.Text.RegularExpressions.Group>().Skip(2).First(g => g.Success).Value);
                Equal(match.Groups[1].Value, built.Compilation.Assembly.GetTypeByMetadataName(type.FullName)!.GetMembers()[ordinal].MetadataName, "생성 이름의 번호: " + name);
                seen++;
            }
        if (seen < 5) throw new InvalidOperationException("생성 이름을 충분히 확인하지 못함: " + seen);
        Console.WriteLine($"PASS: 생성 이름의 번호는 멤버 순서와 같다({seen}개)");
    }

    static string Describe(WorkerResponse r) => JsonConvert.SerializeObject(new
    {
        r.ResultCode, r.Outcome, Changed = r.ChangedTargets.OrderBy(t => t.MethodKey, StringComparer.Ordinal),
        Diagnostics = r.Diagnostics.OrderBy(d => d.Code + d.MethodKey + d.Message + d.Line, StringComparer.Ordinal),
    }, Formatting.Indented);

    static void Equal<T>(T expected, T actual, string what)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"{what}\n기대: {expected}\n실제: {actual}");
    }
}
