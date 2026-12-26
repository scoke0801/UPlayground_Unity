
using UnityEngine;
using TMPro;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Sound;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UPlayGround;
using UPlayGround.Components;
using UPlayGround.InputDefine;
using UPlayGround.Data.Path;
using UPlayGround.Data.UI;
using UPlayGround.Manager;
using UPlayGround.UI.Guidance;
using UPlayGround.UI.InputPrompt;
using UPlayGround.Data.Event;

namespace UPlayGround.UI
{
    class UI_HUD_GamePlay : UI_Base
    {
        // 매니저 참조 캐싱 — 반복 Instance 조회(락 경합) 방지, 파괴 시 fake-null로 재조회
        private IUIRuntimeService _cachedUIManager;
        private IUIRuntimeService UIMgr => _cachedUIManager != null ? _cachedUIManager : (_cachedUIManager = UISvc.UI);


        private const string HudWorldMarkerKey = "HudWorldMarker";
        private const string HudBreathWarningKey = "HudBreathWarning";


        [Tooltip("퀘스트 길안내 연출 프로필. 비워 두면 길안내 입력을 받지 않는다.")]
        [SerializeField] private GuideProfileSO _guideProfile;

        [Tooltip("탐험 중 미니맵 HUD를 표시한다. 기본은 비표시.")]
        [SerializeField] private bool _showMinimapHud = false;

        private GuidanceController _guidance;
        private UIGuideHintLine _guideHint;

        private PlayerActor _playerActor;

        private PlayerCombat _playerCombat;

        private UI_HUD_PlayerInfo _hudPlayerInfo;
        [SerializeField] private Texture2D _partyInk, _disc;
        [SerializeField] private DamageFloaterConfigSO _feedback;
        [SerializeField] private TMP_FontAsset _scoreFont;
        [SerializeField] private Texture2D _partyBrush;
        [SerializeField] private Material _ultimateInk;
        private RectTransform _readout;
        private CanvasGroup _scoreVisibility;
        private TextMeshProUGUI _hits, _total, _grade;
        private RawImage _window;
        private int _count, _repeat, _shownScore = -1;
        private float _damage, _remaining, _idle, _score;
        private string _lastAttack;
        private MonsterActor _boss;
        private static readonly string[] RankFormats = { "C  <size=85%>{0}점", "B  <size=85%>{0}점", "A  <size=85%>{0}점", "S  <size=85%>{0}점" };
        private int Rank => Mathf.Min(3, Mathf.FloorToInt(_score / _feedback.rankStep));
        private bool Hidden => UISvc.Settings?.Data?.hideCombatScore == true;

        private TextMeshProUGUI AddLine(string id, float y, float size)
        {
            var line = new GameObject(id, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            line.transform.SetParent(_readout, false);
            if (_scoreFont) line.font = _scoreFont;
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(1, .5f);
            line.rectTransform.pivot = new Vector2(1, .5f);
            line.rectTransform.sizeDelta = new Vector2(276, size * 1.35f);
            line.rectTransform.anchoredPosition = new Vector2(0, y);
            line.fontSize = size;
            line.alignment = TextAlignmentOptions.MidlineRight;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.enableAutoSizing = true;
            line.fontSizeMax = size;
            line.fontSizeMin = size * .56f;
            line.color = new Color(.98f, .97f, .93f);
            line.raycastTarget = false;
            var shadow = line.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.04f, .045f, .04f, .85f);
            shadow.effectDistance = new Vector2(1, -2);
            return line;
        }

