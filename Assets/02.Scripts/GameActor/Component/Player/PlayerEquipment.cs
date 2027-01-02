using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Animation;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Item;
using UPlayGround.Manager;

namespace UPlayGround.Components
{

    /// <summary>
    /// 플레이어의 장비 착용/해제를 관리
    /// State는 "언제" 장비를 착용할지 결정하고
    /// Component는 "어떻게" 장비를 착용하는지 처리
    /// </summary>
    public partial class PlayerEquipment : PlayerActorComponent
    {
        [Header("Weapon Dissolve")]
        [SerializeField, Min(0f)] private float _weaponDissolveDuration = 0.6f;
        [Tooltip("캐릭터 뼈대에 스킨된 내장 주무기는 납도할 때 칼집 쪽 제약으로 전환한다.")]
        [SerializeField] private bool _sheatheBuiltInMainWeapon;
        [Tooltip("전투를 끝내고 멈췄을 때 재생할 내장 무기 납도 동작")]
        [SerializeField] private MotionSetAsset _sheatheMotion;
        internal MotionSetAsset SheatheMotion => SheathConstraint != null ? _sheatheMotion : null;
        internal ParentConstraint SheathConstraint =>
            _sheatheBuiltInMainWeapon && IsMainWeaponEquipped ? _mainWeaponConstraint : null;

        [Header("Weapon Draw FX")]
        [SerializeField] private string _weaponDrawFxKey = string.Empty;
        [SerializeField] private Vector3 _weaponDrawFxOffset = Vector3.zero;
        [SerializeField, Min(0f)] private float _weaponDrawFxDuration = 5f;
        [SerializeField] private bool _parentWeaponDrawFxToWeapon = false;

        [Header("Weapon Definition")]
        [SerializeField] private List<WeaponDefinitionSO> _weaponDefinitions = new List<WeaponDefinitionSO>();

        [Header("Interaction Equipment")]
        [SerializeField] private GameObject _pickaxeObject;
        [SerializeField] private GameObject _fishingRodObject;
        [SerializeField] private GameObject _axeObject;
        [SerializeField, Min(0f)] private float _interactionEquipmentRevealDuration = 0.35f;
        [SerializeField, Min(0f)] private float _interactionEquipmentHideDelay = 1.5f;
        [SerializeField, Min(0f)] private float _interactionEquipmentDissolveDuration = 0.6f;
        
        private WeaponType _subWeaponType = WeaponType.NoWeapon;
        private WeaponType _mainWeaponType = WeaponType.NoWeapon;
        
        private ParentConstraint _subWeaponConstraint = null;
        // 검과 방패가 하나의 장비일 때도 모델의 왼손 소켓은 따로 움직인다.
        internal ParentConstraint ShieldConstraint
        {
            get
            {
                var left = _subWeaponConstraint != null ? _subWeaponConstraint :
                    WeaponAttachmentResolver.Resolve(EquipPosition.LeftHand, _mainWeaponType, transform,
                        _weaponRoot, _weaponConstraints, _weaponSocketBindings, _weaponDefinitions, this, false);
                return left != _mainWeaponConstraint ? left : null;
            }
        }
        private ParentConstraint _mainWeaponConstraint = null;
        private DissolveController _mainWeaponDissolve;
        private DissolveController _subWeaponDissolve;
        internal float MainWeaponDissolveAmount => _mainWeaponDissolve ? _mainWeaponDissolve.DissolveAmount : 0f;
        internal float SubWeaponDissolveAmount => _subWeaponDissolve ? _subWeaponDissolve.DissolveAmount : 0f;
        private bool? _requestedMainWeaponDrawn = null;
        private bool? _requestedSubWeaponDrawn = null;
        private int _mainWeaponDrawRequestVersion = 0;
        private readonly Dictionary<EquipArmorType, int> _equippedArmorItemKeys = new Dictionary<EquipArmorType, int>();
        private readonly Dictionary<Renderer, Material[]> _builtInWeaponSharedMaterials = new Dictionary<Renderer, Material[]>();
        private readonly List<ParentConstraint> _weaponConstraints = new List<ParentConstraint>();
        private readonly List<WeaponSocketBinding> _weaponSocketBindings = new List<WeaponSocketBinding>();
        private Transform _weaponRoot;
        private bool _interactionEquipmentActive;
        private bool _mainWeaponDrawnBeforeInteraction;
        private Coroutine _interactionEquipmentHideCo;
        private Coroutine _cameraDitherRefreshCo;
        private GameObject _currentInteractionEquipmentObj;
        private bool _consumableUseEquipmentHidden;
        private readonly Dictionary<Renderer, bool> _consumableUseWeaponRendererStates = new();

        // 가지고 있는 무기
        private GameObject _currentMainWeaponObj = null;
        [Tooltip("내장 무기의 검기 발광 대상. 칼집과 분리된 검 렌더러를 지정한다.")]
        [SerializeField] private Renderer _builtInBladeRenderer;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _bladeProperties;
        private GameObject _bladeRoot;
        private Renderer _bladeRenderer;
        private Material _bladeMaterial;
        private Color _lastBladeColor;
        private float _bladeFlashEnd, _bladeFlashDuration, _bladeFlashLevels;

        /// <summary>검기 잔량을 바꾸지 않고 기존 날빛만 잠시 밝힌다.</summary>
        public void FlashBlade(float seconds, float levels)
        {
            _bladeFlashEnd = Time.unscaledTime + seconds;
            _bladeFlashDuration = seconds;
            _bladeFlashLevels = levels;
        }

