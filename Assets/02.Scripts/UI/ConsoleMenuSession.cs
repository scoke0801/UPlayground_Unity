using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Data.Sound;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>페이지를 교체해도 같은 탭과 정지 요청을 유지한다.</summary>
    internal static class ConsoleMenuSession
    {
        internal static readonly string[] Shortcuts =
            { UIAction.MenuPanel, UIAction.Map, UIAction.Inventory, UIAction.Party };

        private static readonly List<UI_Base> Modals = new();
        private static UIPrefabDatabase _data;
        private static UI_Base _page;
        private static UI_Base _swappedIn;
        private static UIKeyType _last = UIKeyType.Inventory;
        private static int _openedFrame;
        private static IGameTimeService _clock;
        private static int _token;
        private static ConsoleMenuFrame _frame;
        internal static UIPrefabDatabase Data => _data;

        internal static bool IsPage(UI_Base view) => _page == view;

        /// <summary>
        /// 다른 탭에서 넘어온 페이지인지 한 번만 알려 준다. 이전 본문은 이미 꺼졌으므로
        /// 새 본문을 투명하게 시작하면 빈 배경이 번쩍인다.
        /// </summary>
        internal static bool ConsumeTabSwap(UI_Base view)
        {
            if (_swappedIn != view) return false;
            _swappedIn = null;
            return true;
        }

        /// <summary>
        /// 콘솔 메뉴 페이지를 닫을 때 페이드할 대상. 본문만 흐리면 불투명한 프레임이 남았다가 한 번에 꺼지므로
        /// 프레임째 흐린다. 페이지가 아니면 null.
        /// </summary>
        internal static CanvasGroup CloseFadeGroup(UI_Base view) =>
            _page == view && _frame != null ? _frame.FadeGroup : null;

        internal static void Configure(UIPrefabDatabase data) => _data = data;

        internal static void Open()
        {
            if (_page == null && _data != null)
                UISvc.UI.ShowUI(_last);
        }

        internal static void Shown(UI_Base view, UIKeyType key)
        {
            if ((view.BlocksInput || view.IsCanCloseWithEsc) && view.Layer >= CanvasLayer.Scene && view.Layer < CanvasLayer.WorldSpace)
                Modals.Add(view);
            if (key == UIKeyType.None || _data == null || UISvc.Scene?.CurrentSceneType != SceneType.GamePlay)
                return;

            if (_data.menuFrame == null || !_data.menuFrame.TryGetComponent<ConsoleMenuFrame>(out _))
            {
                Debug.LogError("[콘솔 메뉴] UI 프리팹 데이터에 메뉴 프레임이 연결되지 않았습니다.");
                return;
            }

            UI_Base previous = _page;
            _page = view;
            _last = key;
            _openedFrame = Time.frameCount;

            if (_clock == null)
            {
                _clock = Svc.GameTime;
                _token = _clock?.RequestPause() ?? 0;
            }

            // 새 페이지가 입력을 차단한 뒤에만 이전 페이지의 포커스와 구독을 정리한다.
            _swappedIn = previous != null && previous != view ? view : null;
            if (_swappedIn != null) previous.FinishHide();
            if (_frame == null)
            {
                var root = UnityEngine.Object.Instantiate(_data.menuFrame, view.transform.parent, false);
                _frame = root.GetComponent<ConsoleMenuFrame>();
                _frame.Bind(_data, Navigate, delta => Step(_page, delta));
            }
            _frame.Present((RectTransform)view.transform, key);
        }

        internal static void Hidden(UI_Base view)
        {
            Modals.Remove(view);
            if (_page != view) return;
            _page = null;
            if (_frame != null) _frame.gameObject.SetActive(false);
            _clock?.ReleasePause(_token);
            _clock = null;
        }

        internal static void Close()
        {
            if (_page != null) _page.FinishHide();
        }

        internal static void Dispose()
        {
            Close();
            Modals.Clear();
            if (_frame != null) UnityEngine.Object.Destroy(_frame.gameObject);
            _frame = null;
            _data = null;
            _last = UIKeyType.Inventory;
        }

        private static bool CanNavigate(UI_Base source) =>
            source != null && source == _page && !source.HasMenuOverlay && _openedFrame != Time.frameCount
            && Modals.Count > 0 && Modals[Modals.Count - 1] == source
            && Svc.Input?.IsRebindCaptureActive != true;

        internal static void Shortcut(UI_Base source, string action)
        {
            if (!CanNavigate(source)) return;
            if (action == UIAction.MenuPanel || (action == UIAction.Map && _last == UIKeyType.Map))
                source.Hide();
            else
                Navigate(action == UIAction.Map ? UIKeyType.Map :
                    action == UIAction.Inventory ? UIKeyType.Inventory : UIKeyType.Party);
        }

        internal static void Step(UI_Base source, int delta)
        {
            if (!CanNavigate(source)) return;
            var order = UI_Base.MainPageOrder;
            Navigate(order[(Array.IndexOf(order, _last) + delta + order.Length) % order.Length]);
        }

        private static void Navigate(UIKeyType target)
        {
            if (!CanNavigate(_page) || target == _last) return;
            if (UISvc.UI.ShowUI(target) != null) Svc.Sound?.PlayUi(GameSoundKey.UiClick);
        }
    }
}
