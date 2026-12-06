using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// F11 치트 패널·치트 콘솔과 같은 <see cref="CheatManager"/>를 호출한다.
    /// 등록한 명령만 실행하며 모든 사용은 세션 원장에 남는다. 격리 저장 세션에서만 동작한다.
    /// </summary>
    public static class UplayCheat
    {
        public sealed class Command
        {
            public string Name;
            public string[] Parameters;
            public Func<CheatManager, JObject, AgentResult> Execute;
        }

        private static readonly Command[] Commands =
        {
            Make("grantItem", new[] { "itemId", "count" }, (cheat, args) =>
                Check(cheat.GrantItem((int)args["itemId"], (int)args["count"]))),
            Make("equipGlider", new[] { "itemId" }, (cheat, args) => Check(cheat.EquipGlider((int)args["itemId"]))),
            Make("healParty", new[] { "revive" }, (cheat, args) =>
            {
                cheat.HealParty((bool)args["revive"]);
                return AgentResult.Ok();
            }),
            Make("alwaysParry", new[] { "on" }, (cheat, args) =>
            {
                cheat.SetAlwaysParry((bool)args["on"]);
                return AgentResult.Ok();
            }),
            Make("killNearby", new[] { "radius" }, (cheat, args) =>
                AgentResult.Ok(new { killed = cheat.KillNearbyMonsters((float)args["radius"]) })),
            Make("spawnActor", new[] { "actorId", "count", "distance" }, Spawn),
            Make("travel", new[] { "mapId" }, (cheat, args) => Check(cheat.TravelToMap((string)args["mapId"]))),
            Make("advanceMinutes", new[] { "minutes" }, (cheat, args) =>
            {
                cheat.AdvanceGameMinutes((float)args["minutes"]);
                return AgentResult.Ok();
            }),
            Make("skipToMinute", new[] { "minuteOfDay" }, (cheat, args) =>
            {
                cheat.SkipToMinuteOfDay((float)args["minuteOfDay"]);
                return AgentResult.Ok();
            }),
            Make("revealMap", Array.Empty<string>(), (cheat, _) => Check(cheat.RevealCurrentMap())),
            Make("unlockCharacter", new[] { "character" }, (cheat, args) =>
                TryCharacter(args, out CharacterActorType type, out AgentResult error)
                    ? Check(cheat.UnlockCharacter(type))
                    : error),
            Make("setLevel", new[] { "character", "level" }, (cheat, args) =>
                TryCharacter(args, out CharacterActorType type, out AgentResult error)
                    ? Check(cheat.SetLevel(type, (int)args["level"]))
                    : error),
            Make("resetSwapCooldowns", Array.Empty<string>(), (cheat, _) =>
            {
                cheat.ResetSwapCooldowns();
                return AgentResult.Ok();
            }),
            Make("acceptQuest", new[] { "questId" }, (cheat, args) => Check(cheat.AcceptQuest((string)args["questId"]))),
            Make("completeQuest", new[] { "questId" }, (cheat, args) => Check(cheat.CompleteQuest((string)args["questId"])))
        };

        public static IReadOnlyList<Command> All => Commands;

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "list";
            if (action == "list")
                return AgentResult.Ok(new { commands = Commands.Select(c => c.Name + "(" + string.Join(", ", c.Parameters) + ")") });
            if (action != "run")
                return AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "list 또는 run을 사용하세요.");
            string name = (string)args["command"];
            JObject commandArgs = ReadArguments(args["args"]);
            return AgentRequestCache.RunOnce((string)args["requestId"],
                () => CheckRunnable(name, commandArgs), () => Run(name, commandArgs));
        }

        /// <summary>
        /// 객체와 객체 하나짜리 배열을 모두 받는다. MCP 서버가 처음 등록한 배열 스키마를 유지하는 것을 관찰했다.
        /// </summary>
        public static JObject ReadArguments(JToken token) =>
            token switch
            {
                JObject value => value,
                JArray { Count: 1 } array => array[0] as JObject,
                _ => null
            };

        private static AgentResult CheckRunnable(string name, JObject args)
        {
            if (!TryValidate(name, args, out _, out string error))
                return AgentResult.Fail("BAD_COMMAND", error, "list로 명령과 인자를 확인하세요.");

            UplaySession.Job session = UplaySession.Current;
            if (!EditorApplication.isPlaying || session == null || session.phase != UplaySession.Phase.Ready || !AgentPlayProbe.IsBooted)
                return AgentResult.Fail("NO_OWNED_SESSION", "치트는 uplay 격리 세션에서만 실행해 실제 저장에 남지 않게 합니다.",
                    "uplay_session start 후 READY를 확인하세요.");
            return null;
        }

        /// <summary>실행 전에 명령 이름과 필수 인자를 검사한다.</summary>
        public static bool TryValidate(string name, JObject args, out Command command, out string error)
        {
            command = Commands.FirstOrDefault(c => c.Name == name);
            if (command == null)
            {
                error = "알 수 없는 명령: " + name;
                return false;
            }

            string[] missing = command.Parameters.Where(p => args?[p] == null).ToArray();
            error = missing.Length > 0 ? "필수 인자 누락: " + string.Join(", ", missing) : null;
            return error == null;
        }

        private static AgentResult Run(string name, JObject args)
        {
            TryValidate(name, args, out Command command, out _);
            CheatManager cheat = CheatManager.Instance;
            DateTime startedAt = DateTime.Now;
            AgentLedger.Note(AgentFidelity.Injected, "cheat " + name, true);
            AgentResult result = command.Execute(cheat, args ?? new JObject());
            string[] logs = cheat.RecentLogs.Where(l => l.Time >= startedAt).Select(l => l.Message).Reverse().ToArray();
            return result.IsOk
                ? AgentResult.Ok(new { command = name, logs, detail = result.Data })
                : AgentResult.Fail(result.Code, result.Message ?? "치트가 실패를 반환했습니다.", result.Next, new { logs, detail = result.Data });
        }

        private static AgentResult Spawn(CheatManager cheat, JObject args)
        {
            string actorId = (string)args["actorId"];
            var definitions = cheat.GetSpawnableDefinitions();
            if (!definitions.Any(d => d.actorId == actorId))
            {
                // 틀린 ID는 실행하지 않고 가까운 후보를 알려준다.
                string[] candidates = definitions.Select(d => d.actorId)
                    .Where(id => id.IndexOf(actorId, StringComparison.OrdinalIgnoreCase) >= 0).Take(5).ToArray();
                return AgentResult.Fail("UNKNOWN_ACTOR", "소환할 수 없는 actorId: " + actorId, null,
                    new { candidates, spawnable = definitions.Count });
            }

            int spawned = cheat.SpawnActorInFrontOfPlayer(actorId, (int)args["count"], (float)args["distance"]);
            return spawned > 0 ? AgentResult.Ok(new { spawned }) : AgentResult.Fail("SPAWN_FAILED", "소환된 액터가 없습니다.");
        }

        private static bool TryCharacter(JObject args, out CharacterActorType type, out AgentResult error)
        {
            string name = (string)args["character"];
            bool isValid = Enum.TryParse(name, out type) && type != CharacterActorType.None;
            error = isValid ? null : AgentResult.Fail("BAD_CHARACTER", "알 수 없는 캐릭터: " + name);
            return isValid;
        }

        private static AgentResult Check(bool succeeded) =>
            succeeded ? AgentResult.Ok() : AgentResult.Fail("CHEAT_FAILED", "치트가 실패를 반환했습니다.");

        private static Command Make(string name, string[] parameters, Func<CheatManager, JObject, AgentResult> execute) =>
            new() { Name = name, Parameters = parameters, Execute = execute };
    }
}
