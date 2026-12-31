Shader "UPlayGround/BossField"
{
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual Offset -2,-2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varying { float4 pos : SV_POSITION; float4 color : COLOR; float3 world : TEXCOORD0; float4 uv : TEXCOORD1; };
            float4 _Refuge0, _Refuge1, _Refuge2;
            Varying vert(Input v)
            {
                Varying o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                if (i.uv.x > .5)
                {
                    clip(distance(i.world.xz,_Refuge0.xy)-_Refuge0.z);
                    clip(distance(i.world.xz,_Refuge1.xy)-_Refuge1.z);
                    clip(distance(i.world.xz,_Refuge2.xy)-_Refuge2.z);
                }
                return i.color;
            }
            ENDHLSL
        }
    }
}
