using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    /// <summary>길어진 능력치와 장비 비교를 패드로 읽고 양 끝에서는 일반 탐색으로 복귀한다.</summary>
    [RequireComponent(typeof(ScrollRect))]
    public sealed class UIInventoryDetailScroll : Selectable
    {
        private ScrollRect _scroll;

        protected override void Awake()
        {
            base.Awake();
            _scroll = GetComponent<ScrollRect>();
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Down || eventData.moveDir == MoveDirection.Up)
            {
                float height = _scroll.viewport.rect.height;
                float overflow = _scroll.content.rect.height - height;
                if (overflow > 1f)
                {
                    float position = Mathf.Clamp01(_scroll.verticalNormalizedPosition);
                    float step = height * 0.75f / overflow;
                    float target = Mathf.Clamp01(position + (eventData.moveDir == MoveDirection.Down ? -step : step));
                    if (!Mathf.Approximately(position, target))
                    {
                        _scroll.StopMovement();
                        _scroll.verticalNormalizedPosition = target;
                        eventData.Use();
                        return;
                    }
                }
            }
            base.OnMove(eventData);
        }
    }
}
