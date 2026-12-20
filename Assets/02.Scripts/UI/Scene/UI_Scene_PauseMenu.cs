using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.InputDefine;
using UPlayGround.Data.Path;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 일시정지 메뉴 UI.
    /// 표시/닫기 트윈(Dim 페이드 + Panel 스케일 팝인/아웃)은 UI_PopupBase가 담당한다.
    /// 인스펙터에서 UI_PopupBase의 _dim(CanvasGroup)/_panel(RectTransform)을 연결해야 트윈이 재생된다.
    /// </summary>
    public class UI_Scene_PauseMenu : UI_PopupBase, IUIFocusPresentation
    {
        [Header("UI 버튼")]
        [SerializeField] private Button resumeButton;   // 재개
        [SerializeField] private Button saveButton;     // 저장
        [SerializeField] private Button gotoTitleButton;// 타이틀로 이동
        [SerializeField] private Button exitButton;     // 게임 종료

        [Header("표시 (선택)")]
        [SerializeField] private TMPro.TextMeshProUGUI pauseStatusText; // "게임이 일시정지되었습니다"

        private Button _focusedButton;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _training;

        [System.Serializable]
        private struct HeroArt
        {
            public CharacterActorType character;
            public Texture2D sheet;
            public Rect uv;
        }

        [Header("갈림길 원화")]
        [SerializeField] private RawImage _hero;
        [SerializeField] private GameObject _foreground;
        [SerializeField] private HeroArt[] _heroArt = System.Array.Empty<HeroArt>();
        private Button[] _choices;
        private TMPro.TMP_Text[] _labels;

        public bool SuppressGlobalFocusIndicator => true;
        public RectTransform GlobalFocusIndicatorTarget => null;

        protected override void Awake()
        {
            base.Awake();
            ConfigureMainPageShortcut(UIKeyType.PauseMenu);
            _settings.onClick.AddListener(() => UISvc.UI.ShowUI(UIKeyType.Config));
            _training.onClick.AddListener(OpenTraining);
            _choices = new[] { resumeButton, saveButton, _settings, _training, gotoTitleButton, exitButton };
            _labels = new TMPro.TMP_Text[_choices.Length];
            for (int i = 0; i < _choices.Length; i++)
            {
                var choice = _choices[i];
                _labels[i] = choice.GetComponentInChildren<TMPro.TMP_Text>(true);
                choice.transition = Selectable.Transition.None;
                EnsureSelectOnPointerEnter(choice);
            }
            if (resumeButton != null)    resumeButton.onClick.AddListener(OnResumeClicked);
            if (saveButton != null)      saveButton.onClick.AddListener(OnSaveClicked);
            if (gotoTitleButton != null) gotoTitleButton.onClick.AddListener(OnGoToTitleClicked);
            if (exitButton != null)      exitButton.onClick.AddListener(OnGameExitClicked);

        }

        private static readonly string[] Hints =
        {
            "모험을 계속합니다.", "진행 상황을 저장할 곳을 고릅니다.", "화면과 소리, 조작을 조정합니다.",
            "수련장으로 이동합니다.", "저장하지 않은 진행 상황을 잃을 수 있습니다.", "저장하지 않은 진행 상황을 잃을 수 있습니다."
        };

        private void OpenTraining()
        {
            var config = ConsoleMenuSession.Data.menuTraining;
            if (!TrainingGroundTravel.CanEnter(config)) return;
            ConsoleMenuSession.Close();
            TrainingGroundTravel.Enter(config);
        }

        private static void EnsureSelectOnPointerEnter(Button button)
        {
            if (button == null)
                return;

            if (button.GetComponent<UISelectOnPointerEnter>() == null)
                button.gameObject.AddComponent<UISelectOnPointerEnter>();
        }

        private void OnSaveClicked()
        {
            // 포즈 메뉴를 유지한 채 슬롯 선택 UI만 위에 띄워 일시정지 상태를 보존한다.
            var go = UISvc.UI.ShowUI(UI_Scene_SaveSlotMenu.UIKey);
            go?.GetComponent<UI_Scene_SaveSlotMenu>()?.SetMode(UI_Scene_SaveSlotMenu.SaveSlotMode.Save);
        }

        protected override void Update()
        {
            base.Update();
            SyncFocusedButtonFromEventSystem();
        }

        // 입력 레이어 상승/복원은 UI_Base가 BlocksLowerInput 기준으로 일괄 처리한다.
        protected override bool BlocksLowerInput => true;

        protected override void OnShow()
        {
            RefreshHero(UISvc.Party?.ActiveCharacterType ?? CharacterActorType.None);
            _openDuration = ConsoleMenuSession.Data.menuTransition;
            base.OnShow();

            _training.gameObject.SetActive(TrainingGroundTravel.CanEnter(ConsoleMenuSession.Data.menuTraining));
            UIFocusNavigation.ConfigureVertical(_choices);
            _focusedButton = null;

            SetDefaultFocus(resumeButton);
            SetInitialButtonFocus();
        }

        private void RefreshHero(CharacterActorType current)
        {
            if (_hero == null || _foreground == null) return;

            // 파티 미생성 또는 원화 미등록 시 이전 주인공과 발밑 그림자를 함께 숨긴다.
            foreach (var art in _heroArt)
            {
                if (art.character != current || art.sheet == null) continue;
                _hero.texture = art.sheet;
                _hero.uvRect = art.uv;
                _foreground.SetActive(true);
                return;
            }
            _foreground.SetActive(false);
        }

        /// <summary> 일시정지 메뉴를 열 때 키보드/게임패드 네비게이션 시작 버튼을 지정한다. </summary>
        private void SetInitialButtonFocus()
        {
            if (EventSystem.current == null)
                return;

            var initialButton = resumeButton != null && resumeButton.interactable
                ? resumeButton
                : GetFirstInteractableButton();

            if (initialButton != null)
            {
                EventSystem.current.SetSelectedGameObject(initialButton.gameObject);
                ApplyFocusedButton(initialButton);
            }
        }

        private Button GetFirstInteractableButton()
        {
            if (saveButton != null && saveButton.interactable) return saveButton;
            if (gotoTitleButton != null && gotoTitleButton.interactable) return gotoTitleButton;
            if (exitButton != null && exitButton.interactable) return exitButton;
            return null;
        }

        private static Image GetButtonImage(Button button)
        {
            return button != null ? button.targetGraphic as Image : null;
        }

        private void SyncFocusedButtonFromEventSystem()
        {
            if (!IsVisible || EventSystem.current == null)
                return;

            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null || (_focusedButton && selected == _focusedButton.gameObject)) return;
            foreach (var choice in _choices)
                if (selected == choice.gameObject)
                {
                    ApplyFocusedButton(choice);
                    return;
                }
        }

        private void ApplyFocusedButton(Button button)
        {
            if (button == null)
                return;

            if (button == _focusedButton) return;
            _focusedButton = button;
            for (int i = 0; i < _choices.Length; i++)
            {
                bool selected = button == _choices[i];
                var image = GetButtonImage(_choices[i]);
                if (selected) pauseStatusText.text = Hints[i];
                image.color = selected ? Color.white : Color.clear;
                _labels[i].color = selected ? Color.white :
                    _choices[i] == exitButton ? new Color32(255, 160, 143, 255) : new Color32(240, 230, 206, 255);
            }

        }

        private void OnResumeClicked()
        {
            UISvc.UI.HideUI(UIKeyType.PauseMenu);
        }

        private void OnGoToTitleClicked()
        {
            UISvc.Scene.LoadScene(SceneName.Title);
        }

        private void OnGameExitClicked()
        {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            Application.Quit();
    #endif
        }
    }
}
