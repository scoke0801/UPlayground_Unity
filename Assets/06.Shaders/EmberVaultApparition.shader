Shader "UPlayGround/FX/EmberVaultApparition"
{
    Properties
    {
        [Enum(Sigil,0,Phoenix,1,Eclipse,2,Brand,3,Pillar,4,Shock,5,Mote,6,Star,7)] _Figure ("형상",Float) = 0
        [Toggle] _Night ("월식", Float) = 0
        _Angle ("각도", Float) = 0
        _Intensity ("강도", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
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
                float _Figure, _Night, _Angle, _Intensity;
            CBUFFER_END
            struct Attr { float4 position : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Vary { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float life : TEXCOORD1; };
            Vary Vert(Attr i)
            {
                Vary o;
                o.pos = TransformObjectToHClip(i.position.xyz);
                o.uv = i.uv * 2 - 1;
                o.life = 1 - i.color.a;
                return o;
            }
            float2 turn(float2 p,float a) { float s,c; sincos(a,s,c); return float2(p.x*c-p.y*s,p.x*s+p.y*c); }
            float stroke(float d,float width) {return 1-smoothstep(width,width+.007,abs(d));}
            float haze(float d,float k) {return exp2(-abs(d)*k);}
            float pulse(float t,float endIn,float startOut) { return smoothstep(0,endIn,t)*(1-smoothstep(startOut,1,t)); }
            float hash1(float x) {return frac(sin(x*73.51)*581.93);}
            float star(float2 p)
            {
                float2 a=abs(p);
                return haze(a.x*a.y,420)*saturate(1-length(p)*1.06);
            }

            half4 Frag(Vary i) : SV_Target
            {
                float t=i.life;
                float2 p=turn(i.uv,_Angle);
                float r=length(p);
                float a=atan2(p.y,p.x+.00001);
                float dark=_Night;
                half3 hot=lerp(half3(2.6,1.56,.39),half3(1.72,.92,2.65),dark);
                half3 mid=lerp(half3(1.5,.124,.008),half3(.455,.049,1.55),dark);
                half3 root=lerp(half3(.61,.018,.001),half3(.008,.002,.028),dark);
                half4 col=0;
                float fade=pulse(t,.09,.58);
                if (_Figure<.5)
                {
                    // 지면을 타고 도는 쌍환과 여덟 방향의 칼날 인장
                    float spin=a+t*1.53;
                    float u=abs(frac(spin*1.27324)-.5);
                    float blade=stroke(u*1.65+abs(r-.619),.171)*step(.49,r);
                    float teeth=step(.78,frac((a-t*.83)*7.63944))*stroke(r-.806,.031);
                    float band=stroke(r-.86,.008)+stroke(r-.756,.004)+stroke(r-.429,.006);
                    float filigree=stroke(r-.59-.139*cos(8*spin),.005);
                    float wave=.71+.29*cos(a*4-11*t);
                    col=half4(hot*(band*.56+filigree*.6+teeth*.8)*wave+mid*(blade*.72+haze(r-.78,10)*.82),saturate(blade*.7+band*.4));
                    fade=pulse(t,.23,.79);
                }
                else if (_Figure<1.5)
                {
                    // 겹깃 뒤에서 번지는 열기와 위로 올라가는 금빛 선
                    float2 q=float2(abs(p.x),p.y);
                    float v=q.y-.11*sin(5*q.x+2*t)-q.x*.37+.14;
                    float heat=haze(v,7.5)*(1-smoothstep(.25,.68,abs(q.y)))*smoothstep(.02,.33,q.x)*(1-smoothstep(.44,.91,q.x));
                    float curl=haze(v-.28*sin(4*q.x+t*3),64)*heat;
                    col=half4(mid*heat*.87+hot*curl*.38,heat*.18);
                    fade=pulse(t,.19,.61);
                }
                else if (_Figure<2.5)
                {
                    // 검은 달의 표면을 스치는 역광과 서로 다른 기울기의 궤도
                    float edge=.544+.006*sin(11*a+t*7);
                    float d=r-edge;
                    float umbra=1-smoothstep(-.01,.01,d);
                    float turnAngle=a+t*2.6;
                    float fire=.48+.33*sin(turnAngle*4)+.12*sin(21*a+t*6)+.07*sin(44*a+t*15);
                    float corona=haze(d,12+19*fire);
                    float crescent=saturate(.55+.61*cos(a-t*4));
                    float filaments=stroke(d-.062-.032*fire,.003)+.4*stroke(d-.122-.027*fire,.003);
                    float2 q=turn(p,-.48-t*.34);
                    float ellipse=length(q*float2(1,3.7));
                    float2 q2=turn(p,.41+t*.68);
                    float e2=length(q2*float2(1,4.8));
                    half3 glow=mid*(corona*1.52+filaments*.6)+hot*(stroke(d,.009)+haze(d+.021,46)*crescent);
                    glow+=(hot*stroke(ellipse-.912,.006)+mid*haze(ellipse-.91,20))*(1-smoothstep(-.24,.22,q.y));
                    glow+=(half3(.18,.35,1.18)*stroke(e2-.84,.004)+mid*haze(e2-.84,43)) * smoothstep(-.16,.23,q2.y);
                    glow+=hot*star((q-float2(-.907,0))*4)*1.1;
                    float dust=step(.993,hash1(floor(p.x*143)+floor(p.y*143)*901))*saturate(.55+.41*sin(t*14+p.x*78));
                    col=half4(glow+umbra*(root+half3(.13,.03,.26)*pow(saturate(r*1.76),6)+dust*hot),saturate(umbra*.985+corona*.24));
                    fade=pulse(t,.18,.64);
                }
                else if (_Figure<3.5)
                {
                    // 날이 지난 자리에서 절단선이 벌어졌다 닫힌다.
                    float x=abs(p.x);
                    float distortion=.03*sin(14*p.x+t*5)*dark+.012*sin(37*p.x+5*t);
                    float y=p.y+distortion*x;
                    float reach=saturate(1-x*x*1.2);
                    float tear=.079*reach*pulse(t,.15,.54);
                    float split=haze(abs(y)-tear,74)*reach;
                    float seam=(1-smoothstep(tear*.41,tear+.001,abs(y)))*reach;
                    float core=stroke(y,.008*reach)*reach;
                    float fringe=stroke(abs(y)-tear*1.68-.016*sin(7*p.x),.002)*reach;
                    float flash=star(p)*pulse(t,.04,.22);
                    col=half4(mid*(haze(y,10)*reach*.83+fringe)+hot*(core*.54+split*.93+flash*1.13)+root*seam,saturate(seam+split));
                    fade=pulse(t,.05,.34);
                }
                else if (_Figure<4.5)
                {
                    float h=p.y*.5+.5;
                    float y=h/max(.03,smoothstep(0,.21,t)*(1-.24*t));
                    float flame=sin(11*y-13*t)*.18+sin(21*y-23*t)*.09;
                    float x=p.x-lerp(flame*y,.16*y,dark);
                    float w=lerp(.61*(1-y)+.14*flame,.4*min(.68+y*1.3,(1-y)*3.5),dark);
                    float d=abs(x)-w;
                    float tongues=sin(x*12+y*7-t*18)+.47*sin(x*23-y*14+t*26);
                    d+=.064*tongues*(1-dark);
                    float gate=step(0,y)*step(y,1)*smoothstep(.0,.035,h)*(1-smoothstep(.86,1,y));
                    float fill=(1-smoothstep(-.015,.015,d))*gate;
                    float facet=lerp(saturate(1-abs(x)*2-y),step(x,-w*.15)*.26+stroke(x+.08*y,.013)*.68,dark);
                    float skin=haze(d,17)*gate;
                    facet*=lerp(.82+.22*tongues,1,dark);
                    facet+=stroke(x+.24+.18*flame,.011)*.42;
                    col=half4(fill*(root+mid*facet+hot*pow(saturate(1-y),5)*.85)+mid*skin*1.45+hot*stroke(d,.016)*gate*.73,fill*.94+skin*.06);
                    fade=pulse(t,.06,.46);
                }
                else if (_Figure<5.5)
                {
                    float spread=1-pow(1-t,3);
                    float radial=abs(frac(a*3.81972+.5)-.5);
                    float phase=floor(a*3.81972+.5);
                    float crack=stroke(radial-.11*abs(sin(r*31+phase))-.041*sin(77*r),.022)*step(r,(.41+hash1(phase)*.42)*spread);
                    float d=r-.89*spread;
                    float rim=haze(d,56)+.61*haze(d+.106,79)+.24*haze(d+.04,11);
                    col=half4(hot*(rim+crack*.88)+mid*(haze(d,12)+crack),saturate(crack+rim*.6));
                    fade=pulse(t,.045,.31);
                }
                else if (_Figure<6.5)
                {
                    float d=abs(p.x)*1.85+abs(p.y);
                    float chunk=1-smoothstep(.74,.9,d);
                    col=half4(lerp(mid*.5+hot*chunk,root*chunk+mid*stroke(d-.71,.12)+hot*stroke(d-.75,.02),dark)*saturate(1.35-r*1.3),chunk*.9);
                    fade=pulse(t,.05,.42);
                }
                else
                {
                    float shine=star(p)+haze(r,6);
                    col=half4(shine*hot+mid*haze(r,5.5),saturate(shine));
                    fade=pulse(t,.15,.28);
                }
                float border=1-smoothstep(.89,.993,max(abs(i.uv.x),abs(i.uv.y)));
                if (_Figure<3.5 || _Figure>4.5)
                    border *= 1-smoothstep(.883,1,length(i.uv));
                if (_Figure>6.5) border*=1-smoothstep(.28,.94,r);
                return col*fade*_Intensity*border;
            }
            ENDHLSL
        }
    }
}
