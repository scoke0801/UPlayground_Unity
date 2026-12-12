Shader "UPlayGround/FX/Windup Surface"
{
    Properties
    {
        [HDR] _RimColor ("Rim", Color) = (0.12, 0.62, 0.76, 1)
        [HDR] _StreamColor ("Wind", Color) = (0.55, 1.35, 1.6, 1)
        [HDR] _CrestColor ("Crest", Color) = (1.75, 1.15, 0.55, 1)
        _Spacing ("Stream spacing (m)", Float) = 0.95
        _Travel ("Stream travel (cycles)", Float) = 1.8
        _SurfaceOpacity ("Surface contrast", Range(0,1)) = 0
        _BodyTint ("Body tint (alpha = strength)", Color) = (1, 0.02, 0.04, 0)
        _WindupCharge ("Charge", Range(0,1)) = 0
        [HideInInspector] _WindupOrigin ("Origin", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // 원본이 깊이에 남긴 표면 위에만 결을 그린다.
            ZTest Equal
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _RimColor, _StreamColor, _CrestColor, _WindupOrigin, _BodyTint;
                float _Spacing, _Travel, _WindupCharge, _SurfaceOpacity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = (input.positionWS - _WindupOrigin.xyz) / max(0.01, _Spacing);
                float charge = saturate(_WindupCharge);
                float travel = charge * (0.55 + 0.45 * charge) * _Travel;
                float bend = sin(p.x * 1.7 + p.z * 1.1 - travel);
                float radius = length(p.xz);
                float phase = p.y - 0.64 * radius + 0.48 * bend + 0.32 * sin(p.z * 2.0 + travel) - travel;
                float distanceToLine = abs(frac(phase + 0.5) - 0.5);
                float aa = max(fwidth(phase), 0.005);
                float taper = smoothstep(-0.35, 0.90, sin(p.x * 2.2 + p.z * 2.7 + p.y * 1.3 - travel));
                float ribbon = 1.0 - smoothstep(0.0, 0.043 * taper + aa, distanceToLine);
                float stream = ribbon * taper * (1.0 - smoothstep(0.08, 0.35, aa));

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float rim = pow(saturate(1.0 - abs(dot(normalize(input.normalWS), view))), 3.4);
                float crest = smoothstep(0.73, 0.97, charge);
                float3 color = _RimColor.rgb * rim * lerp(0.30, 0.86, charge);
                color += lerp(_StreamColor.rgb, _CrestColor.rgb, crest) * stream * lerp(0.35, 1.0, charge);
                float fade = smoothstep(0.0, 0.14, charge);
                float edgeOpacity = max(stream, rim) * _SurfaceOpacity * fade;
                float bodyOpacity = _BodyTint.a * smoothstep(0.0, 0.23, charge) * lerp(0.76, 1.0, charge);
                float petalLight = lerp(0.38, 0.90, saturate(normalize(input.normalWS).y * 0.5 + 0.5));
                float bodyWeight = bodyOpacity * (1.0 - edgeOpacity);
                return half4(color * fade + _BodyTint.rgb * petalLight * bodyWeight, edgeOpacity + bodyWeight);
            }
            ENDHLSL
        }
    }
}
