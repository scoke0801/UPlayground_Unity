using Newtonsoft.Json;
using UPlayGround.HotReload.Protocol;
using UPlayGround.HotReload.Worker;

/// <summary>필드를 더하고 빼고 고친 저장의 판정과 새 필드의 초기값. 빠른 경로와 전체 컴파일의 결과가 글자까지 같은지도 확인한다.</summary>
static class AddedFieldTests
{
    const string Unit = @"using System;
using System.Collections.Generic;
using UnityEngine;
namespace Sample
{
    public struct Pair { public int X; public int Y; public Pair(int x, int y) { X = x; Y = y; } }
    public enum Mode { Off, On }
    public class Named : PropertyAttribute { }
    public class Scanned : Attribute { }
    public class Box<T> { public T Value; }
    public static class Tune { public const int Shared = 3; internal const int Local = 4; const int Hidden = 5; public static int Get() { return Hidden; } }
    public partial class Unit
    {
        int _hp = 10;
        readonly List<int> _items = new List<int> { 1 };
        static readonly int s_max = 100;
        [SerializeField] float _speed = 1.5f;
        public int Open = 2;
        public int Free;
        public int Hit(int n) { return _hp - n; }
        public int Max() { return s_max; }
        public Func<int> Later() { return () => _hp; }
    }
    public class Plain { public int Get() { return 1; } }
    public class Started { static int s_first = 1; static Started() { s_first += Tune.Get(); } public static int Get() { return s_first; } }
}
namespace UnityEngine
{
    public class PropertyAttribute : System.Attribute { }
    public class SerializeField : System.Attribute { }
    public class RangeAttribute : PropertyAttribute { public RangeAttribute(float a, float b) { } }
}";
    const string UnitMore = @"namespace Sample
{
    public partial class Unit
    {
        int _more = Tune.Local;
        public Unit() { _hp += 1; }
        public Unit(int hp) { _hp = hp; }
        public Unit(string s) : this(3) { }
        public int More() { return _more; }
    }
}";
    const string App = "namespace Sample { public class Caller { public int Call(Unit u) { return u.Open + Tune.Shared; } public int Calm() { return 5; } } }";

    const string At = "        public int Hit(int n) { return _hp - n; }";
    static string Add(string field, string use = "_hp - n") => $"        {field}\n        public int Hit(int n) {{ return {use}; }}";
    const string PlainAt = "public class Plain { public int Get() { return 1; }";

