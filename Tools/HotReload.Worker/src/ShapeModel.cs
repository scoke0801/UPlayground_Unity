using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;
using UPlayGround.HotReload.Protocol;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 어셈블리의 런타임 표면(타입·필드·메서드 시그니처·attribute·const·초기값·리소스)과 메서드 본문 지문.
    /// 표면 차이는 본문 교체로 표현할 수 없으므로 전체 배치 거부 사유가 된다.
    /// </summary>
    public sealed class ShapeModel
    {
        public readonly SortedDictionary<string, string> Surface = new(StringComparer.Ordinal);
        public readonly Dictionary<string, string> BodyFingerprints = new(StringComparer.Ordinal);
        public readonly Dictionary<string, MethodDefinition> Methods = new(StringComparer.Ordinal);
        /// <summary>표면 키("F:…") → 필드.</summary>
        public readonly Dictionary<string, FieldDefinition> Fields = new(StringComparer.Ordinal);
        /// <summary>생성자와 정적 생성자. 본문을 생략하고 컴파일한 생성자도 필드 초기값은 들어 있어 함께 담는다. 컴파일러가 만든 타입은 뺀다.</summary>
        public readonly Dictionary<string, ConstructorShape> Constructors = new(StringComparer.Ordinal);

        /// <summary>비교에 쓰는 지문만 남긴다. Cecil 모듈과 본문을 붙잡지 않는다.</summary>
        public void KeepFingerprintsOnly()
        {
            Methods.Clear();
            Fields.Clear();
            foreach (var c in Constructors.Values)
                foreach (var field in c.Values.Keys.ToList()) c.Values[field] = new MethodBodyIr { Fingerprint = c.Values[field].Fingerprint };
        }

        /// <summary>bodyFilter를 주면 해당 MethodKey의 본문 지문만 계산한다(표면은 항상 전체).</summary>
        /// <param name="typeFilter">주면 통과한 최상위 타입과 그 중첩 타입만 담는다. 어셈블리 attribute와 리소스는 빠진다.</param>
        /// <param name="omitted">본문을 생략하고 컴파일한 메서드. 생성자가 아니면 담지 않는다.</param>
        public static ShapeModel Build(ModuleDefinition module, Func<string, bool> bodyFilter = null, Func<TypeDefinition, bool> typeFilter = null, Func<MethodDefinition, bool> omitted = null)
        {
            var s = new ShapeModel();
            if (typeFilter == null)
            {
                foreach (var a in module.Assembly.CustomAttributes) s.Surface["A:" + Attr(a)] = "";
                foreach (var r in module.Resources)
                    s.Surface["R:" + r.Name] = r is EmbeddedResource er ? Hash(er.GetResourceData()) : r.ResourceType.ToString();
            }

            foreach (var t in AllTypes(typeFilter == null ? module.Types : module.Types.Where(typeFilter)))
            {
                // 상수 배열의 데이터와 그 크기를 나타내는 타입. 쓰는 본문을 데이터 내용으로 비교하므로(IlExtractor) 표면으로 보지 않는다.
                bool data = IlExtractor.IsArrayData(t);
                if (data && t.IsNested) continue;
                string tn = t.FullName;
                if (!data) s.Surface["T:" + tn] = $"{t.Attributes}|base={t.BaseType?.FullName}|gp={t.GenericParameters.Count}|if={string.Join(",", t.Interfaces.Select(i => i.InterfaceType.FullName).OrderBy(x => x))}|ca={Attrs(t.CustomAttributes)}|layout={t.PackingSize},{t.ClassSize}";
                foreach (var f in data ? Enumerable.Empty<FieldDefinition>() : t.Fields)
                {
                    // Analyzer가 되읽는 형식이다(FieldShape).
                    string key = $"F:{tn}::{f.Name}";
                    s.Surface[key] = string.Join("\n", (int)f.Attributes, f.FieldType.FullName, $"init={(f.InitialValue?.Length > 0 ? Hash(f.InitialValue) : "-")}|off={f.Offset}", Attrs(f.CustomAttributes),
                        f.HasConstant ? "const=" + Convert.ToString(f.Constant, System.Globalization.CultureInfo.InvariantCulture) : "-");
                    s.Fields[key] = f;
                }
                foreach (var p in t.Properties)
                    s.Surface[$"P:{tn}::{p.Name}({string.Join(",", p.Parameters.Select(x => x.ParameterType.FullName))})"] = $"{p.PropertyType.FullName}|get={p.GetMethod?.Name}|set={p.SetMethod?.Name}|ca={Attrs(p.CustomAttributes)}";
                foreach (var e in t.Events)
                    s.Surface[$"E:{tn}::{e.Name}"] = $"{e.EventType.FullName}|ca={Attrs(e.CustomAttributes)}";
                foreach (var m in t.Methods)
                {
                    string key = IlExtractor.MethodKey(m);
                    bool skip = omitted != null && omitted(m);
                    if (m.IsConstructor && m.HasBody && !tn.Contains('<')) s.Constructors[key] = ConstructorShape.Build(m, BodyFingerprint(m));
                    if (skip) continue;
                    s.Methods[key] = m;
                    s.Surface["M:" + key] = $"{m.Attributes}|{m.ImplAttributes}|ca={Attrs(m.CustomAttributes)}|ret={Attrs(m.MethodReturnType.CustomAttributes)}|p={string.Join(";", m.Parameters.Select(p => $"{p.Name}:{p.Attributes}:{(p.HasConstant ? Convert.ToString(p.Constant, System.Globalization.CultureInfo.InvariantCulture) : "-")}:{Attrs(p.CustomAttributes)}"))}|ovr={string.Join(",", m.Overrides.Select(o => o.FullName))}";
                    if (m.HasBody && (bodyFilter == null || bodyFilter(key))) s.BodyFingerprints[key] = BodyFingerprint(m);
                }
            }
            return s;
        }

        /// <summary>v1 IR로 표현 가능한 본문은 IR 지문, 아니면 Cecil 문자열 기반 변경 감지용 지문을 쓴다.</summary>
        static string BodyFingerprint(MethodDefinition m)
        {
            try { return IlExtractor.Extract(m).Fingerprint; }
            catch (UnsupportedException)
            {
                var sb = new StringBuilder("raw|");
                foreach (var v in m.Body.Variables) sb.Append(v.VariableType.FullName).Append(';');
                foreach (var i in m.Body.Instructions) sb.Append(i.OpCode.Name).Append(' ').Append(OperandText(i.Operand)).Append('\n');
                foreach (var h in m.Body.ExceptionHandlers) sb.Append(h.HandlerType).Append(h.CatchType?.FullName).Append(';');
                return "raw:" + Hash(Encoding.UTF8.GetBytes(sb.ToString()));
            }
        }

        static string OperandText(object o) => o switch
        {
            null => "",
            Mono.Cecil.Cil.Instruction i => "IL_" + i.Offset,
            Mono.Cecil.Cil.Instruction[] a => string.Join(",", a.Select(x => "IL_" + x.Offset)),
            MemberReference mr => mr.FullName,
            _ => Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture),
        };

        static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> roots)
        {
            var stack = new Stack<TypeDefinition>(roots);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                yield return t;
                foreach (var n in t.NestedTypes) stack.Push(n);
            }
        }

        static string Attrs(IEnumerable<CustomAttribute> attrs) => string.Join(",", attrs.Select(Attr).OrderBy(x => x, StringComparer.Ordinal));
        // 상태 머신 attribute에는 생성 타입의 이름이 들어 있다. GeneratedNames가 맞춘 이름으로 비교하도록 blob 대신 타입을 읽는다.
        static string Attr(CustomAttribute a) => a.Constructor.FullName + "#" + (IsStateMachine(a) ? ((TypeReference)a.ConstructorArguments[0].Value).FullName : Convert.ToHexString(a.GetBlob()));
        public static bool IsStateMachine(CustomAttribute a) => a.AttributeType.Name.EndsWith("StateMachineAttribute", StringComparison.Ordinal);
        public static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    }
}
