using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace UPlayGround.Components
{
    public sealed partial class ActorCameraProximityDither
    {
        private PlayerFadePass _playerFade;
        private UniversalAdditionalCameraData _cameraData;
        private Camera _drawingCamera;

        private void EnablePlayerFade()
        {
            if (_playerFade != null || _actor is not PlayerActor || !Application.isPlaying ||
                GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset ||
                GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>().enableRenderCompatibilityMode)
                return;

            var shader = Resources.Load<Shader>("Rendering/PlayerCameraFade");
            if (shader == null || !shader.isSupported)
                return;

            _playerFade = new PlayerFadePass(shader);
            ResolveCamera();
            RenderPipelineManager.beginCameraRendering += BeginPlayerFade;
            RenderPipelineManager.endCameraRendering += EndPlayerFade;
        }

        private void DisablePlayerFade()
        {
            if (_playerFade == null)
                return;

            RenderPipelineManager.beginCameraRendering -= BeginPlayerFade;
            RenderPipelineManager.endCameraRendering -= EndPlayerFade;
            EndPlayerFade(default, _drawingCamera);
            Destroy(_playerFade.Composite);
            _playerFade = null;
        }

        private bool CanComposite => _playerFade != null && _cameraData != null &&
            _cameraData.scriptableRenderer is UniversalRenderer;

        private void BeginPlayerFade(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _camera || _drawingCamera != null || _isSuppressed || _isCameraInside ||
                _visibility >= 0.999f || !CanComposite || _hasAppliedRuntimeMaterials)
                return;

            // 일반 색상 패스에서만 제외한다. 그림자와 다른 카메라의 표시 상태는 보존한다.
            _drawingCamera = camera;
            _playerFade.Draws.Clear();
            foreach (var info in _rendererInfos)
            {
                var renderer = info.Renderer;
                if (renderer == null || !renderer.enabled || renderer.forceRenderingOff ||
                    !renderer.gameObject.activeInHierarchy ||
                    (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0 ||
                    renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                    !HasMaterialSet(renderer, info.OriginalMaterials))
                    continue;

                info.SavedCasting = renderer.shadowCastingMode;
                info.InComposite = true;
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                if (_visibility > 0.001f)
                    _playerFade.Draws.Add(info);
            }

            if (_playerFade.Draws.Count == 0)
                return;

            _playerFade.Composite.SetFloat(CameraVisibilityID, _visibility);
            _cameraData.scriptableRenderer.EnqueuePass(_playerFade);
        }

        private void EndPlayerFade(ScriptableRenderContext context, Camera camera)
        {
            if (_drawingCamera == null || camera != _drawingCamera)
                return;
            foreach (var info in _rendererInfos)
            {
                if (!info.InComposite)
                    continue;
                if (info.Renderer != null)
                    info.Renderer.shadowCastingMode = info.SavedCasting;
                info.InComposite = false;
            }
            _drawingCamera = null;
        }

        // 배경을 한 번 보관하고 원래 재질로 그린 전신에 같은 가시도를 적용한다.
        // 머리카락 뒤의 눈이나 옷 안쪽이 여러 겹으로 비치는 현상을 막는다.
        private sealed class PlayerFadePass : ScriptableRenderPass
        {
            public readonly Material Composite;
            public readonly List<RendererInfo> Draws = new();

            private sealed class Data
            {
                public TextureHandle Background;
                public PlayerFadePass Pass;
            }

            public PlayerFadePass(Shader shader)
            {
                Composite = CoreUtils.CreateEngineMaterial(shader);
                renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var color = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(color);
                desc.name = "Player Fade Background";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                var background = graph.CreateTexture(desc);
                graph.AddBlitPass(color, background, Vector2.one, Vector2.zero, passName: "Player Fade Background");

                using var builder = graph.AddRasterRenderPass<Data>("Player Fade", out var data);
                data.Pass = this;
                data.Background = background;
                builder.UseTexture(background);
                builder.SetRenderAttachment(color, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                {
                    // 불투명 부위를 먼저 그려 반투명 앞머리 뒤의 얼굴을 보존한다.
                    for (int group = 0; group < 2; group++)
                    foreach (var info in d.Pass.Draws)
                    {
                        for (int slot = 0; slot < info.OriginalMaterials.Length; slot++)
                        {
                            var mat = info.OriginalMaterials[slot];
                            if (mat == null || (mat.renderQueue > 2500) != (group == 1))
                                continue;
                            ctx.cmd.DrawRenderer(info.Renderer, mat, slot, 0);
                            int outline = mat.FindPass("FORWARD_OUTLINE");
                            if (outline >= 0)
                                ctx.cmd.DrawRenderer(info.Renderer, mat, slot, outline);
                        }
                    }
                    Blitter.BlitTexture(ctx.cmd, d.Background, new Vector4(1, 1, 0, 0), d.Pass.Composite, 0);
                });
            }
        }
    }
}
