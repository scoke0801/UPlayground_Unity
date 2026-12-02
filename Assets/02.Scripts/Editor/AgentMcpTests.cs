using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UPlayGround.Tool.Editor.AgentMcp;

namespace UPlayGround.EditorTools.Tests
{
    /// <summary>uplay 도구의 Play 없이 검사할 수 있는 규칙.</summary>
    public sealed class AgentMcpTests
    {
        private Gamepad _pad;

        [SetUp]
        public void AddPad() => _pad = InputSystem.AddDevice<Gamepad>("UplayTestPad");

        [TearDown]
        public void RemovePad() => InputSystem.RemoveDevice(_pad);

        [Test]
        public void 단일_바인딩은_키보드를_건너뛰고_패드_컨트롤로_해석한다()
        {
            var action = new InputAction("attack");
            action.AddBinding("<Keyboard>/space");
            action.AddBinding("<Gamepad>/buttonWest");

            var controls = AgentBindingResolver.ResolvePress(action, _pad);

            Assert.AreEqual(1, controls.Count);
            Assert.AreSame(_pad.buttonWest, controls[0]);
        }

        [Test]
        public void 키_설정을_바꾸면_해석_결과도_바뀐다()
        {
            var action = new InputAction("attack");
            action.AddBinding("<Gamepad>/buttonWest");
            action.ApplyBindingOverride(0, "<Gamepad>/buttonNorth");

            Assert.AreSame(_pad.buttonNorth, AgentBindingResolver.ResolvePress(action, _pad)[0]);
        }

        [Test]
        public void 조합_바인딩은_보조_키를_앞에_둔다()
        {
            var action = new InputAction("skill");
            action.AddCompositeBinding("ButtonWithOneModifier")
                .With("Button", "<Gamepad>/buttonSouth")
                .With("Modifier", "<Gamepad>/leftShoulder");

            var controls = AgentBindingResolver.ResolvePress(action, _pad);

            CollectionAssert.AreEqual(new InputControl[] { _pad.leftShoulder, _pad.buttonSouth }, controls);
        }

        [Test]
        public void 패드_바인딩이_없으면_해석하지_않는다()
        {
            var action = new InputAction("cheat");
            action.AddBinding("<Keyboard>/f11");

            Assert.IsNull(AgentBindingResolver.ResolvePress(action, _pad));
        }

        [TestCase("[{'press':'Attack'}]", true)]
        [TestCase("[{'move':[0,1],'ms':500},{'wait':'dialogueActive'}]", true)]
        [TestCase("[{'move':[0,1],'until':'state:Idle'}]", true)]
        [TestCase("[]", false)]
        [TestCase("[{'press':'Attack','sleep':10}]", false)]
        [TestCase("[{'move':[0,1]}]", false)]
        [TestCase("[{'wait':'something'}]", false)]
        [TestCase("[{'sleep':999999}]", false)]
        public void 입력_시퀀스는_실행_전에_검사한다(string json, bool expected)
        {
            bool parsed = AgentInputPlan.TryParse(JArray.Parse(json), out _, out string error);

            Assert.AreEqual(expected, parsed, error);
        }

        [Test]
        public void 분류하지_않은_도구와_빌드와_쓰기_도구는_실행하지_않는다()
        {
            var allowlist = new List<UplayTool.AllowedTool>
            {
                new() { id = "검증/A", effect = "report" },
                new() { id = "적용/B", effect = "asset_write" },
                new() { id = "빌드/C", effect = "read" }
            };

            Assert.IsNull(UplayTool.GetDenyReason("검증/A", allowlist));
            Assert.AreEqual("UNCLASSIFIED", UplayTool.GetDenyReason("검증/Z", allowlist));
            Assert.AreEqual("EFFECT_BLOCKED", UplayTool.GetDenyReason("적용/B", allowlist));
            Assert.AreEqual("BUILD_BLOCKED", UplayTool.GetDenyReason("빌드/C", allowlist));
        }

        [Test]
        public void 허용_목록의_ID는_모두_카탈로그에_있다()
        {
            foreach (var tool in UplayTool.LoadAllowlist())
                Assert.IsTrue(UPlaygroundToolCatalog.Contains(tool.id), tool.id);
        }

        [Test]
        public void 맵_프로필의_지침과_씬과_검증_도구가_실제로_있다()
        {
            var allowlist = UplayTool.LoadAllowlist();
            foreach (var profile in UplayMap.LoadProfiles())
            {
                foreach (string path in profile.guides.Concat(profile.scenes))
                    Assert.IsTrue(System.IO.File.Exists(path), path);
                foreach (string validator in profile.validators)
                    Assert.IsNull(UplayTool.GetDenyReason(validator, allowlist), validator);
            }

            Assert.AreEqual("UNSUPPORTED", UplayMap.Handle(new JObject { ["action"] = "apply" }).Code);
        }

        [Test]
        public void 대상_맵_씬이_열려_있지_않으면_검증하지_않는다()
        {
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var profile = UplayMap.LoadProfiles().First(p => !p.scenes.Contains(activeScene));

            AgentResult result = UplayMap.Handle(new JObject
            {
                ["action"] = "validate",
                ["profile"] = profile.id,
                ["validator"] = profile.validators[0]
            });

            Assert.AreEqual("TARGET_SCENE_NOT_OPEN", result.Code);
        }

        [Test]
        public void 치트는_등록한_명령과_필수_인자만_받는다()
        {
            Assert.IsFalse(UplayCheat.TryValidate("deleteEverything", new JObject(), out _, out _));
            Assert.IsFalse(UplayCheat.TryValidate("grantItem", new JObject { ["itemId"] = 1 }, out _, out _));
            Assert.IsTrue(UplayCheat.TryValidate("grantItem", new JObject { ["itemId"] = 1, ["count"] = 2 }, out _, out _));
            CollectionAssert.AllItemsAreUnique(UplayCheat.All.Select(c => c.Name));
        }

        [TestCase("{'itemId':1}", true)]
        [TestCase("[{'itemId':1}]", true)]
        [TestCase("[{'itemId':1},{'itemId':2}]", false)]
        [TestCase("[1]", false)]
        public void 치트_인자는_객체와_객체_하나짜리_배열을_받는다(string json, bool expected)
        {
            Assert.AreEqual(expected, UplayCheat.ReadArguments(JToken.Parse(json)) != null);
        }

        [Test]
        public void 같은_requestId는_한_번만_실행한다()
        {
            string id = "test-" + Guid.NewGuid();
            int executions = 0;
            AgentResult Execute()
            {
                executions++;
                return AgentResult.Ok(new { value = 1 });
            }

            AgentRequestCache.RunOnce(id, null, Execute);
            AgentResult second = AgentRequestCache.RunOnce(id, null, Execute);

            Assert.AreEqual(1, executions);
            Assert.IsTrue(second.IsOk);
            Assert.IsFalse(AgentRequestCache.RunOnce(null, null, Execute).IsOk);
        }

        [Test]
        public void 사전_조건_거부는_저장하지_않아_같은_requestId로_다시_실행한다()
        {
            string id = "test-" + Guid.NewGuid();
            int executions = 0;
            AgentResult Execute()
            {
                executions++;
                return AgentResult.Ok();
            }

            AgentResult rejected = AgentRequestCache.RunOnce(id, () => AgentResult.Fail("NOT_READY", "대기"), Execute);
            AgentResult retried = AgentRequestCache.RunOnce(id, () => null, Execute);

            Assert.IsFalse(rejected.IsOk);
            Assert.IsTrue(retried.IsOk);
            Assert.AreEqual(1, executions);
        }
    }
}
