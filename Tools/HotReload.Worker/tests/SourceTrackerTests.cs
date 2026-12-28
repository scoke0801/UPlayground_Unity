using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using UPlayGround.HotReload.Worker;

/// <summary>실제 임시 폴더에서 감시·읽기를 확인한다. 저장을 놓치거나 반만 읽은 내용을 쓰면 옛 코드가 실행된다.</summary>
static class SourceTrackerTests
{
    static int s_passed;

    public static void Run()
    {
        InTempProject("연속 저장은 마지막 내용으로 끝난다", p =>
        {
            for (int i = 0; i < 50; i++) p.Write("Assets/A.cs", "v" + i);
            p.Until(() => p.Text("Assets/A.cs") == "v49", "마지막 저장 감지");
        });
        InTempProject("내용이 같은 저장은 알리지 않는다", p =>
        {
            p.Write("Assets/A.cs", "A"); File.SetLastWriteTimeUtc(p.Full("Assets/A.cs"), DateTime.UtcNow.AddMinutes(1));
            Thread.Sleep(300);
            Equal(0, p.Events.Count, "알림 수");
        });
        InTempProject("수정시각과 길이를 보존한 저장도 감지한다", p =>
        {
            var time = File.GetLastWriteTimeUtc(p.Full("Assets/A.cs"));
            p.Write("Assets/A.cs", "Z"); File.SetLastWriteTimeUtc(p.Full("Assets/A.cs"), time);
            p.Until(() => p.Text("Assets/A.cs") == "Z", "내용 감지");
        });
        InTempProject("임시 파일로 바꿔치기하는 저장은 삭제로 보지 않는다", p =>
        {
            for (int i = 0; i < 10; i++)
            {
                p.Write("Assets/A.cs.tmp", "swap" + i);
                File.Delete(p.Full("Assets/A.cs")); Thread.Sleep(40);
                File.Move(p.Full("Assets/A.cs.tmp"), p.Full("Assets/A.cs"));
                if (p.Tracker.Refresh().Find(p.Full("Assets/A.cs")) == null) throw new InvalidOperationException("삭제로 판정");
            }
            Equal("swap9", p.Text("Assets/A.cs"), "최종 내용");
        });
        InTempProject("추적 소스 삭제·이름 변경과 새 소스를 구분한다", p =>
        {
            File.Move(p.Full("Assets/A.cs"), p.Full("Assets/A2.cs"));
            p.Write("Assets/note.txt", "x"); p.Write("Assets/Skip/New.cs", "x"); p.Write("Assets/X.asmdef", "{}");
            p.Until(() => p.Text("Assets/A.cs") == null && p.Others.Contains("Assets/A2.cs") && p.Others.Contains("Assets/X.asmdef"), "이름 변경·새 파일");
            Thread.Sleep(100);
            if (p.Others.Any(o => o.EndsWith(".txt") || o.Contains("Skip"))) throw new InvalidOperationException("무관한 파일 알림: " + string.Join(",", p.Others));
        });
        InTempProject("폴더 이름 변경은 안에 든 소스 전체에 반영한다", p =>
        {
            Directory.Move(p.Full("Assets/Sub"), p.Full("Assets/Moved"));
            p.Until(() => p.Text("Assets/Sub/B.cs") == null && p.Others.Contains("Assets/Moved/B.cs"), "폴더 이동");
        });
        InTempProject("알림이 유실돼도 전체 확인으로 따라잡는다", p =>
        {
            // 감시 범위 밖 파일로 알림 유실을 흉내 낸다.
            p.Write("Outside/C.cs", "missed"); Thread.Sleep(150);
            Equal(0, p.Events.Count, "알림 없음");
            p.Tracker.RequestRescan();
            p.Until(() => p.Text("Outside/C.cs") == "missed" && p.Events.Count == 1, "재확인");
        });
        InTempProject("변경 알림을 못 쓰면 폴링으로 감지한다", p =>
        {
            Equal("polling", p.Tracker.WatchMode, "감시 방식");
            p.Write("Assets/A.cs", "polled");
            p.Until(() => p.Text("Assets/A.cs") == "polled", "폴링 감지");
        }, polling: true);
        InTempProject("나눠 쓰는 파일은 저장이 끝난 내용만 쓴다", p =>
        {
            using (var f = new FileStream(p.Full("Assets/A.cs"), FileMode.Create, FileAccess.Write, FileShare.Read))
                for (int i = 0; i < 20; i++) { f.Write("part"u8); f.Flush(true); File.SetLastWriteTimeUtc(f.SafeFileHandle, DateTime.UtcNow); Thread.Sleep(5); }
            p.Until(() => p.Text("Assets/A.cs")?.Length == 80, "완성된 내용");
            Equal(1, p.Events.Count, "중간 상태 알림 없음");
        });
        InTempProject("감시와 분석이 편집기의 저장을 막지 않는다", p =>
        {
            using var stop = new CancellationTokenSource();
            var reader = Task.Run(() => { while (!stop.IsCancellationRequested) try { p.Tracker.Refresh(); } catch (Exception e) when (UnsupportedException.Find(e) != null) { } });
            for (int i = 0; i < 1500; i++) { p.Write("Assets/A.cs", "s" + i); if (i % 100 == 0) Thread.Sleep(60); }
            stop.Cancel(); reader.Wait();
            p.Until(() => p.Text("Assets/A.cs") == "s1499", "마지막 저장");
        });
        InTempProject("쓰는 중인 파일은 잠금이 풀린 뒤 읽는다", p =>
        {
            using (var f = new FileStream(p.Full("Assets/A.cs"), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write("half"u8); f.Flush(); p.Write("Assets/New.cs", "x"); Thread.Sleep(700);
                Equal("A", p.Text("Assets/A.cs"), "반만 쓴 내용은 쓰지 않음");
                f.Write("-full"u8);
            }
            p.Until(() => p.Text("Assets/A.cs") == "half-full" && p.Others.Contains("Assets/New.cs"), "완성된 내용과 함께 온 새 파일 알림");
        });
        InTempProject("Refresh는 직전 저장을 반드시 포함하고 이미 받은 상태는 바뀌지 않는다", p =>
        {
            for (int i = 0; i < 40; i++)
            {
                var before = p.Tracker.Current; string old = Text(before, p.Full("Assets/A.cs"));
                p.Write("Assets/A.cs", "n" + i);
                var after = p.Tracker.Refresh();
                Equal("n" + i, Text(after, p.Full("Assets/A.cs")), "직전 저장");
                Equal(old, Text(before, p.Full("Assets/A.cs")), "불변 상태");
                if (after.Version <= before.Version) throw new InvalidOperationException("버전이 커지지 않음");
            }
            long last = 0;
            foreach (var v in p.Events) { if (v < last) throw new InvalidOperationException("알림 버전 역행"); last = v; }
        });
        InTempProject("테스트용 대체 내용은 BOM을 유지하고 빼면 디스크로 돌아간다", p =>
        {
            File.WriteAllText(p.Full("Assets/A.cs"), "bom", new UTF8Encoding(true));
            var disk = p.Tracker.Refresh();
            p.Tracker.SetOverrides(new Dictionary<string, string> { ["Assets/A.cs"] = "bom" });
            Equal(disk.Hash, p.Tracker.Current.Hash, "같은 텍스트는 같은 소스");
            p.Tracker.SetOverrides(new Dictionary<string, string> { ["Assets/A.cs"] = "other" });
            Equal(disk.Version + 1, p.Tracker.Current.Version, "버전");
            p.Tracker.SetOverrides(new Dictionary<string, string>());
            Equal(disk.Hash, p.Tracker.Current.Hash, "원복");
        });
        Console.WriteLine($"소스 감시 회귀 검사 {s_passed}/{s_passed} 통과");
    }

    static string Text(SourceState s, string full) => s.Find(full) is { } f ? Encoding.UTF8.GetString(f.Bytes) : null!;

    static void Equal<T>(T expected, T actual, string what)
    {
        if (!Equals(expected, actual)) throw new InvalidOperationException($"{what}: 기대 {expected}, 실제 {actual}");
    }

    sealed class Project
    {
        public string Root = "";
        public SourceTracker Tracker = null!;
        public readonly ConcurrentQueue<long> Events = new();
        public readonly ConcurrentQueue<string> Others = new();
        public string Full(string p) => Path.Combine(Root, p).Replace('\\', '/');
        public void Write(string p, string text) => File.WriteAllText(Full(p), text, new UTF8Encoding(false));
        public string Text(string p) => SourceTrackerTests.Text(Tracker.Current, Full(p));
        public void Until(Func<bool> done, string what)
        {
            var clock = Stopwatch.StartNew();
            while (!done()) { if (clock.ElapsedMilliseconds > 5000) throw new InvalidOperationException("시간 초과: " + what); Thread.Sleep(5); }
        }
    }

    static void InTempProject(string name, Action<Project> test, bool polling = false)
    {
        var p = new Project { Root = Path.Combine(Path.GetTempPath(), "hot-reload-tracker-" + Guid.NewGuid().ToString("N")) };
        foreach (var d in new[] { "Assets/Sub", "Assets/Skip", "Outside" }) Directory.CreateDirectory(p.Full(d));
        p.Write("Assets/A.cs", "A"); p.Write("Assets/Sub/B.cs", "B"); p.Write("Outside/C.cs", "C");
        try
        {
            using (p.Tracker = new SourceTracker(p.Root, new[] { "Assets/A.cs", "Assets/Sub/B.cs", "Outside/C.cs" }, 0, (v, o) => { p.Events.Enqueue(v); foreach (var x in o ?? new()) p.Others.Enqueue(x); }))
            {
                p.Tracker.Watch(new[] { "Assets" }, new[] { "Assets/Skip" }, 100, polling);
                p.Tracker.Refresh(); Thread.Sleep(60); p.Events.Clear();
                test(p);
            }
        }
        finally { Directory.Delete(p.Root, true); }
        s_passed++;
        Console.WriteLine("PASS: " + name);
    }
}
