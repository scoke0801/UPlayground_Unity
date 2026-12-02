using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>실행이 무엇을 증명할 수 있는지 나타내는 등급. 아래로 갈수록 검증 근거가 약하다.</summary>
    public enum AgentFidelity
    {
        Input,
        Shared,
        Assisted,
        Injected
    }

    /// <summary>
    /// 한 Play 세션에서 사용한 우회 수단의 누적 기록. 실행 중에는 지울 수 없고 Play가 끝날 때만 초기화한다.
    /// 도메인 리로드를 끈 설정과 컴파일 리로드를 모두 견디도록 SessionState에 둔다.
    /// </summary>
    [InitializeOnLoad]
    public static class AgentLedger
    {
        private const string Key = "UPlayGround.AgentMcp.Ledger";

        public sealed class Record
        {
            public bool usedCheats;
            public bool usedAssist;
            public bool usedInjection;
            public List<string> history = new();
        }

        static AgentLedger()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                SessionState.EraseString(Key);
        }

        public static Record Current
        {
            get
            {
                string json = SessionState.GetString(Key, "");
                return string.IsNullOrEmpty(json) ? new Record() : JsonConvert.DeserializeObject<Record>(json);
            }
        }

        public static void Note(AgentFidelity fidelity, string detail, bool isCheat = false)
        {
            Record record = Current;
            record.usedCheats |= isCheat;
            record.usedAssist |= fidelity == AgentFidelity.Assisted;
            record.usedInjection |= fidelity == AgentFidelity.Injected;
            if (isCheat || fidelity is AgentFidelity.Assisted or AgentFidelity.Injected)
            {
                record.history.Add($"{DateTime.Now:HH:mm:ss} {fidelity} {detail}");
                if (record.history.Count > 30)
                    record.history.RemoveAt(0);
            }

            SessionState.SetString(Key, JsonConvert.SerializeObject(record));
        }

        /// <summary>치트·보조·주입이 없는 실행만 진행 검증 근거가 될 수 있다.</summary>
        public static object Summary()
        {
            Record record = Current;
            return new
            {
                record.usedCheats,
                record.usedAssist,
                record.usedInjection,
                canProveProgression = !record.usedCheats && !record.usedAssist && !record.usedInjection
            };
        }
    }
}
