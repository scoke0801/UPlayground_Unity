using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    public enum AgentStepKind
    {
        Press,
        Move,
        Look,
        Wait,
        Sleep,
        WalkTo
    }

    /// <summary>입력 시퀀스의 한 단계.</summary>
    public sealed class AgentStep
    {
        public AgentStepKind kind;
        public string action;
        public string map;
        public Vector2 vector;
        public Vector3 target;
        public string condition;
        public int durationMs;
        public int timeoutMs;
    }

    /// <summary>실행 전에 전체 시퀀스를 검사해 중간에 형식 오류로 멈추지 않게 한다.</summary>
    public static class AgentInputPlan
    {
        public const int MaxSteps = 40;
        public const int MaxDurationMs = 30000;
        public const int MaxTimeoutMs = 90000;

        private static readonly string[] ParameterlessConditions = { "dialogueActive", "dialogueEnded", "idle", "ready" };
        private static readonly string[] ParameterConditions = { "state:", "ui:", "noUi:" };

        public static bool IsKnownCondition(string condition)
        {
            if (string.IsNullOrEmpty(condition))
                return false;
            foreach (string name in ParameterlessConditions)
                if (condition == name)
                    return true;
            foreach (string prefix in ParameterConditions)
                if (condition.StartsWith(prefix) && condition.Length > prefix.Length)
                    return true;
            return false;
        }

        public static bool TryParse(JToken token, out List<AgentStep> steps, out string error)
        {
            steps = new List<AgentStep>();
            if (token is not JArray array || array.Count == 0)
            {
                error = "steps 배열이 필요합니다.";
                return false;
            }

            if (array.Count > MaxSteps)
            {
                error = $"단계는 {MaxSteps}개까지입니다.";
                return false;
            }

            for (int i = 0; i < array.Count; i++)
            {
                if (array[i] is not JObject source || !TryParseStep(source, out AgentStep step, out string reason))
                {
                    error = $"steps[{i}]: " + (array[i] is JObject ? Describe((JObject)array[i]) : "객체가 아닙니다.");
                    return false;
                }

                steps.Add(step);
            }

            error = null;
            return true;
        }

        private static string Describe(JObject source)
        {
            TryParseStep(source, out _, out string reason);
            return reason;
        }

        private static bool TryParseStep(JObject source, out AgentStep step, out string error)
        {
            step = new AgentStep
            {
                map = (string)source["map"],
                durationMs = (int?)source["ms"] ?? 0,
                timeoutMs = (int?)source["timeoutMs"] ?? 10000,
                condition = (string)source["until"]
            };
            error = null;

            int kinds = 0;
            if (source["press"] != null)
            {
                kinds++;
                step.kind = AgentStepKind.Press;
                step.action = (string)source["press"];
                if (step.durationMs == 0)
                    step.durationMs = 100;
            }

            foreach ((string key, AgentStepKind kind) in new[] { ("move", AgentStepKind.Move), ("look", AgentStepKind.Look) })
            {
                if (source[key] == null)
                    continue;
                kinds++;
                step.kind = kind;
                if (source[key] is not JArray { Count: 2 } values)
                {
                    error = key + "는 [x, y] 형식입니다.";
                    return false;
                }

                step.vector = Vector2.ClampMagnitude(new Vector2((float)values[0], (float)values[1]), 1f);
                if (step.durationMs == 0 && step.condition == null)
                    error = key + "에는 ms 또는 until이 필요합니다.";
            }

            if (source["walkTo"] != null)
            {
                kinds++;
                step.kind = AgentStepKind.WalkTo;
                if (source["walkTo"] is not JArray { Count: 3 } values)
                {
                    error = "walkTo는 [x, y, z] 형식입니다.";
                    return false;
                }

                step.target = new Vector3((float)values[0], (float)values[1], (float)values[2]);
                if (source["timeoutMs"] == null)
                    step.timeoutMs = 45000;
            }

            if (source["wait"] != null)
            {
                kinds++;
                step.kind = AgentStepKind.Wait;
                step.condition = (string)source["wait"];
            }

            if (source["sleep"] != null)
            {
                kinds++;
                step.kind = AgentStepKind.Sleep;
                step.durationMs = (int)source["sleep"];
            }

            if (kinds != 1)
                error = "press, move, look, walkTo, wait, sleep 중 하나만 지정합니다.";
            else if (step.condition != null && !IsKnownCondition(step.condition))
                error = "알 수 없는 조건: " + step.condition;
            else if (step.durationMs < 0 || step.durationMs > MaxDurationMs)
                error = $"ms는 0~{MaxDurationMs}입니다.";
            else if (step.timeoutMs <= 0 || step.timeoutMs > MaxTimeoutMs)
                error = $"timeoutMs는 1~{MaxTimeoutMs}입니다.";
            return error == null;
        }
    }
}
