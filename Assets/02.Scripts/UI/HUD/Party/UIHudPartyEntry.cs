using TMPro;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.UI
{
    public class UIHudPartyEntry : MonoBehaviour
    {
        [SerializeField] private Image _characterIcon;

        [SerializeField] private Image _hpFill;

        [SerializeField] private GameObject _swapCooldownRoot;
        [SerializeField] private Image _swapCooldownFill;
        [SerializeField] private TextMeshProUGUI _swapCooldownText;
        [Tooltip("대상 파티원이 현재 필드에 스폰되어 있을 때 켜는 UI")]
        [SerializeField] private GameObject _spawnedObject;
        [Tooltip("선택 여부와 무관하게 각 파티원의 스킬 게이지가 가득 차면 표시하는 물길")]
        [SerializeField] private RectTransform _gaugeFlow;
        private bool _gaugeFull;
        private TextMeshProUGUI _name, _health, _status, _effect;
        private RawImage _jade;
        private UIUltimateEnergyRail _energyRail;
        private float _lastRatio = -1;
        private RawImage _plate;
        private Outline _rim;

        private Vector2 _from;
        private Tween _swap;
        private bool _active;

        private TextMeshProUGUI AddText(string id, float x, float y, float width, float size, bool right)
        {
            var label = new GameObject(id, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(transform, false);
            label.rectTransform.anchoredPosition = new Vector2(x, y);
            label.rectTransform.sizeDelta = new Vector2(width, 34);
            label.alignment = right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            label.fontSizeMax = size;
            label.fontSizeMin = 16;
            label.enableAutoSizing = true;
            label.raycastTarget = false;
            return label;
        }

        internal void PrepareStatus(Texture2D ink, Texture2D disc, Texture2D brush)
        {
            if (_name || !ink) return;
            var plate = new GameObject("PartyInk", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            plate.transform.SetParent(transform, false);
            plate.transform.SetAsFirstSibling();
            _plate = plate;
            plate.texture = ink;
            plate.color = new Color(.89f, .98f, 1, .86f);
            plate.uvRect = new Rect(0, .22f, 1, .56f);
            plate.rectTransform.sizeDelta = new Vector2(388, 147);
            plate.rectTransform.anchoredPosition = new Vector2(204, 6);
            plate.raycastTarget = false;
            var backing = new GameObject("PortraitInk", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            backing.transform.SetParent(transform, false);
            backing.transform.SetSiblingIndex(1);
            backing.texture = disc;
            backing.rectTransform.anchoredPosition = _characterIcon.rectTransform.anchoredPosition;
            backing.rectTransform.sizeDelta = Vector2.one * 126;
            backing.raycastTarget = false;
            _rim = backing.gameObject.AddComponent<Outline>();
            _rim.effectColor = new Color(1f, .78f, .39f, .95f);
            _rim.effectDistance = new Vector2(2, -2);
            _rim.enabled = false;
            _name = AddText("Name", 136, 42, 116, 26, false);
            _status = AddText("State", 265, 42, 122, 20, true);
            _effect = AddText("Effect", 197, 42, 72, 18, true);
            var border = transform.Find("HpFullBar") as RectTransform;
            if (border) border.gameObject.SetActive(false);
            _hpFill.enabled = false;
            _jade = Gauge("HealthInk", brush, new Vector2(201, 8), new Vector2(264, 37));
            _jade.color = new Color(.24f, .63f, .54f);
            _health = AddText("Health", 201, 8, 228, 20, false);
            _health.alignment = TextAlignmentOptions.Midline;
            var outline = _health.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.03f, .08f, .08f, .76f);
            outline.effectDistance = new Vector2(1, -1);
        }

        internal void BindEnergyRail(UIUltimateEnergyRail template)
        {
            if (_energyRail || !template) return;
            _energyRail = Instantiate(template, transform, false);
            var rect = (RectTransform)_energyRail.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(201, -26);
            // 원본 레일 안의 눈금과 붓끝, 발광은 같은 비율로 축소한다.
            rect.localScale = Vector3.one * (260f / rect.rect.width);
            _energyRail.gameObject.SetActive(true);
            _lastRatio = -1;
        }

        internal void TickEnergyRail(float clock, bool reduceMotion)
        {
            if (_energyRail) _energyRail.Tick(clock, reduceMotion);
        }

        private RawImage Gauge(string id, Texture2D texture, Vector2 center, Vector2 size)
        {
            var track = new GameObject(id, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            track.transform.SetParent(transform, false);
            track.rectTransform.anchoredPosition = center;
            track.rectTransform.sizeDelta = size;
            track.texture = texture;
            track.uvRect = new Rect(0, .36f, 1, .28f);
            track.color = new Color(.34f, .37f, .36f, .82f);
            track.raycastTarget = false;
            var fill = Instantiate(track, track.transform, false);
            fill.name = "Fill";
            fill.color = Color.white;
            var rect = fill.rectTransform;
            rect.pivot = rect.anchorMin = new Vector2(0, .5f);
            rect.anchorMax = rect.anchorMin;
            rect.anchoredPosition = Vector2.zero;
            return fill;
        }

        private static void FillGauge(RawImage fill, float ratio)
        {
            var parent = (RectTransform)fill.transform.parent;
            fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, parent.rect.width * ratio);
            // 붓끝이 남도록 채움의 너비만 바꾼다.
        }

        internal void SetEffects(bool buff, bool debuff)
        {
            if (!_effect) return;
            _effect.text = debuff ? "약화" : buff ? "강화" : "";
            _effect.color = debuff ? new Color(1, .52f, .46f) : new Color(.57f, .98f, .8f);
        }

        internal void SetMemberName(PartyMemberDataSO data)
        {
            if (!data || _boundType == CharacterActorType.None) return;
            if (_name) _name.text = data.GetName(_boundType);
            if (_energyRail) _energyRail.SetElementColor(UICombatElementDisplay.Color(data.GetCombatElement(_boundType)));
        }

        private void RefreshStatus()
        {
            if (!_status) return;
            _status.text = _isDead ? "쓰러짐" : _isConcertoReady ? "교대 공격" : "";
            _status.color = _isDead ? new Color(1, .5f, .4f) : new Color(1, .85f, .52f);
            _name.color = _isDead ? new Color(.72f, .71f, .68f) :
                _active ? new Color(1, .88f, .59f) : Color.white;
        }

        [Header("협주 / 교체 특수")]
        [Tooltip("교체 특수 공격 자원의 진행도를 표시하는 Fill 이미지")]
        [SerializeField] private Image _concertoFill;
        [Tooltip("교체 특수 공격이 준비됐을 때 켜는 강조 오브젝트")]
        [SerializeField] private GameObject _concertoReadyObject;

        [SerializeField] private Animator _animator;

        [Tooltip("쿨타임 텍스트 표시 형식. 예: 0.0 = 소수 1자리, 0.00 = 소수 2자리")]
        [SerializeField] private string _cooldownTextFormat = "0.0";

        [Tooltip("대상 파티원이 전투 불능(사망) 상태일 때 적용할 초상화 밝기")]
        [UnityEngine.Serialization.FormerlySerializedAs("_deadDimAlpha")]
        [SerializeField, Range(0f, 1f)] private float _deadBrightness = 0.4f;

        private CharacterActorType _boundType = CharacterActorType.None;

        private bool _isDead;
        private bool _isConcertoReady;

        public CharacterActorType BoundType => _boundType;

        public bool IsDead => _isDead;

        public void Bind(CharacterActorType type, PartyMemberDataSO memberData)
        {
            _boundType = type;
            _lastRatio = -1;
            SetMemberName(memberData);

            if (_characterIcon != null && memberData != null)
                _characterIcon.sprite = memberData.GetHeadSprite(type);

            if (_hpFill != null) _hpFill.fillAmount = 1f;
            SetSpawned(false);
            SetGaugeFull(false);
            SetConcertoReady(false);
            SetSwapCooldown(0f, 0f);
            SetDead(false);

            gameObject.SetActive(true);
        }

        public void Unbind()
        {
            _boundType = CharacterActorType.None;

            SetSpawned(false);
            SetGaugeFull(false);
            SetConcertoReady(false);
            SetSwapCooldown(0f, 0f);
            SetDead(false);
            gameObject.SetActive(false);
        }

        // ─── 추후 연동 예정 ────────────────────────────────────────────

        public void SetIsInCombat(bool isInCombat)
        {
        }

        public void SetHealth(float current, float max)
        {
            // max가 0인 초기화 프레임(데이터 미바인딩)에서 current=0으로 오탐 사망 처리되는 것을 방지
            SetDead(max > 0f && current <= 0f);
            if (_health) _health.SetText("{0} / {1}", Mathf.Ceil(current), Mathf.Ceil(max));

            if (_hpFill == null) return;

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _hpFill.fillAmount = ratio;
            if (_jade)
            {
                _jade.color = Color.Lerp(new Color(.77f, .34f, .25f), new Color(.25f, .62f, .51f),
                    Mathf.SmoothStep(0, 1, ratio * 3));
                FillGauge(_jade, ratio);
            }
        }

        public void SetDead(bool isDead)
        {
            _isDead = isDead;
            RefreshStatus();

            // 카드 전체를 흐리면 먹지 경계가 초상 안쪽까지 비친다.
            if (_characterIcon)
                _characterIcon.color = isDead
                    ? new Color(_deadBrightness, _deadBrightness, _deadBrightness)
                    : Color.white;
            RefreshGaugeFlow();
            if (isDead) SetConcertoReady(false);
        }

        public void SetSkillGauge(float current, float max)
        {
            if (_energyRail)
            {
                float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0;
                if (_lastRatio == ratio) return;
                _energyRail.SetResource(current, max, immediate: _lastRatio < 0);
                _lastRatio = ratio;
            }
            SetGaugeFull(max > 0f && current >= max);
        }

        internal void CapturePosition()
        {
            _swap?.Kill();
            _from = ((RectTransform)transform).anchoredPosition;
        }

        internal void PlaySwap(float duration)
        {
            var rect = (RectTransform)transform;
            var to = rect.anchoredPosition;
            if (duration <= 0 || Vector2.Distance(_from, to) < 1) return;
            rect.anchoredPosition = _from;
            // 새 주체가 앞쪽으로 살짝 돌아 나오며 아래 자리에 안착한다.
            _swap = DOVirtual.Float(0, 1, duration, t =>
            {
                var pos = Vector2.LerpUnclamped(_from, to, t);
                if (_active) pos.x += 54 * Mathf.Sin(t * Mathf.PI);
                rect.anchoredPosition = pos;
            }).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
        }

        public void SetSelected(bool selected)
        {
            SetSpawned(selected);
        }

        public void SetSpawned(bool spawned)
        {
            _active = spawned;
            if (_rim) _rim.enabled = spawned;
            if (_plate) _plate.color = spawned ? new Color(1, .96f, .84f, .99f) : new Color(.74f, .87f, .92f, .78f);
            transform.localScale = Vector3.one * (spawned ? 1.09f : .92f);
            if (!spawned) SetEffects(false, false);
            RefreshStatus();
            if (_spawnedObject != null)
                _spawnedObject.SetActive(spawned);
        }

        public void SetGaugeFull(bool full)
        {
            _gaugeFull = full;
            RefreshStatus();
            RefreshGaugeFlow();
        }

        private void OnEnable()
        {
            // 교대 공격은 준비 문구만 표시한다. 기존 프리팹의 게이지와 발광은 숨긴다.
            if (_concertoFill && _concertoFill.transform.parent != transform)
                _concertoFill.transform.parent.gameObject.SetActive(false);
            if (_concertoReadyObject) _concertoReadyObject.SetActive(false);
            RefreshGaugeFlow();
        }

        private void RefreshGaugeFlow()
        {
            if (_gaugeFlow == null) return;
            bool visible = _gaugeFull && !_isDead && isActiveAndEnabled;
            _gaugeFlow.gameObject.SetActive(visible);
        }

        internal void SetConcertoReady(bool ready)
        {
            ready &= !_isDead;
            if (_isConcertoReady == ready) return;
            _isConcertoReady = ready;
            RefreshStatus();
        }

        private void OnDisable()
        {
            _swap?.Kill();
            _lastRatio = -1;
        }

        public void SetSwapCooldown(float remaining, float duration)
        {
            float safeRemaining = Mathf.Max(0f, remaining);
            float ratio = duration > 0f ? Mathf.Clamp01(safeRemaining / duration) : 0f;
            bool isVisible = safeRemaining > 0f;

            if (_swapCooldownRoot != null)
                _swapCooldownRoot.SetActive(isVisible);

            if (_swapCooldownFill != null)
                _swapCooldownFill.fillAmount = ratio;

            if (_swapCooldownText != null)
            {
                _swapCooldownText.gameObject.SetActive(isVisible);
                _swapCooldownText.text = isVisible ? safeRemaining.ToString(_cooldownTextFormat) : string.Empty;
            }
        }
    }
}
