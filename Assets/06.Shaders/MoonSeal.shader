Shader "UPlayGround/Effects/MoonSeal"
{
    Properties
    {
        [HDR] _Silver ("달빛", Color) = (0.46, 0.88, 1.65, 1)
        [HDR] _Iris ("잔광", Color) = (0.38, 0.11, 1.08, 1)
        [HDR] _Gold ("별빛", Color) = (1.65, 1.02, 0.46, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Silver, _Iris, _Gold;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 centerRadius : TEXCOORD0;
                float open : TEXCOORD1;
            };

            // 메시 입자 스트림은 Position, Color, Center 순서다. 정육면체의 꼭짓점으로 투영 반경을 복원한다.
            Varyings Vert(float3 position : POSITION, half4 color : COLOR, float3 center : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                o.positionCS = TransformWorldToHClip(world);
                o.centerRadius = float4(center, length(world - center) * 0.57735027);
                o.open = color.a;
                return o;
            }

            float stroke(float d, float width, float aa)
            {
                return 1 - smoothstep(max(0, width - aa), width + aa, abs(d));
            }

            // 각 구간을 한 조각으로 접어 문양 이음매에서 두께가 바뀌지 않게 한다.
            float2 sector(float r, float angle, float count)
            {
                float a = (frac(angle * count / TWO_PI + .5) - .5) * (TWO_PI / count);
                return r * float2(cos(a), sin(a));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionCS.xy / _ScaledScreenParams.xy;
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 p = (world - i.centerRadius.xyz) / max(.001, i.centerRadius.w);
                float r = length(p.xz);
                float aa = clamp(fwidth(r) * .64, .001, .018);
                // 벽과 인물에 문양이 감기지 않도록 바닥을 향한 투영만 남긴다.
                float3 normal = normalize(cross(ddy(world), ddx(world)));
                float ground = smoothstep(.48, .84, abs(normal.y)) * (1 - smoothstep(.14, .32, abs(p.y)));
                clip(min(1 - r, ground - .01));
                float t = _Time.y;
                float a = atan2(p.z, p.x);
                float orbit = a - .22*t;
                float2 q = sector(r, orbit, 8);
                float2 tip = sector(r, orbit + PI/8, 8);
                float2 inner = sector(r, a + .33*t, 6);
                float pulse = .84 + .16*cos(4*a - 3*t);

                // 외곽은 실제 파열 범위에 맞추고 여덟 초승달 사이를 짧은 금빛 눈금으로 잇는다.
                float arc = smoothstep(.073, .105, abs(q.y));
                float rim = stroke(r-.949,.004,aa) + arc * stroke(r-.892,.006,aa);
                float teeth = smoothstep(.78,.98,cos(96*orbit)) * stroke(r-.923,.011,aa);
                float2 moon = q - float2(.856,0);
                float crescent = (1-smoothstep(.062-aa,.062+aa,length(moon))) *
                    smoothstep(.055-aa,.055+aa,length(moon+float2(.023,.009)));
                float gem = abs(tip.x-.87) + 2.8*abs(tip.y);
                float stars = stroke(gem-.106,.008,clamp(.6*fwidth(gem),aa,.03)) + 1-smoothstep(.037,.055,gem);
                float spark = exp2(-31*length(tip-float2(.87,0))) * pulse;

                // 서로 다른 속도로 도는 꽃잎과 두 겹의 달무리. 발밑 중앙은 비워 둔다.
                float petals = length(float2(q.x-.395, abs(q.y)+.235))-.424;
                float filigree = stroke(petals,.004,aa) * smoothstep(.22,.4,r);
                float lotus = length(float2(inner.x-.34,abs(inner.y)+.128))-.266;
                float bud = stroke(lotus,.006,aa) + .4*stroke(lotus+.028,.003,aa);
                float halo = stroke(r-.594,.007,aa) + .6*stroke(r-.632,.003,aa) + stroke(r-.214,.005,aa);
                float wave = pow(saturate(.5+.5*cos(3*a+2*t-4*r)),5);
                float mist = exp2(-20*abs(r-.595)) + .5*exp2(-32*abs(r-.914)) + .38*exp2(-8*r);
                float opening = 1-smoothstep(i.open*1.2-.16, i.open*1.2, r);
                float flash = exp2(-29*abs(r-i.open*1.2+.07))*(1-i.open);
                half3 light = _Silver.rgb*(rim*.63 + halo*(.47+.65*wave) + bud*.57 + flash);
                light += _Iris.rgb*(mist*(.37+.22*wave) + filigree*.89 + bud*.23 + teeth*.8);
                light += _Gold.rgb*(crescent + stars*.88 + spark + teeth*.36);
                float shade = (1-smoothstep(.86,.98,r)) * (.24+.23*mist);
                float edge = 1-smoothstep(.97,1,r);
                return half4(light, saturate(shade + .42*(rim + halo + filigree + bud))) * (ground*opening*edge);
            }
            ENDHLSL
        }
    }
}
