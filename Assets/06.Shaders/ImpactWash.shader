Shader "UPlayGround/Effects/ImpactWash"
{
    Properties
    {
        _Grain ("입자 결", 2D) = "gray" {}
        _Eddy ("흐름", 2D) = "gray" {}
        _Mask ("형태", 2D) = "white" {}
        [Enum(Brush,0,Flame,1,Smoke,2,Flash,3,Ember,4,Stone,5,Haze,6)] _Form ("층", Float) = 0
        _Light ("발광", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Form, _Light;
            CBUFFER_END
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_Eddy); SAMPLER(sampler_Eddy);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            // 파티클 스트림은 위치, 색, UV, 수명 비율 순이다.
            Varyings Vert(float3 vertex : POSITION, float3 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(vertex);
                o.uv = uv;
                o.color = color;
                return o;
            }

            float grain(float2 uv)
            {
                return sqrt(SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv).r);
            }

            float flow(float2 uv)
            {
                return sqrt(SAMPLE_TEXTURE2D(_Eddy,sampler_Eddy,uv).r);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float age = saturate(i.uv.z);
                half3 h = i.color.rgb / max(.01h, max(i.color.r, max(i.color.g, i.color.b)));
                half3 hot = lerp(h, half3(1,.98,.91), .75h);
                half3 fringe = h*h;
                float2 p = i.uv.xy * 2 - 1;
                float rr = dot(p,p);
                float soft = 1 - smoothstep(.43, .96, rr);
                half3 rgb;
                float opacity;
                if (_Form < 1.5)
                {
                    // 메시의 각 붓자국에 별도 결을 부여한다. 폭과 발광이 서로 다른 시점에 무너진다.
                    float id = floor(i.uv.x*.5);
                    float t = i.uv.x - 2*id;
                    float flame = step(.5,_Form);
                    float2 baseUV = float2(t*(1.15-.37*flame)-age*.66, p.y*.28) + id*float2(.261,.149);
                    float eddy = flow(baseUV)-.42;
                    float wind = grain(baseUV*1.64 + age*.26)-.53;
                    float drift = (eddy + wind*.71)*(.61 + .1*flame + .55*age);
                    float y = p.y + drift;
                    float detail = grain(baseUV*float2(2.1,6.3) + float2(-age*.76,drift*.32));
                    float fibers = flow(float2(t*.85-age*.48+id*.27,y*1.92+wind*.23));
                    float tear = .37*eddy + (detail-.52)*.54 + (fibers-.4)*.24;
                    float envelope = smoothstep(.0,.12,t)*(1-smoothstep(.65,1,t))*(1-smoothstep(.64,1,abs(p.y)));
                    float width = .35 + .127*flame + .14*(1-t);
                    float dist = width - abs(y) + tear + wind*.31 - age*.54 - .32*age*(1-t);
                    float aa = clamp(fwidth(dist)*.66,.025,.17);
                    float mass = smoothstep(-aa,aa+.04,dist);
                    float molten = smoothstep(.07,.34,dist+wind*.41-.13*t-age*.19);
                    float light = smoothstep(.28,.55,dist+.12*detail-age*.32);
                    float aura = exp2(-3.7*abs(y))*(.18+.73*detail)*(1-age);
                    float flake = smoothstep(.61,.76,detail+.26*eddy)*smoothstep(-.35,0,dist);
                    rgb = (fringe*(.41*mass + aura) + h*(.8*molten + .46*flake) + hot*light*1.28)*envelope;
                    opacity = (.66*mass+.21*flake+.08*aura)*envelope;
                }
                else if (_Form < 2.5)
                {
                    // 퍼지는 연기의 외곽 조명만 먼저 식힌다.
                    float2 uv = i.uv.xy;
                    float n = flow(uv*.9-float2(.07,.21)*age);
                    float m = grain(uv*1.68+float2(.1,-.23)*age);
                    float cloud = sqrt(SAMPLE_TEXTURE2D(_Mask,sampler_Mask,uv+(n-.45)*.12).r);
                    float density = cloud*.88 + (m-.53)*.44 + (n-.46)*.23 - age*.51;
                    float body = smoothstep(.01,.36,density)*soft;
                    float lit = smoothstep(.20,.42,density) * (.72-.26*p.y);
                    float scallop = smoothstep(.10,.19,density)*(1-smoothstep(.18,.32,density));
                    float heat = pow(saturate(1-1.7*age),2.0);
                    rgb = body * (lerp(half3(.039,.021,.027),h*.24,lit) + h*(scallop*.52+lit)*heat);
                    opacity = body*.91;
                }
                else if (_Form < 3.5)
                {
                    float cracks = sqrt(SAMPLE_TEXTURE2D(_Mask,sampler_Mask,i.uv.xy).r);
                    float breakUp = grain(i.uv.xy + float2(.13,-.57)*age);
                    float flash = cracks * smoothstep(.12,.65,breakUp+.21-age*.76) * soft;
                    float blaze = exp2(-rr*21)*(1-age);
                    rgb = (h*flash*1.22+hot*(blaze+.69*flash*flash))*soft;
                    opacity = .23*flash;
                }
                else if (_Form < 4.5)
                {
                    // 불티의 중심은 짧게 남기고 가장자리를 부드럽게 지운다.
                    float2 q = p + float2(.24*p.y*p.y,0);
                    float d = length(q*float2(1.37,1)) + abs(q.x+q.y)*.17;
                    float m = (1-smoothstep(.07,.71,d))*soft;
                    float flicker = .81 + .19*sin(30*age+4*p.y);
                    rgb = (h*(.36*exp2(-5*rr)+m) + hot*m*m*1.7)*soft*flicker;
                    opacity = .54*m;
                }
                else if (_Form < 5.5)
                {
                    // 돌조각의 어두운 면과 불빛이 닿은 단면을 구분한다.
                    float d = max(abs(p.x+.27*p.y)-.49,abs(p.y-.18*p.x)-.68);
                    d = max(d, dot(p,float2(-.8,.67))-.53);
                    float aa = clamp(fwidth(d),.015,.15);
                    float m = 1-smoothstep(-aa,aa,d);
                    float facet = step(p.x+.35*p.y,-.03)*.14+step(.33,p.y)*.17;
                    float rim = smoothstep(-.14,0,d)*saturate(.44+.64*p.y-.53*p.x);
                    rgb = m*(half3(.023,.013,.022)+h*(facet + (1-age)*(rim*1.14+.17*facet)));
                    opacity = m*.96;
                }
                else
                {
                    // 넓은 잔광도 사각형의 끝에 닿기 전에 지운다.
                    rgb = (fringe*.56*exp2(-rr*5)+h*.71*exp2(-rr*14)+hot*exp2(-rr*40))*soft;
                    opacity = 0;
                }
                return half4(rgb*_Light, saturate(opacity))*saturate(i.color.a);
            }
            ENDHLSL
        }
    }
}
