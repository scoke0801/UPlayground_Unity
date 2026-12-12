using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Combat;

namespace UPlayGround.Data.Event
{
    /// <summary>모션의 준비 구간 동안 시전자 몸의 발광과 지면 경계를 함께 표시한다.</summary>
    [Serializable]
    public sealed class BodyWindupEvent : MotionEventBase, IMotionEventTick
    {
        public GroundTelegraphEffectSequence sequencePrefab;
        [Tooltip("예고 중심을 고를 플레이어 주변 거리(최소·최대)")] public Vector2 playerGroundRadius;
        [Min(0)] public int hitPhaseIndex;

        [Tooltip("단일 서브메시 몸체 위에 그릴 준비 효과")] public Material bodyOverlay;
        [Tooltip("몸 표면 밖으로 확장되는 준비 효과")] public Material auraOverlay;
        private static readonly int Charge = Shader.PropertyToID("_WindupCharge");
        private static readonly int Origin = Shader.PropertyToID("_WindupOrigin");
        [NonSerialized] private Dictionary<GameObject, Windup> _active;

        public override string GetDisplayName() => "몸 발광과 지면 예고";

        public override void Execute(GameObject target)
        {
            OnCompleteEvent(target);
            _active ??= new Dictionary<GameObject, Windup>();
            var instance = new Windup();
            _active.Add(target, instance);
            instance.Begin(target, this);
        }

        public void Tick(GameObject target, float normalizedTime, float deltaTime)
        {
            if (_active != null && _active.TryGetValue(target, out var instance))
                instance.Update(normalizedTime);
        }

        public void Release(GameObject target)
        {
            if (_active != null && _active.TryGetValue(target, out var instance))
                instance.Release();
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (_active != null && _active.Remove(target, out var instance))
                instance.End();
        }

        private sealed class Windup
        {
            private BodyWindupEvent _settings;
            private GroundTelegraphEffectSequence _sequence;
            private SkinnedMeshRenderer[] _body;
            private Material _overlay;
            private Material _aura;
            private Transform _actor;
            private readonly List<Material> _slots = new List<Material>();

            public void Begin(GameObject target, BodyWindupEvent settings)
            {
                _settings = settings;
                _actor = target.transform;
                if (settings.bodyOverlay != null)
                    AttachOverlay(target, settings.bodyOverlay, settings.auraOverlay);
                if (settings.sequencePrefab != null)
                {
                    Vector3 center = target.transform.position;
                    int groundLayers = LayerMask.GetMask("Ground", "Default");
                    if (settings.playerGroundRadius.y > 0f && BeginParticleEvent.TrySamplePlayerGround(
                            settings.playerGroundRadius, groundLayers, 12f, out var sampled))
                        center = sampled;
                    else if (Physics.Raycast(center + Vector3.up * 2f, Vector3.down, out var ground, 12f,
                            groundLayers, QueryTriggerInteraction.Ignore))
                        center.y = ground.point.y;
                    _sequence = UnityEngine.Object.Instantiate(settings.sequencePrefab, center, Quaternion.identity);
                    _sequence.FollowMotion();
                    if (target.TryGetComponent<MonsterActor>(out var monster))
                        monster.Combat?.RecordTelegraphPosition(settings.hitPhaseIndex, center);
                }
                Update(0f);
            }

            private void AttachOverlay(GameObject target, Material template, Material auraTemplate)
            {
                _body = target.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var renderer in _body)
                {
                    // 추가 슬롯은 마지막 서브메시를 재사용한다. 몸 전체를 다시 그릴 수 있는 메시만 받는다.
                    if (renderer.sharedMesh == null || renderer.sharedMesh.subMeshCount != 1) continue;
                    renderer.GetSharedMaterials(_slots);
                    if (_slots.Count != 1) continue;
                    if (_overlay == null) _overlay = new Material(template);
                    _slots.Add(_overlay);
                    if (auraTemplate != null)
                    {
                        if (_aura == null) _aura = new Material(auraTemplate);
                        _slots.Add(_aura);
                    }
                    renderer.SetSharedMaterials(_slots);
                }
            }

            public void Update(float normalizedTime)
            {
                float progress = normalizedTime;
                if (_sequence != null)
                {
                    float elapsed = normalizedTime * (_settings.endTime - _settings.startTime);
                    _sequence.SetMotionTime(elapsed);
                    progress = elapsed / _sequence.WarningSeconds;
                }
                if (progress >= 1f)
                {
                    RestoreBody();
                    return;
                }
                if (_overlay != null)
                {
                    _overlay.SetFloat(Charge, Mathf.Clamp01(progress));
                    _overlay.SetVector(Origin, _actor.position);
                    if (_aura != null)
                    {
                        _aura.SetFloat(Charge, Mathf.Clamp01(progress));
                        _aura.SetVector(Origin, _actor.position);
                    }
                }
            }

            public void Release()
            {
                RestoreBody();
                if (_sequence == null) return;
                _sequence.Release();
                UnityEngine.Object.Destroy(_sequence.gameObject, 4f);
                _sequence = null;
            }

            private void RestoreBody()
            {
                if (_overlay == null) return;
                foreach (var renderer in _body)
                {
                    if (renderer == null) continue;
                    renderer.GetSharedMaterials(_slots);
                    bool changed = _slots.Remove(_overlay);
                    if (_aura != null) changed |= _slots.Remove(_aura);
                    if (changed) renderer.SetSharedMaterials(_slots);
                }
                if (_aura != null) UnityEngine.Object.Destroy(_aura);
                _aura = null;
                UnityEngine.Object.Destroy(_overlay);
                _overlay = null;
                _body = null;
            }

            public void End()
            {
                RestoreBody();
                if (_sequence != null)
                {
                    _sequence.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(_sequence.gameObject);
                    _sequence = null;
                }
            }
        }
    }
}
