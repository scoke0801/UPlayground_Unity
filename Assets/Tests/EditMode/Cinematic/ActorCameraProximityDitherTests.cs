using System.Reflection;
using NUnit.Framework;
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