        public void RefreshBladeGlow(int level, Data.Ability.AbilitySetSO set)
        {
            if (set != null && set.bladeGlowIntensity <= 0) set = set.baseSet;
            GameObject root = _currentMainWeaponObj != null ? _currentMainWeaponObj :
                _builtInBladeRenderer != null ? _builtInBladeRenderer.gameObject : null;
            float brightness = level;
            if (Time.unscaledTime < _bladeFlashEnd && _bladeFlashDuration > 0f)
                brightness += _bladeFlashLevels * ((_bladeFlashEnd - Time.unscaledTime) / _bladeFlashDuration);
            if (brightness <= 0 || !IsMainWeaponEquipped || set == null || set.bladeGlowIntensity <= 0 || root == null)
            {
                ClearBladeGlow();
                return;
            }
            if (_bladeRoot != root)
            {
                ClearBladeGlow();
                _bladeRoot = root;
                _bladeRenderer = _currentMainWeaponObj == null
                    ? _builtInBladeRenderer : root.GetComponentInChildren<MeshRenderer>(true);
                if (_bladeRenderer == null)
                    _bladeRenderer = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            }
            if (_bladeRenderer == null) return;
            Material material = _bladeRenderer.sharedMaterial;
            Color color = set.bladeGlow * (brightness * set.bladeGlowIntensity);
            color.a = set.bladeGlow.a;
            if (material == null || (_bladeMaterial == material && _lastBladeColor == color)) return;
            if (!material.HasProperty(EmissionColorId)) return;
            _bladeMaterial = material;
            _lastBladeColor = color;
            // 발광 키워드는 무기 재질에서 켜고 장착한 검의 색만 바꾼다.
            _bladeProperties ??= new MaterialPropertyBlock();
            _bladeRenderer.GetPropertyBlock(_bladeProperties);
            _bladeProperties.SetColor(EmissionColorId, color);
            _bladeRenderer.SetPropertyBlock(_bladeProperties);
        }

        private void ClearBladeGlow()
        {
            if (_bladeRenderer != null && _bladeMaterial != null)
            {
                _bladeRenderer.GetPropertyBlock(_bladeProperties);
                _bladeProperties.SetColor(EmissionColorId, _bladeMaterial.GetColor(EmissionColorId));
                _bladeRenderer.SetPropertyBlock(_bladeProperties);
            }
            _bladeMaterial = null;
            _bladeRenderer = null;
            _bladeRoot = null;
        }
        private GameObject _currentSubWeaponObj = null;
        

        // 현재 장착 상태
        public bool IsMainWeaponEquipped { get; private set; }
        public bool IsSubWeaponEquipped { get; private set; }

        public int MainWeaponKey { get; private set; } = -1;
        public int SubWeaponKey { get; private set; } = -1;
        
        // [TODO] 실제 Data로 가져올 수 있어야 하겠지만 우선은 단독 데이터로 관리하는 상태
        public WeaponData CurrentWeapon { get; private set; }

        public WeaponType GetSubWeaponType() => _subWeaponType;
        public WeaponType GetMainWeaponType() => _mainWeaponType;

        /// <summary>캐릭터 쇼케이스에서 전투 무기와 생활 도구를 노출하지 않도록 숨긴다.</summary>
        public void HideEquipmentForPresentationPreview()
        {
            Transform previewWeaponRoot =
                WeaponAttachmentResolver.FindWeaponRoot(transform);
            if (previewWeaponRoot != null)
                previewWeaponRoot.gameObject.SetActive(false);

            if (_pickaxeObject != null)
                _pickaxeObject.SetActive(false);
            if (_fishingRodObject != null)
                _fishingRodObject.SetActive(false);
            if (_axeObject != null)
                _axeObject.SetActive(false);
        }

        // [TODO] 테스트 기능
        public void SetWeaponType(WeaponType type)
        {
            SetRightWeaponType(type);
            if (WeaponAttachmentResolver.IsPairedWeaponType(type, _weaponDefinitions))
                SetLeftWeaponType(type);
            else
                SetLeftWeaponType(WeaponType.NoWeapon);
        }

        private void OnEnable()
        {
            RegisterSignatureVisibility();
            if (Svc.Events == null) return;
            Svc.Events.Subscribe<PlayerEvent, PlayerEquipChangeEvent>(PlayerEvent.ChangeWeapon, OnWeaponChanged);
            Svc.Events.Subscribe<PlayerEvent, PlayerEquipChangeEvent>(PlayerEvent.EquipItem,    OnEquipItem);
        }

        private void OnDisable()
        {
            ClearBladeGlow();
            _bladeFlashEnd = 0f;
            ResetInteractionEquipmentImmediate();
            UnregisterSignatureVisibility();
            CancelCameraDitherRefresh();

            if (Svc.Events == null) return;
            Svc.Events.Unsubscribe<PlayerEvent, PlayerEquipChangeEvent>(PlayerEvent.ChangeWeapon, OnWeaponChanged);
            Svc.Events.Unsubscribe<PlayerEvent, PlayerEquipChangeEvent>(PlayerEvent.EquipItem,    OnEquipItem);
        }

        private void Start()
        {
            RefreshWeaponConstraintsFromModel();

            // RefreshForCharacter가 swap 시 미리 세팅한 weapon type이 있으면 constraint 재해결.
            // (RefreshWeaponConstraintsFromModel이 _mainWeaponConstraint를 null로 리셋하기 때문에
            //  start item이 비어있는 모델은 이 보정이 없으면 constraint가 영구 null로 남는다.)
            if (_mainWeaponType != WeaponType.NoWeapon)
                SetRightWeaponType(_mainWeaponType);
            if (_subWeaponType != WeaponType.NoWeapon)
                SetLeftWeaponType(_subWeaponType);

            HideAllInteractionEquipmentImmediate();

            // 시작 장비는 InventoryManager의 보유/장착 데이터로만 시딩한다.
            // 외형은 캐릭터 모델 기본 무기 타입을 유지하므로 여기서 아이템 장착을 실행하지 않는다.
        }

        public int GetActiveEquipmentKey(EquipArmorType type)
        {
            return _equippedArmorItemKeys.TryGetValue(type, out int itemKey) ? itemKey : -1;
        }
        
        private void OnWeaponChanged(PlayerEquipChangeEvent data)
        {
            if (data == null)
            {
                return;
            }

            bool succeeded = EquipWeapon(data.itemKey, data.equipPosition, data.weaponType);
            data.MarkHandled(succeeded, succeeded ? null : "무기 변경 실패");
        }

        private void OnEquipItem(PlayerEquipChangeEvent eventData)
        {
            EquipmentSO itemData = Svc.Item.GetItemData(eventData.itemKey) as EquipmentSO;
            if (itemData == null)
            {
                eventData.MarkHandled(false, "장비 데이터를 찾을 수 없음");
                return;
            }
            
            if (eventData.equipPosition == EquipPosition.LeftHand)
            {
                bool succeeded = EquipWeapon(eventData.itemKey, eventData.equipPosition, eventData.weaponType);
                eventData.MarkHandled(succeeded, succeeded ? null : "왼손 무기 장착 실패");
                return;
            }
            else if (eventData.equipPosition == EquipPosition.RightHand)
            {
                bool succeeded = EquipWeapon(eventData.itemKey, eventData.equipPosition, eventData.weaponType);
                eventData.MarkHandled(succeeded, succeeded ? null : "오른손 무기 장착 실패");
                return;
            }
            
            EquipArmorType armorType = ToArmorType(itemData.equipSlot);
            if (armorType == EquipArmorType.None)
            {
                eventData.MarkHandled(false, "지원하지 않는 장비 슬롯");
                return;
            }

            if (eventData.isEquip)
                _equippedArmorItemKeys[armorType] = itemData.itemId;
            else
                _equippedArmorItemKeys.Remove(armorType);

            eventData.MarkHandled(true);
        }