        private void PrepareScore()
        {
            if (_readout) return;
            _readout = new GameObject("CombatScore", typeof(RectTransform)).GetComponent<RectTransform>();
            _readout.SetParent(transform, false);
            _readout.anchorMin = _readout.anchorMax = new Vector2(1, .7f);
            _readout.pivot = new Vector2(1, .5f);
            _readout.sizeDelta = new Vector2(276, 144);
            _readout.anchoredPosition = new Vector2(-76, 0);
            _scoreVisibility = _readout.gameObject.AddComponent<CanvasGroup>();
            _scoreVisibility.blocksRaycasts = false;
            _hits = AddLine("Hits", 35, 58);
            _total = AddLine("Damage", -16, 29);
            _grade = AddLine("Rank", -57, 22);
            _grade.color = new Color(.9f, .9f, .85f, .88f);
            _window = new GameObject("Window", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var bar = _window.rectTransform;
            bar.SetParent(_readout, false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1, .5f);
            bar.anchoredPosition = new Vector2(0, -39);
            _window.texture = _partyBrush;
            _window.uvRect = new Rect(0, .36f, 1, .28f);
            _window.color = new Color(.82f, .89f, .83f, .7f);
            _window.raycastTarget = false;
            _readout.gameObject.SetActive(false);
        }

        private void ClearScore()
        {
            _boss = null;
            _lastAttack = null;
            _damage = _score = _idle = _remaining = 0;
            _count = _repeat = 0;
            _shownScore = -1;
            if (_readout) _readout.gameObject.SetActive(false);
        }

        private void Award(float points)
        {
            int previous = Rank;
            _score = Mathf.Min(_feedback.rankStep * 4 - 1, _score + points);
            _idle = 0;
            if (Rank <= previous) return;
            if (!Hidden) Svc.Sound?.PlayUi(GameSoundKey.LevelUp);
        }

        private void Observe(CombatResult result)
        {
            var active = UISvc.Party?.ActiveCharacter;
            if (!active || !_feedback) return;
            bool damage = result.DamageApplied && result.FinalDamage > 0;
            if (result.Victim == active)
            {
                if (damage)
                {
                    _remaining = Mathf.Min(_remaining, _feedback.hurtWindow);
                    _score = Mathf.Max(0, _score - _feedback.rankStep);
                }
                else if (result.DefenseOutcome is DefenseOutcome.PerfectGuard or DefenseOutcome.PerfectDodge)
                    Award(_feedback.defensePoints);
                return;
            }
            if (!damage || result.Victim is not MonsterActor monster ||
                (result.Attacker != active && result.Attacker is not CompanionActor)) return;
            if (monster.Grade == MonsterActorGrade.Boss) _boss = monster;
            _count++;
            _damage += result.FinalDamage;
            _remaining = _feedback.comboWindow;
            _hits.SetText("{0}<size=44%> 연타</size>", _count);
            _total.SetText("<size=78%>누적 피해</size>  {0}", Mathf.Round(_damage));
            if (result.Attacker != active) return;

            _idle = 0;
            var hit = result.Hit;
            int points = 0;
            if (hit.RouteFinish || hit.AttackKind == AttackKind.FinishAttack) points += _feedback.finishPoints;
            if (hit.PreciseInput) points += _feedback.precisePoints;
            if (result.ReactionState == CombatReactionState.Airborne || hit.AttackKind == AttackKind.JumpAttack
                || hit.WasAirborne) points += _feedback.airPoints;
            if (hit.JumpFinish || hit.AirborneSlamSpeed > 0) points += _feedback.slamPoints;
            if (hit.IsCounterAttack) points += _feedback.counterPoints;
            if (hit.SwapAttack) points += _feedback.swapPoints;
            if (hit.IsSpecialBreak || result.DefenseOutcome == DefenseOutcome.GuardBreak ||
                (result.Resources.BreakDelta < 0 && monster.BreakGauge?.IsExposed == true)) points += _feedback.breakPoints;

            string key = string.IsNullOrEmpty(hit.AbilityId) ? hit.MotionKey : hit.AbilityId;
            var factors = _feedback.repeatFactors;
            if (factors == null || factors.Length == 0)
            {
                Award(points);
                return;
            }
            _repeat = _lastAttack != null && _lastAttack == key ? Mathf.Min(_repeat + 1, factors.Length - 1) : 0;
            _lastAttack = key;
            Award(points * factors[_repeat]);
        }

        private TextMeshProUGUI _chainCount;
        private RectTransform _chainTime;
        private int _shownChain;

        private void RefreshChainWindow()
        {
            int count = IsVisible && _playerActor && _playerActor.UltimateWindowRemaining > 0
                ? _playerActor.UltimateWindowCount : 0;
            if (count == 0)
            {
                if (_shownChain != 0) _chainCount.gameObject.SetActive(false);
                _shownChain = 0;
                return;
            }
            if (!_chainCount)
            {
                _chainCount = new GameObject("UltimateChain", typeof(RectTransform), typeof(TextMeshProUGUI))
                    .GetComponent<TextMeshProUGUI>();
                var rect = _chainCount.rectTransform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.22f, .7f);
                rect.pivot = new Vector2(.5f, 1);
                rect.sizeDelta = new Vector2(288, 142);
                _chainCount.raycastTarget = false;
                _chainCount.fontSize = 82;
                _chainCount.alignment = TextAlignmentOptions.Center;
                _chainCount.outlineWidth = .2f;
                var track = AddBar(rect, new Color(0, 0, 0, .65f));
                _chainTime = AddBar(track, new Color32(255, 211, 107, 255));
            }
            if (_shownChain != count)
            {
                _shownChain = count;
                _chainCount.gameObject.SetActive(true);
                _chainCount.SetText("<size=32%>오의 연쇄</size>\n<color=#FFE9A8>{0}</color>", count);
            }
            _chainTime.localScale = new Vector3(Mathf.Clamp01(_playerActor.UltimateWindowRemaining), 1, 1);

            static RectTransform AddBar(RectTransform parent, Color color)
            {
                var image = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.raycastTarget = false;
                image.color = color;
                var bar = image.rectTransform;
                bar.SetParent(parent, false);
                bar.anchorMin = bar.pivot = Vector2.zero;
                bar.anchorMax = Vector2.right;
                bar.sizeDelta = new Vector2(0, 8);
                bar.anchoredPosition = Vector2.zero;
                return bar;
            }
        }

