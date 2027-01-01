Shader "UPlayGround/Trials/EclipseSteel"
{
    SubShader
    {
        Tags { "Queue"="Transparent-35" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 position : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                float region : TEXCOORD3;
            };

            float4 _Pulse;

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(input.position);
                o.position = input.position;
                o.normal = input.normal;
                o.view = TransformWorldToObject(GetCameraPositionWS()) - input.position;
                // Blender의 재료별 UV 띠. 경계를 공유하는 점은 저작 단계에서 분리한다.
                o.region = input.uv.x * 8;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float z = i.position.z;
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half3 reflected = reflect(-v, n);
                half rim = 1 - saturate(dot(v, n));
                half key = saturate(dot(n, half3(-.55, 0, -.68)) + abs(n.y)*.52 + .17);
                half streak = saturate(1 - abs(reflected.x*.8 + reflected.z*.56 - .32)*3);
                half glint = streak*streak + rim*rim*.28;
                half shine = saturate(1 - abs(z*.91 + reflected.x*.26 + reflected.z*.35 - .87)*3);
                half travel = saturate(1 - abs(z - frac(_Pulse.x*.72)*2.9 + .7)*5);
                half power = .47 + .17*sin(_Pulse.x*7 - z*3) + .36*_Pulse.y;
                half3 violet = half3(.48, .10, 1.15);
                half3 color;
                float r = floor(i.region);
                if (r == 3 || r == 6)
                {
                    // 자수정의 각 면과 칼날 홈은 같은 박자로 빛난다.
                    half facet = .24 + .63*key + .39*glint;
                    color = r == 6 ? half3(.19,.014,.46)*facet + violet*(glint*.40 + power*.14)
                                   : violet*(.74 + power)*facet + half3(.56,.32,.60)*power*facet;
                    // 중심 보석 안에만 작은 광점을 남겨 먼 거리에서도 가드 위치를 읽게 한다.
                    half spark = saturate(1 - length(float2(i.position.x*29, (z-.057)*17)));
                    color += half3(1.05,.67,1.18)*spark*spark*(.5 + power);
                    color += violet*(travel*travel*.75 + .3*_Pulse.y);
                }
                else
                {
                    half3 metal = r == 1 ? half3(.53,.64,.93) :
                                  r == 2 ? half3(.85,.50,.19) :
                                  r == 4 ? half3(.102,.104,.198) :
                                  r == 5 ? half3(.047,.025,.059) :
                                  r == 7 ? half3(.006,.003,.016) : half3(.026,.021,.056);
                    half polish = r == 1 || r == 2 ? .4 : r == 4 ? .17 : r == 0 ? .079 : r == 5 ? .039 : .012;
                    color = metal*(.44 + .64*key + .24*shine);
                    color += polish*(glint + .32*shine*shine)*half3(.83,.86,1);
                    color += violet*(.12 + polish)*(.32*rim*rim + .42*travel*travel + .26*_Pulse.y);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
