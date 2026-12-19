Shader "Hidden/UPlayGround/SpeedRadialBlur"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _SpeedRadialBlur;
            float4 _SpeedRadialBlurFlow;
            float4 _SpeedRadialBlurTextureSize;
            float4 _SnapshotSplit;

            // 높이 기준으로 절단선의 각도와 간격을 유지한다. 두 조각은 법선 방향으로 벌어진다.
            half4 SplitFrame(float2 uv)
            {
                float2 scale = float2(_SpeedRadialBlurTextureSize.x / _SpeedRadialBlurTextureSize.y, 1);
                float2 tangent = _SnapshotSplit.xy;
                #if !UNITY_UV_STARTS_AT_TOP
                    tangent.y = -tangent.y;
                #endif
                float2 normal = float2(-tangent.y, tangent.x);
                float2 p = (uv - 0.5) * scale;
                float dist = dot(p, normal);
                float t = _SnapshotSplit.z;
                float strength = smoothstep(0, 0.06, t) * (1 - smoothstep(0.15, 0.34, t));
                float gap = 0.5 * _SnapshotSplit.w * strength;
                float2 shift = sign(dist) * gap * (normal + 0.24 * tangent) / scale;
                half4 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - shift, 0);
                float edge = abs(dist) - gap;
                float aa = 1.25 / _SpeedRadialBlurTextureSize.y;
                float3 gold = float3(1, 0.53, 0.13);
                float3 seam = float3(0.003, 0.001, 0.006) + gold * 0.07 * exp2(-abs(dist) * 340);
                color.rgb = lerp(color.rgb, seam, saturate(strength * 8) * (1 - smoothstep(-aa, aa, edge)));
                color.rgb += strength * (gold * 0.35 * exp2(-abs(edge) * 240)
                    + float3(1.35, 0.9, 0.45) * exp2(-abs(edge) / aa));
                return color;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                UNITY_BRANCH if (_SnapshotSplit.w > 0.0)
                    return SplitFrame(uv);
                float2 radial = uv - 0.5;
                float mask = smoothstep(_SpeedRadialBlur.y, _SpeedRadialBlur.z, length(radial * 2.0));
                if (mask <= 0.0)
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float2 flow = radial * _SpeedRadialBlurFlow.z + _SpeedRadialBlurFlow.xy;
                float2 offset = flow * (_SpeedRadialBlur.x * mask);
                float2 textureSize = max(_SpeedRadialBlurTextureSize.xy, 1.0);
                float pixelLength = length(offset * textureSize);
                float maxPixels = _SpeedRadialBlurFlow.w * textureSize.y;
                offset *= min(1.0, maxPixels / max(pixelLength, 0.0001));
                pixelLength = min(pixelLength, maxPixels);
                if (pixelLength < 0.5)
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                int sampleCount = clamp((int)ceil(pixelLength) + 1, 4, 16);
                half4 color = 0;
                half weightSum = 0;
                [loop] for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
                {
                    float progress = (float)sampleIndex / (sampleCount - 1);
                    // 본체 쪽을 더 남겨 화면 전체가 균일하게 뿌옇게 보이지 않도록 한다.
                    half weight = 1.0 - progress * 0.5;
                    color += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - offset * progress, 0) * weight;
                    weightSum += weight;
                }
                return color / weightSum;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Falling Glass"
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex GlassVert
            #pragma fragment GlassFrag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D_X(_GlassSource);
            float4 _SnapshotSplit;
            float4 _SpeedRadialBlurTextureSize;

            struct GlassVertex
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 bary : TEXCOORD1;
                float4 light : TEXCOORD2;
            };

            float HashGlass(float2 v)
            {
                float3 p = frac(v.xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // 인접한 삼각형이 같은 꼭짓점을 사용한다. 중심선은 처음 갈라진 각도를 보존한다.
            float2 GlassPoint(float2 cell)
            {
                float2 jitter = float2(HashGlass(cell), HashGlass(cell + 8.2)) - 0.5;
                jitter.y *= saturate(abs(cell.y));
                return (cell + jitter * 0.82) * float2(0.135, 0.118);
            }

            GlassVertex GlassVert(uint vertex : SV_VertexID)
            {
                uint id = vertex / 3;
                uint k = vertex % 3;
                float2 cell = float2((id / 2) % 18, (id / 36) % 6) - float2(9, 3);
                bool smallShard = id >= 216;
                float2 a = GlassPoint(cell + ((id & 1) == 0 ? 0 : 1));
                float2 b = GlassPoint(cell + float2(1, 0));
                float2 c = GlassPoint(cell + float2(0, 1));
                float2 center = (a + b + c) / 3;
                float2 corner = k == 0 ? a : (k == 1 ? b : c);
                float2 tangent = _SnapshotSplit.xy;
                float2 normal = float2(-tangent.y, tangent.x);
                float2 aspect = float2(_SpeedRadialBlurTextureSize.y / _SpeedRadialBlurTextureSize.x, 1);
                float r = HashGlass(float2(id, 19));
                float s = HashGlass(float2(41, id));
                float u = HashGlass(float2(id, 71));
                float start = 0.08 + abs(center.y) * 0.30 + r * 0.06;
                float t = saturate((_SnapshotSplit.z - start) / (1 - start));
                float side = sign(center.y);
                float2 local = corner - center;
                float angle = t * (s - 0.5) * 9;
                float tilt = t * (3 + u * 7);
                float2 projected = float2(local.x * cos(tilt), local.y);
                projected = float2(projected.x * cos(angle) - projected.y * sin(angle),
                    projected.y * cos(angle) + projected.x * sin(angle));
                projected *= smallShard ? 0.09 + 0.19 * s : 1 - 0.42 * t;
                float2 p = (center.x + projected.x) * tangent + (center.y + projected.y) * normal;
                p += normal * side * (_SnapshotSplit.w * 0.5 + t * (0.12 + r * 0.35));
                p.x += t * (u - 0.5) * (smallShard ? 1.1 : 0.54);
                p.y += t * (0.13 + 0.44 * s) - (1.44 + r * 0.75) * t * t;
                GlassVertex o;
                o.positionCS = float4(p * aspect * 2, 0, 1);
                o.uv = 0.5 + (corner.x * tangent + corner.y * normal + sin(tilt) * 0.045 * normal) * aspect;
                #if UNITY_UV_STARTS_AT_TOP
                    o.positionCS.y *= -1;
                #endif
                o.bary = float3(k == 0, k == 1, k == 2);
                float alpha = smoothstep(0, 0.045, t) * (1 - smoothstep(0.69, 0.99, t));
                o.light = float4(alpha, pow(abs(sin(tilt + r * 5)), 18), r, smallShard ? 1 : 0);
                return o;
            }

            half4 GlassFrag(GlassVertex i) : SV_Target
            {
                float3 edgeDist = i.bary / max(fwidth(i.bary), 0.0001);
                float edge = 1 - smoothstep(0, 1.05, min(edgeDist.x, min(edgeDist.y, edgeDist.z)));
                float3 world = SAMPLE_TEXTURE2D_X(_GlassSource, sampler_LinearClamp, i.uv).rgb;
                float3 rim = lerp(float3(0.48, 0.82, 1), float3(1, 0.66, 0.23), i.light.z);
                float3 glass = world * float3(0.76, 0.88, 1.08) + rim * (0.05 + i.light.y * 0.34);
                glass += rim * edge * (0.32 + 2.4 * i.light.y + i.light.w);
                return half4(glass, i.light.x * (0.58 + 0.37 * edge));
            }
            ENDHLSL
        }
    }
}
