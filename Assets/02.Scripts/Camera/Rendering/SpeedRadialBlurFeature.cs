using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace UPlayGround.CameraSystem.Rendering
{
    /// <summary>플레이 카메라의 월드 화면 복사를 속도 블러와 연출용 화면 절단이 공유한다.</summary>
    public sealed class SpeedRadialBlurFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader _shader;
        private Material _material;
        private BlurPass _pass;

        /// <inheritdoc/>
        public override void Create()
        {
            CoreUtils.Destroy(_material);
            _material = _shader != null ? CoreUtils.CreateEngineMaterial(_shader) : null;
            _pass = _material != null ? new BlurPass(_material) : null;
        }

        /// <inheritdoc/>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_pass == null
                || renderingData.cameraData.cameraType != CameraType.Game
                || renderingData.cameraData.renderType != CameraRenderType.Base) return;
            Camera camera = renderingData.cameraData.camera;
            if (CameraSnapshotSequenceBehavior.ScreenSplit(camera).w <= 0f &&
                (SpeedRadialBlurState.Strength <= 0f || camera != SpeedRadialBlurState.TargetCamera)) return;
            renderer.EnqueuePass(_pass);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
            _pass = null;
        }

        private sealed class BlurPass : ScriptableRenderPass
        {
            private static readonly int ParametersId = Shader.PropertyToID("_SpeedRadialBlur");
            private static readonly int FlowId = Shader.PropertyToID("_SpeedRadialBlurFlow");
            private static readonly int TextureSizeId = Shader.PropertyToID("_SpeedRadialBlurTextureSize");
            private static readonly int SplitId = Shader.PropertyToID("_SnapshotSplit");
            private static readonly int GlassSourceId = Shader.PropertyToID("_GlassSource");
            private readonly Material _material;
            private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock _glass = new MaterialPropertyBlock();

            private sealed class GlassPass
            {
                public TextureHandle Source;
                public Material Material;
                public MaterialPropertyBlock Properties;
                public Vector4 Split;
                public Vector4 Size;
            }

            public BlurPass(Material material)
            {
                _material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                TextureHandle source = resources.activeColorTexture;
                var descriptor = graph.GetTextureDesc(source);
                descriptor.name = "Speed Radial Blur";
                descriptor.clearBuffer = false;
                TextureHandle destination = graph.CreateTexture(descriptor);
                Vector2 radii = SpeedRadialBlurState.Radii;
                _properties.SetVector(ParametersId, new Vector4(SpeedRadialBlurState.Strength, radii.x, radii.y, 0f));
                Vector3 flow = SpeedRadialBlurState.Flow;
                _properties.SetVector(FlowId, new Vector4(flow.x, flow.y, flow.z, SpeedRadialBlurState.MaxRadius));
                var cameraData = frameData.Get<UniversalCameraData>();
                Vector4 split = CameraSnapshotSequenceBehavior.ScreenSplit(cameraData.camera);
                _properties.SetVector(SplitId, split);
                var cameraDescriptor = cameraData.cameraTargetDescriptor;
                Vector4 size = new Vector4(cameraDescriptor.width, cameraDescriptor.height, 0f, 0f);
                _properties.SetVector(TextureSizeId, size);
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, destination,
                    _material, 0, _properties);
                graph.AddBlitPass(parameters, passName: "Speed Radial Blur");
                if (split.w > 0f && split.z > 0.08f)
                {
                    using var builder = graph.AddRasterRenderPass<GlassPass>("Falling Glass", out var data);
                    data.Source = source;
                    data.Material = _material;
                    data.Properties = _glass;
                    data.Split = split;
                    data.Size = size;
                    builder.UseTexture(source, AccessFlags.Read);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (GlassPass pass, RasterGraphContext context) =>
                    {
                        pass.Properties.SetTexture(GlassSourceId, pass.Source);
                        pass.Properties.SetVector(SplitId, pass.Split);
                        pass.Properties.SetVector(TextureSizeId, pass.Size);
                        // 절단선 양쪽 6줄, 한 칸마다 큰 삼각형 두 개와 작은 파편 두 개.
                        context.cmd.DrawProcedural(Matrix4x4.identity, pass.Material, 1,
                            MeshTopology.Triangles, 18 * 6 * 4 * 3, 1, pass.Properties);
                    });
                }
                resources.cameraColor = destination;
            }
        }
    }
}