    // (이름, 바꿀 글자, 새 글자, 기대 판정, 빠른 경로로 끝나야 하는지, 바뀐 메서드 수, 새 필드의 초기값 본문 또는 거부 이유)
    static readonly (string name, string from, string to, string outcome, bool fast, int methods, string[] expect)[] s_cases =
    {
        ("초기값이 있는 필드", At, Add("int _boost = 5;", "_hp - n + _boost"), ResultCodes.Patchable, true, 1, new[] { "_boost = ldc.i4:5 ret" }),
        ("초기값이 없는 필드", At, Add("int _boost;", "_boost++"), ResultCodes.Patchable, true, 1, new[] { "_boost = ldloc ret" }),
        ("한 줄에 여러 필드", At, Add("int _a = 1, _b, _c = 3;", "_a + _b + _c"), ResultCodes.Patchable, true, 1, new[] { "_a = ldc.i4:1 ret", "_b = ldloc ret", "_c = ldc.i4:3 ret" }),
        ("= default", At, Add("Pair _p = default(Pair);", "_p.X"), ResultCodes.Patchable, true, 1, new[] { "_p = ldloc ret" }),
        ("구조체를 지역 변수에서 조립하는 초기값", At, Add("Pair _p = new Pair { X = 1, Y = 2 };", "_p.X"), ResultCodes.Patchable, true, 1, new[] { "_p = ldloca initobj ldloca ldc.i4:1 stfld ldloca ldc.i4:2 stfld ldloc ret" }),
        ("구조체 정적 필드", At, Add("static Pair s_p = new Pair { X = 1 }; static Pair s_q = new Pair(3, 4);", "s_p.X + s_q.Y"), ResultCodes.Patchable, true, 1, new[] { "s_p = ldloca initobj ldloca ldc.i4:1 stfld ldloc ret", "s_q = ldc.i4:3 ldc.i4:4 newobj ret" }),
        ("컬렉션 초기값", At, Add("List<int> _list = new List<int> { 7 };", "_list.Count"), ResultCodes.Patchable, true, 1, new[] { "_list = newobj dup ldc.i4:7 callvirt nop ret" }),
        ("상수 배열 초기값", At, Add("int[] _curve = { 1, 2, 3, 4 };", "_curve[n]"), ResultCodes.Patchable, true, 1, new[] { "_curve = ldc.i4:4 newarr dup ldstr call ret" }),
        ("조건식 초기값", At, Add("int _pick = Tune.Get() > 3 ? 1 : 2; static int s_pick = Tune.Get() > 3 ? 1 : 2;", "_pick + s_pick"), ResultCodes.Patchable, true, 1, new[] { "_pick = call ldc.i4:3 bgt ldc.i4:2 br ldc.i4:1 ret", "s_pick = call ldc.i4:3 bgt ldc.i4:2 br ldc.i4:1 ret" }),
        ("정적 생성자가 없던 타입의 정적 필드", PlainAt, "public class Plain { static int s_n = 4; public int Get() { return s_n; }", ResultCodes.Patchable, true, 1, new[] { "s_n = ldc.i4:4 ret" }),
        ("직접 쓴 정적 생성자가 있는 타입", "public static int Get() { return s_first; }", "static int s_second = 9; public static int Get() { return s_first + s_second; }", ResultCodes.Patchable, true, 1, new[] { "s_second = ldc.i4:9 ret" }),
        ("새 필드끼리, 새 메서드와 함께", At, Add("static int s_seed = 2; int _roll = Make(); static int Make() { return s_seed * 3; }", "_roll"), ResultCodes.Patchable, true, 2, new[] { "_roll = call+ ret", "s_seed = ldc.i4:2 ret" }),
        ("자동 프로퍼티", At, Add("public int Shield { get; private set; } = 8;", "Shield += n"), ResultCodes.Patchable, true, 3, new[] { "<Shield>k__BackingField = ldc.i4:8 ret" }),
        ("인스펙터에 보일 자동 프로퍼티", At, Add("[field: SerializeField] public int Shield { get; private set; }", "Shield"), ResultCodes.Patchable, true, 3, new[] { "<Shield>k__BackingField = ldloc ret" }),
        ("event", At, Add("public event Action Hurt;", "Fire(n)") + " int Fire(int n) { Hurt?.Invoke(); return n; }", ResultCodes.Patchable, true, 4, new[] { "Hurt = ldloc ret" }),
        ("인스펙터용 attribute", At, Add("[SerializeField, Range(0f, 1f), Named] float _rate = 0.5f;", "(int)_rate"), ResultCodes.Patchable, true, 1, new[] { "_rate = ldc.r4 ret" }),
        ("struct의 정적 필드", "public Pair(int x, int y) { X = x; Y = y; }", "public Pair(int x, int y) { X = x; Y = y; } public static int Count = 1;", ResultCodes.Patchable, true, 0, new[] { "Count = ldc.i4:1 ret" }),
        ("이름 변경은 새 필드로 시작", "_items = new", "_things = new", ResultCodes.Patchable, true, 0, new[] { "_things = newobj dup ldc.i4:1 callvirt nop ret" }),
        ("형식 변경은 새 필드로 시작", "public int Free;", "public float Free = 2f;", ResultCodes.Patchable, true, 0, new[] { "Free = ldc.r4 ret" }),
        ("정적으로 변경", "public int Free;", "public static int Free = 6;", ResultCodes.Patchable, true, 0, new[] { "Free = ldc.i4:6 ret" }),
        ("필드 삭제", "        public int Free;\n", "", ResultCodes.Patchable, true, 0, new string[0]),
        ("초기값이 있는 필드 삭제", "        [SerializeField] float _speed = 1.5f;\n", "", ResultCodes.Patchable, true, 0, new string[0]),
        ("필드 순서 바꾸기", "        int _hp = 10;\n        readonly List<int> _items = new List<int> { 1 };", "        readonly List<int> _items = new List<int> { 1 };\n        int _hp = 10;", ResultCodes.Patchable, true, 0, new string[0]),
        ("접근 수준과 인스펙터 attribute만 변경", "        public int Free;", "        [Range(0f, 1f)] protected int Free;", ResultCodes.Patchable, true, 0, new string[0]),
        ("const 추가", At, Add("const int Bonus = 7;", "_hp - n + Bonus"), ResultCodes.Patchable, true, 1, new string[0]),
        ("이 파일에서만 쓰는 const의 값 변경", "const int Hidden = 5;", "const int Hidden = 6;", ResultCodes.Patchable, true, 1, new string[0]),

        ("다른 파일의 초기값이 쓰는 const의 값 변경", "internal const int Local = 4;", "internal const int Local = 5;", ResultCodes.FullCompileRequired, false, 0, new[] { "초기값이 바뀜: Sample.Unit::_more" }),
        ("다른 어셈블리가 쓰는 const의 값 변경", "public const int Shared = 3;", "public const int Shared = 4;", ResultCodes.FullCompileRequired, false, 0, new[] { "App이 같은 이름을 쓰고 있어" }),
        ("다른 어셈블리가 쓰는 필드의 형식 변경", "public int Open = 2;", "public float Open = 2;", ResultCodes.FullCompileRequired, false, 0, new[] { "App이 쓰고 있는 필드" }),
        ("이미 있던 필드의 초기값 변경", "int _hp = 10;", "int _hp = 20;", ResultCodes.FullCompileRequired, false, 0, new[] { "초기값이 바뀜: Sample.Unit::_hp" }),
        ("static readonly 해제", "static readonly int s_max", "static int s_max", ResultCodes.FullCompileRequired, false, 0, new[] { "상수로 굳혔을" }),
        ("struct의 인스턴스 필드", "public int Y; public Pair(int x, int y) { X = x; Y = y; }", "public int Y; public int Z; public Pair(int x, int y) { X = x; Y = y; Z = 0; }", ResultCodes.FullCompileRequired, false, 0, new[] { "struct는" }),
        ("제네릭 타입의 필드", "public T Value;", "public T Value; public int Count;", ResultCodes.FullCompileRequired, false, 0, new[] { "제네릭 타입" }),
        ("enum 값 추가", "Off, On", "Off, On, Auto", ResultCodes.FullCompileRequired, false, 0, new[] { "enum" }),
        ("enum 값 변경", "Off, On", "Off, On = 5", ResultCodes.FullCompileRequired, false, 0, new[] { "enum" }),
        ("volatile 필드", At, Add("volatile int _flag;"), ResultCodes.FullCompileRequired, false, 0, new[] { "volatile" }),
        ("ThreadStatic 필드", At, Add("[ThreadStatic] static int s_each;"), ResultCodes.FullCompileRequired, false, 0, new[] { "ThreadStatic" }),
        ("코드가 찾아 읽는 attribute", At, Add("[Scanned] int _found;"), ResultCodes.FullCompileRequired, false, 0, new[] { "[Scanned]를 읽는 코드" }),
        ("초기값에 람다", At, Add("Func<int> _make = () => 3;", "_make()"), ResultCodes.FullCompileRequired, false, 0, new[] { "람다 등" }),
        ("람다 안에서 새 필드 사용", "        public Func<int> Later() { return () => _hp; }", "        int _late = 1; public Func<int> Later() { return () => _hp + _late; }", ResultCodes.FullCompileRequired, false, 0, new[] { "컴파일러 생성 코드" }),
        ("정적 생성자에서 새 필드에 대입", "static Started() { s_first += Tune.Get(); }", "static int s_second; static Started() { s_first += Tune.Get(); s_second = 1; }", ResultCodes.FullCompileRequired, false, 0, new[] { "생성자 본문이 바뀜" }),
        ("자동 프로퍼티를 가상으로", At, Add("public virtual int Shield { get; set; }"), ResultCodes.FullCompileRequired, false, 0, new[] { "호출 표" }),
    };

    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "hot-reload-fields-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var lib = CrossAssemblyTests.Build(root, "Lib", Unit, new string[0], UnitMore);
            var app = CrossAssemblyTests.Build(root, "App", App, new[] { "Lib" });
            var analyzer = new Analyzer(_ => { });
            var baseline = analyzer.PrepareBaseline(new WorkerRequest
            {
                ProjectRoot = root, Assemblies = new() { lib, app }, AllowedAssemblies = new() { "Lib", "App" },
                AllowedMethods = new() { WorkerProtocol.AllMethods }, RequireNoInlining = false,
            }, default);
            if (baseline.ResultCode != ResultCodes.Ok) throw new InvalidOperationException("기준선: " + baseline.ResultCode);