        /// <summary>
        /// 특정 무기 장착 (아이템 시스템 연동)
        /// </summary>
        public bool EquipWeapon(int itemKey, EquipPosition equipPosition, WeaponType weaponType)
        {
            if (Svc.Item.GetItemData(itemKey) is not EquipmentSO itemData ||
                itemData.weaponType != weaponType ||
                !itemData.HasUsableWeaponVisual)
            {
                return false;
            }

            ParentConstraint constraint = null;
            switch (equipPosition)
            {
                case EquipPosition.LeftHand: 
                    SetLeftWeaponType(weaponType);
                    constraint = _subWeaponConstraint;
                    break;
                case EquipPosition.RightHand: 
                    SetRightWeaponType(weaponType);
                    constraint = _mainWeaponConstraint;
                    break;
                default:
                    return false;
            }

            DestroyEquippedWeapon(equipPosition);

            if (constraint == null)
            {
                Debug.LogWarning($"[PlayerEquipment] {equipPosition}/{weaponType}에 매핑된 ParentConstraint가 없습니다.");
                ResetWeaponType(equipPosition);
                return false;
            }

            GameObject newWeapon = null;
            if (itemData.visualMode == EquipmentVisualMode.Prefab)
            {
                newWeapon = ActorSvc.Objects.CreateWeapon(itemKey);
                if (newWeapon == null)
                {
                    // 슬롯은 DestroyEquippedWeapon으로 이미 비었으므로(key=-1) 타입도 NoWeapon으로 맞춘다.
                    // 그러지 않으면 stale 타입이 모션셋/Idle 분기/발도 시 빌트인 무기 복원을 오작동시킨다.
                    ResetWeaponType(equipPosition);
                    return false;
                }

                // constraint가 붙은 오브젝트의 자식으로 두고 로컬 원점에 정렬한다.
                newWeapon.transform.SetParent(constraint.transform, false);
                newWeapon.transform.localPosition = Vector3.zero;
            }
            else
            {
                RestoreBuiltInWeapon(constraint.gameObject);
            }

            if (equipPosition == EquipPosition.LeftHand)
            {
                _currentSubWeaponObj = newWeapon;
                SubWeaponKey = itemKey;
            }
            else if (equipPosition == EquipPosition.RightHand)
            {
                _currentMainWeaponObj = newWeapon;
                MainWeaponKey = itemKey;
            }

            CacheSignatureWeaponRenderers();

            // 시작/교체 시 weight와 플래그가 어긋난 채 출발하면 발도/납도 가드가 잘못 작동한다.
            // 항상 sheath 상태로 강제 동기화하고, 전투 진입 시 정상 발도 사이클이 돌도록 한다.
            ForceSyncWeaponState(equipPosition, false);

            // 주 무기를 교체했을 때 기존 보조 무기와 타입이 맞지 않으면 자동 해제
            if (equipPosition == EquipPosition.RightHand)
                UnequipIncompatibleSubWeapon(weaponType);

            GetComponentInParent<UPlayGround.Combat.CombatHitboxSet>()?.Refresh();
            RequestCameraDitherRefresh();
            return true;
        }

        // 주 무기 타입이 바뀌어 현재 보조 무기와 호환되지 않으면 보조 무기를 제거하고 타입을 초기화한다.
        private void UnequipIncompatibleSubWeapon(WeaponType newMainType)
        {
            if (SubWeaponKey < 0 || _subWeaponType == newMainType)
                return;

            DestroyEquippedWeapon(EquipPosition.LeftHand);
            ResetWeaponType(EquipPosition.LeftHand);
        }

        private Coroutine _applySnapshotCo;

        /// <summary>
        /// 장비 레지스트리의 주/보조 무기 itemId대로 외형을 동기화한다. (방어구는 외형 반영 없음)
        /// 현재 장착 키와 동일한 슬롯은 재생성하지 않는다. item DB 로드 전이면 로드 후 적용.
        /// 활성(enabled) 모델에서만 동작 — 벤치 모델은 레지스트리가 소스이므로 시각 반영 불필요.
        /// </summary>
        public void ApplyEquipmentSnapshot(int mainKey, int subKey)
        {
            if (!isActiveAndEnabled)
                return;

            if (_applySnapshotCo != null)
                StopCoroutine(_applySnapshotCo);
            _applySnapshotCo = StartCoroutine(CoApplyEquipmentSnapshot(mainKey, subKey));
        }

        private IEnumerator CoApplyEquipmentSnapshot(int mainKey, int subKey)
        {
            yield return new WaitUntil(() => Svc.Item != null && Svc.Item.IsItemDBLoaded);

            // 주 무기 먼저 적용 — 주 무기 교체가 EquipWeapon 내부에서 비호환 보조를 정리할 수 있어,
            // 보조는 그 이후에 최신 상태(live 키)로 판정한다.
            ApplyWeaponSlot(EquipPosition.RightHand, mainKey);
            ApplyWeaponSlot(EquipPosition.LeftHand,  subKey);

            _applySnapshotCo = null;
        }

        private void ApplyWeaponSlot(EquipPosition slot, int targetKey)
        {
            int currentKey = slot == EquipPosition.RightHand ? MainWeaponKey : SubWeaponKey;
            if (targetKey == currentKey)
                return; // 이미 일치 — 재생성 불필요 (방어구 변경 등으로 인한 불필요한 무기 재생성 방지)

            if (targetKey < 0)
            {
                DestroyEquippedWeapon(slot);
                ResetWeaponType(slot);
                GetComponentInParent<UPlayGround.Combat.CombatHitboxSet>()?.Refresh();
                RequestCameraDitherRefresh();
                return;
            }

            WeaponType type = Svc.Item.GetItemData(targetKey) is EquipmentSO eq
                ? eq.weaponType
                : WeaponType.NoWeapon;
            EquipWeapon(targetKey, slot, type);
        }

