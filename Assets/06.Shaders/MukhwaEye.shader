Shader "UPlayGround/Character/MukhwaEye"
{
    Properties
    {
        [HideInInspector] _Cull("컬링", Float) = 2
        [HideInInspector] _BaseMap("깊이 패스", 2D) = "white" {}
        [HideInInspector] _BaseColor("기본색", Color) = (1,1,1,1)
        [HideInInspector] _ActorCameraVisibility("카메라 가시도", Range(0,1)) = 1
        [HideInInspector] _DitherTex("디더", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_DitherTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _DitherTex_TexelSize;
                float _ActorCameraVisibility;
            CBUFFER_END
            #include "CharacterCameraFade.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 eye : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 eye : TEXCOORD0)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.eye = eye;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipCameraFade(i.positionCS.xy);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 localView = TransformWorldToObjectDir(view);
                // 각막 아래 홍채를 약간 뒤로 두고, 가장자리는 짙게 남긴다.
                float2 p = i.eye - localView.xy * 0.065;
                float r = length(p);
                float aa = max(0.012, fwidth(r));
                half3 white = half3(.86,.77,.75);
                half3 ink = half3(.012,.006,.014);
                float glow = smoothstep(.04,.95,-p.y);
                float angle = atan2(p.y,p.x);
                float grain = sin(angle*51+r*4)*sin(angle*87-r*3);
                half3 iris = lerp(half3(.041,.009,.022),half3(.63,.083,.119),glow);
                iris *= 1 + .085*grain;
                iris += half3(.12,.024,.018)*exp(-55*pow(abs(r-.62),2))*glow;
                iris = lerp(iris,ink,smoothstep(.82,1,r));
                iris = lerp(ink,iris,smoothstep(.23-aa,.29+aa,r));
                half3 color = lerp(iris,white,smoothstep(.99-aa,1+aa,r));
                float shade = smoothstep(-.13,.34,i.eye.y + .09*i.eye.x*i.eye.x);
                color *= lerp(half3(1,1,1),half3(.36,.37,.46),shade);
                // 각막의 두 반사점은 시점에만 반응한다.
                float2 spot = i.eye - float2(-.30,.18) - .34*localView.xy;
                float glint = 1-smoothstep(.039,.072+aa,length(spot));
                glint += .56*(1-smoothstep(.012,.033+aa,length(spot+float2(.11,.065))));
                color += .83*glint*(1-smoothstep(.75,1.08,r));
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "UPlayground/Character/CharacterToon/DepthOnly"
        UsePass "UPlayground/Character/CharacterToon/DepthNormalsOnly"
    }
}
