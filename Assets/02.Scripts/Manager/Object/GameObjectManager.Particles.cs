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
            private bool _tinted;

            public ParticleSystem Rent(Color tint)
            {
                leased = true;
                if (tint.a > 0f)
                {
                    if (_layers == null)
                    {
                        _layers = particles.GetComponentsInChildren<ParticleSystem>(true);
                        _originals = new ParticleSystem.MinMaxGradient[_layers.Length];
                    }
                    for (int i = 0; i < _layers.Length; i++)
                    {
                        var main = _layers[i].main;
                        var color = _originals[i] = main.startColor;
                        // 색상 곡선과 투명도, 재질을 쓰는 보조층은 그대로 둔다.
                        if (color.mode == ParticleSystemGradientMode.Color)
                            main.startColor = Recolor(color.color, tint);
                        else if (color.mode == ParticleSystemGradientMode.TwoColors)
                            main.startColor = new ParticleSystem.MinMaxGradient(
                                Recolor(color.colorMin, tint), Recolor(color.colorMax, tint));
                    }
                    _tinted = true;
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
                if (!_tinted) return;
                for (int i = 0; i < _layers.Length; i++)
                {
                    if (!_layers[i]) continue;
                    var main = _layers[i].main;
                    main.startColor = _originals[i];
                }
                _tinted = false;
            }
        }
        private readonly List<ParticleSlot> _particleSlots = new();

        /// <summary>효과별 상한에 도달하면 논리 상태와 무관하게 시각 요청만 생략한다.</summary>
        public ParticleSystem RentParticles(GameObject prefab, int maximum) =>
            RentParticles(prefab, maximum, default);

        /// <summary>부여색은 대여 인스턴스에만 적용하고 즉시 반환과 자연 종료 양쪽에서 복구한다.</summary>
        public ParticleSystem RentParticles(GameObject prefab, int maximum, Color tint)
        {
            if (prefab == null || maximum <= 0) return null;
            int count = 0;
            foreach (var slot in _particleSlots)
            {
                if (slot.prefab != prefab || slot.particles == null) continue;
                count++;
                if (slot.leased || slot.draining) continue;
                return slot.Rent(tint);
            }
            if (count >= maximum) return null;
            var instance = Instantiate(prefab, transform);
            var particles = instance.GetComponent<ParticleSystem>();
            if (particles == null) { Destroy(instance); return null; }
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var created = new ParticleSlot { prefab = prefab, particles = particles };
            _particleSlots.Add(created);
            return created.Rent(tint);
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