        // 장착 실패 슬롯의 무기 타입을 NoWeapon으로 되돌려 key(-1)/obj(null)와 일관시킨다.
        private void ResetWeaponType(EquipPosition equipPosition)
        {
            if (equipPosition == EquipPosition.LeftHand)
                SetLeftWeaponType(WeaponType.NoWeapon);
            else if (equipPosition == EquipPosition.RightHand)
                SetRightWeaponType(WeaponType.NoWeapon);
        }

        public void SetRightWeaponType(WeaponType type)
        {
            RestoreHiddenWeaponSlots();
            // 스킨에 직접 연결한 소켓은 Weapon 루트가 없어도 유효하다.
            if (_weaponConstraints.Count == 0 && _weaponSocketBindings.Count == 0)
                RefreshWeaponConstraintsFromModel();

            _mainWeaponType = type;
            _mainWeaponConstraint = WeaponAttachmentResolver.Resolve(
                EquipPosition.RightHand,
                type,
                transform,
                _weaponRoot,
                _weaponConstraints,
                _weaponSocketBindings,
                _weaponDefinitions,
                this);
            CacheSignatureWeaponRenderers();
        }

        public void SetLeftWeaponType(WeaponType type)
        {
            RestoreHiddenWeaponSlots();
            if (_weaponConstraints.Count == 0 && _weaponSocketBindings.Count == 0)
                RefreshWeaponConstraintsFromModel();

            _subWeaponType = type;
            _subWeaponConstraint = WeaponAttachmentResolver.Resolve(
                EquipPosition.LeftHand,
                type,
                transform,
                _weaponRoot,
                _weaponConstraints,
                _weaponSocketBindings,
                _weaponDefinitions,
                this);
            CacheSignatureWeaponRenderers();
        }

        public void RefreshWeaponConstraintsFromModel()
        {
            RestoreHiddenWeaponSlots();
            _mainWeaponConstraint = null;
            _subWeaponConstraint = null;
            _weaponRoot = WeaponAttachmentResolver.FindWeaponRoot(transform);
            WeaponAttachmentResolver.CollectBindings(transform, _weaponRoot, _weaponConstraints, _weaponSocketBindings);
            CacheBuiltInWeaponSharedMaterials();
            CacheSignatureWeaponRenderers();
            RegisterSignatureVisibility();
        }

        private static EquipArmorType ToArmorType(EquipPosition equipPosition)
        {
            switch (equipPosition)
            {
                case EquipPosition.Chest: return EquipArmorType.Chest;
                case EquipPosition.Head: return EquipArmorType.Head;
                case EquipPosition.Gloves: return EquipArmorType.Arm;
                case EquipPosition.Pants: return EquipArmorType.Waist;
                case EquipPosition.Shoes: return EquipArmorType.Leg;
                default: return EquipArmorType.None;
            }
        }

        public bool CanToggleMainWeapon()
        {
            return _mainWeaponType != WeaponType.NoWeapon &&
                   _mainWeaponConstraint != null &&
                   _mainWeaponConstraint.sourceCount >= 2;
        }

        // 검집에서 끝나는 모션은 대기 자세로 넘어가기 전에 제약도 같은 상태로 고정한다.
        internal void FinishSheathedMotion(MotionSetAsset asset)
        {
            if (!SheathConstraint || asset?.motionSet?.curves == null) return;
            foreach (var curve in asset.motionSet.curves)
            {
                if (curve == null || !curve.enabled || curve.channel != MotionCurveChannel.SheatheWeight) continue;
                if (Mathf.Approximately(curve.Evaluate(1f, 0f), 1f))
                    SetMainWeaponDrawn(false);
                return;
            }
        }

        public void SetMainWeaponDrawn(bool drawn)
        {
            if (!CanToggleMainWeapon())
                return;

            if (drawn)
            {
                // 런타임 장착 무기는 납도 디졸브 뒤에도 인스턴스를 유지한다.
                // 매 전투 진입마다 재생성하면 무기 생성과 액터 전체 디더 재구축이
                // 공격 시작 프레임에 몰리므로 기존 인스턴스를 즉시 복원한다.
                if (_currentMainWeaponObj != null)
                    RestoreRuntimeWeapon(_currentMainWeaponObj);
                else
                    RecreateWeapons();
            }

            if (IsMainWeaponEquipped == drawn)
                return;

            SetWeaponDrawn(_mainWeaponConstraint, drawn);
            IsMainWeaponEquipped = drawn;

            if (drawn)
                PlayWeaponDrawFx(_currentMainWeaponObj, _mainWeaponConstraint);

            if (WeaponAttachmentResolver.IsPairedWeaponType(_mainWeaponType, _weaponDefinitions))
                SetSubWeaponDrawn(drawn);
        }

        public void SetSubWeaponDrawn(bool drawn)
        {
            if (_subWeaponConstraint == null ||
                _subWeaponConstraint.sourceCount < 2 ||
                IsSubWeaponEquipped == drawn)
            {
                return;
            }

            if (drawn && _currentSubWeaponObj != null)
                RestoreRuntimeWeapon(_currentSubWeaponObj);

            SetWeaponDrawn(_subWeaponConstraint, drawn);
            IsSubWeaponEquipped = drawn;

            if (drawn)
                PlayWeaponDrawFx(_currentSubWeaponObj, _subWeaponConstraint);
        }

        public bool TryPlayMainWeaponDrawMotion(bool drawn, ActorAnimator animator, Action onComplete = null)
        {
            if (!CanToggleMainWeapon())
                return false;

            if (IsMainWeaponEquipped == drawn)
            {
                onComplete?.Invoke();
                return true;
            }

            // 납도: 애니메이션 없이 무기 디졸브.
            // 사라지는 연출 중에는 Constraint weight를 전환하지 않는다.
            if (!drawn)
            {
                DissolveDrawnWeapons();
                IsMainWeaponEquipped = false;
                _requestedMainWeaponDrawn = null;
                onComplete?.Invoke();
                return true;
            }

            // 발도: 애니메이션 없이 즉시 무기 장착 (SetMainWeaponDrawn 내부에서 RecreateWeapons 처리)
            _mainWeaponDrawRequestVersion++;
            _requestedMainWeaponDrawn = null;
            SetMainWeaponDrawn(drawn);
            onComplete?.Invoke();
            return true;
        }

