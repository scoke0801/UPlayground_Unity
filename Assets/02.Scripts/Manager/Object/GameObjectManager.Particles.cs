using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Manager
{
    public partial class GameObjectManager : IParticleEffectService
    {
        private sealed class ParticleSlot
        {
            public GameObject prefab;
            public ParticleSystem particles;
            public bool leased, draining;
            private ParticleSystem[] _layers;
            private ParticleSystem.MinMaxGradient[] _originals;
            private float[] _originalSpeeds;
            private bool _tinted;
            private bool _retimed;

            public ParticleSystem Rent(Color tint, float durationScale)
            {
                leased = true;
                _tinted = tint.a > 0f;
                _retimed = durationScale > 0f && durationScale != 1f;
                if (_tinted || _retimed)
                {
                    _layers ??= particles.GetComponentsInChildren<ParticleSystem>(true);
                    if (_tinted) _originals ??= new ParticleSystem.MinMaxGradient[_layers.Length];
                    if (_retimed) _originalSpeeds ??= new float[_layers.Length];
                    for (int i = 0; i < _layers.Length; i++)
                    {
                        var main = _layers[i].main;
                        if (_retimed)
                        {
                            // 주효과와 보조 입자가 서로 다른 원본 속도를 유지하도록 같은 비율로 늦춘다.
                            _originalSpeeds[i] = main.simulationSpeed;
                            main.simulationSpeed = _originalSpeeds[i] / durationScale;
                        }
                        if (!_tinted) continue;
                        var color = _originals[i] = main.startColor;
                        // 색상 곡선과 투명도, 재질을 쓰는 보조층은 그대로 둔다.
                        if (color.mode == ParticleSystemGradientMode.Color)
                            main.startColor = Recolor(color.color, tint);
                        else if (color.mode == ParticleSystemGradientMode.TwoColors)
                            main.startColor = new ParticleSystem.MinMaxGradient(
                                Recolor(color.colorMin, tint), Recolor(color.colorMax, tint));
                    }
                }
                particles.gameObject.SetActive(true);
                return particles;
            }

            private static Color Recolor(Color source, Color tint)
            {
                Color result = tint * source.maxColorComponent;
                result.a = source.a;
                return result;
            }

            public void Recycle()
            {
                particles.gameObject.SetActive(false);
                draining = false;
                if (prefab != null) particles.transform.localScale = prefab.transform.localScale;
                if (!_tinted && !_retimed) return;
                for (int i = 0; i < _layers.Length; i++)
                {
                    if (!_layers[i]) continue;
                    var main = _layers[i].main;
                    if (_tinted) main.startColor = _originals[i];
                    if (_retimed) main.simulationSpeed = _originalSpeeds[i];
                }
                _tinted = _retimed = false;
            }
        }
        private readonly List<ParticleSlot> _particleSlots = new();

        /// <summary>효과별 상한에 도달하면 논리 상태와 무관하게 시각 요청만 생략한다.</summary>
        public ParticleSystem RentParticles(GameObject prefab, int maximum) =>
            RentParticles(prefab, maximum, default);

        /// <summary>부여색과 재생 시간은 대여 인스턴스에만 적용하고 즉시 반환과 자연 종료 양쪽에서 복구한다.</summary>
        public ParticleSystem RentParticles(GameObject prefab, int maximum, Color tint, float durationScale = 1f)
        {
            if (prefab == null || maximum <= 0) return null;
            int count = 0;
            foreach (var slot in _particleSlots)
            {
                if (slot.prefab != prefab || slot.particles == null) continue;
                count++;
                if (slot.leased || slot.draining) continue;
                return slot.Rent(tint, durationScale);
            }
            if (count >= maximum) return null;
            var instance = Instantiate(prefab, transform);
            var particles = instance.GetComponent<ParticleSystem>();
            if (particles == null) { Destroy(instance); return null; }
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var created = new ParticleSlot { prefab = prefab, particles = particles };
            _particleSlots.Add(created);
            return created.Rent(tint, durationScale);
        }

        /// <summary>언로드는 즉시 비우고 소화는 기존 입자를 자연 종료한다.</summary>
        public void ReturnParticles(ParticleSystem particles, bool clear)
        {
            foreach (var slot in _particleSlots)
            {
                if (slot.particles != particles || !slot.leased) continue;
                slot.leased = false; slot.draining = !clear;
                particles.Stop(true, clear ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
                if (clear) slot.Recycle();
                return;
            }
        }

        public void ReturnAfterPlayback(ParticleSystem particles)
        {
            foreach (var slot in _particleSlots)
            {
                if (slot.particles != particles || !slot.leased) continue;
                slot.leased = false;
                slot.draining = true;
                return;
            }
        }

        private void UpdateParticleReturns()
        {
            foreach (var slot in _particleSlots)
            {
                if (!slot.draining || slot.particles == null || slot.particles.IsAlive(true)) continue;
                slot.Recycle();
            }
        }

        private void DisposeParticleSlots()
        {
            foreach (var slot in _particleSlots) if (slot.particles != null) Destroy(slot.particles.gameObject);
            _particleSlots.Clear();
        }
    }
}
