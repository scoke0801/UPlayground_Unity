using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UPlayGround.Components;

namespace UPlayGround.Cinematic.Tests
{
    /// <summary>근접 디더의 재질 복구가 다른 표현 상태를 매 프레임 덮어쓰지 않는지 검사한다.</summary>
    public sealed class ActorCameraProximityDitherTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _actor;
        private GameObject _cameraObject;
        private Material _original;
        private Material _runtime;
        private Material _replacement;
        private ActorCameraProximityDither _dither;
        private Renderer _renderer;

        [SetUp]
        public void SetUp()
        {
            _actor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _actor.SetActive(false);
            _renderer = _actor.GetComponent<Renderer>();
            Shader shader = Shader.Find("lilToon");
            Assert.That(shader, Is.Not.Null);
            _original = new Material(shader);
            _runtime = new Material(shader);
            _replacement = new Material(shader);
            _renderer.sharedMaterial = _original;
            _dither = _actor.AddComponent<ActorCameraProximityDither>();
            _dither.RefreshRenderers();
            _actor.SetActive(true);

            _cameraObject = new GameObject("디더 검사용 카메라", typeof(Camera));
            _cameraObject.transform.position = Vector3.one * 1000;
            Set("_camera", _cameraObject.GetComponent<Camera>());
            Set("_runtimePrepared", true);
            Set("_lastAppliedVisibility", 1f);
            Set("_fadeSpeed", 0f);
            Set("_fullyVisibleEvaluationTimer", 1f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_actor);
            Object.DestroyImmediate(_cameraObject);
            Object.DestroyImmediate(_original);
            Object.DestroyImmediate(_runtime);
            Object.DestroyImmediate(_replacement);
        }

