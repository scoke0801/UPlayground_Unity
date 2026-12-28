using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Mono.Cecil;
using UPlayGround.HotReload.Protocol;
using Diagnostic = UPlayGround.HotReload.Protocol.Diagnostic;
using FieldAttributes = Mono.Cecil.FieldAttributes;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 필드를 더하고 뺀 변경의 판정. 로드된 타입의 크기는 바꿀 수 없으므로 새 필드의 값은 Editor가 객체마다 따로 보관한다.
    /// 여기서는 새 필드마다 초기값을 돌려주는 본문을 하나 만들어 새 메서드와 같은 길로 보낸다. 뺀 필드는 그대로 두면 된다.
    /// </summary>
    public sealed partial class Analyzer
    {
        const string BackingFieldSuffix = ">k__BackingField";

        /// <summary>표면 문자열에서 되읽은 필드 선언.</summary>
        readonly struct FieldShape
        {
            public readonly FieldAttributes Flags;
            public readonly string Type, Layout, Attributes, Const;

            public FieldShape(string surface)
            {
                var part = surface.Split('\n', 5);
                (Flags, Type, Layout, Attributes, Const) = ((FieldAttributes)int.Parse(part[0]), part[1], part[2], part[3], part[4]);
            }

            public bool IsStatic => (Flags & FieldAttributes.Static) != 0;
            public bool IsConst => (Flags & FieldAttributes.Literal) != 0;
            public bool IsPrivate => (Flags & FieldAttributes.FieldAccessMask) == FieldAttributes.Private;
            /// <summary>실행에 영향이 없는 지정(접근 수준, readonly, NonSerialized)을 뺀 나머지.</summary>
            public FieldAttributes Kind => Flags & ~(FieldAttributes.FieldAccessMask | FieldAttributes.InitOnly | FieldAttributes.NotSerialized);
        }

        /// <summary>받아들이면 (null, null).</summary>
        (string code, string why) DiffField(AssemblyState st, string key, string a, string b, ShapeModel after, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            int colon = key.IndexOf("::", StringComparison.Ordinal);
            string type = key.Substring(2, colon - 2).Replace('/', '+'), name = key.Substring(colon + 2);
            if (type.Contains('<')) return (ResultCodes.UnsupportedGeneratedCode, null);
            var old = a == null ? (FieldShape?)null : new FieldShape(a);
            var now = b == null ? (FieldShape?)null : new FieldShape(b);
            if (old is { } x && now is { } y && x.Type == y.Type && x.Kind == y.Kind) return ChangeField(st, type, name, x, y, compilation, changedAssemblies, outcome);

            // 형식이나 static 여부가 바뀐 필드는 옛 필드를 빼고 새 필드를 더한 것과 같다.
            if (old != null && RemoveField(st, type, name, old.Value, changedAssemblies, outcome) is { code: not null } refused) return refused;
            return now == null ? (null, null) : AddField(st, key, type, name, now.Value, after, compilation, changedAssemblies, outcome);
        }

        (string code, string why) ChangeField(AssemblyState st, string type, string name, FieldShape a, FieldShape b, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            if (a.Layout != b.Layout) return (ResultCodes.UnsupportedShapeChange, "필드의 위치나 초기 데이터가 바뀜");
            // JIT는 초기화가 끝난 static readonly 값을 상수로 굳힌다.
            if (a.IsStatic && (a.Flags & FieldAttributes.InitOnly) != 0 && (b.Flags & FieldAttributes.InitOnly) == 0) return (ResultCodes.UnsupportedShapeChange, "이미 실행된 코드가 static readonly 값을 상수로 굳혔을 수 있음");
            if (a.Attributes != b.Attributes && (ShapeChange.FieldAttribute(a.Attributes, compilation) ?? ShapeChange.FieldAttribute(b.Attributes, compilation)) is { } why) return (ResultCodes.UnsupportedShapeChange, why);
            return a.Const == b.Const ? (null, null) : ChangeConst(st, type, name, b.IsPrivate, changedAssemblies, outcome);
        }

        (string code, string why) RemoveField(AssemblyState st, string type, string name, FieldShape field, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            outcome.GoneFields.Add(ConstructorShape.FieldId(type, name));
            if (field.IsConst) return ChangeConst(st, type, name, field.IsPrivate, changedAssemblies, outcome);
            if (field.IsPrivate) return (null, null);
            outcome.AffectsCallers = true;
            string user = UsesOf(st).Find(ConstructorShape.FieldId(type, name), changedAssemblies);
            return user == null ? (null, null) : (ResultCodes.UnsupportedShapeChange, $"{user}이 쓰고 있는 필드");
        }

        /// <summary>const는 쓰는 곳에 값으로 들어간다. 이 어셈블리의 사용처는 본문 비교에서 드러나고, 고치지 않은 다른 어셈블리는 소스에서 이름을 찾는다.</summary>
        (string code, string why) ChangeConst(AssemblyState st, string type, string name, bool isPrivate, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            if (st.Bodies.Declarations.Assembly.GetTypeByMetadataName(type)?.TypeKind == TypeKind.Enum) return (ResultCodes.UnsupportedShapeChange, "이미 로드된 enum에는 값을 더하거나 고칠 수 없음");
            if (isPrivate) return (null, null);
            outcome.AffectsCallers = true;
            var user = _assemblies.FirstOrDefault(d => d != st && !changedAssemblies.Contains(d.Input.Name) && d.Ctx.DependsOn(st.Input.Name) && BodyCompiler.MentionedIn(d.Ctx.SourcePaths, name, _tracker.Current.Read));
            return user == null ? (null, null) : (ResultCodes.UnsupportedShapeChange, $"{user.Input.Name}이 같은 이름을 쓰고 있어 옛 const 값이 남을 수 있음");
        }

        (string code, string why) AddField(AssemblyState st, string key, string type, string name, FieldShape field, ShapeModel after, Compilation compilation, ISet<string> changedAssemblies, AssemblyOutcome outcome)
        {
            var f = after.Fields[key];
            if (!st.AllMethods && !st.AllowedMethods.Contains(type + "::*") && !st.AllowedMethods.Contains(type + "::" + name)) return (ResultCodes.TargetNotAllowlisted, "allowlist에 없는 타입");
            if (f.DeclaringType.IsEnum) return (ResultCodes.UnsupportedShapeChange, "이미 로드된 enum에는 값을 더하거나 고칠 수 없음");
            if (ShapeChange.FieldAttribute(field.Attributes, compilation) is { } attribute) return (ResultCodes.UnsupportedShapeChange, attribute);
            if (!field.IsConst)
            {
                for (var t = f.DeclaringType; t != null; t = t.DeclaringType)
                    if (t.HasGenericParameters) return (ResultCodes.UnsupportedShapeChange, "제네릭 타입의 필드");
                if (!f.IsStatic && f.DeclaringType.IsValueType) return (ResultCodes.UnsupportedShapeChange, "struct는 값이 복사되므로 새 필드를 따로 보관할 수 없음");
                if (!f.IsStatic && !f.DeclaringType.IsAutoLayout) return (ResultCodes.UnsupportedShapeChange, "메모리 배치를 지정한 타입의 필드");
                if (field.Type.Contains("modreq(")) return (ResultCodes.UnsupportedShapeChange, "volatile 필드");
            }
            if (!field.IsPrivate && HiddenUse(st, compilation.Assembly.GetTypeByMetadataName(type), name, compilation, changedAssemblies, outcome) is { } user)
                return (ResultCodes.UnsupportedShapeChange, $"{user}이 같은 이름의 멤버를 쓰고 있어 정상 컴파일하면 다른 것을 가리킬 수 있음");
            if (field.IsConst) return (null, null);

            MemberRef member;
            try { member = IlExtractor.ToMemberRef(f); }
            catch (UnsupportedException e) { return (e.Code, e.Message); }
            member.AddedKey = IlExtractor.CanonMember(member);
            outcome.Added[member.AddedKey] = name;
            outcome.NewFields[ConstructorShape.FieldId(type, name)] = member;
            return (null, null);
        }

        /// <summary>생성자가 더하거나 뺀 필드의 초기값에서만 달라졌는지 확인하고, 새 필드마다 초기값을 돌려주는 본문을 만든다.</summary>
        static void DiffConstructors(ShapeModel before, ShapeModel after, IReadOnlyDictionary<string, string> added, AssemblyOutcome outcome)
        {
            var none = new ConstructorShape { OnlyValues = true };
            foreach (var key in before.Constructors.Keys.Union(after.Constructors.Keys))
            {
                before.Constructors.TryGetValue(key, out var a);
                after.Constructors.TryGetValue(key, out var b);
                if (a?.Fingerprint == b?.Fingerprint) continue;
                if (a == null || b == null)
                {
                    // 정적 필드의 초기값이 처음 생기거나 모두 없어지면 정적 생성자가 통째로 생기거나 없어진다. 그 밖의 추가·삭제는 메서드 판정이 거부한다.
                    if (!IsStaticConstructor(key)) continue;
                    (a, b) = (a ?? none, b ?? none);
                }
                var x = a.Values.Where(v => !outcome.GoneFields.Contains(v.Key)).ToDictionary(v => v.Key, v => v.Value.Fingerprint);
                var y = b.Values.Where(v => !outcome.NewFields.ContainsKey(v.Key)).ToDictionary(v => v.Key, v => v.Value.Fingerprint);
                string changed = x.Keys.Union(y.Keys).FirstOrDefault(f => x.GetValueOrDefault(f) != y.GetValueOrDefault(f));
                string why = changed != null ? $"이미 있던 필드의 초기값이 바뀜: {changed}. 만들어 둔 객체에는 적용되지 않음"
                    : a.Rest != b.Rest && !(a.OnlyValues && b.OnlyValues) ? "생성자 본문이 바뀜. 만들어 둔 객체에는 다시 실행되지 않음" : null;
                if (why != null) outcome.Blocking.Add(new Diagnostic { Code = ResultCodes.UnsupportedShapeChange, MethodKey = key, Message = why });
            }

            foreach (var (id, field) in outcome.NewFields)
            {
                var value = after.Constructors.Values.Select(c => c.Values.GetValueOrDefault(id)).FirstOrDefault(v => v != null) ?? ConstructorShape.Default(field.FieldType);
                try
                {
                    if (IlExtractor.FindGeneratedReference(value) is { } generated) throw new UnsupportedException(ResultCodes.UnsupportedGeneratedCode, "초기값이 컴파일러 생성 코드(람다 등)를 포함: " + generated);
                    ShapeChange.LinkAdded(value, added);
                    value.Method = MemberRef.InitialValueOf(field);
                    value.MethodKey = field.AddedKey;
                    outcome.Changed.Add(value);
                }
                catch (UnsupportedException e) { outcome.Blocking.Add(new Diagnostic { Code = e.Code, MethodKey = field.AddedKey, Message = e.Message }); }
            }
        }

        static bool IsStaticConstructor(string methodKey) => methodKey.Contains("::.cctor(", StringComparison.Ordinal);
    }
}
