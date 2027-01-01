Shader "UPlayground/Character/Player Skin"
{
    Properties
    {
        [Header(Complexion)]
        _SkinTone("피부 기본색",Color)=(.949,.813,.78,1)
        _Brightness("명도",Range(.65,1.35))=1
        _Saturation("채도",Range(0,1.6))=1
        _Warmth("색온도",Range(-1,1))=0
        _BloodColor("혈색",Color)=(1,.57,.55,1)
        _Blood("혈색 강도",Range(0,.4))=.045
        _Blush("홍조",Range(0,.5))=.14
        [Header(Lighting)]
        _ShadowColor("그늘색",Color)=(.85,.74,.8,1)
        _ShadowStrength("음영 강도",Range(0,1))=.65
        _Softness("음영 경계",Range(.05,.8))=.32
        _Ambient("환경광",Range(0,1.5))=.58
        _Direct("직접광",Range(0,1.5))=.74
        _LightFloor("피부 암부 보정 (권장 0.60~0.72)",Range(0,1))=.67
        _Bounce("암부 보존",Range(0,.6))=.29
        _Scatter("투과광",Range(0,.4))=.09
        _Highlight("피부 반사광",Range(0,.16))=.024
        _Rim("역광 테두리",Range(0,.4))=.095
        _FaceStrength("얼굴 명암",Range(0,1))=.76
        _NeckStrength("턱 아래 그늘",Range(0,1))=.7
        _HairJoin("모발 접합 높이와 혼합 폭 (mm, 폭 0이면 끔)",Vector)=(0,0,0,0)
        [Header(Surface)]
        [MainTexture] [NoScaleOffset] _BaseMap("채색 UV0",2D)="white"{}
        _SourceTone("원본 피부 중간색",Color)=(1,1,1,1)
        [ToggleUI] _Face("얼굴",Float)=0
        [Toggle(_SKIN_CENTROID)] _SkinCentroid("MSAA 경계 안쪽에서 채색 보간",Float)=0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("컬링",Float)=2
        [ToggleUI] _Masked("영역 마스크 사용",Float)=0
        [NoScaleOffset] _SkinMask("피부 / 혈색 / 턱 / 가림",2D)="white"{}
        [Enum(Off,0,Texture,1,UV3,2)] _UseZones("기준 자세 마스크 (선형 맵 또는 UV3)",Float)=0
        [NoScaleOffset] _ZoneMap("목 연결 / 턱 가림 / 홍조 / 반사 (선형)",2D)="black"{}
        [Header(Detail)]
        [Enum(Off,0,UV0,1,UV1,2,UV3,3)] _DetailUV("덧칠",Float)=0
        [NoScaleOffset] _DetailMap("덧칠 맵",2D)="white"{}
        _DetailColor("덧칠 색",Color)=(1,1,1,1)
        [ToggleUI] _JawMap("덧칠에 구운 턱 음영 분리",Float)=0
        _JawLevels("턱 덧칠의 그늘과 밝은 면 R (선형)",Vector)=(.42,.8,0,0)
        [ToggleUI] _Multiply("곱하기",Float)=0
        [ToggleUI] _UseOcclusion("가림 맵 사용",Float)=0
        [NoScaleOffset] _OcclusionMap("가림 강도 UV0",2D)="white"{}
        _InkWidth("안쪽 외곽선",Range(0,2))=0
        _InkTint("윤곽선 색",Color)=(.55,.39,.51,1)
        [NoScaleOffset] _InkMask("윤곽선 농도",2D)="white"{}
        [Header(Rest Space)]
        [Enum(Texture,0,Projection,1,Vertex,2,RestXY,3,RestXZ,4)] _Layout("채색 형식",Float)=0
        [ToggleUI] _RestRelative("RestXY 원거리 조명 보정",Float)=0
        [NoScaleOffset] _FaceSDF("방향 거리장 4×4",2D)="gray"{}
        [NoScaleOffset] _FringeOcclusion("앞머리 5방향 3높이",2D)="black"{}
        _FringeBelowEyes("눈 아래 앞머리 그림자",Range(0,1))=1
        _JawPaintLift("턱에 구운 그늘 완화",Range(0,1))=0
        _FaceWindow("얼굴 중심과 크기 mm",Vector)=(0,1500,210,210)
        _Features("볼 가로 위치와 높이, 코와 입 높이 mm",Vector)=(40,-33,-39,-66)
        _JawBand("턱 높이, 기울기, 경계 폭, 좌우 이동 mm",Vector)=(1456,.65,3,3)
        [ToggleUI] _Lining("하의 안감",Float)=0
        _Fabric("안감 색",Color)=(.108,.097,.181,1)
        _Hem("허리 높이, 밑단, 반폭, 굴곡 m",Vector)=(1.158,.773,.218,.011)
        [HideInInspector] _InkLighting("홍채 채색",Float)=0
        [HideInInspector] _IrisFrame("홍채 기준",Vector)=(0,0,0,0)
        [HideInInspector] _IrisAmber("홍채 하단",Color)=(.69,.409,.155,1)
        [HideInInspector] _IrisGlint("홍채 반사",Float)=1
        [HideInInspector] _LipFrame("입술 기준",Vector)=(0,0,0,0)
        [HideInInspector] _LipInk("입선 색",Color)=(.22,.12,.12,1)
        [HideInInspector] _Part ("채색 부위 (1 안구, 3 목)", Float) = 0
        [HideInInspector] _FaceFrame ("눈 중심 XYZ (mm), 비례", Vector) = (0,0,0,1)
        [HideInInspector] _Cheek ("볼 중심 X·Y, 반폭·반높이 (mm)", Vector) = (0,0,1,1)
        [HideInInspector] _Nose ("코 중심 X·Y, 반폭·반높이 (mm)", Vector) = (0,0,1,1)
        [HideInInspector] _Chin ("턱밑 높이·기울기·경계 폭·깊이", Vector) = (0,0,1,0)
        [HideInInspector] _ProfileEye ("측면 홍채 깊이·기울기·폭·높이", Vector) = (0,0,1,1)
        [HideInInspector] _Lip ("투영 입술 중심 X·Y, 반폭·선 굵기", Vector) = (0,0,1,0)
        [HideInInspector] _LineColor ("투영 윤곽선", Color) = (.331,.194,.197,1)
        [HideInInspector] _LineWidth ("투영 윤곽선 굵기", Range(0,2)) = 1
        [HideInInspector] _Fringe ("앞머리 가림", Range(0,2)) = 1
        [HideInInspector] _Jaw ("턱 아래 높이·기울기·경계 폭·깊이", Vector) = (0,0,1,0)
        [HideInInspector] _Lips ("정점 입술 중심 X·Y, 반폭·선 굵기", Vector) = (0,0,1,0)
        [HideInInspector] _LipColor ("입술색", Color) = (.69,.33,.37,1)
        [HideInInspector] _Gloss ("눈과 입술 반사", Range(0,2)) = 1
        [MainColor] [HideInInspector] _BaseColor("피격색",Color)=(1,1,1,1)
        [HideInInspector] _Color("혼합 슬롯 피격색",Color)=(1,1,1,1)
        [HideInInspector] _HeadForward("머리 전방",Vector)=(0,0,1,0)
        [HideInInspector] _HeadRight("머리 우측",Vector)=(1,0,0,0)
        [HideInInspector] _ActorCameraVisibility("카메라 가시도",Float)=1
        [HideInInspector] _DitherTex("디더",2D)="white"{}
        [Toggle] _UseActorDissolve("사망 디졸브",Float)=1
        [HDR] _ActorDissolveEdgeColor("디졸브 경계색",Color)=(1.3,.83,.42,1)
        [HideInInspector] _ActorDissolve("디졸브",Vector)=(0,0,1,0)
        [HideInInspector] _Cutoff("불투명도",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_SkinMask);
        TEXTURE2D(_ZoneMap); SAMPLER(sampler_ZoneMap);
        TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
        TEXTURE2D(_InkMask);
        TEXTURE2D(_OcclusionMap);
        TEXTURE2D(_FaceSDF); SAMPLER(sampler_FaceSDF);
        TEXTURE2D(_FringeOcclusion); SAMPLER(sampler_FringeOcclusion);
        TEXTURE2D(_DitherTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _SkinTone, _BloodColor, _ShadowColor, _SourceTone, _DetailColor, _InkTint;
            float4 _BaseMap_TexelSize, _Color, _BaseColor, _FaceWindow, _IrisFrame, _Features, _Hem, _Fabric;
            float4 _HeadForward, _HeadRight, _ActorDissolve, _ActorDissolveEdgeColor, _DitherTex_TexelSize;
            float4 _IrisAmber, _LipFrame, _LipInk, _JawBand;
            float _Brightness, _Saturation, _Warmth, _Blood, _Blush, _ShadowStrength, _Softness;
            float _LightFloor, _Ambient, _Direct, _Bounce, _Scatter, _Highlight, _Rim, _FaceStrength, _NeckStrength;
            float4 _JawLevels, _HairJoin;
            float _FringeBelowEyes, _JawPaintLift;
            float _UseZones, _JawMap, _Face, _Masked, _Layout, _DetailUV, _Multiply, _UseOcclusion, _InkWidth, _Lining;
            float _InkLighting, _IrisGlint, _ActorCameraVisibility, _Cull, _Cutoff, _UseActorDissolve;
            float4 _FaceFrame, _Cheek, _Nose, _Chin, _ProfileEye, _Lip, _LineColor;
            float4 _Jaw, _Lips, _LipColor;
            float _Part, _LineWidth, _Fringe, _Gloss;
            float _RestRelative;
        CBUFFER_END
        #include "CharacterSilkFade.hlsl"
        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            float2 uv : TEXCOORD0;
            float4 uv1 : TEXCOORD1;
            float4 uv2 : TEXCOORD2;
            float4 uv3 : TEXCOORD3;
            half4 pigment : COLOR;
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normal : TEXCOORD1;
            // 픽셀 중심이 삼각형 밖이면 UV 섬 바깥의 배경색이 얼굴에 점으로 찍힌다.
            #if defined(_SKIN_CENTROID)
            centroid float2 uv : TEXCOORD2;
            #else
            float2 uv : TEXCOORD2;
            #endif
            float4 uv1 : TEXCOORD3;
            float4 uv2 : TEXCOORD4;
            float4 uv3 : TEXCOORD5;
            half4 tangent : TEXCOORD6;
            half4 pigment : COLOR;
            half4 fogLights : TEXCOORD7;
        };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.world=TransformObjectToWorld(v.position.xyz);
            o.positionCS=TransformWorldToHClip(o.world);
            o.normal=TransformObjectToWorldNormal(v.normal);
            o.tangent=half4(TransformObjectToWorldDir(v.tangent.xyz,false),v.tangent.w);
            o.uv=v.uv;
            o.uv1=v.uv1;
            o.uv2=v.uv2;
            o.uv3=v.uv3;
            // 정점 채색과 원거리 보정을 켠 RestXY의 빈 보간 채널에 평행 이동을 뺀 좌표를 전달한다.
            // 먼 필드에서도 작은 얼굴의 화면 미분이 정밀도를 잃지 않도록 한다.
            if(_Layout==2 || (_Layout==3 && _RestRelative>.5))
            {
                float3 relative=mul((float3x3)GetObjectToWorldMatrix(),v.position.xyz);
                o.uv1.w=relative.x;
                o.uv2.zw=relative.yz;
            }
            o.pigment=v.pigment;
            o.fogLights=half4(ComputeFogFactor(o.positionCS.z),VertexLighting(o.world,o.normal));
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "SkinForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SKIN_CENTROID
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "PlayerSkinLighting.hlsl"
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
            half4 Depth(Varyings i):SV_Target
            {
                ClipCameraFade(i.positionCS.xy);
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
            half4 DepthNormals(Varyings i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                ClipCameraFade(i.positionCS.xy);
                ClipDeathDissolve(i.world);
                half3 n=NormalizeNormalPerPixel(i.normal)*IS_FRONT_VFACE(front,1,-1);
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
            Varyings ShadowVert(Attributes v)
            {
                Varyings o=Vert(v);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l=normalize(_LightPosition-o.world);
                #else
                    float3 l=_LightDirection;
                #endif
                o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,l)));
                return o;
            }
            half4 ShadowDepth(Varyings i):SV_Target
            {
                ClipDeathDissolve(i.world);
                return 0;
            }
            ENDHLSL
        }
    }
}
