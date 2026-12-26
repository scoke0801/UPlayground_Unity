Shader "UPlayGround/Effects/Sight Sector"
{
    Properties
    {
        _Calm ("평온한 색", Color) = (0.78, 0.9, 1, 1)
        _Alert ("눈치챈 색", Color) = (1, 0.72, 0.22, 1)
        _Range ("시야 길이(m)", Float) = 7
        _Extent ("메시 반경(m)", Float) = 8
        _HalfAngle ("시야 절반각(rad)", Float) = 1.05
        _Facing ("바라보는 방향(rad)", Float) = 0
        _Center ("메시 중심에서 적까지(m)", Vector) = (0, 0, 0, 0)
        _Fill ("낌새", Range(0,1)) = 0
        _Opacity ("불투명도", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+9" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Calm, _Alert, _Center;
            float _Range, _Extent, _HalfAngle, _Facing, _Fill, _Opacity;
            CBUFFER_END
            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                return o;
            }

            float4 frag(Output i) : SV_Target
            {
                float2 p = ((i.uv * 2 - 1) * _Extent - _Center.xy) / _Range;
                float r = length(p);
                float s, c;
                sincos(_Facing, s, c);
                // x는 오른쪽, y는 앞. 각도 대신 옆선까지의 거리로 재어 경계 두께를 일정하게 둔다.
                float2 q = float2(abs(c * p.x - s * p.y), s * p.x + c * p.y);
                sincos(_HalfAngle, s, c);
                float side = s * q.y - c * q.x;
                float aa = max(fwidth(r), 0.002);
                float inside = smoothstep(-aa, aa, side) * (1 - smoothstep(1 - aa, 1, r));
                float rim = max(smoothstep(0.972 - aa, 0.972 + aa, r), 1 - smoothstep(0.012, 0.012 + 2 * aa, side));
                float filled = 1 - smoothstep(_Fill - aa, _Fill + aa, r);
                float3 color = lerp(_Calm.rgb, _Alert.rgb, saturate(max(filled, _Fill * 1.2 - 0.2)));
                float alpha = max(lerp(0.15, 0.06, r) + filled * 0.2 * step(0.001, _Fill), rim * 0.5);
                return float4(color, alpha * inside * smoothstep(0.03, 0.12, r) * _Opacity);
            }
            ENDHLSL
        }
    }
}
