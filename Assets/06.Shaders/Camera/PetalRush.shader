Shader "UPlayGround/Effects/PetalRush"
{
    Properties
    {
        _Shade ("잔영", Color) = (.06,.02,.1,.45)
        _Peak ("가속 정점", Range(0.05,0.8)) = .2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Shade;
                float _Peak;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float3 data : TEXCOORD0; };
            // 단일 입자의 UV와 수명 진행률을 사용한다. 정사영 미니맵에는 그리지 않는다.
            Varyings Vert(float3 data : TEXCOORD0)
            {
                Varyings o;
                o.pos = float4((data.xy*2-1)*(1-unity_OrthoParams.w),.5,1);
                o.data = data;
                return o;
            }
            float Noise(float x)
            {
                x = frac(x*.1031);
                x *= x+33.33;
                return frac(x*(x+x));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = i.data.z;
                float2 p = i.data.xy*2-1;
                p.x *= _ScreenParams.x/_ScreenParams.y;
                float d = length(p);
                float a = atan2(p.y,p.x+.00001);
                float shade = smoothstep(.01,_Peak,t)*(1-smoothstep(.62,.99,t));
                float edge = smoothstep(.25,1.9,d);
                float opacity = _Shade.a*shade*(.12+edge*.93);
                float3 rgb = _Shade.rgb;
                // 방향별 길이가 다른 가는 결을 화면 바깥으로 흘린다.
                float band = (a+3.141593)*29;
                float seed = Noise(floor(band));
                float streak = saturate(1-abs(frac(band)-.5)*7);
                streak *= smoothstep(.46+seed*.7,1.75,d)*(.4+.6*sin(d*6-t*29+seed*43));
                float ray = saturate(streak*shade*(.18+.33*seed));
                rgb = lerp(rgb,float3(.75,.91,1),ray);
                opacity += ray*.35;
                // 화면 바깥으로 회전하며 벌어지는 얇은 잎의 실루엣.
                float lane = (a+3.141593)*3.1831+t*.8;
                float h = Noise(floor(lane)+17);
                float2 q = float2(d-(.13+h*1.05+(t-_Peak)*(1.2+2*h)),(frac(lane)-.5)*d*.314);
                float sn,cs;
                sincos(h*19+t*8,sn,cs);
                q = mul(float2x2(cs,-sn,sn,cs),q);
                float leaf = 1-smoothstep(.91,1.03,abs(q.x)/(.017+h*.054)+abs(q.y)/(.004+h*.02));
                leaf *= shade*saturate(d*5)*(1-smoothstep(.42,.75,t));
                rgb = lerp(rgb,float3(.023,.009,.041),leaf*.97);
                return half4(rgb,saturate(max(opacity,leaf)));
            }
            ENDHLSL
        }
    }
}
