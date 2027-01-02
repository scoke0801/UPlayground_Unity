Shader "UPlayGround/Trials/EclipseIntercept"
{
    SubShader
    {
        Tags { "Queue"="Transparent+32" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Offset -2,-2
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Pulse;
            struct Input { float3 pos:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; half4 tint:COLOR; };
            Varyings vert(Input v)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(v.pos);
                o.uv=v.uv;
                o.tint=v.color;
                return o;
            }

            float hash21(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.103,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float grain(float2 p)
            {
                float2 b=floor(p),t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash21(b),hash21(b+float2(1,0)),t.x),
                            lerp(hash21(b+float2(0,1)),hash21(b+1),t.x),t.y);
            }

            // 1픽셀보다 얇아지는 문양은 멀어질 때 밝기를 줄인다.
            float stroke(float d,float w,float aa)
            {
                return (1-smoothstep(max(0,w-aa),w+aa,abs(d)))*saturate(2*w/aa);
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.uv.xy;
                float layer=i.uv.z,k=i.uv.w,time=_Pulse.x;
                float3 ink=float3(.021,.004,.047),violet=float3(.42,.072,.97),tint=i.tint.rgb;
                float r=length(p);
                float aa=max(.001,fwidth(r));
                float x=abs(p.x),y=p.y*.5+.5;
                float ax=max(.001,fwidth(p.x));
                if(layer<-.5) return half4(tint*i.tint.a,i.tint.a);
                // 지면의 피해 경계는 고정하고 금빛 진행선과 검 자국만 움직인다.
                if(layer>5.5)
                {
                    float border,clock,thread,flare;
                    if(layer<6.5)
                    {
                        float hole=i.tint.a;
                        clip(1-r);
                        if(hole>0)clip(r-hole);
                        float a=atan2(p.x,p.y+.00001);
                        float seam=abs(frac(a*1.909859+.5+.038*sin(r*27+a*5))-.5);
                        float teeth=saturate(1-seam*15-abs(r-.968)*6);
                        border=stroke(r-.978,.018,aa)+teeth;
                        if(hole>0)border+=stroke(r-hole-.012,.013,aa);
                        float cracks=stroke(seam,.017,aa*2)*smoothstep(.06,.44,r)*(1-smoothstep(.72,.93,r));
                        float jewel=stroke(x+abs(p.y)*.48-.128,.016,aa);
                        thread=(cracks*k+jewel)*(.36+.5*k);
                        clock=stroke(r-.944,.012,aa)*smoothstep(-.015,.015,k-abs(a)*.31831);
                        flare=exp2(-abs(k-abs(a)*.31831)*40)*smoothstep(.72,.95,r);
                    }
                    else
                    {
                        float edge=max(x,abs(p.y));
                        border=stroke(edge-.966,.03,ax);
                        float tip=abs(x-.18*max(0,1-abs(y-.82)*8));
                        thread=stroke(tip,.022,ax)*(.35+.55*k);
                        clock=stroke(x-.90,.018,ax)*smoothstep(-.012,.012,k-y);
                        flare=exp2(-abs(y-k)*24)*(1-x);
                    }
                    float fleck=grain(p*13+time*.42);
                    float3 gold=float3(1.85,1.25,.63);
                    float etch=stroke(r-.81,.005,aa)*step(layer,6.5)*smoothstep(.35,.65,fleck);
                    float3 c=ink*.72+violet*(.012+.041*fleck)+tint*(.009+.016*k+.43*border+.25*thread+.023*fleck);
                    c+=gold*(.82*clock+.23*flare+.28*etch);
                    return half4(c,saturate(.47+.10*k+.35*border+thread*.19+clock+.14*fleck));
                }
                if(layer<2.5 || layer>4.5)
                {
                    float n=grain(float2(p.x*9,y*13-time*7));
                    float silk=grain(float2(p.x*23,y*6-time*10));
                    float spine=stroke(x,.032,ax);
                    float edge=stroke(x-.955,.041,ax);
                    float tail=smoothstep(0,.035,y)*(1-smoothstep(.97,1,y));
                    if(layer>4.5)
                    {
                        float wake=pow(saturate(1-x),3)*smoothstep(0,.86,y);
                        return half4((tint*(silk+n)+spine)*wake,wake*.45);
                    }
                    float current=frac(y*5-time*2);
                    if(layer<1.5)
                    {
                        float thread=stroke(x-.21*(1-k)*current,.013,ax);
                        float beam=spine*(.65+current*current)+thread*.48+exp2(-x*9)*n;
                        return half4(tail*(tint*beam+spine*.37),tail*saturate(beam+exp2(-x*6)*.6));
                    }
                    float sweep=exp2(-abs(k-y)*22);
                    float fringe=smoothstep(.48,1,x+.38*(n-.5));
                    float barb=frac(y*7+x*.42-time*1.6);
                    float rune=stroke(barb-.52,.031,max(.01,fwidth(y)*7))*(1-smoothstep(.36,.75,x));
                    float heat=edge*.66+fringe*silk*.53+sweep*.39+spine*.23+rune*.46;
                    float a=.23+.18*k+heat*.55;
                    return half4(ink*a+tint*heat+violet*silk*.17+edge*.16,saturate(a));
                }
                clip(1-r);
                float angle=atan2(p.y,p.x+.00001);
                float2 wind=float2(cos(angle),sin(angle));
                float n=grain(wind*7+r*3-time*2);
                float ring=stroke(r-.974,.024,aa);
                if(layer>3.5)
                {
                    // 접촉 순간부터 넓게 터지고 빛이 걷힌 자리에 어두운 균열을 남긴다.
                    float life=1-k;
                    float front=.93-.58*pow(life,6);
                    float rock=grain(p*9+wind*.65)*.58+grain(p*24)*.42;
                    float d=r-front+(rock-.5)*.19;
                    float crest=stroke(d,.009+.043*life,aa);
                    float curl=exp2(-abs(d)*13)*(.31+n)*rock;
                    float flash=exp2(-k*24-r*r*14);
                    float radial=grain(wind*9+rock*1.7+r);
                    float cracks=smoothstep(.42,.89,radial)*smoothstep(.15,.49,r)*(1-smoothstep(-.24,.035,d));
                    float mask=1-smoothstep(.9,1,r);
                    float hot=life*life*(crest*(.12+n*.81)+curl*.84+cracks*.72);
                    float3 c=tint*(hot+flash)+float3(1,.88,.71)*(hot*hot*.46+flash*1.8);
                    float shadow=(.12+rock*.54+cracks*.3)*life*(1-smoothstep(-.16,0,d));
                    return half4(c+ink*shadow,saturate(shadow+hot*.44+flash*.35))*mask;
                }
                float ripple=stroke(r-(1-k)*.91,.019,aa);
                float iris=abs(frac((angle-time*.43)*1.27324+.5)-.5);
                float points=saturate(1-abs(r-.82)*5.5-iris*6);
                float band=stroke(r-.82,.014,aa)*smoothstep(.12,.22,iris);
                float cracks=stroke(sin(angle*6+r*3+n*2),.11,aa*6)*(1-r)*smoothstep(.11,.32,r);
                float ash=grain(p*8+wind*time)*grain(p*16-time);
                float fire=ring+band*.61+points*1.35+ripple*.88+cracks*.6+
                           (.16+k*.54)*(n*.38+ash)*smoothstep(.21,.87,r+k*.35);
                return half4(ink*.6+tint*fire+ring*.32+violet*n*.16,saturate(.31+.19*k+fire*.42));
            }
            ENDHLSL
        }
    }
}
