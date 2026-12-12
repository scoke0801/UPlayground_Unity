Shader "UPlayGround/FX/Windup Lightning"
{
    Properties
    {
        [HDR] _ArcColor ("Corona", Color) = (2.0,0.035,0.08,1)
        [HDR] _CoreColor ("Core", Color) = (2.8,1.25,0.95,1)
        _Clearance ("Surface clearance (m)", Float) = 0.12
        _Spacing ("Arc spacing (m)", Float) = 0.65
        _WindupCharge ("Charge", Range(0,1)) = 0
        [HideInInspector] _WindupOrigin ("Origin", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            ZTest LEqual
            Cull Back
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _ArcColor, _CoreColor, _WindupOrigin;
                float _Clearance, _Spacing, _WindupCharge;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 localWS : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                world += TransformObjectToWorldNormal(input.normalOS) * _Clearance;
                output.positionCS = TransformWorldToHClip(world);
                output.localWS = world - _WindupOrigin.xyz;
                return output;
            }
            float Triangle(float x) { return abs(frac(x) * 2.0 - 1.0); }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.localWS / max(0.01, _Spacing);
                float t = saturate(_WindupCharge);
                float stepId = floor(t * 8.0);
                float across = p.x + p.z * 0.73;
                float zig = Triangle(across * 2.7 + stepId * 0.31);
                float track = p.y + 0.48 * p.x - 0.34 * p.z + 0.32 * zig
                    + 0.084 * Triangle(across * 7.3 - stepId * 0.19) - t * 0.9;
                float baseDist = abs(frac(track + 0.5) - 0.5);
                float fork = frac(across * 1.6 + stepId * 0.23);
                float forkDist = abs(frac(track + 0.5 - 0.58 * fork) - 0.5);
                float d = min(baseDist, forkDist + smoothstep(0.19, 0.32, fork));
                float aa = max(fwidth(track) * 0.55, 0.002);
                float core = 1.0 - smoothstep(0.003, 0.012 + aa, d);
                float corona = 1.0 - smoothstep(0.0, 0.045 + aa, d);
                float segment = sin(across * 3.8 - p.y * 1.5 + stepId * 1.76);
                float mask = smoothstep(0.02, 0.67, segment) * smoothstep(0.04, 0.25, t);
                // 화면에 얇게 투영된 꽃잎에서 여러 겹의 섬광이 뭉치지 않도록 감쇠한다.
                mask *= 1.0 - smoothstep(0.032, 0.105, aa);
                float pulse = lerp(0.6, 1.0, Triangle(t * 8.0));
                return half4((_CoreColor.rgb * core * 0.65 + _ArcColor.rgb * corona) * mask * pulse, 0);
            }
            ENDHLSL
        }
    }
}
