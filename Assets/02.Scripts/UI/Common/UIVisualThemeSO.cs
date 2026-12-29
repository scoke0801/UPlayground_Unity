using UnityEngine;
using UPlayGround.Data.Combat;

namespace UPlayGround.UI
{
    /// <summary>
    /// 런타임 UI와 에디터 프리팹 빌더가 공유하는 비주얼 토큰의 단일 원본.
    /// 프레임·버튼은 Layer Lab 주력 스킨을 사용하고, 프로젝트 전용 아이콘·초상화는
    /// 의미 리소스로만 조합하는 것을 전제로 한다.
    /// </summary>
    [CreateAssetMenu(
        menuName = "UPlayGround/UI/비주얼 테마",
        fileName = "UIVisualTheme")]
    public sealed class UIVisualThemeSO : ScriptableObject
    {
        [SerializeField] private Texture2D _hudWash;
        [SerializeField] private Texture2D _jadeGrain;
        [SerializeField] private Texture2D _amberGrain;
        internal Texture2D JadeGrain => _jadeGrain;
        internal Texture2D AmberGrain => _amberGrain;
        internal Texture2D HudWash => _hudWash;
        [SerializeField] private WeaponResourceStyleSO _weaponResource;
        public WeaponResourceStyleSO WeaponResource => _weaponResource;
        [Header("주력 스킨")]
        [SerializeField] private Sprite _panelFrame;
        [SerializeField] private Sprite _buttonFrame;
        [SerializeField] private Sprite _tabFocusFrame;
        [SerializeField] private Sprite _cardFrame;
        [SerializeField] private Sprite _slotFocusFrame;
        [SerializeField] private InputPrompt.InputGlyphDataSO _inputGlyphs;

        [Header("표면 색")]
        [SerializeField] private Color _screenDim = new(0.01f, 0.015f, 0.025f, 0.78f);
        [SerializeField] private Color _panel = new(0.045f, 0.06f, 0.08f, 0.97f);
        [SerializeField] private Color _surface = new(0.08f, 0.105f, 0.13f, 0.96f);
        [SerializeField] private Color _surfaceRaised = new(0.12f, 0.15f, 0.18f, 0.98f);
        [SerializeField] private Color _focus = new(0.82f, 0.65f, 0.32f, 1f);

        [Header("텍스트·상태 색")]
        [SerializeField] private Color _textMain = new(0.96f, 0.97f, 0.98f, 1f);
        [SerializeField] private Color _textSub = new(0.72f, 0.76f, 0.80f, 1f);
        [SerializeField] private Color _textMuted = new(0.46f, 0.50f, 0.54f, 1f);
        [SerializeField] private Color _positive = new(0.34f, 0.82f, 0.53f, 1f);
        [SerializeField] private Color _negative = new(0.90f, 0.30f, 0.32f, 1f);
        [SerializeField] private Color _warning = new(0.95f, 0.70f, 0.25f, 1f);
        [SerializeField] private Color _disabled = new(0.36f, 0.39f, 0.43f, 1f);

        [Header("타이포그래피 단계 (2560x1440 기준)")]
        [SerializeField, Min(1f)] private float _titleSize = 40f;
        [SerializeField, Min(1f)] private float _headingSize = 32f;
        [SerializeField, Min(1f)] private float _bodySize = 24f;
        [SerializeField, Min(1f)] private float _labelSize = 20f;
        [SerializeField, Min(1f)] private float _captionSize = 18f;

        [Header("HUD 먹선 이름표")]
        [SerializeField] private Sprite _hudInkHeader;
        [SerializeField] private Sprite _combatPanel;
        [SerializeField] private Sprite _modifierRing;
        [SerializeField] private Sprite _breakIcon;
        [SerializeField] private Sprite _chainUltimateIcon;
        [SerializeField, Range(0f, 1f)] private float _chainIdleAlpha = .32f;
        public float ChainIdleAlpha => _chainIdleAlpha;
        [Header("소모품 원형 HUD")]
        [SerializeField, Range(0f, 1f)] private float _quickSlotIdleAlpha = .45f;
        [SerializeField, Range(0f, 1f)] private float _quickSlotCombatAlpha = .8f;
        [SerializeField, Range(.5f, 1f)] private float _quickSlotIdleScale = .85f;
        [SerializeField, Range(1f, 1.5f)] private float _quickSlotFocusScale = 1.15f;
        [SerializeField, Range(0f, 1f)] private float _quickSlotLowHealth = .3f;
        public float QuickSlotIdleAlpha => _quickSlotIdleAlpha;
        public float QuickSlotCombatAlpha => _quickSlotCombatAlpha;
        public float QuickSlotIdleScale => _quickSlotIdleScale;
        public float QuickSlotFocusScale => _quickSlotFocusScale;
        public float QuickSlotLowHealth => _quickSlotLowHealth;
        public Sprite BreakIcon => _breakIcon;
        public Sprite ChainUltimateIcon => _chainUltimateIcon;
        public Sprite CombatPanel => _combatPanel;
        public Sprite ModifierRing => _modifierRing;
        [Header("전투 HUD 채색과 물감 번짐")]
        [SerializeField] private Sprite _skillLandscape;
        [SerializeField] private Sprite _paintBloom;
        [SerializeField, Min(.01f)] private float _landscapeDuration = .22f;
        [SerializeField, Min(.01f)] private float _bloomDuration = .42f;
        [SerializeField, Min(1f)] private float _bloomSize = 110f;
        public Sprite SkillLandscape => _skillLandscape;
        public Sprite PaintBloom => _paintBloom;
        public float LandscapeDuration => _landscapeDuration;
        public float BloomDuration => _bloomDuration;
        public float BloomSize => _bloomSize;
        [SerializeField] private Sprite _revivalRing;
        [SerializeField] private Sprite _rescueInk;
        public Sprite RescueInk => _rescueInk;
        [Tooltip("파티 스킬 완충 붓결이 한 바퀴 도는 시간(초)")]
        [SerializeField, Min(.1f)] private float _partyFlowPeriod = 2.4f;
        public float PartyFlowPeriod => Mathf.Max(.1f, _partyFlowPeriod);
        [SerializeField, Range(0f, 1f)] private float _hudInkOpacity = .82f;
        public Sprite HudInkHeader => _hudInkHeader;
        public Sprite RevivalRing => _revivalRing;
        public float HudInkOpacity => _hudInkOpacity;

