using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Mono.Cecil;
using UPlayGround.HotReload.Protocol;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 로드된 타입은 그대로 둔 채 메서드를 더하거나 뺀 변경을 받아들일지 정한다. 새 메서드는 고친 본문에서 직접 호출하거나 델리게이트로 넘길 때만 실행된다.
    /// 엔진·런타임이 이름, 가상 호출, attribute로 찾아 부르는 메서드는 추가해도 불리지 않으므로 거부한다.
    /// </summary>
    static class ShapeChange
    {
        static readonly Regex s_attributeType = new(@"System\.Void ([^\s:]+)::\.ctor\(", RegexOptions.Compiled);
        static readonly Regex s_accessors = new(@"\|get=[^|]*\|set=[^|]*", RegexOptions.Compiled);
        static readonly Regex s_access = new(@"^(CompilerControlled|Private|FamANDAssem|Assembly|Family|FamORAssem|Public)(?=[,|])", RegexOptions.Compiled);

        static readonly HashSet<string> s_unityMessages = new(StringComparer.Ordinal)
        {
            "Awake", "Start", "Update", "FixedUpdate", "LateUpdate", "OnEnable", "OnDisable", "OnDestroy", "OnGUI", "Reset", "OnValidate",
            "OnDrawGizmos", "OnDrawGizmosSelected", "OnApplicationFocus", "OnApplicationPause", "OnApplicationQuit", "OnBecameVisible", "OnBecameInvisible",
            "OnCollisionEnter", "OnCollisionStay", "OnCollisionExit", "OnCollisionEnter2D", "OnCollisionStay2D", "OnCollisionExit2D",
            "OnTriggerEnter", "OnTriggerStay", "OnTriggerExit", "OnTriggerEnter2D", "OnTriggerStay2D", "OnTriggerExit2D",
            "OnControllerColliderHit", "OnJointBreak", "OnJointBreak2D", "OnParticleCollision", "OnParticleSystemStopped", "OnParticleTrigger", "OnParticleUpdateJobScheduled",
            "OnMouseDown", "OnMouseDrag", "OnMouseEnter", "OnMouseExit", "OnMouseOver", "OnMouseUp", "OnMouseUpAsButton",
            "OnPreCull", "OnPreRender", "OnPostRender", "OnRenderImage", "OnRenderObject", "OnWillRenderObject", "OnAnimatorIK", "OnAnimatorMove", "OnAudioFilterRead",
            "OnTransformChildrenChanged", "OnTransformParentChanged", "OnBeforeTransformParentChanged", "OnRectTransformDimensionsChange", "OnRectTransformRemoved",
            "OnCanvasGroupChanged", "OnCanvasHierarchyChanged", "OnDidApplyAnimationProperties", "OnLevelWasLoaded",
            "CreateGUI", "OnFocus", "OnLostFocus", "OnHierarchyChange", "OnInspectorUpdate", "OnProjectChange", "OnSelectionChange", "OnInspectorGUI", "OnSceneGUI",
        };

        static readonly HashSet<string> s_callsByName = new(StringComparer.Ordinal)
        {
            "Invoke", "InvokeRepeating", "CancelInvoke", "IsInvoking", "StartCoroutine", "StopCoroutine", "SendMessage", "SendMessageUpwards", "BroadcastMessage",
        };

        /// <summary>새 메서드가 엔진이나 런타임의 호출에 기대는지 본다. 문제가 없으면 null.</summary>
        public static string WhyNotAdded(MethodDefinition m, string surface, INamedTypeSymbol type)
        {
            if (m.IsConstructor) return "생성자";
            if (m.IsVirtual || m.IsAbstract) return "virtual·override·인터페이스 구현은 이미 로드된 타입의 호출 표에 넣을 수 없음";
            return EngineAttribute(surface) ?? UnityMessage(m.Name, type);
        }

        /// <summary>없앤 메서드를 엔진이나 런타임이 계속 부르는지 본다. 문제가 없으면 null.</summary>
        public static string WhyNotRemoved(string name, string surface, INamedTypeSymbol type)
        {
            if (name is ".ctor" or ".cctor") return "생성자";
            string flags = surface.Substring(0, surface.IndexOf('|'));
            if (flags.Contains("Virtual") || flags.Contains("Abstract")) return "virtual·override·인터페이스 구현은 이미 로드된 타입의 호출 표에서 뺄 수 없음";
            return EngineAttribute(surface) ?? UnityMessage(name, type);
        }

        public static string EngineAttribute(string surface)
        {
            var name = s_attributeType.Matches(surface).Select(m => m.Groups[1].Value)
                .FirstOrDefault(n => n.StartsWith("System.Runtime.Serialization.", StringComparison.Ordinal)
                    || !n.StartsWith("System.", StringComparison.Ordinal) && !n.StartsWith("JetBrains.Annotations.", StringComparison.Ordinal));
            return name == null ? null : $"[{name.Substring(name.LastIndexOf('.') + 1).Replace("Attribute", "")}]는 정상 컴파일 뒤에 등록됨";
        }

        /// <summary>새 필드에 붙일 수 없는 attribute. 인스펙터 표시용은 정상 컴파일 전까지 보이지 않을 뿐이라 허용한다. 문제가 없으면 null.</summary>
        public static string FieldAttribute(string attributes, Compilation compilation)
        {
            foreach (string name in s_attributeType.Matches(attributes).Select(m => m.Groups[1].Value))
            {
                string shortName = name.Substring(name.LastIndexOf('.') + 1).Replace("Attribute", "");
                if (name is "System.ThreadStaticAttribute" or "System.ContextStaticAttribute" || name.StartsWith("System.Runtime.InteropServices.", StringComparison.Ordinal)) return $"[{shortName}]는 런타임이 필드에 직접 적용함";
                if (name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("JetBrains.Annotations.", StringComparison.Ordinal) || name.StartsWith("UnityEngine.", StringComparison.Ordinal)) continue;
                var type = compilation.GetTypeByMetadataName(name.Replace('/', '+'));
                while (type != null && type.ToDisplayString() != "UnityEngine.PropertyAttribute") type = type.BaseType;
                if (type == null) return $"[{shortName}]를 읽는 코드가 새 필드를 찾지 못함";
            }
            return null;
        }

        static string UnityMessage(string name, INamedTypeSymbol type)
        {
            if (!s_unityMessages.Contains(name)) return null;
            for (var t = type; t != null; t = t.BaseType)
                if (t.Name == "Object" && t.ContainingNamespace?.ToDisplayString() == "UnityEngine") return $"{name}은 Unity가 이름으로 찾아 부르는 메서드라 정상 컴파일 뒤에 불림";
            return null;
        }

        /// <summary>get·set 유무만 다른 프로퍼티. 접근자 메서드 자체는 따로 검사한다.</summary>
        public static bool OnlyAccessorsDiffer(string a, string b) => s_accessors.Replace(a, "") == s_accessors.Replace(b, "");

        /// <summary>private → public처럼 접근 수준만 다른 메서드. 교체한 본문은 접근 검사를 하지 않으므로 할 일이 없다.</summary>
        public static bool OnlyAccessDiffers(string a, string b) => s_access.Replace(a, "") == s_access.Replace(b, "");

        public static bool IsPrivate(string surface) => surface.StartsWith("Private,", StringComparison.Ordinal) || surface.StartsWith("Private|", StringComparison.Ordinal);

        /// <summary>본문이 쓰는 새 메서드와 새 필드를 표시한다. 로드된 어셈블리에는 없는 멤버라 Editor가 따로 연결해야 한다.</summary>
        public static void LinkAdded(MethodBodyIr ir, IReadOnlyDictionary<string, string> added)
        {
            if (added.Count == 0) return;
            for (int i = 0; i < ir.Instructions.Count; i++)
            {
                var ins = ir.Instructions[i];
                if (ins.Member == null || ins.Member.Kind == MemberRef.Ctor) continue;
                string key = IlExtractor.CanonMember(ins.Member);
                if (!added.ContainsKey(key)) continue;
                if (ins.Member.Kind == MemberRef.Field)
                {
                    if (ins.Op is not ("ldfld" or "stfld" or "ldflda" or "ldsfld" or "stsfld" or "ldsflda") || i > 0 && ir.Instructions[i - 1].Op is "volatile." or "unaligned.")
                        throw new UnsupportedException(ResultCodes.UnsupportedIL, $"새 필드를 읽기·쓰기가 아닌 방식({ins.Op})으로 참조: {ins.Member.Name}");
                }
                else if (ins.Op is not ("call" or "callvirt" or "ldftn") || i > 0 && ir.Instructions[i - 1].Op == "constrained.")
                    throw new UnsupportedException(ResultCodes.UnsupportedIL, $"새 메서드를 호출이나 델리게이트가 아닌 방식({ins.Op})으로 참조: {ins.Member.Name}");
                ins.Member.AddedKey = key;
            }
            var called = ir.Instructions.FirstOrDefault(i => i.Member != null && s_callsByName.Contains(i.Member.Name) && i.Member.DeclaringType.Name?.StartsWith("UnityEngine.", StringComparison.Ordinal) == true);
            var named = called == null ? null : ir.Instructions.FirstOrDefault(i => i.OperandKind == IrInstruction.OpString && added.Any(a => a.Value == i.Text && !MemberRef.IsFieldKey(a.Key)));
            if (named != null) throw new UnsupportedException(ResultCodes.UnsupportedShapeChange, $"새 메서드 {named.Text}을 이름 문자열로 부름({called.Member.Name}). Unity는 정상 컴파일한 메서드만 찾음");
        }
    }

    /// <summary>한 어셈블리의 메서드와 필드를 다른 어셈블리들이 쓰는지 디스크의 DLL에서 찾는다. 세션 동안 DLL은 바뀌지 않으므로 한 번만 읽는다.</summary>
    sealed class ExternalUses
    {
        readonly ConcurrentDictionary<string, HashSet<string>> _byAssembly = new(StringComparer.OrdinalIgnoreCase);

        public ExternalUses(string directory, string assembly)
        {
            Parallel.ForEach(Directory.EnumerateFiles(directory, "*.dll"), path =>
            {
                if (string.Equals(Path.GetFileNameWithoutExtension(path), assembly, StringComparison.OrdinalIgnoreCase)) return;
                using var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(path)));
                if (module.AssemblyReferences.All(r => r.Name != assembly)) return;
                var uses = new HashSet<string>(StringComparer.Ordinal);
                foreach (var m in module.GetMemberReferences())
                {
                    var type = m.DeclaringType.GetElementType();
                    if (ScopeName(type) != assembly) continue;
                    uses.Add(GeneratedNames.MetadataName(type) + "::" + m.Name);
                    try { uses.Add(IlExtractor.CanonMember(IlExtractor.ToMemberRef(m))); } catch (UnsupportedException) { }
                }
                _byAssembly[module.Assembly.Name.Name] = uses;
            });
        }

        static string ScopeName(TypeReference t)
        {
            while (t.DeclaringType != null) t = t.DeclaringType;
            return (t.Scope as AssemblyNameReference)?.Name;
        }

        /// <param name="except">이번에 새 선언으로 다시 컴파일하는 어셈블리. 여전히 쓰고 있으면 컴파일 오류로 드러난다.</param>
        public string Find(string use, ISet<string> except) => _byAssembly.FirstOrDefault(kv => !except.Contains(kv.Key) && kv.Value.Contains(use)).Key;
    }
}