        public void CancelMainWeaponDrawMotionRequest()
        {
            _mainWeaponDrawRequestVersion++;
            _requestedMainWeaponDrawn = null;
        }

        private void SetWeaponDrawn(ParentConstraint constraint, bool drawn)
        {
            var rightHand = constraint.GetSource(0);
            var back = constraint.GetSource(1);

            rightHand.weight = drawn ? 1 : 0;
            back.weight = drawn ? 0 : 1;

            constraint.SetSource(0, rightHand);
            constraint.SetSource(1, back);
        }

        private void PlayWeaponDrawFx(GameObject weaponObj, ParentConstraint constraint)
        {
            if (string.IsNullOrWhiteSpace(_weaponDrawFxKey) || ActorSvc.Objects == null)
                return;

            Transform fxParent = null;
            Vector3 position;
            Quaternion rotation = transform.rotation;

            if (weaponObj != null)
            {
                fxParent = _parentWeaponDrawFxToWeapon ? weaponObj.transform : null;
                position = weaponObj.transform.TransformPoint(_weaponDrawFxOffset);
                rotation = weaponObj.transform.rotation;
            }
            else if (constraint != null)
            {
                fxParent = _parentWeaponDrawFxToWeapon ? constraint.transform : null;
                position = constraint.transform.TransformPoint(_weaponDrawFxOffset);
                rotation = constraint.transform.rotation;
            }
            else
            {
                position = transform.TransformPoint(_weaponDrawFxOffset);
            }

            ActorSvc.Objects.ShowFX(_weaponDrawFxKey, position, rotation, fxParent, _weaponDrawFxDuration);
        }

        /// <summary>
        /// 캐릭터 교체 시 현재 전투 상태에 맞춰 메인 무기 weight와 플래그를 가드 없이 강제 동기화.
        /// </summary>
        public void ForceSyncMainWeaponState(bool drawn)
        {
            if (drawn)
            {
                RecreateWeapons();
                ForceSyncWeaponState(EquipPosition.RightHand, true);
                if (_subWeaponConstraint != null)
                    ForceSyncWeaponState(EquipPosition.LeftHand, true);
            }
            else
            {
                CompleteHideDrawnWeapons();
            }
        }

        /// <summary>
        /// 인터렉션 모션 중 생활 도구 외형을 표시한다.
        /// 채광=곡괭이, 낚시=낚싯대, 벌목=도끼이며 채집/기타는 맨손 처리한다.
        /// </summary>
        public void BeginInteractionEquipment(InteractionObjectType interactionObjectType)
        {
            // 비활성 모델(벤치 캐릭터)의 장비에 호출되면 리빌/숨김 코루틴이 모두 실패한다.
            // 호출측이 stale 참조를 쓴 설정 오류이므로 조용히 무시하지 않고 보고 후 중단한다.
            if (!isActiveAndEnabled)
            {
                Debug.LogWarning($"[PlayerEquipment] 비활성 상태({name})에서 BeginInteractionEquipment 호출이 무시됩니다.");
                return;
            }

            CancelInteractionEquipmentHide();

            if (!_interactionEquipmentActive)
            {
                _mainWeaponDrawnBeforeInteraction = IsMainWeaponEquipped;
                ForceSyncMainWeaponState(false);
                _interactionEquipmentActive = true;
            }

            GameObject target = GetInteractionEquipmentObject(interactionObjectType);
            HideInteractionEquipmentExcept(target);
            _currentInteractionEquipmentObj = target;

            if (target != null)
                ShowInteractionEquipment(target);
        }

        public void EndInteractionEquipment()
        {
            if (!_interactionEquipmentActive)
                return;

            _interactionEquipmentActive = false;

            if (_currentInteractionEquipmentObj != null)
            {
                _interactionEquipmentHideCo = StartCoroutine(
                    CoHideInteractionEquipmentAfterDelay(_currentInteractionEquipmentObj));
                return;
            }

            RestoreMainWeaponAfterInteraction();
        }

        /// <summary>
        /// 소모품 사용 모션 동안 무기와 생활 도구 외형을 즉시 숨긴다.
        /// 종료 시 손/등 장착 위치를 포함한 기존 주·보조 무기 상태를 복구한다.
        /// </summary>
        public void BeginConsumableUseEquipment()
        {
            if (_consumableUseEquipmentHidden)
                return;

            CompletePendingInteractionEquipmentBeforeConsumableUse();
            CacheAndHideConsumableUseWeaponRenderers();
            _consumableUseEquipmentHidden = true;
        }

        public void EndConsumableUseEquipment()
        {
            if (!_consumableUseEquipmentHidden)
                return;

            _consumableUseEquipmentHidden = false;
            RestoreConsumableUseWeaponRenderers();
        }

        /// <summary>
        /// 캐릭터 교체/모델 비활성화 시 인터렉션 장비 상태를 즉시 버린다.
        /// 대기 디졸브나 무기 복원 예약을 이어가지 않는다.
        /// </summary>
        public void ResetInteractionEquipmentImmediate()
        {
            RestoreHiddenWeaponSlots();
            CancelInteractionEquipmentHide();
            HideAllInteractionEquipmentImmediate();
            RestoreConsumableUseWeaponRenderers();
            _interactionEquipmentActive = false;
            _mainWeaponDrawnBeforeInteraction = false;
            _consumableUseEquipmentHidden = false;
        }

        private void CompletePendingInteractionEquipmentBeforeConsumableUse()
        {
            bool hasPendingInteractionHide =
                _interactionEquipmentHideCo != null || _currentInteractionEquipmentObj != null;
            bool restoreMainWeaponDrawn = _mainWeaponDrawnBeforeInteraction;

            CancelInteractionEquipmentHide();
            HideAllInteractionEquipmentImmediate();

            if (!hasPendingInteractionHide || _interactionEquipmentActive)
                return;

            // 상호작용 종료 지연 중 Drink가 시작되면 기존 코루틴의 무기 복구가 유실된다.
            // 무기를 납도 위치로 재생성한 뒤 상호작용 전 발도 상태만 다시 적용한다.
            RecreateWeapons();
            if (restoreMainWeaponDrawn)
            {
                ForceSyncWeaponState(EquipPosition.RightHand, true);
                if (WeaponAttachmentResolver.IsPairedWeaponType(_mainWeaponType, _weaponDefinitions))
                    ForceSyncWeaponState(EquipPosition.LeftHand, true);
            }

            _mainWeaponDrawnBeforeInteraction = false;
        }