        protected override void Update()
        {
            base.Update();
            RefreshChainWindow();
            if (!IsVisible || !_feedback || !_readout) return;
            float dt = Time.deltaTime;
            if (UIFaceStrip.Visible || (_boss && _boss.IsAlive() && !_boss.CanTakeDamage())) dt = 0;
            _remaining -= dt;
            if (_remaining <= 0 && _count > 0)
            {
                _count = 0;
                _damage = 0;
                _lastAttack = null;
            }
            _idle += dt;
            if (_idle > _feedback.scoreGrace) _score = Mathf.Max(0, _score - dt * _feedback.decayPerSecond);
            bool show = (_count > 0 || _score >= 1) && !Hidden && !UIFaceStrip.Visible;
            if (_readout.gameObject.activeSelf != show) _readout.gameObject.SetActive(show);
            if (!show) return;

            _hits.enabled = _total.enabled = _window.enabled = _count > 0;
            _grade.enabled = _score >= 1;
            _readout.localScale = Vector3.one * (_boss && _boss.IsAlive() ? 1f : .9f);
            float fraction = Mathf.Clamp01(_remaining / _feedback.comboWindow);
            _window.rectTransform.sizeDelta = new Vector2(158 * fraction, 3);
            _scoreVisibility.alpha = _score >= 1 || UISvc.Settings?.Data?.reduceHudMotion == true
                ? 1 : Mathf.Clamp01(_remaining / .22f);
            int score = Mathf.FloorToInt(_score);
            if (score == _shownScore) return;
            _shownScore = score;
            _grade.SetText(RankFormats[Rank], score);
        }

        protected override void OnDispose()
        {
            CombatLogRecorder.ResultObserved -= Observe;
            base.OnDispose();
        }
        private UI_HUD_Party _hudParty;
        private UI_HUD_Quest _hudQuest;
        private UI_HUD_Skill _hudSkill;
        private UPlayGround.UI.HUD.Notification.UI_Scene_Notification _notification;

        #region UI_Base

        protected override void Awake()
        {
            base.Awake();
        }