        [Header("적 체력바 (2560×1440 기준)")]
        [SerializeField] private float _enemyWidth = 292f;
        [SerializeField] private float _bossWidth = 664f;
        [SerializeField] private float _bossTop = 32f;
        [Tooltip("일반 적 이름 먹선의 체력바 대비 폭")]
        [SerializeField, Range(0f, 1.2f)] private float _enemyNameInkRatio = 1f;
        [Tooltip("보스 이름 먹선의 체력바 대비 폭")]
        [SerializeField, Range(0f, 1.2f)] private float _bossNameInkRatio = .85f;
        [Tooltip("이름 양옆 여백의 합. 먹선 끝의 흐린 장식에 글자가 걸리지 않게 한다")]
        [SerializeField, Min(0f)] private float _nameInkPadding = 96f;
        public float EnemyNameInkRatio => _enemyNameInkRatio;
        public float BossNameInkRatio => _bossNameInkRatio;
        public float NameInkPadding => _nameInkPadding;
        [Tooltip("무속성, 불, 물, 자연, 빛, 어둠 순서")]
        [SerializeField] private Sprite[] _enemyElements;
        public float EnemyWidth => _enemyWidth;
        public float BossWidth => _bossWidth;
        public float BossTop => _bossTop;

        public Sprite EnemyElement(CombatElement element)
        {
            int index = (int)element;
            return _enemyElements != null && (uint)index < _enemyElements.Length
                ? _enemyElements[index] : null;
        }

        [Header("소형 상호작용 연출")]
        [SerializeField, Range(0.01f, 0.5f)] private float _focusDuration = 0.10f;
        [SerializeField, Range(1f, 1.15f)] private float _focusScale = 1.035f;
        [SerializeField, Range(0.8f, 1f)] private float _pressedScale = 0.96f;

        public Sprite PanelFrame => _panelFrame;
        public Sprite ButtonFrame => _buttonFrame;
        public Sprite TabFocusFrame => _tabFocusFrame;
        public Sprite CardFrame => _cardFrame;
        public Sprite SlotFocusFrame => _slotFocusFrame;
        public InputPrompt.InputGlyphDataSO InputGlyphs => _inputGlyphs;

        public Color ScreenDim => _screenDim;
        public Color Panel => _panel;
        public Color Surface => _surface;
        public Color SurfaceRaised => _surfaceRaised;
        public Color Focus => _focus;
        public Color TextMain => _textMain;
        public Color TextSub => _textSub;
        public Color TextMuted => _textMuted;
        public Color Positive => _positive;
        public Color Negative => _negative;
        public Color Warning => _warning;
        public Color Disabled => _disabled;

        public float TitleSize => _titleSize;
        public float HeadingSize => _headingSize;
        public float BodySize => _bodySize;
        public float LabelSize => _labelSize;
        public float CaptionSize => _captionSize;
        public float FocusDuration => _focusDuration;
        public float FocusScale => _focusScale;
        public float PressedScale => _pressedScale;
        [Header("파티 전투 표시")]
        [Min(.01f)] public float damageHold = 0.2f;
        [Min(.01f)] public float damageFade = 0.4f;
        [Min(.01f)] public float healDuration = 0.32f;
        [Min(.01f)] public float partySwapDuration = 0.24f;
        [Min(.01f)] public float chargedFlash = 0.45f;
        [Min(.01f)] public float lowHealth = 0.3f;
        [Min(.01f)] public float criticalHealth = 0.15f;
        [Min(.01f)] public float dangerPeriod = 1.6f;
    }
}
