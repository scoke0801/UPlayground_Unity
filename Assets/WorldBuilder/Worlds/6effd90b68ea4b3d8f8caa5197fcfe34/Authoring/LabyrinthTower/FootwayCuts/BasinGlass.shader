Shader "UPlayGround/World/BasinGlass"
{
    Properties
    {
        _Tint ("Glass", Color) = (0.17,0.58,0.66,0.16)
        _Edge ("Edge", Color) = (0.64,0.92,1,0.62)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _Edge;
            CBUFFER_END
            struct Input { float4 pos : POSITION; float3 n : NORMAL; };
            struct Varying
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varying Vert(Input v)
            {
                Varying o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.n);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Varying i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 n = normalize(i.normal);
                float3 r = reflect(-v, n);
                float rim = 1 - saturate(abs(dot(v,n)));
                // 곡면의 시선각과 반사 방향에 따라 좁은 채광 띠가 이동한다.
                float band = abs(dot(r, normalize(float3(.65,.28,.7))) - .35);
                float gleam = .36*(1-smoothstep(.01,.05,band)) + .16*(1-smoothstep(.06,.24,band));
                half4 c = lerp(_Tint,_Edge,saturate(rim*rim + gleam));
                return half4(MixFog(c.rgb,i.fog), c.a);
            }
            ENDHLSL
        }
    }
}