        protected override void OnShow()
        {
            _hudPlayerInfo = UIMgr.ShowUI(UIKeyType.HudPlayerInfo)?.GetComponent<UI_HUD_PlayerInfo>();
            bool showExploration = UISvc.Scene?.ShowExplorationHud ?? true;
            // 미니맵 HUD는 기본 비표시다. 목표 방향은 월드 마커와 길안내 연출이 맡고, 목표 좌표 소스인
            // MinimapMarkerRegistry는 HUD와 무관하게 유지된다.
            if (showExploration && _showMinimapHud) UIMgr.ShowUI(UIKeyType.Minimap);
            else UIMgr.HideUI(UIKeyType.Minimap);

            _hudParty = UIMgr.ShowUI(UIKeyType.HudParty)?.GetComponent<UI_HUD_Party>();

            _hudQuest = UIMgr.ShowUI(UIKeyType.HudQuest)?.GetComponent<UI_HUD_Quest>();

            _hudSkill = UIMgr.ShowUI(UIKeyType.HudSkill)?.GetComponent<UI_HUD_Skill>();

            var quickSlot = UIMgr.ShowUI(UIKeyType.HudQuickSlot)?.GetComponent<UI_HUD_QuickSlot>();
            quickSlot?.SetInk(_disc);
            _hudParty?.SetStatusArt(_partyInk, _disc, _partyBrush, _hudPlayerInfo?.EnergyRailTemplate);
            _hudPlayerInfo?.BindPartyRail(_hudParty, _partyBrush, _ultimateInk);
            if (_feedback)
            {
                PrepareScore();
                CombatLogRecorder.ResultObserved -= Observe;
                CombatLogRecorder.ResultObserved += Observe;
            }

            if (UIMgr.GetUIPrefabEntry(UIKeyType.Notification.ToKey()) != null)
            {
                _notification = UIMgr.ShowUI(UIKeyType.Notification, CanvasLayer.HUD)
                    ?.GetComponent<UPlayGround.UI.HUD.Notification.UI_Scene_Notification>();
            }

            UIMgr.ShowUI(UIKeyType.OffscreenThreatIndicator);

            // 잠수 경고 화면 효과 (UIKeyType은 자동 생성 enum이라 문자열 키 사용. DB 미등록 시 생략)
            if (UIMgr.GetUIPrefabEntry(HudBreathWarningKey) != null)
                UIMgr.ShowUI(HudBreathWarningKey, CanvasLayer.HUD);

            // 인게임 월드 마커 HUD (UIKeyType은 자동 생성 enum이라 문자열 키 사용. DB 미등록 시 생략)
            if (UIMgr.GetUIPrefabEntry(HudWorldMarkerKey) != null)
            {
                UIMgr.ShowUI(HudWorldMarkerKey, CanvasLayer.HUD);
            }

            if (_guideProfile != null && _guidance == null)
            {
                _guidance = gameObject.AddComponent<GuidanceController>();
                _guidance.Initialize(_guideProfile);
            }

            if (UISvc.Actors != null)
            {
                _playerActor = UISvc.Actors.Player;
                _playerCombat = _playerActor?.GetCombat();
                if (_playerCombat != null)
                {
                    _playerCombat.OnChangeCombatState += OnPlayerCombatStateChanged;
                }
            }
        }

        protected override void OnHide()
        {
            CombatLogRecorder.ResultObserved -= Observe;
            ClearScore();
            SetGuideHint(null);
            var uiManager = UIMgr;
            if (uiManager != null)
            {
                uiManager.HideUI(UIKeyType.HudPlayerInfo);
                uiManager.HideUI(UIKeyType.Minimap);
                uiManager.HideUI(UIKeyType.HudParty);
                uiManager.HideUI(UIKeyType.HudQuest);
                uiManager.HideUI(UIKeyType.HudSkill);
                uiManager.HideUI(UIKeyType.HudQuickSlot);
                uiManager.HideUI(UIKeyType.Notification);
                uiManager.HideUI(UIKeyType.OffscreenThreatIndicator);
                uiManager.HideUI(HudWorldMarkerKey);
                uiManager.HideUI(HudBreathWarningKey);
            }

            if (_guidance != null)
                Destroy(_guidance);
            _guidance = null;

            if (_playerCombat != null)
                _playerCombat.OnChangeCombatState -= OnPlayerCombatStateChanged;
            _playerCombat = null;
            _playerActor = null;
            _hudPlayerInfo = null;
            _hudParty = null;
            _hudQuest = null;
            _hudSkill = null;
            _notification = null;
        }

        protected override void RegisterInputEvents()
        {
            var inputManager = Svc.Input;
            if (inputManager == null)
                return;

            inputManager.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Guide,
                null, OnPerformedGuide, null, null, null, InputLayer.Level_0);

            inputManager.RegisterInputEvent(InputMapNames.UI, UIAction.Inventory,
                null, OnPerformedInventory, null, null, null, InputLayer.Level_0);

            inputManager.RegisterInputEvent(InputMapNames.UI, UIAction.Map,
                null, OnPerformedMap, null, null, null, InputLayer.Level_0);

            inputManager.RegisterInputEvent(InputMapNames.UI, UIAction.Party,
                null, OnPerformedParty, null, null, null, InputLayer.Level_0);

            inputManager.RegisterInputEvent(InputMapNames.UI, UIAction.MenuPanel,
                null, OnPerformedMenuPanel, null, null, null, InputLayer.Level_0);

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            inputManager.RegisterInputEvent(InputMapNames.UI, UIAction.CheatPanel,
                null, OnPerformedCheatPanel, null, null, null, InputLayer.Level_0);
    #endif
        }

