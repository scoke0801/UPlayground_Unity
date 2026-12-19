Shader "UPlayGround/FX/LightFilament"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float taper = saturate(1 - p.x * p.x);
                float y = abs(p.y);
                float aa = max(fwidth(p.y), 0.001);
                float core = 1 - smoothstep(0.015 * taper, 0.035 * taper + aa, y);
                float halo = exp2(-y * 12) + 0.18 * exp2(-y * 4);
                //  중앙의 검광에서 갈라졌다 가늘어지는 보조 궤적과 이동하는 별빛.
                float glint = frac(_Time.y * 0.72 + i.color.b * 4.8) * 1.7 - 0.85;
                float x = abs(p.x - glint);
                float star = exp2(-x * 230 - y * 5) + exp2(-x * 55 - y * 26);
                float echo = abs(p.y - 0.22 * p.x * p.x - 0.06);
                float thread = (1 - smoothstep(0, 0.012 + aa, echo)) * abs(p.x);
                float3 light = float3(1.8, 1.6, 1.25) * core + float3(1, 0.42, 0.09) * halo
                    + float3(0.45, 0.8, 1) * thread + float3(3, 2.4, 1.4) * star;
                return half4(light * taper * i.color.rgb * i.color.a, 0);
            }
            ENDHLSL
        }
    }
}