            var failures = new List<string>();
            int count = 0;
            void Check(string name, Dictionary<string, string> overrides, string outcome, bool? fast, int methods, string[] expect)
            {
                count++;
                try
                {
                    analyzer.CompileBodiesOnly = true;
                    var quick = analyzer.Analyze(new WorkerRequest { Overrides = overrides }, default);
                    analyzer.CompileBodiesOnly = false;
                    var full = analyzer.Analyze(new WorkerRequest { Overrides = overrides }, default);
                    string reasons = string.Join(" / ", quick.Diagnostics.Select(d => d.Message));
                    Equal(CrossAssemblyTests.Describe(full), CrossAssemblyTests.Describe(quick), name + ": 두 경로의 판정");
                    Equal(outcome, quick.Outcome, name + ": 판정 " + reasons);
                    if (fast != null) Equal(fast, !quick.TimingsMs.ContainsKey("compile:Lib"), name + ": 빠른 경로로 끝남");
                    Equal(methods, quick.ChangedTargets.Count(t => !MemberRef.IsFieldKey(t.MethodKey)), name + ": 바뀐 메서드 수 " + string.Join(", ", quick.ChangedTargets.Select(t => t.MethodKey)));
                    if (outcome == ResultCodes.Patchable)
                        Equal(string.Join("\n", expect), string.Join("\n", quick.ChangedTargets.Where(t => MemberRef.IsFieldKey(t.MethodKey)).Select(Show).OrderBy(s => s, StringComparer.Ordinal)), name + ": 초기값");
                    else if (!expect.All(reasons.Contains)) throw new InvalidOperationException($"{name}: 이유에 '{string.Join("', '", expect)}'이 없음: {reasons}");
                    Console.WriteLine($"PASS: {name} → {quick.Outcome}");
                }
                catch (InvalidOperationException e) { failures.Add(e.Message); }
            }

