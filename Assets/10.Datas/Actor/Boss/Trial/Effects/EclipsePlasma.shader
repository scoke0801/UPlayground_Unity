Shader "UPlayGround/Trials/EclipsePlasma"
{
    SubShader
    {
        // 먼저 깊이를 기록해 반대편 불티와 바닥의 사선이 구를 뚫고 보이지 않게 한다.
        Tags { "Queue"="Transparent-15" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Tint, _Phase;
            struct Varyings { float4 pos:SV_POSITION; float3 sphere:TEXCOORD0; float3 ray:TEXCOORD1; };
            Varyings vert(float3 position:POSITION)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(position);
                o.pos=TransformWorldToHClip(world);
                o.ray=GetWorldSpaceViewDir(world);
                o.sphere=position;
                return o;
            }

            float4 hash4(float n)
            {
                float4 p=frac((n+float4(0,1,57,58))*.1031);
                p*=p+33.33;
                return frac(p*(p+p));
            }
            float cloud(float3 p)
            {
                float3 f=frac(p);
                f=f*f*(3-2*f);
                float n=dot(floor(p),float3(1,57,113));
                float4 v=lerp(hash4(n),hash4(n+113),f.z);
                float2 xy=lerp(v.xz,v.yw,f.x);
                return lerp(xy.x,xy.y,f.y);
            }

            // 서로 다른 깊이에서 솟는 불길이 큰 소용돌이를 따라 접히도록 흐름을 비튼다.
            float plume(float3 p,float t)
            {
                float s,c;
                sincos(.72*t+.65*p.y,s,c);
                p.xz=mul(float2x2(c,-s,s,c),p.xz);
                p*=float3(2.8,1.65,2.8);
                p.y-=t*1.8;
                float eddy=cloud(p*.83+float3(.33*t,0,0))-.5;
                float curl=cloud(p.zxy*1.18+float3(0,1.8*eddy,-t*.4))-.5;
                p+=float3(curl,-eddy,eddy+curl)*1.45;
                float billow=cloud(p+float3(0,0,t*.48));
                float flame=cloud(p*2.55+float3(billow*1.85,-t,0));
                return .62*billow+.38*flame;
            }

            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.sphere);
                float3 v=normalize(i.ray);
                float facing=saturate(dot(n,v));
                float t=_Phase.x, linked=_Phase.z;
                float3 light=normalize(float3(-.48,.72,-.45));
                float key=saturate(dot(n,light)*.59+.41);

                // 시선이 구 안을 지나는 길이에 맞춰 중심부와 표면 가까운 불길의 시차를 만든다.
                float3 inward=v*facing;
                float deep=plume((n-inward*.84)*.98,t*.74);
                float front=plume((n-inward*.18)*1.52,t*1.15+4.7);
                float rolling=smoothstep(.31,.72,lerp(front,deep,.63*facing));
                float crest=smoothstep(.48,.75,front+.18*(deep-.5));
                float pulse=.92+.08*sin(t*7+deep*6);

                // 내부의 고온부가 앞 불길 사이로 비친다. 먼 거리에서는 좁은 불꽃 끝을 부드럽게 감쇠한다.
                float core=facing*facing*smoothstep(.31,.72,deep);
                float edge=abs(front-.56);
                float flare=exp2(-edge*41)*saturate(1-fwidth(front)*2.5);
                float3 tint=_Tint.rgb;
                float3 hot=lerp(tint,1,.62);
                float3 body=float3(.016,.003,.046)+tint*(.032+.105*key*key);
                body+=tint*((.23*rolling+.37*rolling*rolling)*(.42+.58*facing)+.4*core)*pulse;
                body+=hot*(.5*crest*crest+.95*flare+.66*core*core)*(.38+.62*facing)*(1+.2*linked);
                float rim=pow(1-facing,2.7);
                float shine=pow(saturate(dot(n,normalize(light+v))),31);
                body+=tint*rim*(.48+front)+float3(1,.94,.86)*shine*.35;
                return half4(body*(.91+.19*_Phase.y),1);
            }
            ENDHLSL
        }
    }
}
