Shader "UPlayground/Character/Porcelain"
{
    Properties
    {
        [MainTexture] _BaseMap ("기존 채색", 2D) = "white" {}
        [MainColor] _BaseColor ("기본색", Color) = (1,1,1,1)
        [KeywordEnum(Face,Eye,Hair,Neck,Ink)] _Part ("부위", Float) = 0
        _ShadowColor ("그늘색", Color) = (.86,.76,.82,1)
        _IrisColor ("홍채 빛", Color) = (.91,.27,.32,1)
        [Toggle(_IRIS_MAP)] _UseIrisMap ("기존 채색에 홍채 맵 사용", Float) = 0
        _LipColor ("입술색", Color) = (.69,.33,.37,1)
        _Lips ("입술 중심 X·Y, 반폭, 선 반폭 (mm)", Vector) = (0,1224.88,11.38,.326)
        _Nose ("코끝 중심 X·Y, 반폭, 높이 (mm)", Vector) = (0,1247.38,5.35,8.4)
        _Cheek ("볼 중심 X·Y, 폭, 높이 (mm)", Vector) = (39,1257,19,10)
        _Jaw ("턱 그늘 기준점, 기울기, 반음영 폭, 깊이 (mm)", Vector) = (1180,.77,2.6,10)
        _Contour ("윤곽선 굵기 (mm)", Range(0,.8)) = .48
        _InkColor ("윤곽선 색", Color) = (.373,.216,.277,1)
        _Gloss ("광택", Range(0,2)) = 1
        _Blush ("혈색", Range(0,2)) = 1
        _Bounce ("반사광", Range(0,1)) = .55
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("컬링", Float) = 2
        [HideInInspector] _SrcBlend ("원본 혼합", Float) = 1
        [HideInInspector] _DstBlend ("대상 혼합", Float) = 0
        [HideInInspector] _ActorCameraVisibility ("카메라 가시도", Float) = 1
        [HideInInspector] _DitherTex ("디더", 2D) = "white" {}
        [Toggle] _UseActorDissolve ("사망 디졸브", Float) = 1
        [HDR] _ActorDissolveEdgeColor ("디졸브 경계색", Color) = (1.3,.83,.42,1)
        [HideInInspector] _ActorDissolve ("디졸브", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_DitherTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _ShadowColor, _LipColor, _IrisColor;
            float4 _Lips, _Nose, _Cheek, _Jaw;
            float4 _ActorDissolve, _ActorDissolveEdgeColor, _DitherTex_TexelSize;
            float _Part, _Cull, _UseActorDissolve, _ActorCameraVisibility;
            float4 _InkColor;
            float _Gloss, _Blush, _Bounce, _SrcBlend, _DstBlend, _Contour;
        CBUFFER_END
        #include "CharacterSilkFade.hlsl"

        struct Input
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            float3 restXY : TEXCOORD1;
            float4 tangent : TANGENT;
            float2 depthPart : TEXCOORD2;
            half4 paint : COLOR;
        };
        struct Interp
        {
            float4 pos : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float4 rest : TEXCOORD3;
            half4 paint : COLOR;
            half fog : TEXCOORD4;
            half side : TEXCOORD5;
        };
        Interp Vert(Input v)
        {
            Interp o;
            o.world = TransformObjectToWorld(v.vertex.xyz);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.side = 0;
            #if defined(_PART_FACE)
                float nx = v.restXY.z;
                float3 right = TransformObjectToWorldDir(v.tangent.xyz)*sqrt(saturate(1-nx*nx))+o.normal*nx;
                o.side = dot(right,GetWorldSpaceNormalizeViewDir(o.world));
            #endif
            if (_Part > 3.5)
            {
                // 턱 밑과 볼의 경계가 사선에서 끊기지 않도록 윤곽용 면이 만나는 지점까지 두께를 유지한다.
                float jaw = max(1-smoothstep(1217,1221,v.restXY.y),smoothstep(30,33,abs(v.restXY.x)));
                jaw *= (1-smoothstep(1250,1270,v.restXY.y))*smoothstep(22,31,v.depthPart.x);
                o.world += o.normal*(.001*_Contour*jaw);
            }
            o.pos = TransformWorldToHClip(o.world);
            o.uv = v.uv;
            o.rest = float4(v.restXY.xy,v.depthPart);
            o.paint = v.paint;
            o.fog = ComputeFogFactor(o.pos.z);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "PortraitForward"
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma shader_feature_local _PART_FACE _PART_EYE _PART_HAIR _PART_NECK _PART_INK
            #pragma shader_feature_local_fragment _IRIS_MAP
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "CharacterPorcelain.hlsl"
            #include "Assets/06.Shaders/PlayerLowLight.hlsl"

            half4 Frag(Interp i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                ClipCameraFade(i.pos.xy);
                half edge = ClipDeathDissolve(i.world);
                #if defined(_PART_INK)
                    return half4(MixFog(_InkColor.rgb+edge*_ActorDissolveEdgeColor.rgb,i.fog),1);
                #endif
                half3 normal = SafeNormalize(i.normal)*IS_FRONT_VFACE(front,1,-1);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sc = ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 sc = TransformWorldToShadowCoord(i.world);
                #endif
                Light key = GetMainLight(sc);
                #if defined(_PART_EYE) || defined(_PART_HAIR)
                    key.direction = PlayerKeyDirection(key.direction);
                #endif
                half nl = dot(normal,key.direction);
                half nv = saturate(dot(normal,view));
                half3 add = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for(uint lightIndex=0; lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light lamp = GetAdditionalLight(lightIndex,i.world);
                            add += lamp.color*lamp.distanceAttenuation*saturate(dot(normal,lamp.direction));
                        }
                    #endif
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
                        Light lamp = GetAdditionalLight(lightIndex,i.world);
                        add += lamp.color*lamp.distanceAttenuation*saturate(dot(normal,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                half3 direct = key.color*key.distanceAttenuation*lerp(.53,1,key.shadowAttenuation);
                half3 sh = max(0,SampleSH(normal));
                half3 signal = sh*.69+direct*.92+add*.45;
                half3 light = lerp(clamp(signal,.17,1.15),1,_Bounce);
                half band = smoothstep(-.44,.19,nl);
                half transparency = 1;
                #if defined(_PART_EYE)
                    half3 pigment = GlassEye(i.uv,view,key.direction);
                    half3 color = PlayerEye(pigment*light,pigment,PlayerDim(key.color*key.distanceAttenuation,sh));
                #elif defined(_PART_HAIR)
                    half3 pigment = SilkHair(i,normal,nv,nl,view,key.direction,transparency);
                    half3 color = PlayerFabric(pigment*light,pigment,PlayerDim(key.color*key.distanceAttenuation,sh),nl,nv,1);
                #elif defined(_PART_NECK)
                    half3 color = NeckShadow(i,nv,band)*light;
                #else
                    half3 color = SoftSkin(i,nv,band)*light;
                #endif
                color = color*_BaseColor.rgb + edge*_ActorDissolveEdgeColor.rgb;
                return half4(MixFog(color,i.fog),transparency);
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
            half4 Depth(Interp i):SV_Target
            {
                ClipCameraFade(i.pos.xy);
                ClipDeathDissolve(i.world);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 DepthNormals(Interp i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                ClipCameraFade(i.pos.xy);
                ClipDeathDissolve(i.world);
                half3 n = NormalizeNormalPerPixel(i.normal)*IS_FRONT_VFACE(front,1,-1);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowDepth
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Interp ShadowVert(Input v)
            {
                Interp o = Vert(v);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition-o.world);
                #else
                    float3 l = _LightDirection;
                #endif
                o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,l)));
                return o;
            }
            half4 ShadowDepth(Interp i):SV_Target
            {
                ClipDeathDissolve(i.world);
                return 0;
            }
            ENDHLSL
        }
    }
}