            foreach (var c in s_cases)
                Check(c.name, new() { ["Lib.cs"] = CrossAssemblyTests.Replace(Unit, c.from, c.to) }, c.outcome, c.fast, c.methods, c.expect);
            Check("부분 클래스의 다른 파일에 더한 필드", new() { ["Lib2.cs"] = CrossAssemblyTests.Replace(UnitMore, "public int More() { return _more; }", "int _extra = 6; public int More() { return _more + _extra; }") }, ResultCodes.Patchable, true, 1, new[] { "_extra = ldc.i4:6 ret" });
            Check("생성자에서 새 필드에 대입", new() { ["Lib2.cs"] = CrossAssemblyTests.Replace(UnitMore, "public Unit() { _hp += 1; }", "int _extra; public Unit() { _hp += 1; _extra = 2; }") }, ResultCodes.FullCompileRequired, false, 0, new[] { "생성자 본문이 바뀜" });
            Check("다른 어셈블리에서 새 필드 사용", new() { ["Lib.cs"] = CrossAssemblyTests.Replace(Unit, "public int Free;", "public int Free; public int Fresh = 3;"), ["App.cs"] = CrossAssemblyTests.Replace(App, "return 5;", "return new Unit().Fresh;") }, ResultCodes.Patchable, true, 1, new[] { "Fresh = ldc.i4:3 ret" });
            Check("const를 쓰는 어셈블리를 함께 고침", new() { ["Lib.cs"] = CrossAssemblyTests.Replace(Unit, "Shared = 3;", "Shared = 4;"), ["App.cs"] = CrossAssemblyTests.Replace(App, "return 5;", "return 6;") }, ResultCodes.Patchable, true, 2, new string[0]);

            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n\n", failures));
            Console.WriteLine($"필드 변경 회귀 검사 {count}/{count} 통과");
        }
        finally { Directory.Delete(root, true); }
    }

    static string Show(MethodBodyIr ir) => ir.Method.Name + " = " + string.Join(" ", ir.Instructions.Select(i => i.Op + (i.OperandKind == IrInstruction.OpInt ? ":" + i.Value : "") + (i.Member?.AddedKey != null ? "+" : "")));

    static void Equal<T>(T expected, T actual, string what)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"{what}\n기대: {expected}\n실제: {actual}");
    }
}
