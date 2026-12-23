using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Sound;
using UPlayGround.Manager;

namespace UPlayGround
{
    /// <summary>
    /// 등장 연출의 월드 효과와 효과음을 연출 시계로 진행한다.
    /// 연출 중에는 게임 시간이 거의 멈추므로 입자를 스스로 재생시키면 정지해 버린다.
    /// </summary>
    internal sealed class MonsterIntroEffects
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private sealed class Instance
        {
            public GameObject Root;
            public ParticleSystem[] Particles;
            public Renderer[] Meshes;
        }

        private readonly MonsterIntro.Effect[] _effects;
        private readonly Instance[] _instances;
        private readonly GameObject _holder;
        private readonly MaterialPropertyBlock _block = new();
        private float _elapsed;

        public MonsterIntroEffects(Transform actor, MonsterIntro.Effect[] effects, MonsterIntroLeapPath path)
        {
            _effects = effects ?? System.Array.Empty<MonsterIntro.Effect>();
            _instances = new Instance[_effects.Length];
            if (_effects.Length == 0) return;

            _holder = new GameObject("등장 효과");
            SceneManager.MoveGameObjectToScene(_holder, actor.gameObject.scene);
            _holder.transform.SetPositionAndRotation(actor.position, actor.rotation);
            for (int i = 0; i < _effects.Length; i++)
                if (_effects[i].prefab != null) _instances[i] = Create(_effects[i], path);
        }

        private Instance Create(MonsterIntro.Effect effect, MonsterIntroLeapPath path)
        {
            var root = UnityEngine.Object.Instantiate(effect.prefab, _holder.transform);
            root.SetActive(false);
            Vector3 anchor = effect.anchor == MonsterIntro.EffectAnchor.LeapStart ? path.Start : Vector3.zero;
            root.transform.localPosition = anchor + effect.offset;
            root.transform.localScale *= effect.scale;

            var particles = new List<ParticleSystem>();
            var meshes = new List<Renderer>();
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var parent = system.transform.parent;
                if (system.gameObject == root || parent.GetComponentInParent<ParticleSystem>(true) == null)
                    particles.Add(system);
            }
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true)) meshes.Add(renderer);
            return new Instance { Root = root, Particles = particles.ToArray(), Meshes = meshes.ToArray() };
        }

        public void Advance(float elapsed, Vector3 contact)
        {
            float previous = _elapsed;
            _elapsed = elapsed;
            for (int i = 0; i < _effects.Length; i++)
            {
                float age = elapsed - _effects[i].time;
                if (age < 0) continue;
                bool isStarting = previous < _effects[i].time || previous <= 0;
                if (isStarting && _effects[i].sound != null)
                    Svc.Sound?.PlayClip(_effects[i].sound, SoundBusType.SFX, null, _effects[i].volume);
                if (_instances[i] != null)
                    Draw(_effects[i], _instances[i], age, elapsed - previous, contact, isStarting);
            }
        }

        private void Draw(MonsterIntro.Effect effect, Instance instance, float age, float delta, Vector3 contact, bool isStarting)
        {
            bool isAlive = age < effect.seconds;
            if (instance.Root.activeSelf != isAlive) instance.Root.SetActive(isAlive);
            if (!isAlive) return;

            if (effect.anchor == MonsterIntro.EffectAnchor.PropContact)
                instance.Root.transform.position = contact + _holder.transform.rotation * effect.offset;
            foreach (var system in instance.Particles)
                system.Simulate(Mathf.Min(age, delta), true, isStarting, false);
            if (instance.Meshes.Length == 0) return;
            _block.SetFloat(ProgressId, age / effect.seconds);
            foreach (var mesh in instance.Meshes) mesh.SetPropertyBlock(_block);
        }

        public void Release()
        {
            if (_holder == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_holder);
            else UnityEngine.Object.DestroyImmediate(_holder);
        }
    }
}