        [Test]
        public void 제작_플레이어의_모든_메시가_카메라_내부에서_함께_숨고_복원된다()
        {
            const string runtime = "Assets/08.Models/Characters/Runtime/Player";
            const string models = "Assets/03.Prefabs/Actor/Player/Models";
            if (!AssetDatabase.IsValidFolder(runtime))
                Assert.Ignore("로컬 캐릭터 원본이 없어 제작 모델 검사를 생략합니다.");

            // 안구 이름이나 셰이더 종류에 의존하지 않고 실제 슬롯 조합을 그대로 검사한다.
            // 프리팹의 물리·애니메이션 컴포넌트를 실행하지 않도록 재질만 옮긴다.
            _actor.SetActive(false);
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { runtime, models }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!name.StartsWith("PlayerModel_", System.StringComparison.Ordinal))
                    continue;
                if (path.StartsWith(models + "/", System.StringComparison.Ordinal) &&
                    !AssetDatabase.IsValidFolder(runtime + "/" + name.Substring("PlayerModel_".Length)))
                    continue;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                foreach (var source in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (source is not MeshRenderer && source is not SkinnedMeshRenderer)
                        continue;
                    var probe = new GameObject(path + " → " + source.name);
                    probe.transform.SetParent(_actor.transform, false);
                    probe.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
                    count++;
                }
            }
            Assert.That(count, Is.Positive);
            _dither.RefreshRenderers();
            var apply = typeof(ActorCameraProximityDither).GetMethod("ApplyVisibility", PrivateInstance);
            var renderers = _actor.GetComponentsInChildren<MeshRenderer>(true);
            apply.Invoke(_dither, new object[] { 0f, true });
            foreach (var renderer in renderers)
                Assert.That(renderer.forceRenderingOff, Is.True, renderer.name);
            apply.Invoke(_dither, new object[] { 1f, false });
            foreach (var renderer in renderers)
                Assert.That(renderer.forceRenderingOff, Is.False, renderer.name);
            TestContext.WriteLine($"제작 모델 메시 {count}개 숨김과 복원 확인");
        }

        [Test]
        public void 완전히_보이는_동안_다른_시스템의_렌더러_숨김을_덮어쓰지_않는다()
        {
            _renderer.forceRenderingOff = true;
            Call("LateUpdate");
            Assert.That(_renderer.forceRenderingOff, Is.True);
            Assert.That(_renderer.sharedMaterial, Is.SameAs(_original));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 페이드_종료시_한번_복구하고_외부_재질_교체를_보존한다(bool externallyReplaced)
        {
            var infos = (System.Collections.IList)typeof(ActorCameraProximityDither)
                .GetField("_rendererInfos", PrivateInstance).GetValue(_dither);
            Assert.That(infos.Count, Is.EqualTo(1));
            infos[0].GetType().GetField("RuntimeMaterials").SetValue(infos[0], new[] { _runtime });
            Call("EnsureRuntimeMaterials");
            Assert.That(_renderer.sharedMaterial, Is.SameAs(_runtime));

            if (externallyReplaced) _renderer.sharedMaterial = _replacement;
            Set("_visibility", 0.5f);
            Call("LateUpdate");
            Assert.That(_renderer.sharedMaterial, Is.SameAs(externallyReplaced ? _replacement : _original));
            Assert.That(typeof(ActorCameraProximityDither).GetField("_hasAppliedRuntimeMaterials", PrivateInstance)
                .GetValue(_dither), Is.False);

            _renderer.forceRenderingOff = true;
            Set("_fullyVisibleEvaluationTimer", 1f);
            Call("LateUpdate");
            Assert.That(_renderer.forceRenderingOff, Is.True);
        }

        [TestCase(ShadowCastingMode.Off, false)]
        [TestCase(ShadowCastingMode.TwoSided, true)]
        public void 합성중_다른_카메라의_종료는_무시하고_렌더러_교체전에도_원래_그림자를_복원한다(
            ShadowCastingMode original, bool refresh)
        {
            var camera = _cameraObject.GetComponent<Camera>();
            var type = typeof(ActorCameraProximityDither);
            var infos = (System.Collections.IList)type.GetField("_rendererInfos", PrivateInstance).GetValue(_dither);
            var info = infos[0];
            info.GetType().GetField("SavedCasting").SetValue(info, original);
            info.GetType().GetField("InComposite").SetValue(info, true);
            Set("_drawingCamera", camera);
            _renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var end = type.GetMethod("EndPlayerFade", PrivateInstance);
            end.Invoke(_dither, new object[] { default(ScriptableRenderContext), null });
            Assert.That(_renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.ShadowsOnly));

            if (refresh)
                _dither.RefreshRenderers();
            else
                end.Invoke(_dither, new object[] { default(ScriptableRenderContext), camera });
            Assert.That(_renderer.shadowCastingMode, Is.EqualTo(original));
            Assert.That(_renderer.sharedMaterial, Is.SameAs(_original));
            Assert.That(type.GetField("_drawingCamera", PrivateInstance).GetValue(_dither), Is.Null);
        }

        [TestCase("lilToon")]
        [TestCase("Hidden/ltspass_cutout")]
        [TestCase("_lil/lilToonMulti")]
        public void 지원하는_키워드만_켜고_끄며_없는_키워드는_추가하지_않는다(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                // 일반 셰이더와 Multi는 지원하는 키워드 구성이 다르다.
                Assert.That(shader.keywordSpace.keywordCount, Is.GreaterThan(0));
                string existing = shader.keywordSpace.keywordNames[0];
                const string missing = "UPLAYGROUND_MISSING_TEST_KEYWORD";
                Assert.That(shader.keywordSpace.FindKeyword(existing).isValid, Is.True);
                var method = typeof(ActorCameraProximityDither).GetMethod(
                    "SetKeywordIfExists", BindingFlags.Static | BindingFlags.NonPublic);
                method.Invoke(null, new object[] { material, existing, true });
                Assert.That(material.IsKeywordEnabled(existing), Is.True);
                method.Invoke(null, new object[] { material, missing, true });
                Assert.That(material.IsKeywordEnabled(missing), Is.False);
                Assert.That(material.IsKeywordEnabled(existing), Is.True);
                method.Invoke(null, new object[] { material, existing, false });
                Assert.That(material.IsKeywordEnabled(existing), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void 캐릭터툰은_원본을_보존하고_복제본의_카메라_가시도만_변경한다()
        {
            var shader = Shader.Find("UPlayground/Character/CharacterToon");
            Assert.That(shader, Is.Not.Null);
            var source = new Material(shader);
            Material copy = null;
            var type = typeof(ActorCameraProximityDither);
            var list = (System.Collections.IList)type.GetField("_runtimeMaterials", PrivateInstance).GetValue(_dither);
            object info = null;
            try
            {
                var lookup = BindingFlags.NonPublic | BindingFlags.Static;
                var accepts = type.GetMethod("CanConvertMaterial", lookup);
                Assert.That(accepts.Invoke(null, new object[] { source }), Is.EqualTo(true));
                var create = type.GetMethod("CreateDitherMaterial", lookup);
                info = create.Invoke(null, new object[] { source, Texture2D.blackTexture });
                list.Add(info);
                copy = (Material)info.GetType().GetField("Material").GetValue(info);
                type.GetMethod("ApplyVisibility", PrivateInstance).Invoke(_dither, new object[] { 0.4f, false });
                Assert.That(copy.shader, Is.SameAs(shader));
                Assert.That(copy.GetFloat("_ActorCameraVisibility"), Is.EqualTo(0.4f));
                Assert.That(copy.GetTexture("_DitherTex"), Is.SameAs(Texture2D.blackTexture));
                Assert.That(source.GetFloat("_ActorCameraVisibility"), Is.EqualTo(1f));
            }
            finally
            {
                if (info != null) list.Remove(info);
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(source);
            }
        }

        private void Set(string name, object value) =>
            typeof(ActorCameraProximityDither).GetField(name, PrivateInstance).SetValue(_dither, value);

        private void Call(string name) =>
            typeof(ActorCameraProximityDither).GetMethod(name, PrivateInstance).Invoke(_dither, null);
    }
}
