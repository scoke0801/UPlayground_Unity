Shader "UPlayGround/Effects/ImpactRefraction"
{
    Properties
    {
        _Strength ("최대 변위 (화면 높이 비율)", Range(0, 0.02)) = 0.009
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
            CBUFFER_END

            // 빌보드의 UV 다음에 AgePercent를 전달한다.
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uvAge : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 uvAge : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uvAge = uvAge;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uvAge.xy * 2 - 1;
                float age = saturate(i.uvAge.z);
                float remaining = 1 - age;
                float radius = 0.78 - 0.58 * remaining * remaining;
                float r = length(p);
                float wave = 1 - smoothstep(0, 0.21, abs(r - radius));

                // 화면 좌표에서 바깥 방향을 구해 UV 반전과 종횡비에 대응한다.
                float2 gradient = float2(ddx(r), ddy(r));
                float slope = max(length(gradient), 0.00001);
                float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
                float pixels = min(_Strength * _ScaledScreenParams.y, 0.13 / slope);
                float2 offset = gradient / slope * pixels / _ScaledScreenParams.xy;
                // 불투명 컬러 복사본이 없는 카메라에서는 원래 화면을 유지한다.
                clip(min(_CameraOpaqueTexture_TexelSize.z - 4, wave - 0.001));
                half3 color = SampleSceneColor(saturate(screenUV - offset * wave * remaining));
                return half4(color, wave * (1 - age * age));
            }
            ENDHLSL
        }
    }
}
