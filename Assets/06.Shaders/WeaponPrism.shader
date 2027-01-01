Shader "UPlayGround/Effects/WeaponPrism"
{
    Properties
    {
        [Enum(Strike,1,Shard,2,Glint,3,Mist,4,Wake,5)] _Form ("형태", Float) = 1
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            // 입자별 수명은 UV 다음에 둔다. 타격의 검광에는 기존 UV와 색상만 쓴다.
            Varyings Vert(float3 position : POSITION, float3 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.uv = uv;
                o.color = color;
                return o;
            }

            float edge(float d, float w)
            {
                float aa = clamp(fwidth(d)*.62,.002,.2);
                return (1-smoothstep(max(0,w-aa),w+aa,abs(d)))*saturate(1.7*w/aa);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy*2-1;
                half3 hue = i.color.rgb / max(.002,max(i.color.r,max(i.color.g,i.color.b)));
                half3 light = lerp(hue,half3(1,.98,.93),.84);
                half3 shade = hue*hue;
                float age = i.uv.z;
                half3 rgb;
                float alpha;

                if (_Form < 1.5)
                {
                    // 강한 베기는 뾰족한 날 뒤로 잘린 먹선이 짧게 남는다.
                    float t = i.uv.x;
                    float width = saturate(min(t*1.6,(1-t)*3.1));
                    float d = p.y-.14*p.x;
                    float v = d/max(.03,width);
                    float phase = v*34+11*t+sin(12*v-6*t)*2;
                    float fibers = .5+(.31*sin(phase)+.19*sin(phase*2.3))*(1-smoothstep(1,5,fwidth(phase)));
                    float blade = (1-smoothstep(.20,.27,abs(v+.12))) * smoothstep(.05,.38,t+.23*fibers);
                    float chips = edge(d+.52-.55*t,.048*width)*smoothstep(.09,.32,t)*(1-smoothstep(.45,.81,t))
                                + edge(d-.32+.23*t,.025*width)*(1-smoothstep(.52,.94,t));
                    float flash = edge(d,.036*width);
                    float gleam = exp2(-13*abs(d))*width;
                    rgb = shade*blade*(.12+.67*fibers) + hue*(chips+.67*gleam) + light*(1.45*flash+.28*blade);
                    alpha = saturate(.84*blade+.45*chips+flash);
                    float taper = smoothstep(0,.24,width);
                    rgb *= taper; alpha *= taper;
                }
                else if (_Form < 2.5)
                {
                    // 한 장씩 다른 속도로 날아가는 비대칭 결정. 능선과 안쪽 반사면을 분리한다.
                    float y = p.y;
                    float x = p.x + .28*y - .19*y*y;
                    float spine = x+.11*(1-abs(y));
                    float wedge = min(.43*(1-y), .57*(1+y));
                    float cut = max(x-.85*wedge,-x-.56*wedge);
                    float aa = clamp(fwidth(cut)*.6,.008,.24);
                    float body = 1-smoothstep(-aa,aa,cut);
                    float facet = smoothstep(-.06,.02,spine);
                    float tip = smoothstep(.07,.84,y+.3*x);
                    float refract = edge(spine,.042) + edge(y-1.21*x+.16,.05)*.48;
                    float rim = edge(cut,.034) * smoothstep(-.4,.48,y-2*x);
                    float flicker = .54+.46*sin(12*age+2.5*y);
                    half3 inner = lerp(shade*.19,hue*(.46+.42*flicker),facet);
                    float fade = smoothstep(-1,-.34,y)*(1-smoothstep(.78,1,y));
                    rgb = (inner+light*(.42*refract+.65*tip))*body;
                    rgb += (light*.55+hue*.17)*rim + hue*.24*exp2(-6*abs(cut));
                    rgb *= fade;
                    alpha = saturate(.88*body+.2*rim)*fade;
                }
                else if (_Form < 3.5)
                {
                    // 빛점은 번갈아 짧게 반짝이고 십자 끝은 빠르게 사라진다.
                    float2 q = abs(p);
                    float r = min(5.3*q.x+q.y,1.47*q.x+7*q.y);
                    float star = saturate(1-r);
                    float flash = exp2(-12*length(q));
                    rgb = (1.4*light*star + 2*hue*flash)*(.67+.33*cos(14*age));
                    alpha = saturate(star+flash);
                }
                else if (_Form < 4.5)
                {
                    // 잔상에만 낮게 깔리는 안개. 가장자리부터 조각나며 걷힌다.
                    float2 q = p + .13*sin(p.yx*5 + float2(4,-6)*age);
                    float f = sin(q.x*7+q.y*4)*sin(q.y*9-age*3);
                    float d = length(q)+.14*f + .36*age;
                    float mask = (1-smoothstep(.15,.91,d))*(1-smoothstep(.7,1,dot(p,p)));
                    rgb = (shade*.26 + hue*.24*edge(d-.52,.17))*mask;
                    alpha = mask*.68;
                }
                else
                {
                    // 수명이 짧은 개별 파편의 이동 경로만 좁게 빛낸다.
                    float thread = exp2(-4*abs(p.y))*(1-smoothstep(.5,1,abs(p.y)));
                    rgb = hue*thread*.75;
                    alpha = thread*.32;
                }
                return half4(rgb*_Light,alpha)*i.color.a;
            }
            ENDHLSL
        }
    }
}
