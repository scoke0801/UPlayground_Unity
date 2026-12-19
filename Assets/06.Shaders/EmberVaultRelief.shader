Shader "UPlayGround/FX/EmberVaultRelief"
{
    Properties
    {
        [Enum(Pinions,0,Obsidian,1,Plasma,2,Vortex,3)] _Surface ("형상",Float)=0
        [Toggle] _Eclipse ("월식",Float)=0
        _Power ("발광 배율",Range(0,2))=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Surface, _Eclipse, _Power;
            CBUFFER_END
            struct Attr { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Data { float4 pos:SV_POSITION; float4 fx:TEXCOORD0; };
            float decay(float v,float b) {return exp2(-b*abs(v));}
            float band(float v,float w) {return 1-smoothstep(w,w+.018,abs(v));}
            Data Vert(Attr v)
            {
                Data o;
                float t=1-v.color.a;
                // UV의 정수부는 조각 번호, 소수부는 단면 위치다.
                float id=floor(v.uv.x);
                float u=frac(v.uv.x)*2-1;
                float h=v.uv.y;
                float3 pos=TransformObjectToWorld(v.pos.xyz);
                if (_Surface < .5)
                {
                    float fan=smoothstep(.02,.44,t);
                    float fold=smoothstep(.56,1,t);
                    pos.y+=h*h*((fan-.82)*1.15-fold*1.14+.065*sin(12*t+id*.66+3*h));
                }
                else if (_Surface>1.5 && _Surface<2.5)
                {
                    pos.y+=h*(.065*sin(9*h-14*t+id)+.3*t);
                    pos.xz+=h*h*.13*float2(sin(id+11*h-8*t),cos(id+6*h-9*t));
                }
                o.pos=TransformWorldToHClip(pos);
                o.fx=float4(u,h,id,t);
                return o;
            }

            half4 Frag(Data i):SV_Target
            {
                float x=i.fx.x,h=i.fx.y,id=i.fx.z,t=i.fx.w;
                float a=abs(x);
                float seed=frac(id*.618034);
                half3 rim=lerp(half3(2.6,1.66,.48),half3(1.16,1.29,2.45),_Eclipse);
                half3 mid=lerp(half3(1.35,.13,.005),half3(.45,.045,1.56),_Eclipse);
                half3 deep=lerp(half3(.36,.014,.002),half3(.009,.002,.046),_Eclipse);
                float glow=0,alpha=0;
                half3 rgb=0;
                if (_Surface<.5)
                {
                    // 각 깃의 중심맥에서 바깥으로 빛이 달린 뒤 끝부터 흩어진다.
                    float v=h+.12*a;
                    float front=smoothstep(.0,.43,t-.06*seed)*1.36;
                    float fade=smoothstep(0,.13,front-v)*(1-smoothstep(.56,.94,t-.12*(1-h)));
                    float flare=decay(v-1.68*t+.12,12);
                    float grain=.5+.5*sin(120*v+seed*21);
                    float notch=smoothstep(.55,1,grain)*smoothstep(.37,.93,a);
                    float wing=(1-smoothstep(.68,.99,a+.32*notch));
                    float vein=decay(x+.13,13)*(.6+.4*h);
                    float fillet=decay(x-.62+notch*.19,11);
                    float glint=decay(x+.68,18);
                    float facet=step(x,-.12)*.42;
                    half3 body=lerp(half3(.86,.063,.001)+half3(.6,.29,.012)*(1-a)*h,
                        deep+half3(.085,.055,.32)*facet+half3(.33,.015,.48)*h*h,_Eclipse);
                    rgb=body*wing*.62+mid*(.025+fillet*.48+grain*.09*wing)+rim*(vein*.71+fillet*.34+glint*.27+flare*wing*.48);
                    alpha=wing*.93;
                    glow=fade*smoothstep(0,.09,h)*(1-smoothstep(.94,1,h));
                }
                else if (_Surface<1.5)
                {
                    // 결정면의 방향별로 다른 굴절색과 내부 균열
                    float edge=decay(1-a,15);
                    float phase=floor(id*.1666667);
                    float frost=frac(h*3.9+x*.19+.07*sin(h*42+x*4)+phase);
                    float crack=band(frost-.5,.004)*smoothstep(.18,.75,h)*.48;
                    float wave=decay(h-2.7*t+.15+phase*.005,12);
                    float vein=pow(saturate(h),4);
                    float face=frac(id*.381966);
                    float shade=face*.5+.3*step(.7,face);
                    half3 glass=lerp(half3(.017,.005,.073),half3(.145,.019,.39),shade);
                    rgb=glass+mid*(edge*.66+vein*.62+wave*.6+crack)+rim*(edge*.48+vein*.38+crack*.52)+half3(.095,.32,.85)*face*vein;
                    alpha=.935;
                    glow=smoothstep(0,.11,t)*(1-smoothstep(.54,.96,t+.1*h));
                }
                else if (_Surface<2.5)
                {
                    float turbulence=sin(13*h-15*t+id*6)+.38*sin(h*28+6*x-25*t+id);
                    float d=x+.19*turbulence;
                    float shell=abs(d)+h*.27+sin(x*9-h*24+t*31)*.083;
                    float strip=1-smoothstep(.44,.72,shell);
                    float burn=smoothstep(.54,1,t);
                    float erode=1-smoothstep(.65,1,h+.14*turbulence+burn*.75);
                    rgb=deep*strip+mid*(.042+strip*.26)+rim*(decay(d+.14,12)*.44+decay(shell-.49,32)*.39+strip*(1-h)*.09);
                    alpha=strip*.83;
                    glow=erode*(1-a*a)*smoothstep(0,.13,t)*(1-burn);
                }
                else
                {
                    float thread=decay(x-.27,16)+decay(x+.51,31)*.65;
                    float k=frac(h*1.21-t*1.75+seed);
                    float head=decay(k-.81,14);
                    rgb=(mid*(1-a)+rim*(thread*.72+head*.93))*saturate(k*1.8);
                    alpha=thread*.54;
                    glow=sin(3.14159*h)*smoothstep(0,.14,t)*(1-smoothstep(.51,1,t));
                }
                return half4(rgb*_Power,saturate(alpha))*glow;
            }
            ENDHLSL
        }
    }
}
