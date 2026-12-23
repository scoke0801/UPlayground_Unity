using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPlayGround.Components
{
    /// <summary>의상이 숨겨진 부위만 복원하고 재착의 시 기존 피부와 장비 파지를 유지한다.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ActorBodyLayer : MonoBehaviour
    {
        [System.Serializable]
        private struct Region
        {
            public Renderer skin;
            public Renderer cover;
        }

        [SerializeField] private Renderer _outfit;
        [SerializeField] private Renderer[] _wornSkin;
        [SerializeField] private Region[] _regions;

        private void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += BeforeRender;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= BeforeRender;
            ApplyVisibility(false, false);
        }

        private void BeforeRender(ScriptableRenderContext context, List<Camera> cameras)
        {
            RefreshVisibility();
        }

        /// <summary>렌더 직전 또는 의상 변경 직후에 현재 의상 표시 상태를 반영한다.</summary>
        public void RefreshVisibility()
        {
            // 겉옷 오브젝트를 제거해도 몸체 레이어는 계속 동작한다.
            bool active = isActiveAndEnabled;
            ApplyVisibility(active, active && !IsVisible(_outfit));
        }

        private void ApplyVisibility(bool active, bool showBody)
        {
            // 착의 메시의 활성 상태는 장비 전환에서도 사용하므로 그리기만 제어한다.
            if (_wornSkin != null)
                foreach (var part in _wornSkin)
                    SetHidden(part, showBody);

            if (_regions == null)
                return;

            foreach (var region in _regions)
            {
                // 하의나 장화만 벗은 경우에도 그 부위의 피부를 드러낸다.
                bool visible = region.cover ? !IsVisible(region.cover) : showBody;
                SetHidden(region.skin, !active || !visible);
            }
        }

        private static void SetHidden(Renderer part, bool hidden)
        {
            if (part && part.forceRenderingOff != hidden)
                part.forceRenderingOff = hidden;
        }

        private static bool IsVisible(Renderer part)
        {
            if (!part || !part.enabled || !part.gameObject.activeInHierarchy)
                return false;
#if UNITY_EDITOR
            if (!Application.isPlaying && UnityEditor.SceneVisibilityManager.instance.IsHidden(part.gameObject))
                return false;
#endif
            return true;
        }
    }
}
