Shader "UPlayGround/FX/Firebird"
{
    Properties
    {
        [KeywordEnum(Crest, Wave, Rift, Trail, Spark, Cinder, Dust, Edge)] _Layer ("형상", Float) = 0
        _Power ("발광 배율", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+9" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            // 한 번만 보이는 짧은 검광에 에디터의 임시 청록색 패스가 섞이지 않도록 한다.
            #pragma editor_sync_compilation
            #pragma shader_feature_local_fragment _LAYER_CREST _LAYER_WAVE _LAYER_RIFT _LAYER_TRAIL _LAYER_SPARK _LAYER_CINDER _LAYER_DUST _LAYER_EDGE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Layer, _Power;
            CBUFFER_END
            struct Input { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half age:TEXCOORD1; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.pos.xyz);
                o.uv=v.uv;
                // 모든 레이어의 입자 알파는 수명에 따라 1에서 0으로 줄어든다.
                o.age=saturate(1-v.color.a);
                return o;
            }
            float ridge(float x,float k) { return exp2(-abs(x)*k); }
            float lineAA(float d,float w)
            {
                float aa=max(.001,fwidth(d)*.6);
                return 1-smoothstep(w-aa,w+aa,abs(d));
            }
            float hash21(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise2(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                            lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
            }
            half4 Frag(Varyings i):SV_Target
            {
                float t=i.age;
                float2 p=i.uv*2-1;
                float r=length(p);
                half3 sun=half3(3.0,2.12,.81), gold=half3(1.92,.46,.036);
                half3 flame=half3(.94,.048,.008), coal=half3(.047,.009,.014);
                half3 rgb=0;
                float alpha=0;
                float fade=1-smoothstep(.55,1,t);
            #if defined(_LAYER_CREST)
                // 여섯 갈래의 깃을 바깥에서 안쪽으로 감는다. 발이 닿는 중심부는 비운다.
                float a=atan2(p.y,p.x+.00001);
                float open=smoothstep(0,.24,t);
                float pull=smoothstep(.59,1,t);
                float radius=r+.09*(1-open)+pull*pull*.25;
                float u=frac((a+.71*t+pull*.85)*.95493);
                float v=frac(u+.5);
                float blade=radius-(.34+.49*u*(2-u));
                float wing=radius-(.47+.24*v);
                float mask=smoothstep(.01,.26,u)*(1-smoothstep(.62,.99,u));
                float mask2=smoothstep(.03,.19,v)*(1-smoothstep(.51,.97,v));
                float arc=lineAA(blade,.049*mask)*mask;
                float feather=lineAA(wing,.017*mask2)*mask2;
                float hair=lineAA(blade-.085*mask,.006)*mask+lineAA(wing+.058,.004)*mask2;
                float outer=radius-.842;
                float notch=abs(frac((a-.37*t)*1.90986+.5)-.5);
                float tip=abs(outer)+notch*.35;
                float gem=lineAA(tip-.057,.009)+.68*lineAA(tip,.025);
                float orbit=(lineAA(outer,.007)+.55*lineAA(outer+.039,.004))*smoothstep(.12,.27,notch);
                float light=pow(saturate(.5+.5*cos(3*a-12*t+radius*4)),6);
                float halo=(ridge(blade,13)*mask+ridge(outer,26))*(.42+.58*light);
                float body=arc+feather+orbit;
                rgb=flame*halo*.65+gold*(body*.43+hair*.53)+sun*(gem*.57+body*(.22+.5*light)+hair*.19);
                rgb+=sun*ridge(outer,46)*light*.82;
                alpha=.64*body+.73*gem+.26*halo;
                fade=open*(1-smoothstep(.64,1,t))*(1-smoothstep(.93,.99,r));
            #elif defined(_LAYER_WAVE)
                // 충격파의 앞부분만 밝게, 바깥으로 갈수록 찢어져 사라진다.
                float a=atan2(p.y,p.x+.00001);
                float n=noise2(p*9);
                float wave=1-(1-t)*(1-t)*(1-t);
                float d=r-.915*wave+.024*(n-.5);
                float parts=smoothstep(.18,.69,n+.18*sin(7*a+3*t));
                float front=lineAA(d,.006+.014*(1-wave))*(.12+.88*parts);
                float wake=ridge(d+.047,18)*parts;
                float splits=lineAA(d+.054+.094*n,.006)*parts;
                rgb=sun*(front*.63+splits*.28)+gold*(ridge(d,44)*(.12+.28*parts)+wake*.32)+flame*wake;
                alpha=.54*front+.37*wake;
                fade=(1-smoothstep(.16,.94,t))*smoothstep(0,.045,t)*(1-smoothstep(.9,1,r));
            #elif defined(_LAYER_RIFT)
                // 12개 방사 구역에 꺾이는 균열과 갈라져 나가는 가는 금을 만든다.
                float a=atan2(p.y,p.x+.00001)*1.90986;
                float k=floor(a+.5);
                float fid=frac((k+12)/12);
                float seed=hash21(float2(fid,3.7));
                float rough=noise2(p*11.8)*.72+noise2(p*36)*.28;
                float s=frac(a+.5)-.5;
                float cut=s+.39*(rough-.5)+.12*sin(14*r+seed*23)+.14*(seed-.5);
                float branch=cut-(r-.29-.15*seed)*1.26;
                float d=min(abs(cut),abs(branch)*1.6+.012)*max(.067,r);
                float limit=(.56+.36*seed)*smoothstep(0,.21,t);
                float gate=(1-smoothstep(limit-.17,limit,r))*smoothstep(.006,.055,t);
                float heat=1-smoothstep(.09,.89,t+.32*r);
                float hotLine=lineAA(d,.017*(1-r))*gate;
                float scar=lineAA(d,.051*(1-r))*gate;
                float ash=(1-smoothstep(.11,.57,r+.24*(rough-.5)))*smoothstep(.02,.15,t);
                rgb=coal*(ash+scar)+flame*(ridge(d,22)*gate*.93+ash*.27)*heat;
                rgb+=(gold+sun*heat*.55)*hotLine*(.18+.82*heat);
                alpha=saturate(ash*.83+scar*.88+hotLine);
                fade=1-smoothstep(.5,.98,t);
            #elif defined(_LAYER_TRAIL)
                // 메시의 세로축은 시간, 가로축은 손잡이에서 검 끝을 향하는 방향이다.
                float u=i.uv.x, v=i.uv.y;
                float n=noise2(float2(u*12,v*4-t*2));
                float head=saturate(t*5.2+.24);
                float leading=smoothstep(-.08,.012,head-v);
                float tail=smoothstep(-.03,.22,v+.22+n*.19-1.69*t);
                float w=1-v*.22;
                float edge=u-.854;
                float brush=u+.19*(n-.5)+.039*sin(39*u+8*v+3*t);
                float ribbon=smoothstep(.18,.79,brush)*(1-smoothstep(.82,.9,u));
                float core=ridge(edge,49)+ridge(edge+.089-.05*n,110)*.61;
                float streak=lineAA(u-.46-.135*n,.009)+lineAA(u-.94,.006);
                rgb=coal*ribbon+flame*ribbon*.98+gold*(ridge(edge,12)+streak*.42)+sun*core;
                alpha=.74*ribbon+.65*core+.24*streak;
                fade=leading*tail*w*smoothstep(0,.19,v)*(1-smoothstep(.96,1,v))*(1-smoothstep(.39,.87,t))*(1-smoothstep(.93,1,u));
            #elif defined(_LAYER_SPARK)
                float d=length(float2(p.x*4.6,p.y*.86));
                float core=1-smoothstep(.16,.63,d);
                float glow=ridge(length(p*float2(2.4,1)),4.7);
                rgb=sun*core*(1-.68*t)+gold*(glow+.52*core)+flame*glow;
                alpha=.94*core;
                fade*=smoothstep(0,.053,t)*(1-smoothstep(.7,1,r));
            #elif defined(_LAYER_CINDER)
                float d=max(max(abs(p.x+.29*p.y)*.93,abs(p.y-.12*p.x)*1.42),abs(p.x-.91*p.y)*.94);
                float chip=1-smoothstep(.68,.79,d);
                float facet=step(.18,p.y-.36*p.x);
                float heat=1-smoothstep(.04,.55,t);
                rgb=lerp(half3(.025,.012,.025),half3(.19,.052,.013),facet)*chip;
                rgb+=(flame*facet+gold*ridge(d-.68,15))*heat*chip;
                alpha=chip;
            #elif defined(_LAYER_DUST)
                float n=noise2(p*3+float2(0,-t))*.7+noise2(p*6.8)*.3;
                float d=r+.7*(n-.5);
                float cloud=1-smoothstep(.28,.78,d+.32*t);
                alpha=cloud*.69;
                rgb=lerp(half3(.095,.035,.025),half3(.62,.37,.17),smoothstep(.04,.64,d))*alpha;
                rgb+=gold*ridge(d-.57,13)*.28*(1-t);
                fade*=smoothstep(0,.15,t)*(1-smoothstep(.74,.99,r));
            #else
                // 양쪽 끝으로 갈수록 좁아지는 불티와 검 끝으로 달리는 백열선
                float v=p.y-.22*t;
                float n=noise2(float2(p.x*3,v*7-3*t));
                float edge=abs(p.x+.044*sin(11*v-12*t));
                float spark=ridge(p.y+.72-1.46*smoothstep(0,.68,t),13);
                float width=.07+.49*(1-p.y*p.y);
                float tongue=edge/width+.45*(n-.5);
                float band=ridge(edge,14);
                float curl=ridge(tongue-.59,12)*(1-abs(p.y));
                rgb=sun*(band*.34+spark*ridge(edge,5)*.96)+gold*(ridge(edge,7)*.54+curl*.46)+flame*ridge(tongue,1.9)*.64;
                alpha=band*.54;
                fade=smoothstep(.01,.28,t)*(1-smoothstep(.82,1,t))*(1-smoothstep(.72,1,abs(p.y)))*(1-smoothstep(.62,1,edge));
            #endif
                return half4(rgb*_Power,saturate(alpha))*fade;
            }
            ENDHLSL
        }
    }
}
