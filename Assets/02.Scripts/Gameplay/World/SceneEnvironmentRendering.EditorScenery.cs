#if UNITY_EDITOR
using System.Collections.Generic;
using MagicaCloth2;
using Unity.Profiling;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    public sealed partial class SceneEnvironmentRendering
    {
        private static readonly ProfilerMarker BuildSceneryMarker = new("World.EditorScenery.Build");
        private static readonly ProfilerMarker CullSceneryMarker = new("World.EditorScenery.Cull");

        // 지형·물·캐릭터와 카메라 절단면은 그대로 둔다. 씬에 배치된 배경 메시만 묶는다.
        private sealed class SceneryGroup
        {
            public readonly List<MeshRenderer> Meshes = new();
            public Bounds Bounds;
            public bool Hidden;

            public void Add(MeshRenderer mesh)
            {
                if (Meshes.Count == 0) Bounds = mesh.bounds;
                else Bounds.Encapsulate(mesh.bounds);
                Meshes.Add(mesh);
            }

            public void SetHidden(bool hidden)
            {
                if (Hidden == hidden) return;
                Hidden = hidden;
                foreach (var mesh in Meshes)
                    if (mesh != null) mesh.forceRenderingOff = hidden;
            }
        }

        private List<SceneryGroup> _scenery;
        private readonly List<SceneryLight> _sceneryLights = new();
        private readonly List<(MagicaCloth cloth, CheckSliderSerializeData original, CheckSliderSerializeData applied)> _sceneryCloth = new();
        private float _clothDistance;
        private float _sceneryDistance;
        private Vector3 _lastSceneryEye;

        private void UpdateEditorScenery(float distance)
        {
            if (distance <= 0f)
            {
                RestoreEditorScenery();
                return;
            }
            var camera = Camera.main;
            if (camera == null) return;
            CullEditorScenery(distance, camera.transform.position);
        }

        private void CullEditorScenery(float distance, Vector3 eye)
        {
            if (_scenery != null && _sceneryDistance == distance && _clothDistance == _editorSceneryClothDistance &&
                (eye - _lastSceneryEye).sqrMagnitude < 4f) return;

            if (_scenery == null || _sceneryDistance != distance || _clothDistance != _editorSceneryClothDistance)
            {
                RestoreEditorScenery();
                BuildEditorScenery(distance);
            }
            using var sample = CullSceneryMarker.Auto();
            _lastSceneryEye = eye;
            // 경계 부근에서 앞뒤로 움직여도 묶음 전체가 깜박이지 않게 한다.
            float hideDistance = distance * 1.05f;
            foreach (var group in _scenery)
            {
                float limit = group.Hidden ? distance : hideDistance;
                group.SetHidden(group.Bounds.SqrDistance(eye) > limit * limit);
            }
            foreach (var item in _sceneryLights) item.Cull(eye, distance, hideDistance);
        }

        // 광원 중심이 아니라 빛이 닿는 구의 가장자리까지 거리를 비교한다.
        private sealed class SceneryLight
        {
            private readonly Light _light;
            private bool _hidden;

            public SceneryLight(Light light) => _light = light;

            public void Cull(Vector3 eye, float distance, float hideDistance)
            {
                if (_light == null) return;
                float limit = (_hidden ? distance : hideDistance) + _light.range;
                if ((_light.transform.position - eye).sqrMagnitude <= limit * limit) Restore();
                else if (_light.enabled)
                {
                    _light.enabled = false;
                    _hidden = true;
                }
            }

            public void Restore()
            {
                if (_hidden && _light != null) _light.enabled = true;
                _hidden = false;
            }
        }

        private void BuildEditorScenery(float distance)
        {
            using var sample = BuildSceneryMarker.Auto();
            _sceneryDistance = distance;
            _clothDistance = _editorSceneryClothDistance;
            _scenery = new List<SceneryGroup>();
            int ground = LayerMask.NameToLayer("Ground");
            var meshes = new List<MeshRenderer>();
            var lights = new List<Light>();
            var cloths = new List<MagicaCloth>();
            var sections = new Dictionary<Transform, SceneryGroup>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.layer != 0 && root.layer != ground) continue;
                root.GetComponentsInChildren(false, lights);
                foreach (var light in lights)
                {
                    if (!light.isActiveAndEnabled || (light.type != LightType.Point && light.type != LightType.Spot))
                        continue;
                    if (light.GetComponentInParent<WorldTimeFixtureGroup>() == null)
                        _sceneryLights.Add(new SceneryLight(light));
                }
                if (_clothDistance > 0f)
                {
                    root.GetComponentsInChildren(false, cloths);
                    foreach (var cloth in cloths)
                    {
                        var settings = cloth.SerializeData.cullingSettings;
                        var original = settings.distanceCullingLength;
                        if (original.GetValue(float.PositiveInfinity) <= _clothDistance) continue;
                        var applied = new CheckSliderSerializeData(true, _clothDistance);
                        _sceneryCloth.Add((cloth, original, applied));
                        settings.distanceCullingLength = applied;
                        cloth.SetParameterChange();
                    }
                }
                root.GetComponentsInChildren(false, meshes);
                if (meshes.Count == 0) continue;
                var whole = new SceneryGroup();
                foreach (var mesh in meshes)
                {
                    int layer = mesh.gameObject.layer;
                    if ((layer == 0 || layer == ground) && mesh.enabled && !mesh.forceRenderingOff)
                        whole.Add(mesh);
                }
                if (whole.Meshes.Count == 0) continue;

                // 탑처럼 수직으로 긴 랜드마크는 멀리서도 기초부터 꼭대기까지 보존한다.
                Vector3 size = whole.Bounds.size;
                float span = Mathf.Max(size.x, size.z);
                if (size.y > span) continue;
                if (span <= distance)
                {
                    _scenery.Add(whole);
                    continue;
                }

                // 여러 지역에 걸친 상위 컨테이너만 직계 자식 단위로 나눈다.
                sections.Clear();
                Transform parent = root.transform;
                foreach (var mesh in whole.Meshes)
                {
                    Transform section = mesh.transform;
                    while (section != parent && section.parent != parent) section = section.parent;
                    if (!sections.TryGetValue(section, out var group))
                    {
                        group = new SceneryGroup();
                        sections.Add(section, group);
                    }
                    group.Add(mesh);
                }
                _scenery.AddRange(sections.Values);
            }
        }

        private void RestoreEditorScenery()
        {
            if (_scenery == null) return;
            foreach (var group in _scenery) group.SetHidden(false);
            foreach (var item in _sceneryLights) item.Restore();
            _sceneryLights.Clear();
            foreach (var (cloth, original, applied) in _sceneryCloth)
            {
                if (cloth == null || cloth.SerializeData.cullingSettings.distanceCullingLength != applied) continue;
                cloth.SerializeData.cullingSettings.distanceCullingLength = original;
                cloth.SetParameterChange();
            }
            _sceneryCloth.Clear();
            _scenery = null;
        }
    }
}
#endif
