Shader "UPlayGround/VFX/StaffBloomFlow"
{
    Properties
    {
        [NoScaleOffset] _Flow ("결", 2D) = "white" {}
        _Speed ("흐르는 속도", Float) = 1
        _Grain ("결의 밀도", Float) = 1
        _Heat ("광량", Float) = 1
        _Warp ("일렁임", Float) = 1
        _Edge ("가장자리 광량", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Flow);
            SAMPLER(sampler_Flow);
            CBUFFER_START(UnityPerMaterial)
                float _Speed, _Grain, _Heat, _Warp, _Edge;
            CBUFFER_END

            struct Input
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(v.positionOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // 리본 길이 방향으로 두 층의 결을 서로 다른 속도로 흘린다.
                float2 p = i.uv;
                float t = _Time.y * _Speed;
                float2 q = float2(p.x * _Grain - t, p.y * .38);
                half2 n = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, q).rg - .5;
                half2 w = SAMPLE_TEXTURE2D(_Flow, sampler_Flow,
                    float2(.64 * q.x + .28 * t, p.y + n.x * .37)).gb - .5;
                half y = p.y + _Warp * (.37 * n.x + .15 * w.x);
                half body = saturate(1 - abs(y - .47) * 2.1);
                half glint = saturate(1 - abs(y - .32 + w.y * .046) * 14);
                half fine = saturate(1 - abs(y - .68 - n.y * .14) * 21);
                half grain = saturate(.33 + 1.1 * n.y + 1.22 * w.x + .83 * w.y);
                half edge = (glint * glint + .55 * fine * grain) * _Edge;
                half mask = saturate(10 * p.y * (1 - p.y)) * saturate(9 * p.x * (1 - p.x));
                half a = mask * i.color.a;
                half3 ink = i.color.rgb;
                half3 light = lerp(sqrt(ink), half3(1,1,1), .29 + grain * .54);
                // 밝은 부분은 짧은 결에만 남기고 나머지는 끊어져 보이도록 감쇠한다.
                half fire = body * body * grain;
                half3 c = ink * body * (.064 + grain * grain * 1.18)
                    + light * (edge * (.31 + grain * 1.15) + fire * fire * .77);
                return half4(c * (a * _Heat), a * saturate(body * (.14 + grain * .53) + edge * .21));
            }
            ENDHLSL
        }
    }
}
