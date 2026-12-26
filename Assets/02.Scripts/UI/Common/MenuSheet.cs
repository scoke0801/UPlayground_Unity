using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    /// <summary>독립 메뉴에 공용 버튼과 현재 장치의 조작 안내를 연결한다.</summary>
    internal sealed class MenuSheet : MonoBehaviour
    {
        internal static readonly Color Gold = new Color32(255, 217, 144, 255);
        internal static ConsoleMenuFrame Frame => ConsoleMenuSession.Data?.menuFrame
            ? ConsoleMenuSession.Data.menuFrame.GetComponent<ConsoleMenuFrame>() : null;
        private TMP_Text _hint;
        private IInputService _input;
        private bool _required;

        internal static void Apply(UI_Base view, Button primary)
        {
            var frame = Frame;
            if (!frame) return;
            var root = view.transform;
            var panel = (RectTransform)(root.Find("Panel") ?? root.Find("Window"));
            if (!panel) return;
            bool board = view is UI_Scene_GuildQuestBoard;
            bool shop = view is UI_Scene_Merchant;
            bool slots = view is UI_Scene_SaveSlotMenu;
            bool revive = view is UI_Popup_Respawn;
            bool guide = view is UI_Popup_Guide;
            if (root.Find("Dim") is Transform dim && dim.TryGetComponent(out Image shade))
                Paint(shade, null, new Color32(12, 16, 28, revive ? (byte)222 : guide ? (byte)194 : (byte)160));
            if (panel.TryGetComponent(out Image backing))
            {
                if (revive || guide || board) Paint(backing, null, Color.clear);
                else Paint(backing, frame.Paper, Color.white);
            }
            if (guide || board)
            {
                var sheetArt = new GameObject("PagePaper", typeof(RectTransform), typeof(Image));
                sheetArt.transform.SetParent(panel, false);
                sheetArt.transform.SetAsFirstSibling();
                var page = sheetArt.GetComponent<Image>();
                page.sprite = ConsoleMenuSession.Data.menuPaper;
                page.raycastTarget = false;
                if (board) Place(page.rectTransform, -.175f, -.20f, 1.025f, 1.17f);
            }

            if (revive && panel.TryGetComponent(out VerticalLayoutGroup recovery))
                recovery.padding.bottom = 58;
            if (shop && panel.TryGetComponent(out VerticalLayoutGroup layout))
            {
                Place(panel, .075f, .09f, .925f, .91f);
                layout.padding = new RectOffset(42, 42, 32, 70);
                // 설명 길이가 목록의 폭을 바꾸지 않도록 프리팹의 두 열 비율을 유지한다.
                foreach (Transform column in panel.Find("Body"))
                    if (column.TryGetComponent(out LayoutElement sizing))
                        sizing.minWidth = sizing.preferredWidth = 0;
            }
            if (shop)
            {
                var band = new GameObject("Detail", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                band.transform.SetParent(panel, false);
                band.transform.SetAsFirstSibling();
                band.GetComponent<LayoutElement>().ignoreLayout = true;
                Place((RectTransform)band.transform, 0, 0, 1, .067f);
                frame.Detail(band.GetComponent<Image>());
            }
            foreach (var image in panel.GetComponentsInChildren<Image>(true))
            {
                if (image.TryGetComponent(out Button button))
                {
                    bool tab = image.TryGetComponent<UITabButton>(out _);
                    Paint(image, tab ? null : button.name == "Offer" ? frame.Tile :
                        frame.Stroke(button == primary), tab ? Color.clear : Color.white);
                    image.canvasRenderer.cullTransparentMesh = false;
                    ConsoleMenuFrame.ApplyButtonTint(button);
                    if (button.TryGetComponent(out UICommonButton feedback))
                        feedback.UseMenuFeedback();
                    continue;
                }
                switch (image.name)
                {
                    case "Border": case "Edge": image.enabled = false; break;
                    case "Selected":
                        Paint(image, frame.Stroke(true), Color.white);
                        Place(image.rectTransform, .28f, .01f, .72f, .19f);
                        break;
                    case "HeaderRule": case "Divider":
                        Paint(image, null, new Color32(55, 59, 73, 85)); break;
                    case "DetailRule":
                        Paint(image, null, new Color32(55, 59, 73, 85)); break;
                    case "Card": Paint(image, null, Color.clear); break;
                    case "DetailPanel": frame.Detail(image); break;
                    case "ItemScroll": case "ListPanel": case "ImageFrame": case "IconFrame":
                        Paint(image, null, Color.clear); break;
                    case "GoldPanel": case "QuantityFrame":
                        Paint(image, frame.Stroke(false), Color.white); break;
                    case "TrainingIcon": image.color = frame.Ink; break;
                }
            }

            var detail = panel.Find("Body/DetailPanel");
            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = frame.Font;
                bool dark = revive || label.GetComponentInParent<Button>(true) != null ||
                    (shop && ((detail && label.transform.IsChildOf(detail)) || label.name == "Gold"));
                if (label.name == "Label" && shop)
                {
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 18;
                    label.fontSizeMax = 28;
                }
                label.color = label.name switch
                {
                    "CardTitle" or "Price" or "Gold" => Gold,
                    "LeftTitle" or "RightTitle" or "Reward" => frame.Red,
                    _ => dark ? frame.PaperColor : frame.Ink
                };
            }

            if (shop)
                foreach (var tab in panel.GetComponentsInChildren<UITabButton>(true))
                    tab.SetPalette(frame.Ink, frame.Red);
            if (view is UI_Scene_TrainingGround) return; // 기존 글리프 두 개를 유지한다.
            var hint = new GameObject("Controls", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            hint.transform.SetParent(panel, false);
            hint.font = primary.GetComponentInChildren<TMP_Text>(true).font;
            hint.raycastTarget = false;
            hint.alignment = TextAlignmentOptions.Center;
            hint.fontSize = shop ? 26 : 23;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 15;
            hint.fontSizeMax = hint.fontSize;
            hint.color = board || slots ? frame.Ink : frame.PaperColor;
            hint.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (slots && panel.Find("Footer/Spacer") is Transform spacer)
            {
                hint.transform.SetParent(spacer, false);
                hint.alignment = TextAlignmentOptions.Left;
                Place(hint.rectTransform, 0, 0, 1, 1);
            }
            else if (board) Place(hint.rectTransform, .45f, .895f, .91f, .956f);
            else if (shop) Place(hint.rectTransform, .3f, .01f, .7f, .07f);
            else if (guide) Place(hint.rectTransform, .18f, .012f, .82f, .09f);
            else Place(hint.rectTransform, .2f, .02f, .8f, .092f);
            var sheet = hint.gameObject.AddComponent<MenuSheet>();
            sheet._required = view is UI_Popup_Respawn;
            sheet._hint = hint;
            if (sheet.isActiveAndEnabled) sheet.Bind();
        }

        internal static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static void Paint(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = sprite && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
        }

        // 임무 목록과 같은 종이 카드와 주홍색 표시를 쓰고 행 전체를 클릭 영역으로 유지한다.
        internal static Image Row(Button button)
        {
            var frame = Frame;
            if (!frame) return null;
            ConsoleMenuFrame.ApplyButtonTint(button);
            return Row(button.image);
        }

        // 한 행에 여러 동작이 있으면 종이와 선택 표시만 공유한다.
        internal static Image Row(Image background)
        {
            var frame = Frame;
            if (!frame) return null;
            Paint(background, frame.Tile, Color.white);
            var mark = new GameObject("Selection", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            mark.transform.SetParent(background.transform, false);
            mark.GetComponent<LayoutElement>().ignoreLayout = true;
            var stripe = mark.GetComponent<Image>();
            stripe.raycastTarget = false;
            stripe.color = frame.Red;
            Place(stripe.rectTransform, .01f, .12f, .019f, .88f);
            return stripe;
        }

        private void OnEnable()
        {
            if (_hint) Bind();
        }

        private void Bind()
        {
            _input = Svc.Input;
            if (_input == null) return;
            _input.OnActiveDeviceChanged += Refresh;
            _input.OnBindingsChanged += RefreshBindings;
            RefreshBindings();
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.OnActiveDeviceChanged -= Refresh;
            _input.OnBindingsChanged -= RefreshBindings;
            _input = null;
        }

        private void RefreshBindings() => Refresh(_input.ActiveDevice);

        private void Refresh(ActiveInputDevice device)
        {
            string Key(string action, string label)
            {
                var glyph = InputGlyphResolver.Resolve(InputMapNames.UI, action, device, _input.GamepadBrand, null);
                return glyph.IsValid ? $"{glyph.GetDisplayText()}  {label}" : "";
            }
            string submit = Key(UIAction.Submit, "선택");
            if (device != ActiveInputDevice.Gamepad)
                submit = submit.Length == 0 ? "클릭  선택" : "클릭  /  " + submit;
            _hint.text = submit + (_required ? "" : "      " + Key(UIAction.Cancel, "뒤로"));
        }
    }
}
