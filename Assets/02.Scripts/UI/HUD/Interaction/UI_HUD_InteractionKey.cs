using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    public class UI_HUD_InteractionKey : UI_Base
    {
        // 상호작용 키 프롬프트. 활성 디바이스에 따라 F(키보드) / 버튼(게임패드)로 자동 전환된다.
        [SerializeField] private UIInputPromptIcon _promptIcon;
        [SerializeField] private Image _progressFill;

        private RawImage _wash;
        private TextMeshProUGUI _action;
        private RectTransform _key;
        private float _keyWidth;

        private void PreparePrompt()
        {
            if (_wash) return;
            if (!_promptIcon) _promptIcon = GetComponentInChildren<UIInputPromptIcon>(true);
            if (!_promptIcon) return;
            _promptIcon.StyleHud(48, 178);
            _key = _promptIcon.transform.Find("HudKeys") as RectTransform;
            _wash = new GameObject("Ink", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _wash.transform.SetParent(transform, false);
            _wash.transform.SetAsFirstSibling();
            _wash.raycastTarget = false;
            var theme = UIVisualThemeProvider.Current;
            _wash.texture = theme ? theme.HudWash : null;
            _wash.uvRect = new Rect(0, .665f, 1, .335f);
            _wash.color = new Color(.12f, .14f, .15f, .91f);
            _action = new GameObject("Action", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            _action.transform.SetParent(transform, false);
            _action.raycastTarget = false;
            _action.color = HudGoldTrim.Ivory;
            _action.alignment = TextAlignmentOptions.MidlineLeft;
            _action.fontStyle = FontStyles.Bold;
            _action.enableAutoSizing = true;
            _action.fontSize = _action.fontSizeMax = 32;
            _action.fontSizeMin = 18;
            _action.textWrappingMode = TextWrappingModes.NoWrap;
            _action.overflowMode = TextOverflowModes.Ellipsis;
            _action.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -2);
        }

        private void RefreshPrompt(IActorInteractionService handler)
        {
            if (!_action) return;
            string label = handler?.CurrentClosestInteractable?.InteractionLabel ?? string.Empty;
            float width = _promptIcon.HudWidth;
            if (_action.text == label && _keyWidth == width && _key.anchoredPosition.x < -width * .5f) return;
            _keyWidth = width;
            _action.text = label;
            float length = Mathf.Min(510, _action.GetPreferredValues(label).x + 8);
            float total = width + 18 + length;
            _wash.rectTransform.sizeDelta = new Vector2(total + 102, 82);
            _action.rectTransform.sizeDelta = new Vector2(length, 60);
            _action.rectTransform.anchoredPosition = Vector2.right * ((width + 18) * .5f);
            _key.anchoredPosition = Vector2.left * (total * .5f);
            if (_progressFill) _progressFill.rectTransform.anchoredPosition = Vector2.left * ((total - width) * .5f);
        }

        protected override void OnShow()
        {
            AnimationChange("On");
            PreparePrompt();
            if (_promptIcon != null)
                _promptIcon.SetAction(InputMapNames.PlayerAction, PlayerAction.Interact);
            SetProgressVisible(false);
            RefreshPrompt(UISvc.Actors?.InteractionHandler);
        }

        protected override void Update()
        {
            IActorInteractionService handler = UISvc.Actors?.InteractionHandler;
            RefreshPrompt(handler);
            if (handler == null || !handler.IsInteractionProgressActive)
            {
                SetProgressVisible(false);
                return;
            }

            SetProgressVisible(true);
            if (_progressFill != null)
            {
                _progressFill.fillAmount = handler.InteractionProgress;
            }
        }

        protected override void OnHide()
        {
            SetProgressVisible(false);
        }

        protected override void OnClose()
        {
            SetProgressVisible(false);
        }

        private void SetProgressVisible(bool visible)
        {
            if (_progressFill == null)
            {
                return;
            }

            if (_progressFill.gameObject.activeSelf != visible)
            {
                _progressFill.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                _progressFill.fillAmount = 0f;
            }
        }
    }
}
