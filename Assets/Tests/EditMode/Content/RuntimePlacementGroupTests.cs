using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    /// <summary>
    /// 씬 오브젝트 없이 배치 데이터만으로 몬스터 그룹을 만드는지 확인한다.
    /// 멤버는 그룹 GUID로 그룹을 찾으므로 GUID 등록, 씬 그룹 우선, 정리 뒤 재조회, 재생성 시 재사용이 맞아야 한다.
    /// 런타임 타입은 테스트 어셈블리가 참조하지 않으므로 이름으로 찾는다.
    /// </summary>
    public sealed class RuntimePlacementGroupTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly Type LoaderType = FindType("UPlayGround.Manager.World.RuntimePlacementLoader");
        private static readonly Type GroupType = FindType("UPlayGround.Group.MonsterGroupController");
        private static readonly Type EntityIdType = FindType("UPlayGround.Components.SceneEntityId");

        private Scene _scene;
        private WorldPlacementDataSO _data;
        private readonly List<GameObject> _objects = new();

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _data = ScriptableObject.CreateInstance<WorldPlacementDataSO>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject instance in _objects)
            {
                if (instance != null)
                    UnityEngine.Object.DestroyImmediate(instance);
            }
            _objects.Clear();
            EditorSceneManager.ClosePreviewScene(_scene);
            UnityEngine.Object.DestroyImmediate(_data);
        }

        [Test]
        public void 런타임_그룹은_GUID로_조회되고_정리하면_조회에서_빠진다()
        {
            _data.SetRuntimeGroups(new[] { Group("group-a", new Vector3(10f, 0f, 20f)) });
            Component loader = CreateLoader();

            Invoke(loader, "CreateRuntimeGroups");
            Component group = Resolve(loader, "group-a");
            Assert.That(group, Is.Not.Null);
            Assert.That(GuidOf(group.gameObject), Is.EqualTo("group-a"));
            Assert.That(group.transform.position, Is.EqualTo(new Vector3(10f, 0f, 20f)));
            Assert.That(group.transform.parent, Is.EqualTo(loader.transform));

            Invoke(loader, "DestroyRuntimeGroups");
            Assert.That(group == null, Is.True);
            Assert.That(Resolve(loader, "group-a"), Is.Null);
        }

        [Test]
        public void 씬에_같은_GUID의_그룹이_있으면_런타임_그룹을_만들지_않는다()
        {
            var sceneGroup = new GameObject("SceneGroup");
            _objects.Add(sceneGroup);
            SceneManager.MoveGameObjectToScene(sceneGroup, _scene);
            SetGuid(sceneGroup.AddComponent(EntityIdType), "group-a");
            Component expected = sceneGroup.AddComponent(GroupType);

            _data.SetRuntimeGroups(new[] { Group("group-a", Vector3.zero) });
            Component loader = CreateLoader();
            Invoke(loader, "CreateRuntimeGroups");

            Assert.That(Resolve(loader, "group-a"), Is.SameAs(expected));
            Assert.That(loader.GetComponentsInChildren(GroupType, true), Is.Empty);
        }

        [Test]
        public void 다시_생성해도_기존_런타임_그룹을_재사용한다()
        {
            _data.SetRuntimeGroups(new[] { Group("group-a", Vector3.zero) });
            Component loader = CreateLoader();

            Invoke(loader, "CreateRuntimeGroups");
            Component first = Resolve(loader, "group-a");
            ResetLookup(loader);
            Invoke(loader, "CreateRuntimeGroups");

            Assert.That(Resolve(loader, "group-a"), Is.SameAs(first));
            Assert.That(loader.GetComponentsInChildren(GroupType, true).Length, Is.EqualTo(1));
        }

        private Component CreateLoader()
        {
            var root = new GameObject("Loader");
            _objects.Add(root);
            SceneManager.MoveGameObjectToScene(root, _scene);
            Component loader = root.AddComponent(LoaderType);
            LoaderType.GetField("_placementData", PrivateInstance).SetValue(loader, _data);
            return loader;
        }

        private static WorldPlacementGroup Group(string guid, Vector3 position)
            => new() { groupGuid = guid, displayName = guid, position = position };

        private static void Invoke(Component loader, string method)
            => LoaderType.GetMethod(method, PrivateInstance).Invoke(loader, null);

        private static void ResetLookup(Component loader)
        {
            foreach (string field in new[] { "_groupLookupByName", "_groupLookupByGuid", "_ambiguousGroupNames", "_ambiguousGroupGuids" })
                LoaderType.GetField(field, PrivateInstance).SetValue(loader, null);
        }

        private static Component Resolve(Component loader, string guid)
        {
            var record = new WorldPlacementRecord { groupGuid = guid };
            return (Component)LoaderType.GetMethod("ResolveGroup", PrivateInstance).Invoke(loader, new object[] { record });
        }

        private static void SetGuid(Component entityId, string guid)
            => EntityIdType.GetMethod("RuntimeSetGuid").Invoke(entityId, new object[] { guid });

        private static string GuidOf(GameObject target)
            => (string)EntityIdType.GetProperty("Guid").GetValue(target.GetComponent(EntityIdType));

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null)
                    return type;
            }

            throw new InvalidOperationException($"타입을 찾지 못했습니다: {fullName}");
        }
    }
}
