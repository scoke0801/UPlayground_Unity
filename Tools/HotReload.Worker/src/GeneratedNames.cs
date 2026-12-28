using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Mono.Cecil;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 컴파일러가 만든 이름(람다·로컬 함수·상태 머신)에는 소속 메서드가 타입 안에서 몇 번째 멤버인지가 들어 있다.
    /// 메서드를 넣거나 빼거나 옮기면 뒤따르는 번호가 모두 밀려, 고치지 않은 메서드까지 바뀐 것으로 보인다.
    /// 새 모듈의 번호를 기준선의 번호로 고쳐 써서 같은 멤버는 같은 이름을 갖게 한다. 새 멤버에는 기준선에 없는 번호를 준다.
    /// </summary>
    static class GeneratedNames
    {
        const int NewMemberBase = 100000;

        // <M>b__12_0 · <>9__12_0 · <>c__DisplayClass12_0 · <M>g__Local|12_0 · <M>d__12 · <>o__12 · <>c__12
        // 클로저 안의 <M>b__0처럼 숫자가 하나뿐인 람다는 멤버 번호가 없으므로 건드리지 않는다.
        static readonly Regex s_ordinal = new(@"(?<=>b__|>9__|DisplayClass|>g__[^|]*\|)\d+(?=_\d)|(?<=>d__|>o__|>c__)\d+", RegexOptions.Compiled);

        // 제네릭 타입 인자의 <는 항상 `2<처럼 개수 뒤에 온다. 그 밖의 <는 컴파일러가 만든 이름이다.
        static readonly Regex s_generated = new(@"(?<!`\d+)<", RegexOptions.Compiled);
        public static bool IsGeneratedKey(string surfaceKey) => s_generated.IsMatch(surfaceKey);

        /// <param name="topLevelTypes">바뀐 파일이 선언하는 최상위 타입. 나머지 타입은 멤버 구성이 같다.</param>
        public static void Align(ModuleDefinition module, Compilation before, Compilation after, IEnumerable<string> topLevelTypes)
        {
            var maps = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);
            var scope = new List<TypeDefinition>();
            foreach (var type in topLevelTypes.Distinct(StringComparer.Ordinal).Select(module.GetType).Where(t => t != null))
            {
                var all = WithNested(type).ToList();
                int known = maps.Count;
                foreach (var t in all.Where(t => !IsGenerated(t)))
                    if (OrdinalMap(before.Assembly.GetTypeByMetadataName(MetadataName(t)), after.Assembly.GetTypeByMetadataName(MetadataName(t))) is { } map) maps[t.FullName] = map;
                if (maps.Count > known) scope.AddRange(all);
            }
            if (scope.Count == 0) return;

            // Cecil은 본문과 attribute 인자를 처음 볼 때 이름으로 찾는다. 이름을 바꾸기 전에 모두 읽어 둔다.
            var renames = new Dictionary<MemberReference, string>(ReferenceEqualityComparer.Instance);
            void Plan(MemberReference r, TypeReference owner)
            {
                if (r.Name.Contains('<') && maps.TryGetValue(OrdinaryOwner(owner).FullName, out var map))
                    renames[r] = s_ordinal.Replace(r.Name, m => (map.TryGetValue(int.Parse(m.Value), out int old) ? old : int.Parse(m.Value)).ToString());
            }
            foreach (var t in scope)
            {
                if (IsGenerated(t)) Plan(t, t);
                foreach (var f in t.Fields) Plan(f, t);
                foreach (var m in t.Methods)
                {
                    Plan(m, t);
                    foreach (var a in m.CustomAttributes) if (ShapeModel.IsStateMachine(a)) _ = a.ConstructorArguments;
                    if (!m.HasBody) continue;
                    foreach (var i in m.Body.Instructions)
                    {
                        var r = i.Operand is GenericInstanceMethod g ? g.ElementMethod : i.Operand as MemberReference;
                        if (r is MethodReference or FieldReference && r is not IMemberDefinition) Plan(r, r.DeclaringType);
                    }
                }
            }
            foreach (var (r, name) in renames) r.Name = name;
        }

        /// <summary>새 번호 → 기준선 번호. 멤버 구성이 같으면 null.</summary>
        static Dictionary<int, int> OrdinalMap(INamedTypeSymbol before, INamedTypeSymbol after)
        {
            if (before == null || after == null) return null;
            // 람다 이름에 쓰는 번호는 GetMembers()에서의 순서다(Roslyn MethodCompiler).
            var o = before.GetMembers().Select(Key).ToList();
            var n = after.GetMembers().Select(Key).ToList();
            if (o.SequenceEqual(n)) return null;
            var old = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < o.Count; i++) old.TryAdd(o[i], i);
            return n.Select((key, i) => (key, i)).ToDictionary(x => x.i, x => old.TryGetValue(x.key, out int i) ? i : NewMemberBase + x.i);
        }

        static string Key(ISymbol s) => s.Kind + "|" + s.MetadataName + "|" + s switch
        {
            IMethodSymbol m => m.Arity + "|" + Types(m.Parameters) + "|" + Name(m.ReturnType),
            IPropertySymbol p => Types(p.Parameters) + "|" + Name(p.Type),
            _ => "",
        };

        static string Types(IEnumerable<IParameterSymbol> ps) => string.Join(",", ps.Select(p => p.RefKind + " " + Name(p.Type)));
        static string Name(ITypeSymbol t) => t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        static bool IsGenerated(TypeReference t) => t.Name.Contains('<');

        static TypeReference OrdinaryOwner(TypeReference t)
        {
            t = t.GetElementType();
            while (IsGenerated(t) && t.DeclaringType != null) t = t.DeclaringType;
            return t;
        }

        public static string MetadataName(TypeReference t) =>
            t.DeclaringType != null ? MetadataName(t.DeclaringType) + "+" + t.Name : string.IsNullOrEmpty(t.Namespace) ? t.Name : t.Namespace + "." + t.Name;

        static IEnumerable<TypeDefinition> WithNested(TypeDefinition t) => t.NestedTypes.SelectMany(WithNested).Prepend(t);
    }
}
