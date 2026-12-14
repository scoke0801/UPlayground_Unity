Shader "UPlayGround/Environment/Glacier Ice"
{
    Properties
    {
        _Inclusions ("내부 균열과 기포", 2D) = "gray" {}
        _Core ("깊은 얼음", Color) = (0.12,0.38,0.62,1)
        _Edge ("빛이 스미는 얼음", Color) = (0.72,0.92,1,1)
        _Depth ("내부층 깊이 (m)", Range(0,3)) = 1.2
        _Grain ("균열 간격 (m)", Range(1,30)) = 14
        _Roughness ("표면 거칠기", Range(0.04,0.7)) = 0.16
        _Frost ("서리", Range(0,1)) = 0.22
        _BaseMap ("석재 바탕", 2D) = "white" {}
        _Stone ("석재 노출량", Range(0,1)) = 0
        _CrystalClarity ("결정 내부 대비", Range(0,1)) = 0
        [Toggle(_ICE_RELIEF)] _IceRelief ("빙면 요철 사용", Float) = 0
        [Normal][NoScaleOffset] _BumpMap ("빙면 노멀", 2D) = "bump" {}
        _BumpScale ("빙면 기울기", Range(0,2)) = 1
        [NoScaleOffset] _ParallaxMap ("절단면 높이", 2D) = "gray" {}
        _Parallax ("빙면 깊이", Range(0,.03)) = .006
        _IceBase ("광맥 기준 고도 (m)", Float) = 229
        _IceRise ("서리층까지 높이 (m)", Float) = 44
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // GPU Resident Drawer가 사용하는 모든 패스에서 머티리얼 버퍼 배치를 공유한다.
        CBUFFER_START(UnityPerMaterial)
            float4 _Core, _Edge, _BaseMap_ST;
            float _Depth, _Grain, _Roughness, _Frost, _Stone;
            float _IceBase, _IceRise, _Cull;
            float _CrystalClarity;
            float _IceRelief, _BumpScale, _Parallax;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "GlacierForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ICE_RELIEF
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Inclusions); SAMPLER(sampler_Inclusions);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            #if defined(_ICE_RELIEF)
                #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"
                TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
                TEXTURE2D(_ParallaxMap); SAMPLER(sampler_ParallaxMap);
            #endif
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                #if defined(_ICE_RELIEF)
                    float4 tangentOS : TANGENT;
                #endif
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 shadow : TEXCOORD4;
                #if defined(_ICE_RELIEF)
                    half4 tangent : TEXCOORD5;
                #endif
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS);
                o.positionCS = p.positionCS;
                o.world = p.positionWS;
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_ICE_RELIEF)
                    o.tangent = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.shadow = GetShadowCoord(p);
                return o;
            }
            // 서로 기운 두 단면을 통과시키면 아치와 부벽의 UV 경계에서도 광맥이 이어진다.
            float2 SectionUV(float3 p)
            {
                return float2(dot(p,float3(.86,.13,.47)),dot(p,float3(-.21,.94,.26))) / _Grain;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_ICE_RELIEF)
                    // 절단면 높이로 표면 UV를 옮기고 같은 위치의 노멀로 굴절과 반사를 함께 보정한다.
                    float3 t = SafeNormalize(i.tangent.xyz - n * dot(n, i.tangent.xyz));
                    float3 b = cross(n, t) * i.tangent.w;
                    half3 viewTS = half3(dot(v,t), dot(v,b), max(.05, dot(v,n)));
                    i.uv += ParallaxMapping(TEXTURE2D_ARGS(_ParallaxMap, sampler_ParallaxMap), viewTS, _Parallax, i.uv);
                    half3 detail = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                    n = normalize(t * detail.x + b * detail.y + n * detail.z);
                #endif
                float3 ray = refract(-v,n,1.0/1.31);
                float2 shallowUV = SectionUV(i.world + ray * _Depth * .24);
                float2 deepUV = SectionUV(i.world + ray * _Depth * 1.8);
                deepUV = float2(deepUV.y,-deepUV.x)*.57 + float2(.28,.74);
                half shallow = SAMPLE_TEXTURE2D(_Inclusions,sampler_Inclusions,shallowUV).g;
                half deep = SAMPLE_TEXTURE2D(_Inclusions,sampler_Inclusions,deepUV).g;
                half veins = smoothstep(.44,.82,shallow);
                half facing = saturate(dot(n,v));
                half rim = pow(1-facing,3);
                half frost = saturate(_Frost * (.24 + .85*saturate(n.y)) + veins*.13);
                // 균열층보다 얕은 표면 요철에서만 반사 방향을 꺾는다.
                half skin = SAMPLE_TEXTURE2D(_Inclusions,sampler_Inclusions,SectionUV(i.world)).g;
                float3 dx = ddx(i.world), dy = ddy(i.world);
                float3 tx = cross(dy,n), ty = cross(n,dx);
                float det = dot(dx,tx);
                float3 slope = (tx*ddx(skin)+ty*ddy(skin))*sign(det)/max(abs(det),1e-7);
                float3 polish = normalize(n-clamp(slope,-1,1)*.13);
                #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                #else
                    Light sun = GetMainLight(i.shadow);
                #endif
                half facingSun = saturate(dot(n,sun.direction));
                half sunlit = sun.shadowAttenuation;
                half elevation = saturate((i.world.y-_IceBase)/max(_IceRise,.1));
                half scattering = saturate(.015 + deep*.24 + elevation*.41 + rim*.42 + frost*.37 + veins*.24);
                half3 body = lerp(_Core.rgb,_Edge.rgb,scattering);
                half3 stone = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                body = lerp(body,body*(.35+stone*1.5),_Stone);
                // 빙하 절단면의 밝은 균열과 안쪽 기포층을 서로 다른 깊이에서 읽는다.
                half fracture = smoothstep(.25, .49, shallow);
                half ripple = smoothstep(.19, .36, deep);
                half facets = saturate(.05 + .58 * fracture + .32 * ripple + .42 * rim + .16 * n.y);
                body = lerp(body, lerp(_Core.rgb, _Edge.rgb, facets), _CrystalClarity);
                half3 ambient = max(SampleSH(n),half3(.12,.16,.19));
                half3 color = body * (ambient + sun.color*(.12 + .72*facingSun)*sunlit);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    inputData.positionWS = i.world;
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light lamp = GetAdditionalLight(lightIndex,i.world);
                        color += body*lamp.color*lamp.distanceAttenuation*saturate(dot(n,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                // 얼음 안에서 산란한 빛과 표면에서 반사된 빛의 방향을 분리한다.
                half transmission = pow(saturate(dot(-v,sun.direction)),3);
                color += body*(.20 + .46*transmission*sunlit + veins*.12);
                half roughness = saturate(_Roughness + frost*.23);
                half3 reflection = GlossyEnvironmentReflection(reflect(-v,polish),i.world,roughness,1,GetNormalizedScreenSpaceUV(i.positionCS));
                half fresnel = .018 + .982*pow(1-facing,5);
                color = lerp(color,reflection,fresnel*.86);
                half highlight = pow(saturate(dot(polish,SafeNormalize(v+sun.direction))),lerp(230,22,roughness));
                color += highlight*sun.color*sunlit*(1-roughness)*.78;
                half glint = smoothstep(.37, .62, skin) + .55 * fracture * ripple;
                color += _CrystalClarity * _Edge.rgb * (.16 * ripple + .7 * glint + .42 * rim);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
