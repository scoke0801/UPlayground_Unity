using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 작업 구간의 새 오류·경고만 돌려주기 위한 로그 수집기.
    /// 전체 Console 덤프 대신 표식 이후 항목을 같은 메시지끼리 묶어 반환한다.
    /// </summary>
    [InitializeOnLoad]
    internal static class AgentLogTracker
    {
        private const int Capacity = 400;

        private readonly struct Entry
        {
            public readonly int Sequence;
            public readonly bool IsError;
            public readonly string Message;

            public Entry(int sequence, bool isError, string message)
            {
                Sequence = sequence;
                IsError = isError;
                Message = message;
            }
        }

        private static readonly List<Entry> Entries = new();
        private static int s_sequence;

        static AgentLogTracker()
        {
            Application.logMessageReceived -= Capture;
            Application.logMessageReceived += Capture;
        }

        /// <summary>현재 위치를 반환한다. 이후 <see cref="Summarize"/>에 넘기면 새 항목만 본다.</summary>
        public static int Mark => s_sequence;

        private static void Capture(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log)
                return;

            Entries.Add(new Entry(++s_sequence, type != LogType.Warning, FirstLine(message)));
            if (Entries.Count > Capacity)
                Entries.RemoveAt(0);
        }

        private static string FirstLine(string message)
        {
            if (string.IsNullOrEmpty(message))
                return string.Empty;
            int end = message.IndexOf('\n');
            string line = end < 0 ? message : message.Substring(0, end);
            return line.Length > 240 ? line.Substring(0, 240) + "…" : line;
        }

        public static object Summarize(int mark, bool includeWarnings = false, int limit = 3)
        {
            var scoped = Entries.Where(e => e.Sequence > mark).ToList();
            var groups = scoped.Where(e => e.IsError || includeWarnings)
                .GroupBy(e => e.Message)
                .Select(g => new { error = g.First().IsError, count = g.Count(), message = g.Key })
                .OrderByDescending(g => g.error)
                .ToList();
            return new
            {
                errors = scoped.Count(e => e.IsError),
                warnings = scoped.Count(e => !e.IsError),
                top = groups.Take(Mathf.Clamp(limit, 0, 50)).ToList(),
                omitted = Mathf.Max(0, groups.Count - limit)
            };
        }

        public static int CountErrors(int mark) => Entries.Count(e => e.Sequence > mark && e.IsError);
    }
}
