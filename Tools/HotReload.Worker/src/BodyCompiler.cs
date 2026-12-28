using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// 메서드 본문을 고치거나 메서드·필드를 더하고 뺀 저장을 빠르게 컴파일한다. 어셈블리의 모든 본문을 표식(<see cref="Marker"/>)으로 바꾼 뼈대를 보관해 두고,
    /// 바뀐 파일만 진짜 소스로 끼워 컴파일한다. 나머지 파일의 선언은 그대로라 바뀐 파일의 의미 분석과 생성 이름은 전체 컴파일과 같다.
    /// 이 가정은 믿지 않고 파일마다 확인한다. 같은 방식으로 컴파일한 기준선 소스가 전체 컴파일(W0)과 다르면 결과를 내지 않는다.
    /// 결과를 낼 수 없으면 null이며, 그때는 호출자가 어셈블리 전체를 컴파일한다.
    /// </summary>
    public sealed class BodyCompiler
    {
        public const string Marker = "UPlayGround.HotReload:body-omitted:6f1d5c0e";

        public sealed class Result
        {
            public List<Protocol.Diagnostic> Errors;
            /// <summary>바뀐 파일이 선언하는 타입만 담는다. Old는 기준선 소스, New는 현재 소스.</summary>
            public ShapeModel Old, New;
            /// <summary>현재 선언을 모두 담은 이미지. 다른 어셈블리가 새 메서드를 쓸 때 참조한다. 바뀌지 않은 파일의 본문은 표식이다.</summary>
            public byte[] Pe;
            public Compilation Compilation;
        }

        readonly UnityCompileContext _ctx;
        readonly CSharpCompilation _skeleton;
        readonly Dictionary<string, SyntaxTree> _trees = new(StringComparer.OrdinalIgnoreCase);
        readonly ShapeModel _w0;
        /// <summary>마지막으로 쓴 파일 묶음의 기준선 형태. 가정이 맞지 않은 묶음은 shape가 null이다.</summary>
        (string key, ShapeModel shape) _before;
        /// <summary>다른 어셈블리의 새 선언을 참조하는 뼈대. 참조가 그대로면 다시 쓴다.</summary>
        (IReadOnlyList<MetadataReference> references, CSharpCompilation skeleton) _rebased;

        /// <summary>기준선의 선언.</summary>
        public CSharpCompilation Declarations => _skeleton;

        /// <param name="trees">기준선 전체 컴파일의 트리. source generator가 만든 트리도 포함한다. generator는 선언만 읽으므로 본문을 고칠 때 다시 실행하지 않는다.</param>
        /// <param name="w0">기준선 전체 컴파일의 형태.</param>
        public BodyCompiler(UnityCompileContext ctx, IReadOnlyList<SyntaxTree> trees, ShapeModel w0)
        {
            (_ctx, _w0) = (ctx, w0);
            var skeletons = new SyntaxTree[trees.Count];
            Parallel.For(0, trees.Count, i => skeletons[i] = Skeleton(trees[i]));
            foreach (var t in skeletons) _trees[UnityCompileContext.Norm(t.FilePath)] = t;
            _skeleton = ctx.CreateCompilation(skeletons);
        }

        /// <summary>참조 바인딩과 JIT를 미리 끝내 첫 저장이 느리지 않게 한다.</summary>
        public UnityCompileContext.CompileResult WarmUp(CancellationToken ct) => _ctx.Emit(_skeleton, ct);

        /// <param name="updated">이번 저장에서 선언이 바뀐 다른 어셈블리.</param>
        public Result Compile(IReadOnlyList<string> changedFiles, Func<string, byte[]> baseline, Func<string, byte[]> current, CancellationToken ct, IReadOnlyDictionary<string, MetadataReference> updated = null)
        {
            var files = changedFiles.Select(UnityCompileContext.Norm).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var members = new List<ChangedMember>();
            var before = new SyntaxTree[changedFiles.Count];
            var after = new SyntaxTree[changedFiles.Count];
            for (int i = 0; i < changedFiles.Count; i++)
            {
                string path = Path.GetFullPath(changedFiles[i]);
                before[i] = _ctx.Parse(path, baseline(path), ct);
                after[i] = _ctx.Parse(path, current(path), ct);
                if (after[i].GetDiagnostics(ct).Any(d => d.Severity == DiagnosticSeverity.Error)) continue; // 컴파일 오류로 끝난다.
                var changed = ChangedMembers(before[i], after[i]);
                if (changed == null) return null;
                members.AddRange(changed);
            }
            if (members.Any(m => UsedElsewhere(m, files, baseline))) return null;

            string key = string.Join("|", changedFiles.OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
            if (_before.key == key && _before.shape == null) return null;
            var types = before.SelectMany(TopLevelTypes).ToHashSet(StringComparer.Ordinal);
            var oldTask = _before.key == key ? Task.FromResult(_before.shape) : Task.Run(() => BuildBaseline(before, types, ct), ct);
            var result = Build(Rebased(updated), after, types, ct);
            var old = oldTask.GetAwaiter().GetResult();
            _before = (key, old);
            if (old == null) return null;
            result.Old = old;
            // 바뀐 파일 밖의 오류는 이런 변경으로는 생기지 않는다. 전체 컴파일이 판정한다.
            return result.Errors == null || result.Errors.All(e => e.File != null && files.Contains(UnityCompileContext.Norm(e.File))) ? result : null;
        }

        ShapeModel BuildBaseline(SyntaxTree[] before, HashSet<string> types, CancellationToken ct)
        {
            var built = Build(_skeleton, before, types, ct);
            var shape = built.New;
            string wrong = shape == null ? string.Join("; ", built.Errors.Take(3).Select(e => $"{e.Code} {e.Message} {e.File}({e.Line})"))
                : shape.Surface.Where(kv => _w0.Surface.GetValueOrDefault(kv.Key) != kv.Value).Concat(shape.BodyFingerprints.Where(kv => _w0.BodyFingerprints.GetValueOrDefault(kv.Key) != kv.Value)).Select(kv => kv.Key)
                    .Concat(shape.Constructors.Where(kv => !SameValues(kv.Value, _w0.Constructors.GetValueOrDefault(kv.Key))).Select(kv => kv.Key)).FirstOrDefault();
            if (wrong != null)
            {
                Console.Error.WriteLine($"본문만 컴파일한 기준선이 전체 컴파일과 달라 전체 컴파일을 쓴다: {before[0].FilePath} · {wrong}");
                return null;
            }
            shape.KeepFingerprintsOnly();
            return shape;
        }

        /// <summary>생성자 본문을 생략하고 컴파일해도 필드 초기값은 전체 컴파일과 같아야 한다.</summary>
        static bool SameValues(ConstructorShape a, ConstructorShape b) => b != null && a.Values.Count == b.Values.Count && a.Values.All(v => b.Values.TryGetValue(v.Key, out var w) && w.Fingerprint == v.Value.Fingerprint);

        CSharpCompilation Rebased(IReadOnlyDictionary<string, MetadataReference> updated)
        {
            if (updated == null || updated.Count == 0) return _skeleton;
            var references = _ctx.Referencing(updated).ToList();
            if (_rebased.references == null || !_rebased.references.SequenceEqual(references)) _rebased = (references, _skeleton.WithReferences(references));
            return _rebased.skeleton;
        }

        Result Build(CSharpCompilation comp, SyntaxTree[] real, HashSet<string> types, CancellationToken ct)
        {
            foreach (var t in real) comp = comp.ReplaceSyntaxTree(_trees[UnityCompileContext.Norm(t.FilePath)], t);
            var emitted = _ctx.Emit(comp, ct);
            if (!emitted.Success) return new Result { Errors = emitted.Errors };
            var module = ModuleDefinition.ReadModule(new MemoryStream(emitted.Pe));
            GeneratedNames.Align(module, _skeleton, comp, types);
            return new Result { New = ShapeModel.Build(module, typeFilter: t => types.Contains(t.FullName) || t.Name.Contains('<'), omitted: IsOmitted), Pe = emitted.Pe, Compilation = comp };
        }

        static bool IsOmitted(MethodDefinition m)
        {
            // 생성자는 필드 초기화와 기반 생성자 호출이 표식보다 먼저 온다.
            return m.HasBody && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == Marker);
        }

        public static IEnumerable<string> TopLevelTypes(SyntaxTree tree) =>
            tree.GetRoot().DescendantNodes(n => n is CompilationUnitSyntax or NamespaceDeclarationSyntax).Select(TypeName).Where(n => n != null);

        /// <summary>최상위 타입 선언의 metadata 이름. 타입 선언이 아니면 null.</summary>
        static string TypeName(SyntaxNode node)
        {
            var (name, arity) = node switch
            {
                TypeDeclarationSyntax t => (t.Identifier.ValueText, t.TypeParameterList?.Parameters.Count ?? 0),
                EnumDeclarationSyntax e => (e.Identifier.ValueText, 0),
                DelegateDeclarationSyntax d => (d.Identifier.ValueText, d.TypeParameterList?.Parameters.Count ?? 0),
                _ => (null, 0),
            };
            if (name == null) return null;
            string ns = string.Join(".", node.Ancestors().OfType<NamespaceDeclarationSyntax>().Reverse().Select(n => string.Concat(n.Name.DescendantTokens().Select(x => x.ValueText))));
            return (ns.Length == 0 ? "" : ns + ".") + name + (arity == 0 ? "" : "`" + arity);
        }

        readonly struct ChangedMember
        {
            public readonly string Name, Type;
            public readonly bool Private;
            public ChangedMember(string name, string type, bool isPrivate) { Name = name; Type = type; Private = isPrivate; }
        }

        /// <summary>
        /// 본문을 뺀 선언을 비교한다. 같으면 빈 목록, 메서드·필드·프로퍼티·event만 더하거나 뺐으면 그 멤버들, 그 밖의 선언이 바뀌었으면 null.
        /// using은 그 파일 안에서만 쓰이고 표면 비교로 확인되므로 달라도 된다.
        /// </summary>
        static List<ChangedMember> ChangedMembers(SyntaxTree a, SyntaxTree b)
        {
            var strip = new BodyOmitter(omitUsings: true);
            var (x, y) = (strip.Visit(a.GetRoot()), strip.Visit(b.GetRoot()));
            if (SyntaxFactory.AreEquivalent(x, y, topLevel: false)) return new List<ChangedMember>();
            var drop = new MemberDropper();
            if (!SyntaxFactory.AreEquivalent(drop.Visit(x), drop.Visit(y), topLevel: false)) return null;
            var (old, now) = (Droppable(x), Droppable(y));
            return old.Where(kv => !now.ContainsKey(kv.Key)).Concat(now.Where(kv => !old.ContainsKey(kv.Key))).Select(kv => kv.Value).ToList();
        }

        static Dictionary<string, ChangedMember> Droppable(SyntaxNode root)
        {
            var found = new Dictionary<string, ChangedMember>(StringComparer.Ordinal);
            foreach (var m in root.DescendantNodes(n => n is not BlockSyntax).OfType<MemberDeclarationSyntax>().Where(MemberDropper.CanDrop))
            {
                var types = m.Ancestors().OfType<BaseTypeDeclarationSyntax>().ToList();
                bool open = types[0] is InterfaceDeclarationSyntax || m.Modifiers.Any(t => t.IsKind(SyntaxKind.PublicKeyword) || t.IsKind(SyntaxKind.InternalKeyword) || t.IsKind(SyntaxKind.ProtectedKeyword));
                string text = string.Join("+", types.Select(t => t.Identifier.ValueText)) + " " + string.Join(" ", m.DescendantTokens().Select(t => t.Text));
                foreach (string name in MemberDropper.Names(m)) found[name + " " + text] = new ChangedMember(name, TypeName(types[^1]), !open);
            }
            return found;
        }

        /// <summary>더하거나 뺀 멤버의 이름이 바뀌지 않은 파일에도 나오면, 그 파일의 호출이 다른 메서드로 연결될 수 있어 전체 컴파일이 필요하다.</summary>
        bool UsedElsewhere(ChangedMember member, HashSet<string> changedFiles, Func<string, byte[]> read)
        {
            if (member.Name.Any(c => c > 127)) return true; // 파일 인코딩에 따라 바이트가 달라 찾을 수 없다.
            IEnumerable<string> files = _ctx.SourcePaths;
            if (member.Private) files = _skeleton.Assembly.GetTypeByMetadataName(member.Type)?.DeclaringSyntaxReferences.Select(r => r.SyntaxTree.FilePath).Distinct() ?? files;
            byte[] name = System.Text.Encoding.ASCII.GetBytes(member.Name);
            return files.AsParallel().Any(f => !changedFiles.Contains(UnityCompileContext.Norm(f)) && _trees.ContainsKey(UnityCompileContext.Norm(f)) && Mentions(f, name, read));
        }

        /// <summary>파일들 가운데 하나라도 이 이름을 쓰는지.</summary>
        public static bool MentionedIn(IEnumerable<string> files, string name, Func<string, byte[]> read)
        {
            if (name.Any(c => c > 127)) return true;
            byte[] ascii = System.Text.Encoding.ASCII.GetBytes(name);
            return files.AsParallel().Any(f => Mentions(f, ascii, read));
        }

        static bool Mentions(string file, byte[] name, Func<string, byte[]> read)
        {
            static bool Part(byte b) => b > 127 || b == '_' || char.IsAsciiLetterOrDigit((char)b);
            ReadOnlySpan<byte> text = read(file);
            for (int at = 0; ;)
            {
                int i = text.Slice(at).IndexOf(name);
                if (i < 0) return false;
                int start = at + i, end = start + name.Length;
                if ((start == 0 || !Part(text[start - 1])) && (end == text.Length || !Part(text[end]))) return true;
                at = end;
            }
        }

        /// <summary>더하고 뺄 수 있는 종류의 멤버를 뺀다. 실제로 받아들일지는 컴파일한 결과로 판정한다.</summary>
        sealed class MemberDropper : CSharpSyntaxRewriter
        {
            public static bool CanDrop(MemberDeclarationSyntax m) => m switch
            {
                MethodDeclarationSyntax x => x.Body != null,
                PropertyDeclarationSyntax x => x.AccessorList != null && !x.Modifiers.Any(SyntaxKind.AbstractKeyword) && x.Parent is not InterfaceDeclarationSyntax,
                FieldDeclarationSyntax or EventFieldDeclarationSyntax => true,
                _ => false,
            };
            public static IEnumerable<string> Names(MemberDeclarationSyntax m) => m switch
            {
                MethodDeclarationSyntax x => new[] { x.Identifier.ValueText },
                PropertyDeclarationSyntax x => new[] { x.Identifier.ValueText },
                _ => ((BaseFieldDeclarationSyntax)m).Declaration.Variables.Select(v => v.Identifier.ValueText),
            };
            public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax n) => CanDrop(n) ? null : n;
            public override SyntaxNode VisitPropertyDeclaration(PropertyDeclarationSyntax n) => CanDrop(n) ? null : n;
            public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax n) => null;
            public override SyntaxNode VisitEventFieldDeclaration(EventFieldDeclarationSyntax n) => null;
        }

        static SyntaxTree Skeleton(SyntaxTree tree) => UnityCompileContext.Settle(tree.WithRootAndOptions(new BodyOmitter(omitUsings: false).Visit(tree.GetRoot()), tree.Options));

        /// <summary>본문이 있는 멤버의 본문을 표식으로 바꾼다. 멤버의 개수와 순서, 시그니처, attribute, 필드 초기값은 그대로 둔다.</summary>
        sealed class BodyOmitter : CSharpSyntaxRewriter
        {
            // 진짜 소스에는 나올 수 없는 본문이라, 부분 클래스에서 다른 파일의 본문과 바뀐 파일의 본문을 구분할 수 있다.
            static readonly BlockSyntax s_body = (BlockSyntax)SyntaxFactory.ParseStatement("{ throw (global::System.Exception)(object)\"" + Marker + "\"; }");
            static readonly SyntaxToken s_none = default;
            readonly bool _omitUsings;

            public BodyOmitter(bool omitUsings) { _omitUsings = omitUsings; }

            public override SyntaxNode VisitUsingDirective(UsingDirectiveSyntax n) => _omitUsings ? null : n;
            public override SyntaxNode VisitAttributeList(AttributeListSyntax n) => n;
            public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax n) => n;
            public override SyntaxNode VisitEventFieldDeclaration(EventFieldDeclarationSyntax n) => n;
            public override SyntaxNode VisitEnumDeclaration(EnumDeclarationSyntax n) => n;
            public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax n) => n;

            static SyntaxTokenList NotAsync(SyntaxTokenList modifiers) => SyntaxFactory.TokenList(modifiers.Where(m => !m.IsKind(SyntaxKind.AsyncKeyword)));

            public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithModifiers(NotAsync(n.Modifiers)).WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitConstructorDeclaration(ConstructorDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitDestructorDeclaration(DestructorDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitOperatorDeclaration(OperatorDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitAccessorDeclaration(AccessorDeclarationSyntax n) =>
                n.Body == null && n.ExpressionBody == null ? n : n.WithBody(s_body).WithExpressionBody(null).WithSemicolonToken(s_none);
            public override SyntaxNode VisitPropertyDeclaration(PropertyDeclarationSyntax n) =>
                n.ExpressionBody == null ? base.VisitPropertyDeclaration(n) : n.WithExpressionBody(null).WithSemicolonToken(s_none).WithAccessorList(Getter());
            public override SyntaxNode VisitIndexerDeclaration(IndexerDeclarationSyntax n) =>
                n.ExpressionBody == null ? base.VisitIndexerDeclaration(n) : n.WithExpressionBody(null).WithSemicolonToken(s_none).WithAccessorList(Getter());

            static AccessorListSyntax Getter() => SyntaxFactory.AccessorList(SyntaxFactory.SingletonList(SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration, s_body)));
        }
    }
}
