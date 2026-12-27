using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Item;
using UPlayGround.Data.Event;
using UPlayGround.Particle;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>Addressable 캐릭터 모델을 격리된 스테이지에 표시하는 UI 프리뷰 렌더러.</summary>
    [DisallowMultipleComponent]
    public sealed class UICharacterPreviewRenderer : MonoBehaviour
    {
        [Header("출력")]
        [SerializeField] private RawImage _display;
        [SerializeField, Min(256)] private int _textureSize = 1024;

        [Header("카메라")]
        [SerializeField, Range(15f, 60f)] private float _fieldOfView = 30f;
        [SerializeField, Range(0.75f, 1.25f)] private float _cameraDistanceScale = 1.03f;
        [SerializeField, Range(0.5f, 1f)] private float _horizontalFramingWeight = 0.62f;
        [Tooltip("양수일수록 모델이 프리뷰 화면 위쪽에 배치됩니다.")]
        [SerializeField, Range(-0.15f, 0.15f)] private float _modelVerticalOffset = 0.045f;
        [SerializeField] private float _initialYaw;

        [Header("조명")]
        [SerializeField, Min(0f)] private float _keyLightIntensity = 1.25f;
        [SerializeField, Min(0f)] private float _fillLightIntensity = 0.65f;
        [SerializeField] private Color _keyLightColor = new(1f, 0.93f, 0.84f, 1f);
        [SerializeField] private Color _fillLightColor = new(0.55f, 0.72f, 1f, 1f);

        private GameObject _previewStage;
        private Transform _characterRoot;
        private Transform _loadingRoot;
        private Camera _previewCamera;
        private RenderTexture _renderTexture;
        private GameObject _currentPreviewCharacter;
        private IAssetLease<GameObject> _currentModelLease;
        private GameObject[] _currentPreservedInactiveObjects;
        private Renderer[] _currentPreservedDisabledRenderers;
        private CancellationTokenSource _loadCancellation;
        private float _currentRotation;
        private bool _isPreviewVisible;
        private readonly System.Collections.Generic.List<PreviewParticle> _particles = new();
        private sealed class PreviewParticle
        {
            internal GameObject Visual;
            internal float Start;
            internal float End;
            internal WeaponSlashVfxSpawner Blade;
            internal SlashVFXEvent Slash;
            internal bool Played;
        }

        private readonly System.Collections.Generic.List<ParentConstraint> _weaponSockets = new();
        private readonly System.Collections.Generic.List<Vector2> _verticalLimits = new();
        private readonly System.Collections.Generic.List<float> _cameraHeights = new();
        private MotionKey _skillKey;
        private MotionSet _skillMotion;
        private PlayableGraph _previewGraph;
        private AnimationPlayableOutput _output;
        private AnimationClipPlayable _clip;
        private float _elapsed;
        private int _clipIndex = -1;
        private CharacterActorType _skillOwner;

        /// <summary>성장 화면 전용으로 모션의 클립만 평가한다. 어빌리티와 모션 이벤트는 실행하지 않는다.</summary>
        internal void PreviewSkill(CharacterActorType owner, MotionKey key)
        {
            if (!key.IsValid)
            {
                HidePreview();
                return;
            }
            if (_skillOwner == owner && _skillKey.Equals(key) && _currentPreviewCharacter != null) return;
            _skillKey = key;
            if (_skillOwner == owner && _currentPreviewCharacter != null && StartSkill(_currentPreviewCharacter))
                return;
            HidePreview();
            _skillOwner = owner;
            _skillKey = key;
            _previewStage.transform.position = Vector3.up * 1500f;
            _display.uvRect = new Rect(0, .23f, 1, .54f);
            ShowPreview(owner);
        }

        private bool StartSkill(GameObject model)
        {
            var definition = UISvc.Party.GetCharacterDefinition(_skillOwner);
            var controller = model.GetComponentInChildren<PlayerActorAnimator>(true);
            if (!controller || !definition || !controller.PlayerMotionSet) return false;
            var motion = controller.PlayerMotionSet.GetAbilityMotionAsset(definition.defaultWeaponType, _skillKey)?.motionSet;
            var animator = model.GetComponentInChildren<Animator>();
            if (motion == null || motion.TotalDuration <= 0 || !animator) return false;
            if (!_previewGraph.IsValid())
            {
                animator.fireEvents = false;
                animator.applyRootMotion = false;
                _previewGraph = PlayableGraph.Create("성장 기술 미리보기");
                _previewGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                _output = AnimationPlayableOutput.Create(_previewGraph, "모델", animator);
                _previewGraph.Play();
            }
            _cameraHeights.Clear();
            _skillMotion = motion;
            PrepareParticles(model);
            _clipIndex = -1;
            _elapsed = 0;
            SampleSkill();
            FrameSkill(model);
            return true;
        }

        private void SampleSkill()
        {
            if (!_skillMotion.GetMotionAtTime(_elapsed, out int index, out float localTime)) return;
            var segment = _skillMotion.motions[index];
            if (!segment.motionClip) return;
            if (index != _clipIndex)
            {
                _clipIndex = index;
                if (_clip.IsValid()) _previewGraph.DestroyPlayable(_clip);
                _clip = AnimationClipPlayable.Create(_previewGraph, segment.motionClip);
                _clip.SetSpeed(0);
                _output.SetSourcePlayable(_clip);
            }
            _clip.SetTime(segment.ClipStartTime + localTime * (segment.playbackSpeed > 0 ? segment.playbackSpeed : 1));
            _previewGraph.Evaluate(0);
            // 일시정지 중 수동 평가한 손 포즈는 일반 제약 계산보다 늦다. 같은 프레임에 검과 검기 기준점을 맞춘다.
            foreach (var socket in _weaponSockets)
            {
                if (!socket || socket.sourceCount == 0) continue;
                var bone = socket.GetSource(0).sourceTransform;
                if (bone) WeaponSlashVfxSpawner.PlaceConstrainedFromSourcePose(socket, bone.position, bone.rotation);
            }
            if (_cameraHeights.Count > 1)
            {
                float frame = Mathf.Clamp01(_elapsed / _skillMotion.TotalDuration) * (_cameraHeights.Count - 1);
                int i = Mathf.Min((int)frame, _cameraHeights.Count - 2);
                Vector3 position = _previewCamera.transform.position;
                position.y = Mathf.Lerp(_cameraHeights[i], _cameraHeights[i + 1], frame - i);
                // 두 표본 사이에서 빠르게 치솟는 검도 현재 손 위치를 기준으로 한 번 더 보정한다.
                var range = MeasurePose(out _, out _);
                float half = _cameraDistance * _slope.y;
                float low = range.max.y - half;
                float high = range.min.y + half;
                position.y = _frameOrigin.y + (low <= high
                    ? Mathf.Clamp(position.y - _frameOrigin.y, low, high)
                    : (low + high) * .5f);
                position.z = _frameOrigin.z + Mathf.Max(_cameraDistance, range.size.y / (2 * _slope.y));
                _previewCamera.transform.position = position;
            }
        }

        // 이벤트 객체를 실행하면 전투 풀과 타격 판정에 접근한다. 그림만 복제해 격리된 자식으로 재생한다.
        private void PrepareParticles(GameObject model)
        {
            ClearParticles();
            var blade = model.GetComponentInChildren<WeaponSlashVfxSpawner>();
            var bones = model.GetComponentsInChildren<Transform>();
            foreach (var effect in _skillMotion.GetEventsInRange(0, _skillMotion.TotalDuration))
            {
                GameObject prefab;
                Transform parent = model.transform;
                float duration;
                if (effect is SlashVFXEvent slash && blade)
                {
                    prefab = slash.vfxPrefab ? slash.vfxPrefab : blade.SlashVfxPrefab;
                    duration = slash.destroyDelay;
                }
                else if (effect is BeginParticleEvent particle && particle.preparedWindup == null)
                {
                    if (particle.useCurrentHitTarget || particle.projectToGround) continue;
                    prefab = particle.particlePrefab;
                    duration = particle.particleLifeTime;
                    if (!string.IsNullOrWhiteSpace(particle.spawnPointName))
                        foreach (var bone in bones)
                            if (bone.name == particle.spawnPointName) { parent = bone; break; }
                }
                else continue;
                if (!prefab || prefab.GetComponentInChildren<MonoBehaviour>(true)
                    || prefab.GetComponentInChildren<Collider>(true) || prefab.GetComponentInChildren<AudioSource>(true)
                    || !prefab.GetComponentInChildren<ParticleSystem>(true)
                    || !_skillMotion.TryGetEventGlobalStart(effect, out float start)) continue;
                var visual = Instantiate(prefab, _loadingRoot, false);
                visual.SetActive(false);
                visual.transform.SetParent(parent, false);
                SetLayerRecursively(visual, model.layer);
                foreach (var system in visual.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    main.useUnscaledTime = true;
                    main.stopAction = ParticleSystemStopAction.None;
                    main.playOnAwake = true;
                    var collision = system.collision;
                    collision.enabled = false;
                    var trigger = system.trigger;
                    trigger.enabled = false;
                }
                if (effect is BeginParticleEvent emitter)
                    visual.transform.SetLocalPositionAndRotation(emitter.offset,
                        prefab.transform.localRotation * Quaternion.Euler(emitter.rotationOffset));
                if (effect is SlashVFXEvent sweep)
                    visual.transform.localScale *= sweep.scale;
                _particles.Add(new PreviewParticle
                {
                    Visual = visual, Start = start, End = duration > 0 ? start + duration : _skillMotion.TotalDuration,
                    Blade = blade, Slash = effect as SlashVFXEvent
                });
            }
        }

        private void ClearParticles()
        {
            foreach (var effect in _particles)
                if (effect.Visual)
                {
                    effect.Visual.SetActive(false);
                    DestroyPreviewObject(effect.Visual);
                }
            _particles.Clear();
        }

        private void PlayParticles(bool loop)
        {
            foreach (var effect in _particles)
            {
                if (loop)
                {
                    effect.Played = false;
                    effect.Visual.SetActive(false);
                }
                if (_elapsed < effect.Start || _elapsed >= effect.End)
                {
                    if (effect.Visual.activeSelf) effect.Visual.SetActive(false);
                    continue;
                }
                if (effect.Played) continue;
                effect.Played = true;
                if (effect.Slash is { } slash)
                {
                    var origin = _currentPreviewCharacter.transform;
                    if (!WeaponSlashVfxSpawner.TryGetSpawnPose(effect.Blade.BladeBase, effect.Blade.BladeTip, origin,
                            slash.positionOffset, slash.positionSpace == SlashVFXPositionSpace.World, slash.rotationOffset,
                            slash.rotationSpace == SlashVFXRotationSpace.World, origin.rotation, out var position, out var rotation))
                        continue;
                    effect.Visual.transform.SetPositionAndRotation(position, rotation);
                }
                effect.Visual.SetActive(true);
            }
        }

        // 첫 프레임의 웅크린 자세만으로 거리를 정하면 후속 동작에서 머리와 발이 잘린다.
        private void FrameSkill(GameObject model)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (!animator || !animator.isHuman)
            {
                FrameCamera(model);
                _previewCamera.transform.position += Vector3.forward *
                    (_previewCamera.transform.position.z - model.transform.position.z);
                _previewCamera.farClipPlane *= 3f;
                return;
            }
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _weapons.Clear();
            foreach (var socket in _weaponSockets)
                foreach (var mesh in socket.GetComponentsInChildren<Renderer>())
                    if (mesh.enabled && (mesh is MeshRenderer || mesh is SkinnedMeshRenderer))
                        _weapons.Add(mesh);

            Vector3 origin = _frameOrigin = model.transform.position;
            float tangent = Mathf.Tan(_previewCamera.fieldOfView * Mathf.Deg2Rad * .5f) * .9f;
            float slopeX = tangent * _previewCamera.aspect * _display.uvRect.width;
            float slopeY = tangent * _display.uvRect.height;
            _slope = new Vector2(slopeX, slopeY);
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float farthest = 0, nearest = 0;
            // 재생 전 한 번만 측정한다. 도약은 높이로 따라가고 줌과 좌우 구도는 고정한다.
            _verticalLimits.Clear();
            int samples = Mathf.Clamp(Mathf.CeilToInt(_skillMotion.TotalDuration * 60f), 32, 180);
            for (int i = 0; i <= samples; i++)
            {
                _elapsed = _skillMotion.TotalDuration * i / samples;
                SampleSkill();
                Rect range = MeasurePose(out float back, out float front);
                farthest = Mathf.Min(farthest, back);
                nearest = Mathf.Max(nearest, front);
                minX = Mathf.Min(minX, range.xMin);
                maxX = Mathf.Max(maxX, range.xMax);
                _verticalLimits.Add(new Vector2(range.yMin, range.yMax));
            }

            // 앞뒤 자세를 함께 보고 부드러운 높이 경로를 만든 뒤 모든 자세에 필요한 거리를 구한다.
            float distance = Mathf.Max(nearest + .2f, (maxX - minX) / (2 * slopeX));
            foreach (var limits in _verticalLimits)
                distance = Mathf.Max(distance, (limits.y - limits.x) / (2 * slopeY));
            int radius = Mathf.Clamp(Mathf.RoundToInt(.15f * samples / _skillMotion.TotalDuration), 2, 12);
            for (int i = 0; i <= samples; i++)
            {
                float sum = 0, weights = 0;
                for (int j = -radius; j <= radius; j++)
                {
                    Vector2 range = _verticalLimits[Mathf.Clamp(i + j, 0, samples)];
                    float weight = radius + 1 - Mathf.Abs(j);
                    sum += (range.x + range.y) * .5f * weight;
                    weights += weight;
                }
                Vector2 limits = _verticalLimits[i];
                float half = distance * slopeY;
                float y = Mathf.Clamp(sum / weights, limits.y - half, limits.x + half);
                _cameraHeights.Add(origin.y + y);
            }
            _cameraDistance = distance;
            _previewCamera.transform.SetPositionAndRotation(
                new Vector3(origin.x + (minX + maxX) * .5f, _cameraHeights[0], origin.z + distance),
                Quaternion.LookRotation(Vector3.back, Vector3.up));
            _previewCamera.nearClipPlane = .1f;
            _previewCamera.farClipPlane = distance - farthest + 2f;
            _elapsed = 0;
            SampleSkill();
        }

        private readonly System.Collections.Generic.List<Renderer> _weapons = new();
        private Transform _head, _leftFoot, _rightFoot, _leftHand, _rightHand;
        private Vector3 _frameOrigin;
        private Vector2 _slope;
        private float _cameraDistance;

        // 양의 Z가 카메라 방향이다. 가까운 꼭짓점은 원근에 따라 더 넓게 잡는다.
        private Rect MeasurePose(out float back, out float front)
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            float farthest = 0, nearest = 0;
            void Include(Vector3 world)
            {
                Vector3 p = world - _frameOrigin;
                min = Vector2.Min(min, (Vector2)p - _slope * p.z);
                max = Vector2.Max(max, (Vector2)p + _slope * p.z);
                farthest = Mathf.Min(farthest, p.z);
                nearest = Mathf.Max(nearest, p.z);
            }
            Include(_head.position + Vector3.up * .27f);
            Include(_leftFoot.position - Vector3.up * .12f);
            Include(_rightFoot.position - Vector3.up * .12f);
            Include(_rightHand.position);
            Include(_leftHand.position);
            // 이펙트용 기준점은 비활성 무기에도 남을 수 있어 실제 장착한 메시만 측정한다.
            foreach (var mesh in _weapons)
            {
                var box = mesh.localBounds;
                var matrix = mesh.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                    Include(matrix.MultiplyPoint3x4(new Vector3(
                        (corner & 1) == 0 ? box.min.x : box.max.x,
                        (corner & 2) == 0 ? box.min.y : box.max.y,
                        (corner & 4) == 0 ? box.min.z : box.max.z)));
            }
            back = farthest;
            front = nearest;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void PrepareWeapon(GameObject model)
        {
            var definition = UISvc.Party.GetCharacterDefinition(_skillOwner);
            _weaponSockets.Clear();
            // 생활 도구도 손 본에 붙어 있으므로 전부 숨긴 뒤 실제 무기 소켓만 다시 켠다.
            foreach (var equipment in model.GetComponentsInChildren<PlayerEquipment>(true))
                equipment.HideEquipmentForPresentationPreview();
            foreach (var trail in model.GetComponentsInChildren<TrailRenderer>(true))
            {
                trail.emitting = false;
                trail.Clear();
                trail.enabled = false;
            }
            var root = WeaponAttachmentResolver.FindWeaponRoot(model.transform);
            if (!root || !definition) return;
            var constraints = new System.Collections.Generic.List<ParentConstraint>();
            var bindings = new System.Collections.Generic.List<WeaponSocketBinding>();
            WeaponAttachmentResolver.CollectBindings(model.transform, root, constraints, bindings);
            root.gameObject.SetActive(true);
            foreach (var socket in constraints)
                if (socket && socket.transform != root) socket.gameObject.SetActive(false);
            Attach(EquipPosition.RightHand);
            if (WeaponAttachmentResolver.IsPairedWeaponType(definition.defaultWeaponType, null))
                Attach(EquipPosition.LeftHand);

            void Attach(EquipPosition hand)
            {
                var socket = WeaponAttachmentResolver.Resolve(hand, definition.defaultWeaponType,
                    model.transform, root, constraints, bindings, null, logFailure: false);
                if (!socket || socket.sourceCount < 1) return;
                socket.gameObject.SetActive(true);
                for (int i = 0; i < socket.sourceCount; i++)
                {
                    var source = socket.GetSource(i);
                    source.weight = i == 0 ? 1 : 0;
                    socket.SetSource(i, source);
                }
                socket.enabled = false;
                _weaponSockets.Add(socket);
                var weapon = definition.startingEquipment?.Find(item => item && item.weaponType == definition.defaultWeaponType);
                if (!weapon || weapon.visualMode != EquipmentVisualMode.Prefab || !weapon.equipmentPrefab) return;
                var display = Instantiate(weapon.equipmentPrefab, socket.transform, false);
                display.transform.localPosition = Vector3.zero;
                display.SetActive(true);
            }
        }

        /// <summary>모델 프리뷰와 초상화 폴백의 표시 전환을 화면에 알린다.</summary>
        public event Action<bool> PreviewVisibilityChanged;
        /// <summary>모델을 표시할 수 없을 때 초상화 폴백을 허용하도록 알린다.</summary>
        public event Action PreviewLoadFailed;

        public bool IsPreviewVisible => _isPreviewVisible;

        private void Awake()
        {
            Initialize(_display);
        }

        /// <summary>출력 RawImage를 연결하고 프리뷰 전용 렌더 스테이지를 준비한다.</summary>
        public void Initialize(RawImage display)
        {
            if (display != null)
                _display = display;

            EnsureRenderStage();
            if (_display == null)
                return;

            _display.texture = _renderTexture;
            _display.raycastTarget = true;
            _display.enabled = _isPreviewVisible;
        }

        /// <summary>현재 플레이어 캐릭터의 모델을 프리뷰한다.</summary>
        public void ShowPreview()
        {
            CharacterActorType type = UISvc.Party?.ActiveCharacterType
                                      ?? CharacterActorType.None;
            ShowPreview(type);
        }

        /// <summary>선택한 캐릭터의 Addressable 모델을 비동기로 교체한다.</summary>
        public void ShowPreview(CharacterActorType characterType)
        {
            CancelPendingLoad();

            if (characterType == CharacterActorType.None)
            {
                ReleaseCurrentPreview();
                return;
            }
            if (!EnsureRenderStage())
            {
                ReleaseCurrentPreview();
                PreviewLoadFailed?.Invoke();
                return;
            }

            _loadCancellation = new CancellationTokenSource();
            LoadPreviewAsync(characterType, _loadCancellation.Token).Forget();
        }

        /// <summary>게임 액터가 없는 검수된 펫 표현 프리팹만 격리 스테이지에 표시한다.</summary>
        public bool ShowPetPreview(UPlayGround.Data.Pet.PetDefinitionSO definition, string appearanceId)
        {
            CancelPendingLoad();
            Initialize(_display);
            if (definition?.previewPrefab == null || !EnsureRenderStage()) return false;
            var prefab = definition.previewPrefab;
            foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour != null && behaviour.GetType().FullName != "Animancer.AnimancerComponent") return false;
            var prepared = Instantiate(prefab, _loadingRoot, false);
            PreparePreviewInstance(prepared);
            prepared.transform.SetParent(_characterRoot, false);
            prepared.transform.localRotation = Quaternion.Euler(0f, _initialYaw, 0f);
            var appearance = definition.FindAppearance(appearanceId);
            var body = prepared.GetComponentInChildren<SkinnedMeshRenderer>();
            if (body != null && appearance != null)
            {
                var materials = body.sharedMaterials;
                if (materials.Length > 0) materials[0] = appearance.body;
                if (materials.Length > 1) materials[1] = appearance.face;
                body.sharedMaterials = materials;
            }
            ReleaseCurrentPreview();
            _currentPreviewCharacter = prepared;
            _previewStage.SetActive(true); prepared.SetActive(true);
            UPlayGround.Components.Pet.PetPresentation.PlayPreviewIdle(prepared, definition.previewIdle);
            FrameCamera(prepared, false); _previewCamera.enabled = true; SetPreviewVisible(true);
            return true;
        }

        /// <summary>프리뷰 카메라와 모델 임대를 즉시 해제한다.</summary>
        public void HidePreview()
        {
            CancelPendingLoad();
            _skillOwner = CharacterActorType.None;
            _skillKey = default;
            ReleaseCurrentPreview();
        }

        /// <summary>현재 모델을 지정한 Y축 각도만큼 회전한다.</summary>
        public void RotateCharacter(float yawDelta)
        {
            if (_currentPreviewCharacter == null)
                return;

            _currentRotation = Mathf.Repeat(_currentRotation + yawDelta, 360f);
            _currentPreviewCharacter.transform.localRotation =
                Quaternion.Euler(0f, _currentRotation, 0f);
        }

        /// <summary>기존 프리뷰 소비자가 사용할 출력 텍스처를 반환한다.</summary>
        public RenderTexture GetRenderTexture()
        {
            EnsureRenderStage();
            return _renderTexture;
        }

        private async UniTaskVoid LoadPreviewAsync(
            CharacterActorType characterType,
            CancellationToken cancellationToken)
        {
            IAssetLease<GameObject> acquiredLease = null;
            GameObject preparedInstance = null;
            GameObject[] preservedInactiveObjects = null;
            Renderer[] preservedDisabledRenderers = null;
            try
            {
                IUIPartyService party = UISvc.Party;
                if (party == null)
                    throw new InvalidOperationException("UI 파티 서비스가 없습니다.");

                string owner = $"{nameof(UICharacterPreviewRenderer)}.{GetInstanceID()}";
                acquiredLease = await party.AcquireCharacterPreviewModelAsync(
                    characterType,
                    owner,
                    cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                if (acquiredLease?.Asset == null)
                    throw new InvalidOperationException("프리뷰 모델 에셋이 비어 있습니다.");

                preparedInstance = Instantiate(
                    acquiredLease.Asset,
                    _loadingRoot,
                    false);
                preparedInstance.SetActive(false);
                if (_skillKey.IsValid) PrepareWeapon(preparedInstance);
                PreparePreviewInstance(preparedInstance, _skillKey.IsValid);
                CapturePrefabVisibilityState(
                    preparedInstance,
                    out preservedInactiveObjects,
                    out preservedDisabledRenderers);

                preparedInstance.transform.SetParent(_characterRoot, false);
                _currentRotation = _skillKey.IsValid ? 58f : _initialYaw;
                preparedInstance.transform.SetLocalPositionAndRotation(
                    Vector3.zero,
                    Quaternion.Euler(0f, _currentRotation, 0f));
                preparedInstance.transform.localScale = Vector3.one;

                _previewStage.SetActive(true);
                preparedInstance.SetActive(true);

                if (_skillKey.IsValid && !StartSkill(preparedInstance))
                {
                    ReleaseCurrentPreview();
                    PreviewLoadFailed?.Invoke();
                    return;
                }
                if (!_skillKey.IsValid && !PlayIdleMotion(preparedInstance))
                {
                    throw new InvalidOperationException(
                        $"{characterType} 프리뷰 대기 모션을 재생할 수 없습니다.");
                }
                RestorePrefabVisibilityState(
                    preservedInactiveObjects,
                    preservedDisabledRenderers);
                if (!_skillKey.IsValid) FrameCamera(preparedInstance);

                GameObject previousInstance = _currentPreviewCharacter;
                IAssetLease<GameObject> previousLease = _currentModelLease;
                _currentModelLease = acquiredLease;
                acquiredLease = null;
                _currentPreviewCharacter = preparedInstance;
                _currentPreservedInactiveObjects = preservedInactiveObjects;
                _currentPreservedDisabledRenderers = preservedDisabledRenderers;
                preparedInstance = null;
                preservedInactiveObjects = null;
                preservedDisabledRenderers = null;

                ReleasePreviewInstance(previousInstance, previousLease);
                _previewCamera.enabled = true;
                SetPreviewVisible(true);
            }
            catch (OperationCanceledException)
            {
                // 선택 변경과 화면 닫기는 정상적인 취소 경로다.
            }
            catch (Exception exception)
            {
                ReleaseCurrentPreview();
                PreviewLoadFailed?.Invoke();
                Debug.LogError(
                    $"[UICharacterPreviewRenderer] {characterType} 모델 프리뷰 로드 실패: " +
                    exception.Message,
                    this);
            }
            finally
            {
                ReleasePreviewInstance(preparedInstance, acquiredLease);
            }
        }

        private bool EnsureRenderStage()
        {
            if (_previewStage != null)
                return _previewCamera != null && _renderTexture != null;

            int previewLayer = LayerMask.NameToLayer("CharacterPreview");
            if (previewLayer < 0)
            {
                Debug.LogError(
                    "[UICharacterPreviewRenderer] CharacterPreview 레이어가 없습니다.",
                    this);
                return false;
            }

            _previewStage = new GameObject(
                $"CharacterPreviewStage_{GetInstanceID()}");
            _previewStage.hideFlags = HideFlags.DontSave;
            _previewStage.SetActive(false);

            _characterRoot = new GameObject("CharacterRoot").transform;
            _characterRoot.SetParent(_previewStage.transform, false);

            _loadingRoot = new GameObject("LoadingRoot").transform;
            _loadingRoot.SetParent(_previewStage.transform, false);
            _loadingRoot.gameObject.SetActive(false);

            GameObject cameraObject = new("PreviewCamera", typeof(Camera));
            cameraObject.transform.SetParent(_previewStage.transform, false);
            _previewCamera = cameraObject.GetComponent<Camera>();
            _previewCamera.enabled = false;
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = Color.clear;
            _previewCamera.cullingMask = 1 << previewLayer;
            _previewCamera.fieldOfView = _fieldOfView;
            _previewCamera.allowHDR = true;
            _previewCamera.allowMSAA = true;

            CreatePreviewLight(
                "KeyLight",
                new Vector3(35f, -35f, 0f),
                _keyLightColor,
                _keyLightIntensity,
                previewLayer);
            CreatePreviewLight(
                "FillLight",
                new Vector3(20f, 145f, 0f),
                _fillLightColor,
                _fillLightIntensity,
                previewLayer);

            int size = Mathf.Max(256, _textureSize);
            _renderTexture = new RenderTexture(
                size,
                size,
                24,
                RenderTextureFormat.ARGB32)
            {
                name = $"RT_CharacterPreview_{GetInstanceID()}",
                antiAliasing = 4,
                useMipMap = false,
                autoGenerateMips = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            _renderTexture.Create();
            _previewCamera.targetTexture = _renderTexture;
            return true;
        }

        private void CreatePreviewLight(
            string objectName,
            Vector3 eulerAngles,
            Color color,
            float intensity,
            int previewLayer)
        {
            GameObject lightObject = new(objectName, typeof(Light));
            lightObject.transform.SetParent(_previewStage.transform, false);
            lightObject.transform.localRotation = Quaternion.Euler(eulerAngles);

            Light previewLight = lightObject.GetComponent<Light>();
            previewLight.type = LightType.Directional;
            previewLight.color = color;
            previewLight.intensity = intensity;
            previewLight.shadows = LightShadows.None;
            previewLight.cullingMask = 1 << previewLayer;
        }

        private static void PreparePreviewInstance(GameObject instance, bool skill = false)
        {
            SetLayerRecursively(instance, LayerMask.NameToLayer("CharacterPreview"));

            PlayerEquipment[] equipmentComponents =
                instance.GetComponentsInChildren<PlayerEquipment>(true);
            for (int i = 0; !skill && i < equipmentComponents.Length; i++)
                equipmentComponents[i].HideEquipmentForPresentationPreview();

            MonoBehaviour[] behaviours =
                instance.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null || (!skill && IsPreviewAnimationComponent(behaviour)))
                    continue;

                behaviour.enabled = false;
            }

            Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animators[i].updateMode = AnimatorUpdateMode.UnscaledTime;
            }

            Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            Rigidbody[] rigidbodies = instance.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].useGravity = false;
            }

            AudioSource[] audioSources =
                instance.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < audioSources.Length; i++)
                audioSources[i].enabled = false;

            ParticleSystem[] particles =
                instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
        }

        private static void CapturePrefabVisibilityState(
            GameObject instance,
            out GameObject[] inactiveObjects,
            out Renderer[] disabledRenderers)
        {
            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            var inactive = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < transforms.Length; i++)
            {
                GameObject target = transforms[i].gameObject;
                if (target != instance && !target.activeSelf)
                    inactive.Add(target);
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            var disabled = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
                if (!renderers[i].enabled)
                    disabled.Add(renderers[i]);

            inactiveObjects = inactive.ToArray();
            disabledRenderers = disabled.ToArray();
        }

        private static void RestorePrefabVisibilityState(
            GameObject[] inactiveObjects,
            Renderer[] disabledRenderers)
        {
            if (inactiveObjects != null)
            {
                for (int i = 0; i < inactiveObjects.Length; i++)
                {
                    GameObject target = inactiveObjects[i];
                    if (target != null && target.activeSelf)
                        target.SetActive(false);
                }
            }

            if (disabledRenderers == null)
                return;

            for (int i = 0; i < disabledRenderers.Length; i++)
            {
                Renderer renderer = disabledRenderers[i];
                if (renderer != null && renderer.enabled)
                    renderer.enabled = false;
            }
        }

        private static bool IsPreviewAnimationComponent(MonoBehaviour behaviour)
        {
            if (behaviour is ActorAnimator)
                return true;

            Type type = behaviour.GetType();
            return type.Namespace == "Animancer"
                   && type.Name == "AnimancerComponent";
        }

        private static bool PlayIdleMotion(GameObject instance)
        {
            PlayerActorAnimator animator =
                instance.GetComponentInChildren<PlayerActorAnimator>(true);
            return animator != null && animator.TryPlayPresentationIdle();
        }

        private void FrameCamera(GameObject instance, bool useHumanoidBounds = true)
        {
            Bounds bounds;
            bool hasBounds = useHumanoidBounds ? TryCalculateRenderableBounds(instance, out bounds)
                : TryEncapsulateBounds(instance.GetComponentsInChildren<Renderer>(false), out bounds);
            if (!hasBounds)
            {
                bounds = new Bounds(
                    instance.transform.position + Vector3.up,
                    new Vector3(1f, 2f, 1f));
            }

            float aspect = _renderTexture != null && _renderTexture.height > 0
                ? (float)_renderTexture.width / _renderTexture.height
                : 1f;
            float distance = CalculateCameraDistance(
                bounds.extents,
                _fieldOfView,
                aspect,
                _cameraDistanceScale,
                useHumanoidBounds ? _horizontalFramingWeight : 1f);
            if (!useHumanoidBounds) distance += bounds.extents.z;
            Vector3 target = bounds.center
                             - Vector3.up * bounds.size.y * _modelVerticalOffset;
            _previewCamera.transform.SetPositionAndRotation(
                target + Vector3.forward * distance,
                Quaternion.LookRotation(Vector3.back, Vector3.up));
            _previewCamera.nearClipPlane = Mathf.Max(
                0.01f,
                distance - bounds.size.magnitude);
            _previewCamera.farClipPlane =
                distance + bounds.size.magnitude * 2f;
        }

        internal static float CalculateCameraDistance(
            Vector3 extents,
            float verticalFieldOfView,
            float aspect,
            float distanceScale,
            float horizontalWeight)
        {
            float halfVerticalRadians =
                Mathf.Deg2Rad * Mathf.Clamp(verticalFieldOfView, 1f, 179f) * 0.5f;
            float verticalDistance = extents.y / Mathf.Tan(halfVerticalRadians);
            float horizontalHalfRadians = Mathf.Atan(
                Mathf.Tan(halfVerticalRadians) * Mathf.Max(0.01f, aspect));
            float horizontalDistance = extents.x
                                       / Mathf.Tan(horizontalHalfRadians)
                                       * Mathf.Clamp(horizontalWeight, 0.5f, 1f);
            return Mathf.Max(0.1f, Mathf.Max(verticalDistance, horizontalDistance))
                   * Mathf.Clamp(distanceScale, 0.75f, 1.25f);
        }

        private static bool TryCalculateRenderableBounds(
            GameObject instance,
            out Bounds bounds)
        {
            if (TryCalculateHumanoidBounds(instance, out bounds))
                return true;

            SkinnedMeshRenderer[] characterRenderers =
                instance.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            if (TryEncapsulateBounds(characterRenderers, out bounds))
                return true;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(false);
            return TryEncapsulateBounds(renderers, out bounds);
        }

        private static bool TryCalculateHumanoidBounds(
            GameObject instance,
            out Bounds bounds)
        {
            Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator animator = animators[i];
                if (animator == null || animator.avatar == null || !animator.isHuman)
                    continue;

                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (head == null || hips == null || leftFoot == null || rightFoot == null)
                    continue;

                float floor = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                float skeletalHeight = head.position.y - floor;
                if (skeletalHeight <= 0.1f)
                    continue;

                Vector3 min = Vector3.Min(leftFoot.position, rightFoot.position);
                Vector3 max = Vector3.Max(leftFoot.position, rightFoot.position);
                EncapsulatePoint(ref min, ref max, hips.position);
                EncapsulatePoint(ref min, ref max, head.position);
                EncapsulateHumanoidBone(
                    animator,
                    HumanBodyBones.LeftHand,
                    ref min,
                    ref max);
                EncapsulateHumanoidBone(
                    animator,
                    HumanBodyBones.RightHand,
                    ref min,
                    ref max);

                min.y = floor - skeletalHeight * 0.04f;
                max.y = head.position.y + skeletalHeight * 0.26f;
                float horizontalPadding = skeletalHeight * 0.08f;
                min.x -= horizontalPadding;
                max.x += horizontalPadding;
                min.z -= horizontalPadding;
                max.z += horizontalPadding;

                bounds = new Bounds();
                bounds.SetMinMax(min, max);
                return true;
            }

            bounds = default;
            return false;
        }

        private static void EncapsulateHumanoidBone(
            Animator animator,
            HumanBodyBones bone,
            ref Vector3 min,
            ref Vector3 max)
        {
            Transform transform = animator.GetBoneTransform(bone);
            if (transform != null)
                EncapsulatePoint(ref min, ref max, transform.position);
        }

        private static void EncapsulatePoint(
            ref Vector3 min,
            ref Vector3 max,
            Vector3 point)
        {
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        private static bool TryEncapsulateBounds<T>(
            T[] renderers,
            out Bounds bounds)
            where T : Renderer
        {
            bounds = default;
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            Transform transform = target.transform;
            for (int i = 0; i < transform.childCount; i++)
                SetLayerRecursively(transform.GetChild(i).gameObject, layer);
        }

        private void CancelPendingLoad()
        {
            _loadCancellation?.Cancel();
            _loadCancellation?.Dispose();
            _loadCancellation = null;
        }

        private void ReleaseCurrentPreview()
        {
            ClearParticles();
            if (_previewGraph.IsValid()) _previewGraph.Destroy();
            _weaponSockets.Clear();
                        _clip = default;
            _weapons.Clear();
            _head = _leftFoot = _rightFoot = _leftHand = _rightHand = null;
            _skillMotion = null;
            if (_previewCamera != null)
                _previewCamera.enabled = false;
            if (_display != null)
                _display.enabled = false;

            SetPreviewVisible(false);
            IAssetLease<GameObject> modelLease = _currentModelLease;
            _currentModelLease = null;
            _currentPreservedInactiveObjects = null;
            _currentPreservedDisabledRenderers = null;
            GameObject previewCharacter = _currentPreviewCharacter;
            _currentPreviewCharacter = null;
            ReleasePreviewInstance(previewCharacter, modelLease);

            if (_previewStage != null)
                _previewStage.SetActive(false);
        }

        private static void ReleasePreviewInstance(
            GameObject instance,
            IAssetLease<GameObject> modelLease)
        {
            if (instance == null)
            {
                modelLease?.Dispose();
                return;
            }

            instance.SetActive(false);
            DestroyPreviewObject(instance);
            ReleaseModelLeaseAfterDestroyAsync(modelLease).Forget();
        }

        private static async UniTaskVoid ReleaseModelLeaseAfterDestroyAsync(
            IAssetLease<GameObject> modelLease)
        {
            if (modelLease == null)
                return;

            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            modelLease.Dispose();
        }

        private void SetPreviewVisible(bool visible)
        {
            if (_isPreviewVisible == visible)
                return;

            _isPreviewVisible = visible;
            if (_display != null)
                _display.enabled = visible;
            PreviewVisibilityChanged?.Invoke(visible);
        }

        private void LateUpdate()
        {
            if (_skillMotion != null && _previewGraph.IsValid())
            {
                float previous = _elapsed;
                _elapsed = Mathf.Repeat(_elapsed + Time.unscaledDeltaTime, _skillMotion.TotalDuration);
                SampleSkill();
                PlayParticles(_elapsed < previous);
            }
            RestorePrefabVisibilityState(
                _currentPreservedInactiveObjects,
                _currentPreservedDisabledRenderers);
        }

        private void OnDestroy()
        {
            CancelPendingLoad();
            ReleaseCurrentPreview();

            if (_previewCamera != null)
                _previewCamera.targetTexture = null;
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                DestroyPreviewObject(_renderTexture);
                _renderTexture = null;
            }
            if (_previewStage != null)
            {
                DestroyPreviewObject(_previewStage);
                _previewStage = null;
            }
        }

        private static void DestroyPreviewObject(UnityEngine.Object instance)
        {
            if (Application.isPlaying) Destroy(instance);
            else DestroyImmediate(instance);
        }
    }
}
