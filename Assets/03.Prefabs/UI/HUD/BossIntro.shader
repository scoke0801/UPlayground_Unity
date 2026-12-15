Shader "UPlayGround/UI/BossIntro"
{
    Properties { [PerRendererData] _MainTex("원본",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+100" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            float4 _Points, _Cue;
            struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                V o; o.position=TransformObjectToHClip(vertex.xyz); o.uv=uv; return o;
            }
            float hash(float2 p){return frac(52.982*frac(dot(p,float2(.06711,.005837))));}
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target
            {
                float2 aspect=float2(_ScreenParams.x/_ScreenParams.y,1);
                float2 p=(i.uv-_Points.xy)*aspect;
                float2 axis=(_Points.zw-_Points.xy)*aspect;
                float t=_Cue.y;
                float envelope=smoothstep(0,.09,t)*(1-smoothstep(.73,1,t));
                if(_Cue.x<1.5)
                {
                    float u=saturate(dot(p,axis)/max(dot(axis,axis),.0001));
                    float d=length(p-u*axis);
                    float2 glint=p-axis;
                    float ray=exp(-abs(glint.x)*125-abs(glint.y)*14)+exp(-abs(glint.y)*215-abs(glint.x)*8);
                    float intensity=exp(-d*65)*.46+exp(-d*440)+ray+exp(-length(glint)*29);
                    return half4(lerp(float3(.04,.26,1),float3(.93,1,1),saturate(intensity-.23)),saturate(intensity)*envelope);
                }
                if(_Cue.x<2.5)
                {
                    // 착지점에서 지면을 따라 팽창하는 먼지와 가느다란 충격파
                    float radius=max(.1,length(axis));
                    float2 q=p/radius;
                    float n=noise(q*float2(11,23)-t*3)*.65+noise(q*float2(22,47)+t*2)*.35;
                    float r=length(float2(q.x,q.y*9));
                    float wave=1-(1-t)*(1-t);
                    float shock=exp(-abs(r-wave)*91);
                    float billow=length(float2(q.x,(q.y-t*.09)*5.8))+.36*(n-.5);
                    float dust=saturate(1-abs(billow-wave*.79)*3.4)*smoothstep(.16,.7,n);
                    float sparks=step(.976,hash(floor((q-float2(0,t*.15))*210))) * step(abs(billow-wave),.085);
                    return half4(lerp(float3(.32,.155,.066),float3(1,.77,.39),saturate(n+shock+sparks)),saturate(dust*.92+shock*.72+sparks)*envelope);
                }
                float dist=length(p);
                float phase=dist*37-t*22;
                float strength=envelope*exp(-dist*2.8)*smoothstep(0,.09,dist);
                float wave=sin(phase+noise(p*14)*.7);
                float2 offset=p/max(dist,.001)*wave*_Cue.z*strength/aspect;
                float halo=pow(saturate(wave),7)*strength;
                if(_CameraOpaqueTexture_TexelSize.z<=2) return half4(.3,.8,1,halo*.44);
                float2 uv=GetNormalizedScreenSpaceUV(i.position);
                half3 rgb=SampleSceneColor(saturate(uv+offset));
                rgb.r=SampleSceneColor(saturate(uv+offset*1.3)).r;
                return half4(rgb+half3(.04,.22,.38)*halo,saturate(strength*3));
            }
            ENDHLSL
        }
    }
}
