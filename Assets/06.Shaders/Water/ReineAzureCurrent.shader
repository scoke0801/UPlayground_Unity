Shader "UPlayGround/Effects/AzureCurrent"
{
    Properties
    {
        _Deep ("심해", Color) = (0.018,0.13,0.48,1)
        [HDR] _Crest ("물거품", Color) = (0.35,1.32,1.65,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Crest;
            CBUFFER_END
            struct Input { float3 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varying { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; float2 uv:TEXCOORD2; half4 tint:COLOR; };
            Varying Vert(Input v)
            {
                Varying o;
                float3 world = TransformObjectToWorld(v.position);
                o.clip = TransformWorldToHClip(world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.view = GetWorldSpaceViewDir(world);
                o.uv = v.uv;
                o.tint = v.color;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                float3 n = normalize(i.normal);
                half rim = pow(1-saturate(dot(n,normalize(i.view))),2.1);
                float2 p = i.uv * float2(37.6991,86);
                float ripple = sin(p.x + sin(p.y*.23 - _Time.y*6) + _Time.y*3);
                float wave = sin(p.y + ripple*2 - _Time.y*12);
                half foam = smoothstep(.54,.95,wave)*smoothstep(.1,.95,ripple);
                half light = saturate(dot(n,half3(.32,.78,.48))*.45+.41);
                half3 c = lerp(_Deep.rgb,half3(.012,.52,1.03),light*light);
                c += _Crest.rgb*(rim*.85 + foam*.26 + i.tint.r*.54);
                c = lerp(c,half3(2.7,1.96,.55),i.tint.g);
                return half4(c,saturate(i.tint.a+rim*.25));
            }
            ENDHLSL
        }
    }
}