        protected override void UnRegisterInputEvents()
        {
            var inputManager = Svc.Input;
            if (inputManager == null)
                return;

            inputManager.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Guide, null, OnPerformedGuide, null);
            inputManager.UnRegisterInputEvent(InputMapNames.UI, UIAction.Inventory, null, OnPerformedInventory, null);
            inputManager.UnRegisterInputEvent(InputMapNames.UI, UIAction.Map, null, OnPerformedMap, null);
            inputManager.UnRegisterInputEvent(InputMapNames.UI, UIAction.Party, null, OnPerformedParty, null);
            inputManager.UnRegisterInputEvent(InputMapNames.UI, UIAction.MenuPanel, null, OnPerformedMenuPanel, null);
    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            inputManager.UnRegisterInputEvent(InputMapNames.UI, UIAction.CheatPanel, null, OnPerformedCheatPanel, null);
    #endif
        }

        #endregion

        #region InputCallback

        private void ToggleMap()
        {
            var mapObj = UIMgr.GetActiveUI(UIKeyType.Map);
            var map    = mapObj?.GetComponent<UI_Scene_Map>();
            if (map != null && map.IsVisible)
                UIMgr.HideUI(UIKeyType.Map);
            else
                UIMgr.ShowUI(UIKeyType.Map);
        }

        private void OnPerformedInventory(InputAction.CallbackContext obj)
        {
            UI_Scene_Inventory inventory = UIMgr.GetActiveUI(UIKeyType.Inventory)?.GetComponent<UI_Scene_Inventory>();
            if (inventory == null || inventory.IsVisible == false)
            {
                UIMgr.ShowUI(UIKeyType.Inventory);
            }
            else
            {
                UIMgr.HideUI(UIKeyType.Inventory);
            }
        }


        // 전투 중에는 나비·퀘스트 표시 모두 동작하지 않는다. 퀘스트 표시는 길 유무와 무관하게 수행한다.
        private void OnPerformedGuide(InputAction.CallbackContext obj)
        {
            if (_guidance == null || _guidance.IsBlockedByCombat())
                return;

            _hudQuest?.PeekQuestInfo();
            if (_guidance.TryRequestGuide())
                Svc.EventPublisher?.Send(GameMilestoneEvent.UsedQuestGuidance);
        }

        internal void SetGuideHint(FirstTimeGuideEntry entry)
        {
            if (_guideHint == null && entry != null)
                _guideHint = UIGuideHintLine.Create(transform, UIVisualThemeProvider.Current?.InputGlyphs);
            if (_guideHint != null)
                _guideHint.Set(entry);
        }

        private void OnPerformedMap(InputAction.CallbackContext obj)
        {
            ToggleMap();
        }

        private void OnPerformedParty(InputAction.CallbackContext obj)
        {
            UI_Scene_PartyMenu party = UIMgr.GetActiveUI(UIKeyType.Party)?.GetComponent<UI_Scene_PartyMenu>();
            if (party == null || party.IsVisible == false)
            {
                UIMgr.ShowUI(UIKeyType.Party);
            }
            else
            {
                UIMgr.HideUI(UIKeyType.Party);
            }
        }

        private void OnPerformedMenuPanel(InputAction.CallbackContext obj)
        {
            ConsoleMenuSession.Open();
        }

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnPerformedCheatPanel(InputAction.CallbackContext obj)
        {
            var mgr = UIMgr;
            if (mgr == null)
                return;

            // GetActiveUI는 객체 존재만 반환한다(Hide 후에도 캐시에 남음). 다른 토글과 동일하게
            // 실제 가시성(IsVisible)으로 판단해야 한 번 닫은 뒤에도 다시 열 수 있다.
            var panelObj = mgr.GetActiveUI("DevCheatPanel");
            var panel = panelObj != null ? panelObj.GetComponentInChildren<UI_Base>(true) : null;
            if (panel != null && panel.IsVisible)
                mgr.HideUI("DevCheatPanel");
            else
                mgr.ShowUI("DevCheatPanel");
        }
    #endif

        #endregion

        #region EventCallback

        private void OnPlayerCombatStateChanged(bool isInCombat)
        {
            if (_hudPlayerInfo != null)
            {
                _hudPlayerInfo.AnimationChange(isInCombat ? "Show" : "Hide");
                _hudPlayerInfo.SetIsInCombat(isInCombat);
            }
        }

        #endregion
    }
}
