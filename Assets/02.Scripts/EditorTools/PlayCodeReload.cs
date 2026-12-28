using System;
using System.Collections.Generic;

namespace UPlayGround.EditorTools
{
    /// <summary>
    /// 실행 중인 Play에 저장한 코드를 적용하는 기능의 연결점. 구현인 Hot Reload 패키지는 Git에 올라가지 않으므로,
    /// 쓰는 쪽이 패키지를 직접 참조하면 패키지가 없는 환경에서 컴파일되지 않는다.
    /// </summary>
    public static class PlayCodeReload
    {
        public enum Outcome
        {
            Applied,
            NoChange,
            CompileError,
            /// <summary>Hot Reload로는 바꿀 수 없다. Play를 끝내고 정상 컴파일해야 한다.</summary>
            NeedsCompile,
            /// <summary>세션이 없거나 멈춰 있어 이번에는 시도하지 못했다.</summary>
            Unavailable
        }

        public sealed class Result
        {
            public Outcome Outcome;
            public string Message;
            /// <summary>오류·거부 이유. 파일과 줄 번호를 포함한다.</summary>
            public IReadOnlyList<string> Details = Array.Empty<string>();
        }

        /// <param name="files">새 내용을 적용할 파일(프로젝트 상대 경로). null이면 저장된 변경 전부.</param>
        /// <param name="done">결과가 정해지면 메인 스레드에서 한 번 부른다.</param>
        public delegate void Handler(IReadOnlyCollection<string> files, Action<Result> done);

        /// <summary>구현이 도메인을 불러올 때마다 등록한다. 없으면 null.</summary>
        public static Handler Apply { get; set; }
    }
}
