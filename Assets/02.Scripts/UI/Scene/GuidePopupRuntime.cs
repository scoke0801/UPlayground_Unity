using UPlayGround.Data.Path;
using UPlayGround.Data.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI.Guide
{
    /// <summary>
    /// 런타임에서 가이드 팝업을 표준 방식으로 여는 헬퍼.
    /// UI_Popup_Guide이 입력 차단과 게임 일시정지를 담당한다.
    /// </summary>
    public static class GuidePopupRuntime
    {
        /// <summary>현재 씬의 가이드 차단 설정을 반환한다.</summary>
        public static bool IsSuppressed => UIGuidePopupSuppression.IsSuppressed;

        public static UI_Popup_Guide Open(GuidePopupDataSO data, int startPageIndex = 0)
        {
            if (IsSuppressed || data == null || UISvc.UI == null)
                return null;

            var go = UISvc.UI.ShowUI(UIKeyType.GuidePopup, CanvasLayer.Popup);
            var popup = go != null ? go.GetComponent<UI_Popup_Guide>() : null;
            popup?.Setup(data, startPageIndex);
            return popup;
        }

        public static bool IsOpen()
        {
            var popup = UISvc.UI?.GetUI<UI_Popup_Guide>(UIKeyType.GuidePopup);
            return popup != null && popup.IsVisible;
        }

        public static void Close()
        {
            UISvc.UI?.HideUI(UIKeyType.GuidePopup);
        }

        public static bool SetHint(FirstTimeGuideEntry entry)
        {
            var hud = UISvc.UI?.GetUI<UI_HUD_GamePlay>(UIKeyType.GamePlay);
            if (hud == null || !hud.IsVisible) return false;
            hud.SetGuideHint(entry);
            return true;
        }
    }
}
