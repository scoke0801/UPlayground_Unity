using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Gameplay.World;

namespace UPlayGround.EditorTools.Tests
{
    public sealed class EditorSceneryTests
    {
        private Scene _scene;
        private SceneEnvironmentRendering _owner;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _owner = Root().AddComponent<SceneEnvironmentRendering>();
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        private GameObject Root()
        {
            var root = new GameObject("검증");
            SceneManager.MoveGameObjectToScene(root, _scene);
            return root;
        }

        private MeshRenderer Box(Transform root, float x, float height = 1f)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(box, _scene);
            box.transform.SetParent(root);
            box.transform.position = new Vector3(x, height / 2f, 0);
            box.transform.localScale = new Vector3(1, height, 1);
            return box.GetComponent<MeshRenderer>();
        }

        private void Invoke(string method, params object[] args) =>
            typeof(SceneEnvironmentRendering).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_owner, args);

        private void Cull(float x) => Invoke("CullEditorScenery", 100f, new Vector3(x, 0f, 0f));

        [Test]
        public void GroupHidesAndReturnsTogetherWithHysteresis()
        {
            var root = Root().transform;
            var a = Box(root, 0);
            var b = Box(root, 40);
            Cull(143);
            Assert.IsFalse(a.forceRenderingOff || b.forceRenderingOff);
            Cull(150);
            Assert.IsTrue(a.forceRenderingOff && b.forceRenderingOff);
            Cull(143);
            Assert.IsTrue(a.forceRenderingOff && b.forceRenderingOff);
            Cull(138);
            Assert.IsFalse(a.forceRenderingOff || b.forceRenderingOff);
        }

        [Test]
        public void PreservesTallLandmarksAndOtherOwners()
        {
            var tower = Box(Root().transform, 200, 30);
            var hidden = Box(Root().transform, 200);
            hidden.forceRenderingOff = true;
            var actor = Box(Root().transform, 200);
            actor.gameObject.layer = LayerMask.NameToLayer("Player");
            Cull(0);
            Assert.IsFalse(tower.forceRenderingOff || actor.forceRenderingOff);
            Invoke("RestoreEditorScenery");
            Assert.IsTrue(hidden.forceRenderingOff);
        }

        [Test]
        public void LightRangeAndOwnershipSurviveCullingAndRestore()
        {
            var lamp = Root().AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 20f;
            var inactive = Root().AddComponent<Light>();
            inactive.enabled = false;
            var sun = Root().AddComponent<Light>();
            sun.type = LightType.Directional;
            Cull(119);
            Assert.IsTrue(lamp.enabled);
            Cull(130);
            Assert.IsFalse(lamp.enabled);
            Assert.IsTrue(sun.enabled);
            Cull(116);
            Assert.IsTrue(lamp.enabled);
            Cull(150);
            Invoke("RestoreEditorScenery");
            Assert.IsTrue(lamp.enabled);
            Assert.IsFalse(inactive.enabled);
        }

        [Test]
        public void WideContainerUsesSectionsAndRestoresSurvivingMeshes()
        {
            var root = Root().transform;
            var near = Box(root, 10);
            var far = Box(root, 200);
            Cull(0);
            Assert.IsFalse(near.forceRenderingOff);
            Assert.IsTrue(far.forceRenderingOff);
            Object.DestroyImmediate(near.gameObject);
            Invoke("RestoreEditorScenery");
            Assert.IsFalse(far.forceRenderingOff);
        }
    }
}
