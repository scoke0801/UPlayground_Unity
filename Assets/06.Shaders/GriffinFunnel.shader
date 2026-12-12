Shader "UPlayGround/Effects/Griffin Funnel"
{
    Properties
    {
        _Flow ("난류", 2D) = "gray" {}
        _Shadow ("먼지 그늘", Color) = (.23,.29,.31,1)
        _Mist ("공기 중 먼지", Color) = (.68,.75,.72,1)
        _Crest ("바람 능선", Color) = (.88,.92,.85,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Flow);
            SAMPLER(sampler_Flow);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shadow, _Mist, _Crest;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half2 FlowAt(float angle, float h, float t)
            {
                float2 uv = float2(angle-t*.64-h*.36,h*2.45-t*.42);
                half billow = sqrt(saturate(SAMPLE_TEXTURE2D_LOD(_Flow,sampler_Flow,uv,0).r));
                half fleck = SAMPLE_TEXTURE2D_LOD(_Flow,sampler_Flow,uv*float2(2,3.2)+billow*.16,0).r;
                return half2(billow,fleck);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                // 메시의 UV 두 번째 줄은 몸통에서 풀려 나가는 짧은 바람 자국이다.
                if (i.uv.y > 1.5)
                {
                    float v = i.uv.y - 2;
                    half grain = SAMPLE_TEXTURE2D(_Flow,sampler_Flow,float2(i.uv.x*.8-t*.32,v*2)).r;
                    half ends = saturate(4*i.uv.x)*saturate(3*(1-i.uv.x));
                    half brush = saturate(1-abs(v*2-1)+grain*.65-.22)*ends;
                    return half4(MixFog(lerp(_Mist.rgb,_Crest.rgb,grain),i.fog),brush*i.color.a*.84);
                }
                float h = i.uv.y;
                float x = i.uv.x*2-1;
                float bend = .09*sin(6*h+t*1.9)*h + .07*sin(12*h-t*2.3)*h;
                x -= bend;
                float foot = exp(-h*14);
                float radius = .105 + .48*pow(h,1.12) + .17*h*h + .16*foot;
                float coreWidth = .46*radius;
                clip(radius*1.65+.10-abs(x));
                float3 sum = 0;
                float opacity = 0;
                // 시선 방향의 먼지를 앞에서부터 누적한다. 먼 쪽의 바람도 비치되 중심에는 질량이 남는다.
                [unroll] for(int j=0;j<8;j++)
                {
                    float z = (1-(j+.5)*.25)*radius*1.36;
                    float angle = atan2(z,x)*.159155;
                    // 축의 양쪽 기류를 이어 깊이 표본이 중앙 한 줄에 포개지는 자국을 없앤다.
                    half2 flow;
                    if (abs(x)<coreWidth)
                    {
                        float left = atan2(z,-coreWidth)*.159155;
                        float right = atan2(z,coreWidth)*.159155;
                        float across = smoothstep(-coreWidth,coreWidth,x);
                        flow = lerp(FlowAt(left,h,t),FlowAt(right,h,t),across);
                        // 바깥 기류의 기울기까지 부드럽게 연결한다.
                        float shoulder = smoothstep(.64,1,abs(x)/coreWidth);
                        flow = lerp(flow,FlowAt(angle,h,t),shoulder);
                    }
                    else flow = FlowAt(angle,h,t);
                    half billow = flow.x;
                    half fleck = flow.y;
                    float rim = radius*(.91+.27*billow+.13*sin(31*h+angle*6.283-t*4));
                    float thickness = saturate((rim-length(float2(x,z)))/(.09+.15*h)+billow*.55);
                    float cap = smoothstep(0,.043,h)*(1-smoothstep(.75+.13*billow,1,h));
                    float mass = thickness*cap*(.27+.44*billow);
                    half light = saturate(.30+.72*billow+.20*fleck+.20*z/(radius+.01)-.19*x/(radius+.01));
                    half3 dust = lerp(_Shadow.rgb,_Mist.rgb,light);
                    dust = lerp(dust,_Crest.rgb,smoothstep(.63,.96,light)*.45);
                    sum += (1-opacity)*mass*dust;
                    opacity += (1-opacity)*mass;
                }
                return half4(MixFog(sum/max(.001,opacity),i.fog),opacity*i.color.a*_Mist.a);
            }
            ENDHLSL
        }
    }
}
