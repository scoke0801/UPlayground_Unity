Shader "UPlayGround/FX/PartyFinale"
{
    Properties
    {
        [Enum(Strike,0,Cross,1,Wave,2,Shard,3)] _Layer ("형상", Float) = 0
        [HDR] _Azure ("검광", Color) = (0.065,0.78,1.32,1)
        [HDR] _Gold ("날 끝", Color) = (1.7,0.75,0.14,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+9" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Azure, _Gold;
                float _Layer;
            CBUFFER_END
            struct Input { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            Vary Vert(Input v)
            {
                Vary o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv * 2 - 1;
                o.color = v.color;
                return o;
            }

            // 날 끝은 가늘게 뽑고 어두운 외곽과 한쪽으로 갈라진 잔상을 남긴다.
            float4 Blade(float2 p, float2 axis, float3 hue, float t)
            {
                float x = dot(p,axis);
                float y = dot(p,float2(-axis.y,axis.x)) + .073*x*x;
                float width = max(.001, (.062-.057*t)*saturate(1-abs(x)));
                float aa = max(.002, fwidth(y));
                float edge = abs(y-width*.42) / (width+aa);
                float core = 1-smoothstep(.04,.22,edge);
                float grain = sin(83*x+3*sin(19*x))+sin(172*x);
                float ink = 1-smoothstep(.7,1.2,abs(y)/(width*(1+.16*grain)+aa));
                float trail = exp2(-abs(y + width*1.42 + .042*x)*240);
                float tip = 1-smoothstep(.44,.98,abs(x));
                float3 light = core*1.25 + hue*(exp2(-edge*5)*1.5 + trail*.58 + exp2(-abs(y)*32)*.14);
                return float4(light,ink*.98)*tip;
            }

            half4 Frag(Vary i):SV_Target
            {
                // 입자 알파를 실시간 수명으로 사용해 전투 감속 중에도 같은 박자로 진행한다.
                float t = 1-i.color.a;
                float2 p = i.uv;
                float r = length(p);
                float3 blue = lerp(_Azure.rgb,float3(.32,.44,.54),.76);
                float3 gold = lerp(_Gold.rgb,float3(.96,.68,.38),.68);
                if (_Layer > 2.5)
                {
                    float shard = 1-smoothstep(.54,1,abs(p.x)*3.8+abs(p.y));
                    return half4(lerp(gold,blue,i.color.r)*1.6,.65)*shard*(1-t*t);
                }
                float a = atan2(p.y,p.x+.00001);
                if (_Layer > 1.5)
                {
                    float grit = sin(17*a+sin(39*a))+sin(61*a)+.52*sin(123*a);
                    float d = r - (.12+.74*(1-pow(1-t,4)))+.029*grit;
                    float wave = exp2(-abs(d)*95);
                    float echo = exp2(-abs(d+.095+.03*sin(7*a+9*t))*95);
                    float arcs = smoothstep(-.36,.6,sin(a*5-3*t)+.63*cos(a*13)+grit*.3);
                    float band = exp2(-abs(d+.056)*14);
                    return half4((blue*wave+gold*echo*.5)*arcs+band*.06,band*(.58+.12*grit))
                        * (1-smoothstep(.14,1,t))*(1-smoothstep(.96,1,r));
                }
                if (_Layer < .5)
                {
                    float3 hue = lerp(blue,i.color.rgb,.83);
                    float4 slash = Blade(p,float2(.84,.543),hue,t);
                    slash.rgb += (hue+1)*exp2(-r*13)*(1-t);
                    return slash*(1-smoothstep(.12,1,t));
                }
                // 같은 폭의 대칭 문양 대신 주 참격을 따라 뒤늦게 갈라지는 짧은 절단면을 겹친다.
                float4 cut = Blade(p,float2(.941,.338),blue,t);
                float4 reverse = Blade(p*1.25,float2(.55,-.835),gold,t);
                cut += reverse*(1-smoothstep(.12,.57,t));
                cut += Blade(p+float2(.18,.036+t*.085),float2(.968,.251),blue,t)*.53;
                float rays = pow(saturate(.5+.5*sin(31*a+3*sin(13*a))),18);
                float flare = exp2(-r*15)+.22*exp2(-abs(p.y)*125)*saturate(1-abs(p.x));
                cut.rgb += (gold+.65)*flare*1.3*(1-smoothstep(.02,.31,t));
                cut.rgb += gold*rays*exp2(-r*4)*(1-t);
                cut.a = saturate(cut.a + exp2(-r*4)*.8);
                return cut*(1-smoothstep(.14,.92,t))*(1-smoothstep(.88,1,r));
            }
            ENDHLSL
        }
    }
}
