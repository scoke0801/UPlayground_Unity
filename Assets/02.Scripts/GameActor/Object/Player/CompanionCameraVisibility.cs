using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UPlayGround.Components;

namespace UPlayGround
{
    /// <summary>동료의 재질은 그대로 두고 렌즈가 몸을 관통하는 카메라에서만 그리기를 건너뛴다.</summary>
    public sealed class CompanionCameraVisibility : MonoBehaviour
    {
        private CapsuleCollider _body;
        private Renderer[] _parts;
        private bool[] _previous;
        private bool _hidden;
        private readonly Stack<bool> _nested = new(2);

        internal void Bind(CapsuleCollider body)
        {
            _body = body;
            _parts = GetComponentsInChildren<Renderer>(true);
            _previous = new bool[_parts.Length];
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginView;
            RenderPipelineManager.endCameraRendering += EndView;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginView;
            RenderPipelineManager.endCameraRendering -= EndView;
            _nested.Clear();
            HideBody(false);
        }

        private void BeginView(ScriptableRenderContext context, Camera view)
        {
            if (_body == null) return;
            _nested.Push(_hidden);
            HideBody(ActorCameraProximityDither.GetCapsuleSignedDistance(_body, view.transform.position)
                <= view.nearClipPlane);
        }

        private void EndView(ScriptableRenderContext context, Camera view)
        {
            if (_nested.Count > 0) HideBody(_nested.Pop());
        }

        private void HideBody(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            for (int i = 0; i < _parts.Length; i++)
            {
                var part = _parts[i];
                if (part == null) continue;
                if (hidden) _previous[i] = part.forceRenderingOff;
                part.forceRenderingOff = hidden || _previous[i];
            }
        }
    }
}
