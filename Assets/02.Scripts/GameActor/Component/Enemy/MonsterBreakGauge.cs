using System;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround.Components
{
    public class MonsterBreakGauge : MonoBehaviour
    {
        private const float DefaultRepeatBreakCooldown = 5f;

        [HideInInspector, SerializeField] private MonsterBreakGaugeSO _data;

        private MonsterActor _owner;
        private IActorHpBarView _actorUIBar;
        private float _currentGauge;
        private float _exposedTimer;
        private float _exposureDuration;
        private float _exposureMultiplier;
        private float _stunTimer, _stunMultiplier;
        private int _growthCount;
        private bool _interruptWindow, _openedByInterrupt;
        private float _interruptGauge, _savedGauge, _savedCooldown;

        private float _repeatCooldownTimer;
        private bool _isExposed;
        private bool _hasBrokenOnce;
        private ulong _exposureSequence;
        private ulong _companionResponseSequence;
        private float _linkPause;
        public bool CanCallCompanion => IsExposed && !ExposureLocked && ExposureSequence != _companionResponseSequence;
        public bool HasLink { get; private set; }
        public CharacterActorType BreakerType { get; private set; }
        public bool LinkBonusAvailable { get; private set; }
        public float LinkDamageScale => LinkBonusAvailable && LinkPartner ? 1f + LinkPartner.LinkBonus : 1f;
        public bool LinkPaused => _linkPause > 0f;

        public CompanionActor LinkPartner { get; private set; }
        /// <summary>유효 피해가 확정된 뒤에만 첫 타격 보상을 소모한다.</summary>
        public void ConsumeLinkBonus(ulong sequence)
        {
            if (sequence == ExposureSequence) LinkBonusAvailable = false;
        }

        /// <summary>마무리 잠금과 별개로 한 노출에 한 번만 시간을 보류한다.</summary>
        public bool TryBeginLink(ulong sequence, float seconds)
        {
            if (!CanCallCompanion || sequence != ExposureSequence) return false;
            _companionResponseSequence = sequence;
            _linkPause = Mathf.Max(0f, seconds);
            return true;
        }

        public void EndLink(ulong sequence)
        {
            if (sequence == ExposureSequence) _linkPause = 0f;
        }

        /// <summary>이미 무너진 적이 일어나는 시각을 늦춘다. 남은 시간 표시는 늘어난 길이를 기준으로 다시 찬다.</summary>
        public bool ExtendExposure(float seconds)
        {
            if (!_isExposed || seconds <= 0f) return false;
            _exposedTimer += seconds;
            _exposureDuration = Mathf.Max(_exposureDuration, _exposedTimer);
            return true;
        }

        private void ClearLink()
        {
            LinkPartner = null;
            BreakerType = CharacterActorType.None;
            HasLink = LinkBonusAvailable = false;
            _linkPause = 0f;
        }

        private void OnDisable() => _linkPause = 0f;

        public float ExposureRemaining => _isExposed && _data != null
            ? Mathf.Clamp01(_exposedTimer / Mathf.Max(.1f, _exposureDuration)) : 0f;
        public bool ExposureLocked { get; private set; }

        public bool TryLockExposure(ulong sequence)
        {
            if (!IsExposed || ExposureLocked || sequence != ExposureSequence) return false;
            return ExposureLocked = true;
        }

        public void UnlockExposure(ulong sequence)
        {
            if (sequence == ExposureSequence) ExposureLocked = false;
        }

        public bool IsExposed => _isExposed;
        internal float ExposureSeconds => _isExposed ? _exposedTimer : 0f;
        internal bool CanInterruptWith(float damage) => CanAccumulate() &&
            damage * (1f - Mathf.Clamp01(_data.breakResist)) >= _currentGauge;
        public ulong ExposureSequence => _exposureSequence;
        public bool IsRepeatCooldown => _repeatCooldownTimer > 0f;
        public bool UseBreakGauge => _data != null && _data.useBreakGauge;
        public float GaugePercent => MaxGauge > 0f ? _currentGauge / MaxGauge : 0f;
        public float RepeatCooldownPercent => RepeatCooldownDuration > 0f
            ? Mathf.Clamp01(_repeatCooldownTimer / RepeatCooldownDuration)
            : 0f;
        public float DamageTakenMultiplier => _isExposed && _data != null
            ? Mathf.Max(0f, _exposureMultiplier)
            : _stunTimer>0 ? _stunMultiplier : 1f;

        /// <summary>같은 적을 반복해 무너뜨릴수록 커지는 현재 최대치.</summary>
        private float MaxGauge => _data == null ? BaseMaxGauge : BaseMaxGauge
            * Mathf.Min(Mathf.Max(1f, _data.gaugeGrowthCap), 1f + Mathf.Max(0f, _data.gaugeGrowthPerBreak) * _growthCount);

        private float BaseMaxGauge
        {
            get
            {
                if (_data == null) return 100f;
                MonsterActorGrade grade = _owner != null ? _owner.Grade : MonsterActorGrade.Normal;
                float gradeScale = _data.gradePolicy != null ? _data.gradePolicy.GetGaugeMultiplier(grade) : 1f;
                return Mathf.Max(1f, _data.maxGauge * gradeScale);
            }
        }

        private float RepeatCooldownDuration
        {
            get
            {
                if (_data == null) return DefaultRepeatBreakCooldown;
                return _data.repeatBreakCooldown > 0f
                    ? _data.repeatBreakCooldown
                    : DefaultRepeatBreakCooldown;
            }
        }

        public event Action<MonsterBreakGauge> OnBreakExposed;
        public event Action<MonsterBreakGauge> OnBreakRecovered;
        public event Action<float, float> OnGaugeChanged;

        private void Awake()
        {
            _owner = GetComponent<MonsterActor>();
            if (_owner?.Definition != null)
                Init(_owner.Definition);
            else if (_data != null)
                ResetGauge(MaxGauge);
            else
                RefreshUi();
        }

        private void Update()
        {
            float deltaTime = _owner != null ? _owner.DeltaTime : Time.deltaTime;

            if (_repeatCooldownTimer > 0f)
            {
                _repeatCooldownTimer -= deltaTime;
                if (_repeatCooldownTimer <= 0f)
                {
                    _repeatCooldownTimer = 0f;
                    RefreshUi();
                }
                else
                {
                    UpdateUiAsCooldown();
                }
            }
            if (_interruptWindow) _savedCooldown = Mathf.Max(0f, _savedCooldown - deltaTime);

            TickExposure(deltaTime);
        }

        /// <summary>정지 한도를 넘긴 프레임에서는 초과분만 차감한다.</summary>
        public void TickExposure(float deltaTime)
        {
            if (_stunTimer>0) _stunTimer=Mathf.Max(0,_stunTimer-deltaTime);
            if (!_isExposed) return;
            float paused = Mathf.Min(deltaTime, _linkPause);
            _linkPause -= paused;
            if (!ExposureLocked) _exposedTimer -= deltaTime - paused;
            UpdateUiAsTimer();

            if (_exposedTimer <= 0f)
                RecoverFromExpose(false);
        }

        public void Init(MonsterBreakGaugeSO data)
        {
            _data = data;
            _growthCount = 0;
            ResetGauge(MaxGauge);
        }

        public void Init(ActorDefinitionSO definition)
        {
            if (definition?.EffectiveBreakGaugeData == null) return;
            Init(definition.EffectiveBreakGaugeData);
        }

        public void ConnectUiBar(IActorHpBarView actorUIBar)
        {
            _actorUIBar = actorUIBar;
            RefreshUi();
        }

        public float TakeBreakDamage(in HitContext hit, float multiplier = 1f)
        {
            if (!CanAccumulate()) return 0f;

            if (hit.ForceBreakExpose && hit.Attacker is not CompanionActor)
            {
                float before = _currentGauge;
                ForceExpose(hit.Attacker);
                return Mathf.Max(0f, before - _currentGauge);
            }

            return ApplyBreakDamage(hit.BreakDamage * multiplier, hit.Attacker);
        }

        public float ApplyBreakDamage(float breakDamage, GameActor source)
        {
            if (!CanAccumulate()) return 0f;
            if (breakDamage <= 0f) return 0f;

            return DeductGauge(breakDamage * (1f - Mathf.Clamp01(_data.breakResist)), source);
        }

        /// <summary>받아친 보상은 등급을 적용한 최대치의 비율로 계산하며 저항을 다시 적용하지 않는다.</summary>
        public float ApplyParryFraction(float fraction, GameActor source)
        {
            if (!CanAccumulate() || fraction <= 0f) return 0f;
            return DeductGauge(MaxGauge * Mathf.Clamp01(fraction), source);
        }

        private float DeductGauge(float finalBreakDamage, GameActor source)
        {
            float previousGauge = _currentGauge;
            _currentGauge = Mathf.Max(0f, _currentGauge - finalBreakDamage);
            RefreshUi();

            if (_currentGauge <= 0f)
                ForceExpose(source);

            return Mathf.Max(0f, previousGauge - _currentGauge);
        }

        /// <summary>
        /// 저지 가능한 시전의 시작에 게이지를 정해진 양으로 맞춘다.
        /// 직전 브레이크의 노출·재사용 대기와 무관하게 매 시전의 저지 조건을 같게 만든다.
        /// 필요한 양은 커진 최대치가 아니라 처음 최대치로 계산한다.
        /// </summary>
        public bool TryPrepareInterruptWindow(float gaugeRatio)
        {
            if (!UseBreakGauge) return false;
            // 이미 얻은 노출은 지우지 않는다. 시전은 곧바로 저지된다.
            if (_isExposed) return true;
            if (!_data.allowRepeatBreak && _hasBrokenOnce) return false;

            _savedGauge = _currentGauge;
            _savedCooldown = _repeatCooldownTimer;
            _interruptWindow = true;
            _repeatCooldownTimer = 0f;
            _currentGauge = _interruptGauge = BaseMaxGauge * Mathf.Clamp(gaugeRatio, 0.05f, 1f);
            RefreshUi();
            return true;
        }

        /// <summary>저지하지 못한 시전이 끝나면 시전 전 게이지와 재사용 대기로 되돌린다. 그동안 깎은 양은 남긴다.</summary>
        public void EndInterruptWindow()
        {
            if (!_interruptWindow) return;
            _interruptWindow = false;
            float dealt = Mathf.Max(0f, _interruptGauge - _currentGauge);
            _currentGauge = Mathf.Clamp(_savedGauge - dealt, 1f, MaxGauge);
            _repeatCooldownTimer = _savedCooldown;
            RefreshUi();
        }

        public void ConsumeBySpecialAttack()
        {
            RecoverFromExpose(true);
        }

        public void ForceExpose() => ForceExpose(null);

        // 일반 기절은 격파 이력, 게이지, 결정타 신호에 관여하지 않는다.
        public void ExposeForStun(float seconds, float multiplier)
        {
            if (_isExposed || seconds<=0) return;
            _stunTimer=seconds;
            _stunMultiplier=multiplier;
        }

        public void EndStun() => _stunTimer=0;

        /// <summary>특수 브레이크 공격 뒤 무너지는 적이면 그 시간과 자세를 돌려준다.</summary>
        public bool TryGetCollapse(out float seconds, out MotionSetAsset motion)
        {
            seconds = _data != null ? _data.collapseSeconds : 0f;
            motion = _data != null ? _data.collapseMotion : null;
            return seconds > 0f;
        }

        public void BeginCollapse()
        {
            if (_data != null) ExposeForStun(_data.collapseSeconds, _data.collapseDamageMultiplier);
        }

        private void ForceExpose(GameActor source)
        {
            if (!CanExpose()) return;
            EndStun();
            _openedByInterrupt = _interruptWindow;
            _interruptWindow = false;
            _isExposed = true;
            _hasBrokenOnce = true;
            _currentGauge = 0f;
            _exposureDuration = _data.exposedDuration;
            _exposureMultiplier = _data.damageTakenMultiplierWhileExposed;
            _exposedTimer = Mathf.Max(0.1f, _exposureDuration);
            LinkPartner = source as CompanionActor;
            HasLink = LinkBonusAvailable = LinkPartner != null;
            BreakerType = HasLink ? LinkPartner.CharacterType : CharacterActorType.None;
            ulong sequence = ++_exposureSequence;
            RefreshUi();
            OnBreakExposed?.Invoke(this);
            if (IsExposed && sequence == ExposureSequence)
                MonsterBreakSignals.Publish(_owner, source, sequence);
        }

        public void RecoverFromExpose(bool consumed)
        {
            if (!_isExposed) return;

            ExposureLocked = false;
            _isExposed = false;
            ClearLink();
            if (consumed && !_openedByInterrupt) _growthCount++;
            float ratio = consumed
                ? _data.resetGaugeRatioOnSpecialAttack
                : _data.resetGaugeRatioOnExpire;
            _currentGauge = MaxGauge * (1f - Mathf.Clamp01(ratio));
            _repeatCooldownTimer = consumed ? RepeatCooldownDuration : 0f;
            RefreshUi();
            OnBreakRecovered?.Invoke(this);
        }

        private bool CanAccumulate()
        {
            if (_data == null || !_data.useBreakGauge) return false;
            if (_isExposed) return false;
            if (!_data.allowRepeatBreak && _hasBrokenOnce) return false;
            return _repeatCooldownTimer <= 0f;
        }

        private bool CanExpose()
        {
            if (_data == null || !_data.useBreakGauge) return false;
            if (_isExposed) return false;
            if (!_data.allowRepeatBreak && _hasBrokenOnce) return false;
            return _repeatCooldownTimer <= 0f;
        }

        private void ResetGauge(float value)
        {
            _growthCount = 0;
            _interruptWindow = _openedByInterrupt = false;
            _currentGauge = Mathf.Clamp(value, 0f, MaxGauge);
            ExposureLocked = false;
            _isExposed = false;
            ClearLink();
            _exposedTimer = 0f;
            EndStun();
            _repeatCooldownTimer = 0f;
            RefreshUi();
        }

        private void RefreshUi()
        {
            OnGaugeChanged?.Invoke(_currentGauge, MaxGauge);
            if (_actorUIBar != null)
            {
                _actorUIBar.UpdateBreakGauge(_currentGauge, MaxGauge);
                _actorUIBar.SetBreakGaugeEmptyUiActive(ShouldShowBreakGaugeEmptyUi());
            }
        }

        private void UpdateUiAsTimer()
        {
            float max = Mathf.Max(0.1f, _data != null ? _exposureDuration : 1f);
            float current = Mathf.Clamp(_exposedTimer, 0f, max);
            OnGaugeChanged?.Invoke(current, max);
            if (_actorUIBar != null)
            {
                // 브레이크 노출 중에는 누적 게이지가 이미 가득 찬 상태로 보여야 한다.
                // 같은 fill 이미지를 노출 타이머로 다시 쓰면 활성 이펙트와 게이지 표시 시점이 어긋난다.
                _actorUIBar.SetBreakGaugeEmptyUiActive(ShouldShowBreakGaugeEmptyUi());
            }
        }

        private void UpdateUiAsCooldown()
        {
            float max = Mathf.Max(0.1f, RepeatCooldownDuration);
            float current = Mathf.Clamp(_repeatCooldownTimer, 0f, max);
            OnGaugeChanged?.Invoke(current, max);
            if (_actorUIBar != null)
            {
                _actorUIBar.UpdateBreakGauge(_currentGauge, MaxGauge);
                _actorUIBar.SetBreakGaugeEmptyUiActive(ShouldShowBreakGaugeEmptyUi());
            }
        }

        private bool ShouldShowBreakGaugeEmptyUi()
        {
            return _data != null && _data.useBreakGauge && (_isExposed || _currentGauge <= 0f);
        }
    }
}
