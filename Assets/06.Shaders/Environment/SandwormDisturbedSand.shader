Shader "UPlayGround/Environment/Sandworm Disturbed Sand"
{
    Properties
    {
        _BaseMap ("사구 모래", 2D) = "white" {}
        [Normal] _BumpMap ("모래결 노멀", 2D) = "bump" {}
        _MetersPerTile ("텍스처 폭(m)", Float) = 5
        _BumpScale ("모래결 깊이", Range(0, 1)) = 0.38
        [Enum(Travel,0,Breach,1,Grains,2)] _SandMotion ("움직임", Float) = 0
        _Lift ("융기 높이(m)", Float) = 0.4
        [HideInInspector] _UseActorDissolve ("표면 디졸브", Float) = 1
        [HideInInspector] _ActorDissolve ("진행도와 높이", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" "DisableBatching"="True" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Resources/Rendering/ActorSurfaceClip.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float _MetersPerTile, _BumpScale, _SandMotion, _Lift;
                float4 _ActorDissolve;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 uv : TEXCOORD0; // 입 둘레 메시는 UV.z에 입자의 정규화 수명을 받는다.
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half furrow : TEXCOORD2;
                half fog : TEXCOORD3;
                float3 baseWS : TEXCOORD4;
                float2 bankProfile : TEXCOORD5;
                half edgeCoverage : TEXCOORD6;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float furrow = 0;
                o.baseWS = world;
                o.bankProfile = float2(v.uv.y, 0);
                o.edgeCoverage = 1;
                if (_SandMotion < 0.5)
                {
                    float phase = v.uv.y * 14 - _Time.y * 5;
                    float weight = saturate(v.positionOS.y * 3);
                    float swell = sin(phase) * 0.7 + sin(phase * 1.9 + v.uv.x * 12) * 0.3;
                    world += n * (swell * weight * _Lift);
                    furrow = weight * swell;
                    o.edgeCoverage = smoothstep(-0.015,0.13,v.positionOS.y + swell*weight*_Lift);
                }
                else if (_SandMotion < 1.5)
                {
                    float a = v.uv.x * TWO_PI;
                    float age = saturate(v.uv.z);
                    float irregular = sin(3*a + 0.9)*0.45 + sin(7*a - 0.4)*0.35 + cos(13*a)*0.20;
                    float advance = smoothstep(0.21, 0.39, age);
                    float ridge = 0.38 + irregular * 0.065 + advance * 0.23;
                    float width = 4.9 - advance;
                    float distance = (v.uv.y - ridge) * width;
                    float bank = exp2(-distance*distance);
                    float slip = sin(5*a + age*16 + v.uv.y*8) * 0.10 + 0.9;
                    float swell = smoothstep(0, 0.085, age) * (1-smoothstep(0.38, 0.63, age));
                    float sink = smoothstep(0.82, 0.90, age) * (1-smoothstep(0.90, 1, age));
                    float refill = (v.uv.y - (0.58 - sink*0.21 + irregular*0.08)) * 6;
                    float lobes = 0.87 + 0.20*sin(4*a+irregular*3.2) + 0.12*cos(9*a+age*4);
                    float settle = 0.42*exp2(-refill*refill)*sink;
                    furrow = (bank*swell*slip + settle) * lobes;
                    o.bankProfile.y = -1.3863*_Lift*lobes*(width*distance*bank*swell*slip + 6*refill*settle);
                    world += n * (_Lift * furrow);
                    o.edgeCoverage = smoothstep(0.035,0.16,_Lift * furrow);
                }
                o.positionWS = world;
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = n;
                o.furrow = furrow;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            void ClipLooseEdge(Varyings i)
            {
                float alpha;
                ActorSurfaceClip_float(i.positionWS, _ActorDissolve, alpha);
                clip(alpha - 0.5);
                // 지면과 만나는 가장자리를 월드 좌표의 고정된 모래알 단위로 흩뜨린다.
                float3 h = frac(floor(i.positionWS.xzx*82)*0.1031);
                h += dot(h, h.yzx+33.33);
                clip(i.edgeCoverage - frac((h.x+h.y)*h.z));
            }
            half3 SandNormal(Varyings i)
            {
                float3 n = normalize(i.normalWS);
                if (_SandMotion > 0.5 && _SandMotion < 1.5)
                {
                    float3 dx = ddx(i.baseWS), dy = ddy(i.baseWS);
                    float3 u = cross(dy,n), v = cross(n,dx);
                    float area = dot(dx,u);
                    if (abs(area) > 1e-9)
                        n = normalize(n - (u*ddx(i.bankProfile.x) + v*ddy(i.bankProfile.x))*(i.bankProfile.y/area));
                }
                return n;
            }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings i) : SV_Target
            {
                ClipLooseEdge(i);
                float2 uv = i.positionWS.xz / max(_MetersPerTile, 0.01);
                half3 sand = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half3 grain = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                half3 n = normalize(SandNormal(i) + half3(grain.x, 0, grain.y));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = SampleSH(n) + sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 color = sand * light * (1 - 0.09 * saturate(i.furrow));
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 DepthNormals(Varyings i) : SV_Target
            {
                ClipLooseEdge(i);
                float3 normal = SandNormal(i);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(normal)*0.5+0.5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(Varyings i) : SV_Target { ClipLooseEdge(i); return i.positionCS.z; }
            ENDHLSL
        }
    }
}
