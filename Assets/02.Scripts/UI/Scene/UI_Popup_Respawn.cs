using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Item;
using UPlayGround.Data.Path;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 플레이어 사망 후 부활 방식을 선택하는 팝업.
    /// UIManager.ShowUI(UIKeyType.RespawnPopup) 로 표시한 뒤 Setup()을 호출한다.
    /// </summary>
    public class UI_Popup_Respawn : UI_PopupBase
    {
        [Header("제자리 부활")]
        [SerializeField] private Button           _spotReviveButton;
        [SerializeField] private TextMeshProUGUI  _spotReviveLabel;
        [SerializeField] private TextMeshProUGUI  _spotItemCountText;
        [SerializeField] private TextMeshProUGUI  _spotHealText;   // "HP 50% 회복"

        [Header("포탈 부활")]
        [SerializeField] private Button           _portalReviveButton;
        [SerializeField] private TextMeshProUGUI  _portalReviveLabel;
        [SerializeField] private TextMeshProUGUI  _portalHealText; // "HP 100% 회복"

        [Header("공용")]
        [SerializeField] private TextMeshProUGUI  _warningText;    // "전멸 상태입니다..."

        [Header("설정")]
        [Tooltip("제자리 부활에 사용할 아이템 ID (기본: 부활석=100006)")]
        [SerializeField] private int _revivalItemId = (int)ItemIdType.None;
        [Tooltip("제자리 부활 시 회복할 HP 비율 (0~1)")]
        [SerializeField] private float _spotHealPercent = 0.5f;
        [Tooltip("포탈 부활 시 회복할 HP 비율 (0~1)")]
        [SerializeField] private float _portalHealPercent = 1.0f;

        private Action _onSpotRevive;
        private Action _onPortalRevive;

        public float SpotHealPercent   => _spotHealPercent;
        public float PortalHealPercent => _portalHealPercent;

        protected override void Awake()
        {
            base.Awake();
            MenuSheet.Apply(this, _portalReviveButton);
            ConfigureRecovery();
            if (_warningText) _warningText.gameObject.SetActive(false);
            if (_portalReviveLabel) _portalReviveLabel.text = "포탈에서 부활 (무료)";
            _canCloseWithEsc = false;

            if (_spotReviveButton  != null) _spotReviveButton.onClick.AddListener(OnSpotReviveClicked);
            if (_portalReviveButton != null) _portalReviveButton.onClick.AddListener(OnPortalReviveClicked);
        }

        // 입력 레이어 상승/복원은 UI_Base가 BlocksLowerInput 기준으로 일괄 처리한다.
        protected override bool BlocksLowerInput => true;

        protected override void OnShow()
        {
            base.OnShow();
            Svc.GameTime?.SetPause(true);
            RefreshItemCount();
            RefreshHealTexts();
            // 직전 사망 때 마지막으로 고른 유료 선택지가 복원되지 않도록 한다.
            if (UIFocusNavigation.IsNavigable(_portalReviveButton)) _portalReviveButton.Select();
        }

        private void ConfigureRecovery()
        {
            _panel.sizeDelta = new Vector2(1140, 810);
            var title = _panel.Find("Title").GetComponent<TMP_Text>();
            title.text = "다시 일어서기";
            title.fontSize = 48;
            title.color = MenuSheet.Gold;
            _panel.Find("Subtitle").GetComponent<TMP_Text>().text = "부활할 장소를 선택하세요";
            SetRecoveryMeter(_spotReviveButton, _spotHealText, _spotHealPercent);
            SetRecoveryMeter(_portalReviveButton, _portalHealText, _portalHealPercent);
        }

        private static void SetRecoveryMeter(Button action, TMP_Text value, float ratio)
        {
            var card = action.transform.parent;
            var area = card.Find("Icon");
            var track = area.GetComponent<Image>();
            var ring = UIVisualThemeProvider.Current?.RevivalRing;
            var size = area.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = ring ? 230 : 100;
            track.enabled = ring != null;
            track.sprite = ring;
            track.type = Image.Type.Simple;
            track.preserveAspect = true;
            track.color = new Color32(255, 239, 203, 52);
            track.raycastTarget = false;
            if (ring)
            {
                var fill = new GameObject("Recovery", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                fill.transform.SetParent(area, false);
                fill.raycastTarget = false;
                fill.sprite = ring;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Radial360;
                fill.fillOrigin = (int)Image.Origin360.Top;
                fill.fillAmount = Mathf.Clamp01(ratio);
                fill.preserveAspect = true;
                fill.color = MenuSheet.Gold;
                MenuSheet.Place(fill.rectTransform, 0, 0, 1, 1);
            }
            value.transform.SetParent(area, false);
            value.fontSize = 30;
            value.alignment = TextAlignmentOptions.Center;
            value.color = Color.white;
            MenuSheet.Place(value.rectTransform, 0, 0, 1, 1);
        }

        private void RefreshHealTexts()
        {
            if (_spotHealText != null)
                _spotHealText.text = $"HP {Mathf.RoundToInt(_spotHealPercent * 100f)}%\n<size=70%>회복</size>";
            if (_portalHealText != null)
                _portalHealText.text = $"HP {Mathf.RoundToInt(_portalHealPercent * 100f)}%\n<size=70%>회복</size>";
        }

        protected override void OnHide()
        {
            Svc.GameTime?.SetPause(false);
            _onSpotRevive  = null;
            _onPortalRevive = null;
            base.OnHide();
        }

        /// <summary>
        /// 팝업 표시 후 반드시 호출. 버튼 콜백과 소지 아이템 수를 세팅한다.
        /// </summary>
        public void Setup(Action onSpotRevive, Action onPortalRevive)
        {
            _onSpotRevive   = onSpotRevive;
            _onPortalRevive = onPortalRevive;
            RefreshItemCount();
        }

        private void RefreshItemCount()
        {
            int count = UISvc.Inventory?.GetItemCount(_revivalItemId) ?? 0;

            if (_spotItemCountText != null)
                _spotItemCountText.text = count > 0 ? $"부활석  1개 사용  /  보유 {count}개" : "부활석이 없습니다";

            if (_spotReviveButton != null)
                _spotReviveButton.interactable = count > 0;

            if (_spotReviveLabel != null)
                _spotReviveLabel.color = count > 0
                    ? Color.white
                    : new Color(0.5f, 0.5f, 0.5f, 1f);

            RebuildNavigation();
        }

        private void RebuildNavigation()
        {
            UIFocusNavigation.ConfigureHorizontal(new Selectable[]
            {
                _spotReviveButton,
                _portalReviveButton
            });
            SetDefaultFocus(UIFocusNavigation.FirstNavigable(
                _portalReviveButton,
                _spotReviveButton), ensureSelection: true);
        }

        private void OnSpotReviveClicked()
        {
            bool consumed = UISvc.Inventory?.RemoveItem(_revivalItemId, 1) ?? false;
            if (!consumed) { RefreshItemCount(); return; }

            // HideUI -> OnHide에서 필드 콜백을 정리하므로 먼저 지역 변수에 보존한다.
            Action onSpotRevive = _onSpotRevive;
            UISvc.UI.HideUI(UIKeyType.RespawnPopup);
            onSpotRevive?.Invoke();
        }

        private void OnPortalReviveClicked()
        {
            // HideUI -> OnHide에서 필드 콜백을 정리하므로 먼저 지역 변수에 보존한다.
            Action onPortalRevive = _onPortalRevive;
            UISvc.UI.HideUI(UIKeyType.RespawnPopup);
            onPortalRevive?.Invoke();
        }
    }
}