        private void CacheAndHideConsumableUseWeaponRenderers()
        {
            _consumableUseWeaponRendererStates.Clear();

            CacheAndHideRenderers(_weaponRoot != null ? _weaponRoot.gameObject : null);
            CacheAndHideRenderers(_currentMainWeaponObj);
            CacheAndHideRenderers(_currentSubWeaponObj);
            CacheAndHideRenderers(_mainWeaponConstraint != null ? _mainWeaponConstraint.gameObject : null);
            CacheAndHideRenderers(_subWeaponConstraint != null ? _subWeaponConstraint.gameObject : null);
        }

        private void CacheAndHideRenderers(GameObject root)
        {
            if (root == null)
                return;

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || _consumableUseWeaponRendererStates.ContainsKey(renderer))
                    continue;

                _consumableUseWeaponRendererStates.Add(renderer, renderer.enabled);
                renderer.enabled = false;
            }
        }

        private void RestoreConsumableUseWeaponRenderers()
        {
            foreach (var pair in _consumableUseWeaponRendererStates)
            {
                if (pair.Key != null)
                    pair.Key.enabled = pair.Value;
            }

            _consumableUseWeaponRendererStates.Clear();
            RequestCameraDitherRefresh();
        }

        private GameObject GetInteractionEquipmentObject(InteractionObjectType interactionObjectType)
        {
            return interactionObjectType switch
            {
                InteractionObjectType.STONE => _pickaxeObject,
                InteractionObjectType.FISHING_ZONE => _fishingRodObject,
                InteractionObjectType.TREE => _axeObject,
                _ => null,
            };
        }

        private void HideAllInteractionEquipmentImmediate()
        {
            HideInteractionEquipmentImmediate(_pickaxeObject);
            HideInteractionEquipmentImmediate(_fishingRodObject);
            HideInteractionEquipmentImmediate(_axeObject);
            _currentInteractionEquipmentObj = null;
        }

        private void HideInteractionEquipmentExcept(GameObject visibleTarget)
        {
            if (_pickaxeObject != visibleTarget)
                HideInteractionEquipmentImmediate(_pickaxeObject);
            if (_fishingRodObject != visibleTarget)
                HideInteractionEquipmentImmediate(_fishingRodObject);
            if (_axeObject != visibleTarget)
                HideInteractionEquipmentImmediate(_axeObject);
        }

        private void ShowInteractionEquipment(GameObject equipmentObj)
        {
            if (equipmentObj == null)
                return;

            bool wasHidden = !equipmentObj.activeSelf || !HasVisibleRenderer(equipmentObj.transform);
            equipmentObj.SetActive(true);

            var dissolve = equipmentObj.GetComponent<DissolveController>();
            if (dissolve == null)
                dissolve = equipmentObj.AddComponent<DissolveController>();

            dissolve.RefreshRenderers();

            if (wasHidden)
                dissolve.StartReveal(_interactionEquipmentRevealDuration);
            else
                dissolve.ResetDissolve();
        }

        private void HideInteractionEquipmentImmediate(GameObject equipmentObj)
        {
            if (equipmentObj == null)
                return;

            var dissolve = equipmentObj.GetComponent<DissolveController>();
            if (dissolve != null)
                dissolve.ResetDissolve();

            equipmentObj.SetActive(false);
        }

        private IEnumerator CoHideInteractionEquipmentAfterDelay(GameObject equipmentObj)
        {
            if (_interactionEquipmentHideDelay > 0f)
                yield return new WaitForSeconds(_interactionEquipmentHideDelay);

            if (_interactionEquipmentActive || equipmentObj == null || equipmentObj != _currentInteractionEquipmentObj)
            {
                _interactionEquipmentHideCo = null;
                yield break;
            }

            DissolveInteractionEquipment(equipmentObj);
            _currentInteractionEquipmentObj = null;
            _interactionEquipmentHideCo = null;
        }

        private void DissolveInteractionEquipment(GameObject equipmentObj)
        {
            if (equipmentObj == null)
            {
                RestoreMainWeaponAfterInteraction();
                return;
            }

            equipmentObj.SetActive(true);

            var dissolve = equipmentObj.GetComponent<DissolveController>();
            if (dissolve == null)
                dissolve = equipmentObj.AddComponent<DissolveController>();

            dissolve.RefreshRenderers();
            dissolve.StartDissolve(_interactionEquipmentDissolveDuration, destroyOnComplete: false, onComplete: () =>
            {
                equipmentObj.SetActive(false);
                RestoreMainWeaponAfterInteraction();
            });
        }

        private void CancelInteractionEquipmentHide()
        {
            if (_interactionEquipmentHideCo == null)
                return;

            StopCoroutine(_interactionEquipmentHideCo);
            _interactionEquipmentHideCo = null;
        }

        private void RestoreMainWeaponAfterInteraction()
        {
            if (_mainWeaponDrawnBeforeInteraction)
                ForceSyncMainWeaponState(true);

            _mainWeaponDrawnBeforeInteraction = false;
        }

        private void ForceSyncWeaponState(EquipPosition equipPosition, bool drawn)
        {
            ParentConstraint constraint = equipPosition == EquipPosition.LeftHand
                ? _subWeaponConstraint
                : _mainWeaponConstraint;

            if (constraint == null || constraint.sourceCount < 2)
                return;

            SetWeaponDrawn(constraint, drawn);
            if (equipPosition == EquipPosition.RightHand)
                IsMainWeaponEquipped = drawn;
            else
                IsSubWeaponEquipped = drawn;
        }

        // 애니메이션 이벤트 콜백
        private void OnEquipRightWeapon()
        {
            if (!CanToggleMainWeapon())
            {
                return;
            }

            SetMainWeaponDrawn(_requestedMainWeaponDrawn ?? !IsMainWeaponEquipped);
        }
        // 애니메이션 이벤트 콜백
        private void OnEquipLeftWeapon()
        {           
            if (_subWeaponConstraint == null || _subWeaponConstraint.sourceCount < 2)
            {
                return;
            }

            SetSubWeaponDrawn(_requestedSubWeaponDrawn ?? !IsSubWeaponEquipped);
        }

        private void DestroyEquippedWeapon(EquipPosition equipPosition)
        {
            RestoreHiddenWeaponSlots();
            if (equipPosition == EquipPosition.LeftHand)
            {
                if (_currentSubWeaponObj != null)
                {
                    Destroy(_currentSubWeaponObj);
                    _currentSubWeaponObj = null;
                }

                SubWeaponKey = -1;
                IsSubWeaponEquipped = false;
            }
            else if (equipPosition == EquipPosition.RightHand)
            {
                ClearBladeGlow();
                _bladeFlashEnd = 0f;
                if (_currentMainWeaponObj != null)
                {
                    Destroy(_currentMainWeaponObj);
                    _currentMainWeaponObj = null;
                }

                MainWeaponKey = -1;
                IsMainWeaponEquipped = false;
            }
        }

        private void DissolveAndRetain(GameObject weaponObj)
        {
            if (weaponObj == null) return;

            var dissolve = weaponObj.GetComponent<DissolveController>();
            if (dissolve == null)
                dissolve = weaponObj.AddComponent<DissolveController>();

            dissolve.StartDissolve(
                _weaponDissolveDuration,
                destroyOnComplete: false,
                onComplete: () => SetWeaponRenderersEnabled(weaponObj, false));
        }

        private void DissolveDrawnWeapons()
        {
            if (_currentMainWeaponObj != null)
            {
                DissolveAndRetain(_currentMainWeaponObj);
            }
            else if (_mainWeaponConstraint != null)
            {
                if (_sheatheBuiltInMainWeapon)
                    ForceSyncWeaponState(EquipPosition.RightHand, false);
                else
                    DissolveInPlace(_mainWeaponConstraint.gameObject);
            }
            IsMainWeaponEquipped = false;

            if (_currentSubWeaponObj != null)
            {
                DissolveAndRetain(_currentSubWeaponObj);
                IsSubWeaponEquipped = false;
            }
            else if (_subWeaponConstraint != null)
            {
                DissolveInPlace(_subWeaponConstraint.gameObject);
                IsSubWeaponEquipped = false;
            }
            else
            {
                // ParentConstraint 없는 내장 서브 무기(방패 등) — weapon root 직계 자식 탐색
                DissolveBuiltInSubWeapons();
            }
        }

        private void CompleteHideDrawnWeapons()
        {
            if (_currentMainWeaponObj != null)
            {
                CompleteHideAndRetain(_currentMainWeaponObj);
            }
            else if (_mainWeaponConstraint != null)
            {
                if (_sheatheBuiltInMainWeapon)
                    ForceSyncWeaponState(EquipPosition.RightHand, false);
                else
                    CompleteHideInPlace(_mainWeaponConstraint.gameObject);
            }
            IsMainWeaponEquipped = false;

            if (_currentSubWeaponObj != null)
            {
                CompleteHideAndRetain(_currentSubWeaponObj);
                IsSubWeaponEquipped = false;
            }
            else if (_subWeaponConstraint != null)
            {
                CompleteHideInPlace(_subWeaponConstraint.gameObject);
                IsSubWeaponEquipped = false;
            }
            else
            {
                CompleteHideBuiltInSubWeapons();
            }
        }

        private void CompleteHideAndRetain(GameObject weaponObj)
        {
            if (weaponObj == null) return;

            var dissolve = weaponObj.GetComponent<DissolveController>();
            if (dissolve == null)
                dissolve = weaponObj.AddComponent<DissolveController>();

            dissolve.CompleteDissolve(
                destroyOnComplete: false,
                onComplete: () => SetWeaponRenderersEnabled(weaponObj, false));
        }

        private void RestoreRuntimeWeapon(GameObject weaponObj)
        {
            if (weaponObj == null) return;

            var dissolve = weaponObj.GetComponent<DissolveController>();
            if (dissolve != null)
            {
                dissolve.ResetDissolve();
                Destroy(dissolve);
            }

            SetWeaponRenderersEnabled(weaponObj, true);
        }

        private static void SetWeaponRenderersEnabled(GameObject weaponObj, bool enabled)
        {
            if (weaponObj == null) return;

            foreach (Renderer renderer in weaponObj.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = enabled;
        }

        private void CompleteHideBuiltInSubWeapons()
        {
            if (_weaponRoot == null) return;

            foreach (Transform child in _weaponRoot)
            {
                if (_mainWeaponConstraint != null && child == _mainWeaponConstraint.transform) continue;
                if (child.GetComponentInChildren<Renderer>() == null) continue;
                CompleteHideInPlace(child.gameObject);
            }
        }

        private void CompleteHideInPlace(GameObject weaponObj)
        {
            if (weaponObj == null) return;

            RestoreBuiltInWeaponSharedMaterials(weaponObj);

            var dissolve = weaponObj.GetComponent<DissolveController>();
            if (dissolve == null)
                dissolve = weaponObj.AddComponent<DissolveController>();

            dissolve.CompleteDissolve(destroyOnComplete: false, onComplete: () =>
            {
                RestoreBuiltInWeaponSharedMaterials(weaponObj);
                foreach (var r in weaponObj.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            });
        }

        private void DissolveBuiltInSubWeapons()
        {
            if (_weaponRoot == null) return;

            foreach (Transform child in _weaponRoot)
            {
                if (_mainWeaponConstraint != null && child == _mainWeaponConstraint.transform) continue;
                if (child.GetComponentInChildren<Renderer>() == null) continue;
                DissolveInPlace(child.gameObject);
            }
        }

        private void DissolveInPlace(GameObject weaponObj)
        {
            if (weaponObj == null) return;
            if (weaponObj.GetComponent<DissolveController>() != null) return; // 이미 진행 중 또는 완료

            RestoreBuiltInWeaponSharedMaterials(weaponObj);

            var dissolve = weaponObj.AddComponent<DissolveController>();
            if (_mainWeaponConstraint && weaponObj == _mainWeaponConstraint.gameObject)
                _mainWeaponDissolve = dissolve;
            else if (_subWeaponConstraint && weaponObj == _subWeaponConstraint.gameObject)
                _subWeaponDissolve = dissolve;
            dissolve.StartDissolve(_weaponDissolveDuration, destroyOnComplete: false, onComplete: () =>
            {
                RestoreBuiltInWeaponSharedMaterials(weaponObj);
                foreach (var r in weaponObj.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            });
        }

        private void RestoreBuiltInWeapon(GameObject weaponObj)
        {
            if (weaponObj == null) return;

            var dissolve = weaponObj.GetComponent<DissolveController>();
            if (dissolve != null)
            {
                dissolve.ResetDissolve();
                Destroy(dissolve);
            }

            RestoreBuiltInWeaponSharedMaterials(weaponObj);

            foreach (var r in weaponObj.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
        }

        private void RecreateWeapons()
        {
            RestoreHiddenWeaponSlots();
            bool rendererHierarchyChanged = false;

            if (MainWeaponKey != -1)
            {
                bool usesBuiltInVisual = Svc.Item.GetItemData(MainWeaponKey) is EquipmentSO mainData &&
                                         mainData.visualMode == EquipmentVisualMode.CharacterBuiltIn;
                var newMain = usesBuiltInVisual ? null : ActorSvc.Objects.CreateWeapon(MainWeaponKey);
                if (usesBuiltInVisual && _mainWeaponConstraint != null)
                {
                    RestoreBuiltInWeapon(_mainWeaponConstraint.gameObject);
                }
                else if (newMain != null && _mainWeaponConstraint != null)
                {
                    newMain.transform.SetParent(_mainWeaponConstraint.transform, false);
                    newMain.transform.localPosition = Vector3.zero;
                    rendererHierarchyChanged = true;
                }
                _currentMainWeaponObj = newMain;
                ForceSyncWeaponState(EquipPosition.RightHand, false);
            }
            else if (_mainWeaponConstraint != null)
            {
                RestoreBuiltInWeapon(_mainWeaponConstraint.gameObject);
                ForceSyncWeaponState(EquipPosition.RightHand, false);
            }

            if (SubWeaponKey != -1)
            {
                bool usesBuiltInVisual = Svc.Item.GetItemData(SubWeaponKey) is EquipmentSO subData &&
                                         subData.visualMode == EquipmentVisualMode.CharacterBuiltIn;
                var newSub = usesBuiltInVisual ? null : ActorSvc.Objects.CreateWeapon(SubWeaponKey);
                if (usesBuiltInVisual && _subWeaponConstraint != null)
                {
                    RestoreBuiltInWeapon(_subWeaponConstraint.gameObject);
                }
                else if (newSub != null && _subWeaponConstraint != null)
                {
                    newSub.transform.SetParent(_subWeaponConstraint.transform, false);
                    newSub.transform.localPosition = Vector3.zero;
                    rendererHierarchyChanged = true;
                }
                _currentSubWeaponObj = newSub;
                ForceSyncWeaponState(EquipPosition.LeftHand, false);
            }
            else if (_subWeaponConstraint != null)
            {
                RestoreBuiltInWeapon(_subWeaponConstraint.gameObject);
                ForceSyncWeaponState(EquipPosition.LeftHand, false);
            }
            else
            {
                RestoreBuiltInSubWeapons();
            }

            CacheSignatureWeaponRenderers();

            // 내장 무기는 기존 렌더러/디더 머티리얼을 복원할 뿐 계층이 바뀌지 않는다.
            // 이 경우 액터 전체 렌더러와 머티리얼을 다시 만드는 비용을 피한다.
            if (rendererHierarchyChanged)
            {
                RequestCameraDitherRefresh();
            }
        }

        /// <summary>
        /// 장비 스냅샷은 모델 갱신 뒤 코루틴에서 무기를 생성할 수 있다.
        /// Destroy 예약 오브젝트가 계층에서 빠진 다음 프레임에 디더 대상을 다시 수집한다.
        /// 같은 프레임의 주/보조 무기 변경 요청은 마지막 한 번으로 합친다.
        /// </summary>
        private void RequestCameraDitherRefresh()
        {
            if (!isActiveAndEnabled)
                return;

            CancelCameraDitherRefresh();
            _cameraDitherRefreshCo = StartCoroutine(CoRefreshCameraDither());
        }

        private IEnumerator CoRefreshCameraDither()
        {
            yield return null;

            GetComponentInParent<ActorCameraProximityDither>()
                ?.RefreshRenderers();
            _cameraDitherRefreshCo = null;
        }

        private void CancelCameraDitherRefresh()
        {
            if (_cameraDitherRefreshCo == null)
                return;

            StopCoroutine(_cameraDitherRefreshCo);
            _cameraDitherRefreshCo = null;
        }

        private static bool HasVisibleRenderer(Transform root)
        {
            if (root == null || !root.gameObject.activeInHierarchy) return false;

            var renderers = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    return true;
            }

            return false;
        }

        private void RestoreBuiltInSubWeapons()
        {
            if (_weaponRoot == null) return;

            foreach (Transform child in _weaponRoot)
            {
                if (_mainWeaponConstraint != null && child == _mainWeaponConstraint.transform) continue;
                if (child.GetComponentInChildren<Renderer>() == null) continue;
                RestoreBuiltInWeapon(child.gameObject);
            }
        }

        private void CacheBuiltInWeaponSharedMaterials()
        {
            var previousMaterials =
                new Dictionary<Renderer, Material[]>(_builtInWeaponSharedMaterials);
            _builtInWeaponSharedMaterials.Clear();
            if (_weaponRoot == null) return;

            foreach (var renderer in _weaponRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;

                var materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0) continue;

                bool hasValidMaterial = false;
                bool hasTransientRuntimeMaterial = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    hasValidMaterial = true;
                    if ((materials[i].hideFlags & HideFlags.DontSave) != 0)
                        hasTransientRuntimeMaterial = true;
                }

                // 디더/디졸브가 만든 DontSave 머티리얼은 수명주기 소유자가
                // 갱신 과정에서 파괴한다. 이를 무기 원본으로 캐시하면 이후 복원 시
                // 파괴된 Material 참조가 들어가 마젠타로 렌더링된다.
                if (hasTransientRuntimeMaterial)
                {
                    if (previousMaterials.TryGetValue(renderer, out Material[] previous))
                        _builtInWeaponSharedMaterials[renderer] = previous;
                    continue;
                }

                if (hasValidMaterial)
                    _builtInWeaponSharedMaterials[renderer] = (Material[])materials.Clone();
            }
        }

        private void RestoreBuiltInWeaponSharedMaterials(GameObject weaponObj)
        {
            if (weaponObj == null || _builtInWeaponSharedMaterials.Count == 0) return;

            foreach (var renderer in weaponObj.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                if (!_builtInWeaponSharedMaterials.TryGetValue(renderer, out var materials)) continue;

                renderer.sharedMaterials = materials;
            }
        }
    }

}
