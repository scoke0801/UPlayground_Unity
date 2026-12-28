using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using UPlayGround.HotReload.Protocol;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 생성자를 필드 초기값과 나머지로 나눈 것. 컴파일러는 필드 초기값을 생성자의 맨 앞에 넣으므로 필드를 더하거나 빼면 생성자 본문도 바뀐다.
    /// 나누어 비교하면 초기값만 늘어난 생성자와 사용자가 고친 생성자를 구분할 수 있고, 초기값만 따로 실행할 수 있다.
    /// </summary>
    public sealed class ConstructorShape
    {
        /// <summary>본문 전체의 지문.</summary>
        public string Fingerprint;
        /// <summary>초기값을 뺀 나머지의 지문.</summary>
        public string Rest;
        /// <summary>초기값을 넣는 일 말고는 하지 않는다. 정적 필드에 초기값을 주면 컴파일러가 이런 정적 생성자를 만든다.</summary>
        public bool OnlyValues;
        /// <summary>필드(<see cref="FieldId"/>) → 초기값을 돌려주는 본문.</summary>
        public readonly Dictionary<string, MethodBodyIr> Values = new(StringComparer.Ordinal);

        public static string FieldId(string reflectionTypeName, string field) => reflectionTypeName + "::" + field;

        /// <param name="fingerprint">본문 전체의 지문. 나눌 수 없는 본문은 이 값으로만 비교한다.</param>
        public static ConstructorShape Build(MethodDefinition m, string fingerprint)
        {
            var shape = new ConstructorShape { Fingerprint = fingerprint, Rest = fingerprint };
            MethodBodyIr ir;
            int?[] depth;
            try { (ir, depth) = (IlExtractor.Extract(m), StackValidator.Validate(m)); }
            catch (UnsupportedException) { return shape; }

            int at = 0;
            var inValues = new HashSet<int>();
            while (TakeValue(ir, depth, at) is var (field, value, end) && field != null && shape.Values.TryAdd(field, value))
            {
                for (; at < end; at++) if (ir.Instructions[at].OperandKind == IrInstruction.OpLocal) inValues.Add(ir.Instructions[at].Index);
            }
            if (ir.Regions.Any(r => r.TryStart < at)) { shape.Values.Clear(); return shape; }
            var inRest = ir.Instructions.Skip(at).Where(i => i.OperandKind == IrInstruction.OpLocal).Select(i => i.Index).ToHashSet();
            var rest = Slice(ir, at, ir.Instructions.Count, local => inRest.Contains(local) || !inValues.Contains(local));
            shape.Rest = IlExtractor.Fingerprint(rest);
            shape.OnlyValues = rest.Instructions.All(i => i.Op is "nop" or "ret");
            return shape;
        }

        /// <summary>at에서 시작하는 문장이 이 타입의 필드 하나에 값을 넣는 문장이면 그 필드와 값, 문장의 끝. 아니면 field가 null.</summary>
        static (string field, MethodBodyIr value, int end) TakeValue(MethodBodyIr ir, int?[] depth, int at)
        {
            var code = ir.Instructions;
            bool isStatic = !ir.Method.HasThis;
            string owner = IlExtractor.CanonType(ir.Method.DeclaringType);
            bool Own(IrInstruction i) => i.Member != null && i.Member.Kind == MemberRef.Field && IlExtractor.CanonType(i.Member.DeclaringType) == owner;
            string Id(IrInstruction i) => FieldId(i.Member.DeclaringType.Name, i.Member.Name);

            if (at >= code.Count || !isStatic && !(code[at].Op == "ldarg" && code[at].Index == 0)) return default;
            for (int end = at + 1; end < code.Count; end++)
            {
                if (depth[end] != 0 || !IsClosed(code, at, end)) continue;
                var last = code[end - 1];
                int from = isStatic ? at : at + 1;
                if (last.Op == (isStatic ? "stsfld" : "stfld") && Own(last))
                {
                    if (code.Skip(from).Take(end - 1 - from).Any(i => i.OperandKind == IrInstruction.OpArg)) return default;
                    var used = code.Skip(from).Take(end - 1 - from).Where(i => i.OperandKind == IrInstruction.OpLocal).Select(i => i.Index).ToHashSet();
                    var value = Slice(ir, from, end - 1, used.Contains);
                    value.Instructions.Add(new IrInstruction { Op = "ret", OperandKind = IrInstruction.OpNone });
                    return (Id(last), Finish(value), end);
                }
                // = default는 필드 주소에 initobj를 쓴다.
                if (last.Op == "initobj" && end - from == 2 && code[from].Op == (isStatic ? "ldsflda" : "ldflda") && Own(code[from]))
                    return (Id(code[from]), Default(code[from].Member.FieldType), end);
                // 정적 초기값은 값을 지역 변수에서 조립하는 동안 스택이 비는 지점이 생긴다.
                if (isStatic && (last.Op is "stloc" or "initobj" or "stfld" or "stobj" || last.Op == "call" && last.Member.Kind == MemberRef.Ctor)) continue;
                return default;
            }
            return default;
        }

        /// <summary>초기값이 없는 필드의 값.</summary>
        public static MethodBodyIr Default(TypeRef type)
        {
            var ir = new MethodBodyIr { InitLocals = true };
            ir.Locals.Add(new IrLocal { Type = type });
            ir.Instructions.Add(new IrInstruction { Op = "ldloc", OperandKind = IrInstruction.OpLocal, Index = 0 });
            ir.Instructions.Add(new IrInstruction { Op = "ret", OperandKind = IrInstruction.OpNone });
            return Finish(ir);
        }

        static MethodBodyIr Finish(MethodBodyIr ir) { ir.Fingerprint = IlExtractor.Fingerprint(ir); return ir; }

        /// <summary>[at, end)의 분기가 모두 그 안에서 끝나는지.</summary>
        static bool IsClosed(List<IrInstruction> code, int at, int end)
        {
            bool Inside(int target) => target >= at && target < end;
            for (int i = at; i < end; i++)
                if (code[i].OperandKind == IrInstruction.OpBranch && !Inside(code[i].Target) || code[i].OperandKind == IrInstruction.OpSwitch && !code[i].Targets.All(Inside)) return false;
            return true;
        }

        static MethodBodyIr Slice(MethodBodyIr ir, int from, int to, Func<int, bool> keepLocal)
        {
            var part = new MethodBodyIr { InitLocals = true };
            var locals = new Dictionary<int, int>();
            for (int i = 0; i < ir.Locals.Count; i++)
                if (keepLocal(i)) { locals[i] = part.Locals.Count; part.Locals.Add(ir.Locals[i]); }
            for (int i = from; i < to; i++)
            {
                var x = ir.Instructions[i];
                part.Instructions.Add(new IrInstruction
                {
                    Op = x.Op, OperandKind = x.OperandKind, Value = x.Value, Text = x.Text, Type = x.Type, Member = x.Member,
                    Index = x.OperandKind == IrInstruction.OpLocal ? locals[x.Index] : x.Index,
                    Target = x.OperandKind == IrInstruction.OpBranch ? x.Target - from : x.Target,
                    Targets = x.Targets?.Select(t => t - from).ToArray(),
                });
            }
            foreach (var r in ir.Regions.Where(r => r.TryStart >= from && r.HandlerEnd <= to))
                part.Regions.Add(new IrExceptionRegion { Kind = r.Kind, TryStart = r.TryStart - from, TryEnd = r.TryEnd - from, HandlerStart = r.HandlerStart - from, HandlerEnd = r.HandlerEnd - from, CatchType = r.CatchType });
            return part;
        }
    }
}
