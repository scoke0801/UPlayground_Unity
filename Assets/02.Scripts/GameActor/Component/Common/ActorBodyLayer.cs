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

        [System.Serializable]
        private struct Fit
        {
            public Renderer cover;
            public string blendShape;
        }

        [SerializeField] private Renderer _outfit;
        [SerializeField] private Renderer[] _wornSkin;
        [SerializeField] private Region[] _regions;
        [SerializeField] private SkinnedMeshRenderer _fitBody;
        [SerializeField] private Fit[] _fits;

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

            if (_regions != null)
            {
                foreach (var region in _regions)
                {
                    bool visible = region.cover ? !IsCovered(region.cover, showBody) : showBody;
                    SetHidden(region.skin, !active || !visible);
                }
            }

            if (!active || !_fitBody || _fits == null)
                return;

            var mesh = _fitBody.sharedMesh;
            if (!mesh)
                return;

            // 옷이 사라져도 해당 부위만 원형으로 돌린다. 표정과 관절 보정은 건드리지 않는다.
            foreach (var fit in _fits)
            {
                if (string.IsNullOrEmpty(fit.blendShape))
                    continue;
                int index = mesh.GetBlendShapeIndex(fit.blendShape);
                if (index < 0)
                    continue;

                float weight = IsCovered(fit.cover, showBody) ? 100f : 0f;
                if (_fitBody.GetBlendShapeWeight(index) != weight)
                    _fitBody.SetBlendShapeWeight(index, weight);
            }
        }

        private bool IsCovered(Renderer cover, bool showBody)
        {
            // 겉옷을 따라 숨는 소매는 벗은 것으로 보고 카메라 가림은 제외한다.
            return IsVisible(cover) && !(showBody && IsWornPart(cover));
        }

        private bool IsWornPart(Renderer cover)
        {
            if (_wornSkin == null)
                return false;

            foreach (var part in _wornSkin)
                if (part == cover)
                    return true;

            return false;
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
