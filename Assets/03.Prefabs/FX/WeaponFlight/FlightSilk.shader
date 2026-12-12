Shader "UPlayGround/FX/Weapon Flight"
{
    Properties
    {
        [HDR] _Body ("Body", Color) = (0.04, 0.52, 0.36, 1)
        [HDR] _Light ("Edge", Color) = (0.7, 1, 0.88, 1)
        _Flow ("Flow", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Body, _Light;
                float _Flow;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                // 비행축을 유지하면서 얇은 막의 끝부분만 바람에 풀린다. 결정면은 고정한다.
                float layer = floor(input.uv.x);
                float along = frac(input.uv.x);
                float veil = (1.0 - along) * (1.0 - along) * step(0.5, abs(layer - 2.0));
                positionWS.y += veil * 0.045 * sin(along * 10.0 + _Time.y * _Flow * 2.0);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // UV의 정수 구간은 띠·심선·결정면·잔광을 나눈다. 각 구간 내부가 길이 방향이다.
                float layer = floor(input.uv.x);
                float along = frac(input.uv.x);
                float across = saturate(input.uv.y);
                float phase = along * 13.0 - _Time.y * _Flow;
                float fiber = sin(phase + across * 9.0 + 1.7 * sin(phase * 0.53));
                float ridge = exp2(-22.0 * abs(across - 0.70 - 0.065 * fiber));
                float rim = smoothstep(0.70, 0.98, across);
                float veils = smoothstep(-0.68, 0.85, fiber) * smoothstep(0.04, 0.4, across);
                half light = saturate(0.13 + ridge * 0.85 + rim * 0.56 + veils * 0.22);
                half opacity = 0.13 + 0.52 * across + 0.25 * ridge + 0.1 * veils;
                if (layer >= 1.0 && layer < 2.0)
                {
                    light = 0.75 + 0.25 * sin(phase * 0.6);
                    opacity = 0.88;
                }
                else if (layer >= 2.0 && layer < 3.0)
                {
                    light = saturate(0.08 + across * 0.78 + 0.24 * smoothstep(0.5, 1.0, sin(phase)));
                    opacity = 0.88;
                }
                else if (layer >= 3.0)
                {
                    float halo = saturate(1.0 - abs(across * 2.0 - 1.0));
                    opacity = 0.22 * halo * halo;
                    light = 0.24;
                }
                half alpha = saturate(opacity * input.color.a);
                half3 color = lerp(_Body.rgb, _Light.rgb, light) * lerp(0.64, 1.0, input.color.r);
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
