Shader "UPlayground/Character/Organza"
{
    Properties
    {
        [MainColor] _BaseColor("겉감 색", Color)=(.32,.26,.44,.38)
        _Offset("겉감 간격 (m)",Range(0,.015))=.007
        [HideInInspector] _ActorCameraVisibility("카메라 가시도",Float)=1
        [HideInInspector] _DitherTex("디더",2D)="white"{}
        [Toggle] _UseActorDissolve("머터리얼 유지 사망 디졸브",Float)=1
        [HideInInspector] _ActorDissolve("디졸브",Vector)=(0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/06.Shaders/PlayerLowLight.hlsl"
            TEXTURE2D(_DitherTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _ActorDissolve, _DitherTex_TexelSize;
            float _Offset, _ActorCameraVisibility, _UseActorDissolve;
            CBUFFER_END
            #include "CharacterSilkFade.hlsl"
            struct Input
            {
                float4 position:POSITION;
                float3 normal:NORMAL;
                float2 xy:TEXCOORD1;
                float2 zr:TEXCOORD2;
            };
            struct Interp
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float3 rest:TEXCOORD2;
                half fog:TEXCOORD3;
            };
            Interp Vert(Input v)
            {
                Interp o;
                o.rest=float3(v.xy,v.zr.x);
                o.normal=TransformObjectToWorldNormal(v.normal);
                // 허리와 붉은 단은 원단에 붙이고 자수가 있는 부분에서 두 겹을 벌린다.
                float lift=smoothstep(.558,.625,v.zr.x)*(1-smoothstep(.78,.925,v.zr.x));
                o.world=TransformObjectToWorld(v.position.xyz)+o.normal*(_Offset*lift);
                o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Interp i):SV_Target
            {
                ClipDeathDissolve(i.world);
                float z=i.rest.z;
                float mask=smoothstep(.559,.59,z)*(1-smoothstep(.79,.925,z));
                half3 n=normalize(i.normal);
                half nv=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                half rim=pow(1-nv,2);
                Light sun=GetMainLight();
                half nl=dot(n,PlayerKeyDirection(sun.direction));
                half wrap=saturate(.52+.48*nl);
                // 기준 좌표에 결을 고정하고 멀어지면 잔결을 감쇠한다.
                float a=atan2(i.rest.y,i.rest.x);
                float thread=112*a+z*14;
                half grain=cos(thread)*(1-smoothstep(.8,3.1,fwidth(thread)));
                half pleat=.5+.5*cos(17*a+4*z);
                half3 sh=SampleSH(n);
                half3 pigment=_BaseColor.rgb*(.64+.36*pleat+.08*grain);
                half3 silk=pigment*(max(sh,.14)+sun.color*(.20+.46*wrap));
                silk+=half3(.11,.095,.16)*rim;
                silk=PlayerFabric(silk,pigment,PlayerDim(sun.color*sun.distanceAttenuation,sh),nl,nv,0);
                half opacity=saturate(_BaseColor.a*mask*(.53+.32*pleat+.4*rim+.08*grain));
                if (_ActorCameraVisibility < 1) opacity *= CameraCoverage(i.pos.xy);
                return half4(MixFog(silk,i.fog),opacity);
            }
            ENDHLSL
        }
    }
}
