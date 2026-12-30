Shader "UPlayground/Character/Silk Shadow"
{
    Properties
    {
        [MainTexture] _BaseMap("채색",2D)="white"{}
        [MainColor] _BaseColor("기본색",Color)=(1,1,1,1)
        [Toggle(_SILK_FACE_SDF)] _FaceLighting("얼굴 방향 그림자",Float)=0
        [NoScaleOffset] _FaceSDF("얼굴 부호 거리장 4×4",2D)="gray"{}
        [NoScaleOffset] _FringeOcclusion("앞머리 5방향 × 3높이",2D)="black"{}
        _FaceWindow("얼굴 기준 영역 (중심 X·Z, 폭·높이 mm)",Vector)=(0,1478,208,208)
        _IrisFrame("홍채 기준 위치 (좌우 X, 높이, 반경 mm)",Vector)=(0,0,0,0)
        _FaceStrength("얼굴 그림자 강도",Range(0,1))=.93
        _Penumbra("경계 폭 (mm)",Range(.4,10))=3.8
        _FaceShade("피부 그늘색",Color)=(.88,.78,.85,1)
        _FringeStrength("앞머리 그림자 강도",Range(0,1))=.84
        _FringeTint("앞머리 그늘색",Color)=(.78,.65,.79,1)
        _SkinBounce("피부 반사광",Range(0,1))=.63
        _CheekWarmth("볼 혈색",Range(0,1))=.68
        _HairShade("모발 그늘색",Color)=(.71,.71,.83,1)
        _HairShadow("모발 그림자 강도",Range(0,1))=.72
        _Occlusion("다발 사이 가림",Range(0,1))=.44
        _HairFlow("측후면 모발 결",Range(0,1))=.84
        _HairJoin("모발 접합 높이와 혼합 폭 (mm, 폭 0이면 끔)",Vector)=(0,0,0,0)
        _Gloss("광택",Range(0,2))=1
        _Rim("윤곽광",Range(0,2))=1
        [Toggle(_SILK_INK)] _InkLighting("먹선과 모발 덩어리 채색",Float)=0
        _IrisAmber("홍채 하단색",Color)=(.69,.409,.155,1)
        _IrisGlint("눈동자 반사점",Range(0,1))=.94
        _LipFrame("입선 중심 X·Z, 반폭, 굵기 (mm)",Vector)=(0,1424.8,15.2,.36)
        _LipInk("입선 먹색",Color)=(.224,.118,.115,1)
        _JawBand("턱 그림자 높이, 기울기, 경계 폭, 좌우 이동",Vector)=(1376,.82,.68,4)
        _JawShade("턱 아래 그늘색",Color)=(.815,.757,.777,1)
        _HairDye("모발 염색",Color)=(.835,.925,1.09,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("컬링",Float)=0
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
        TEXTURE2D(_FaceSDF); SAMPLER(sampler_FaceSDF);
        TEXTURE2D(_FringeOcclusion); SAMPLER(sampler_FringeOcclusion);
        TEXTURE2D(_DitherTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _FaceWindow, _FaceShade, _FringeTint, _HairShade, _IrisFrame, _HairJoin;
            float4 _HeadForward, _HeadRight, _ActorDissolve, _ActorDissolveEdgeColor, _DitherTex_TexelSize;
            float _FaceStrength, _Penumbra, _FringeStrength, _SkinBounce, _CheekWarmth;
            float _HairShadow, _Occlusion, _HairFlow, _Gloss, _Rim, _ActorCameraVisibility;
            float _FaceLighting, _Cull, _Cutoff, _UseActorDissolve;
            float4 _IrisAmber, _LipFrame, _LipInk, _JawBand, _JawShade, _HairDye;
            float _InkLighting, _IrisGlint;
        CBUFFER_END
        #include "CharacterSilkFade.hlsl"
        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            float2 restXY : TEXCOORD1;
            float2 restZRegion : TEXCOORD2;
            float2 cavity : TEXCOORD3;
            half4 pigment : COLOR;
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 world : TEXCOORD0;
            half3 normal : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float3 rest : TEXCOORD3;
            half3 fogAO : TEXCOORD4;
            half4 pigment : COLOR;
        };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.world=TransformObjectToWorld(v.position.xyz);
            o.positionCS=TransformWorldToHClip(o.world);
            o.normal=TransformObjectToWorldNormal(v.normal);
            o.rest=float3(v.restXY,v.restZRegion.x)*1000;
            o.uv=v.uv;
            o.pigment=v.pigment;
            o.fogAO=half3(ComputeFogFactor(o.positionCS.z),v.cavity);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "SilkShadowForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _SILK_FACE_SDF
            #pragma shader_feature_local_fragment _SILK_INK
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Assets/06.Shaders/PlayerLowLight.hlsl"
            #include "CharacterHairJoin.hlsl"

            half Bell(float d) { return exp2(-d*d); }
            #if defined(_SILK_INK)
                #include "CharacterSilkInk.hlsl"
            #endif

            #if defined(_SILK_FACE_SDF)
            float DistanceAt(float2 uv,float frame)
            {
                float2 tile=float2(frame-4*floor(frame*.25),floor(frame*.25));
                return (SAMPLE_TEXTURE2D_LOD(_FaceSDF,sampler_FaceSDF,(uv+tile)*.25,0).r-.5)*64;
            }
            half3 OcclusionAt(float2 uv,float frame)
            {
                return SAMPLE_TEXTURE2D_LOD(_FringeOcclusion,sampler_FringeOcclusion,
                                             float2((uv.x+frame)*.2,uv.y),0).rgb;
            }
            // 각도별 부호 거리를 보간한 뒤 명암을 나눠 회전할 때 경계가 끊기지 않게 한다.
            void FaceShadow(float3 p,half3 l,out half lit,out half contact)
            {
                float2 uv=clamp((p.xz-_FaceWindow.xy)/max(_FaceWindow.zw,1)+.5,.003,.997);
                float side=dot(l,_HeadRight.xyz);
                float front=dot(l,_HeadForward.xyz);
                float up=dot(l,cross(_HeadForward.xyz,_HeadRight.xyz));
                float lateral=length(float2(side,front));
                float yaw=acos(clamp(front/max(lateral,.0001),-1,1));
                float2 mirror=float2(side<0 ? 1-uv.x : uv.x,uv.y);
                float frame=yaw*(15.0/PI);
                float id=min(14,floor(frame));
                float d=lerp(DistanceAt(mirror,id),DistanceAt(mirror,id+1),frame-id);
                float width=max(_Penumbra,min(12.,fwidth(d)*.75));
                half horizon=smoothstep(.035,.32,lateral);
                lit=lerp(.58+.23*up,smoothstep(-width,width,d+2.5*up),horizon);
                float az=clamp(2+sign(side)*yaw*(180.0/(28*PI)),0,4);
                float index=min(3,floor(az));
                half3 angles=lerp(OcclusionAt(uv,index),OcclusionAt(uv,index+1),az-index);
                half elevation=saturate(up);
                half lower=lerp(angles.r,angles.g,smoothstep(.292,.755,elevation));
                contact=lerp(lower,angles.b,smoothstep(.755,.951,elevation));
                contact*=smoothstep(-.12,.31,up)*smoothstep(-.2,.42,front+.4*up);
            }
            #endif

            half4 Frag(Varyings i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                ClipCameraFade(i.positionCS.xy);
                half dissolve=ClipDeathDissolve(i.world);
                float3 p=i.rest;
                half3 n=SafeNormalize(i.normal)*IS_FRONT_VFACE(front,1,-1);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sc=ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 sc=TransformWorldToShadowCoord(i.world);
                #endif
                Light key=GetMainLight(sc);
                half3 l=key.direction;
                #if !defined(_SILK_FACE_SDF)
                    l=PlayerKeyDirection(l);
                #endif
                half3 h=SafeNormalize(l+view);
                half facing=saturate(dot(n,view));
                half nl=dot(n,l);
                half nh=saturate(dot(n,h));
                half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 paint=lerp(i.pigment.rgb*i.pigment.rgb,tex,i.pigment.a);
                half3 base=paint*_BaseColor.rgb;
                half skin=0;
                half complexion=0;
                half shadow=0;
                half faceLight=1;
                half contact=0;
                #if defined(_SILK_FACE_SDF)
                    skin=smoothstep(.085,.32,paint.r);
                    half face=skin*smoothstep(25,61,-p.y)*(1-smoothstep(1545,1590,p.z));
                    complexion=smoothstep(.12,.39,paint.g)*smoothstep(.006,.064,paint.r-paint.b);
                    half frontMask=smoothstep(36,65,-p.y);
                    half cheek=Bell((abs(p.x)-45)/25)*Bell((p.z-1457)/15)*frontMask;
                    half lip=Bell(p.x/15)*Bell((p.z-1427)/5)*frontMask;
                    // 원래 채색의 한쪽 코 그림자를 걷어 내고 코끝의 밝은 면을 남긴다.
                    half nose=frontMask*(1-smoothstep(7,13,abs(p.x)))*(1-smoothstep(8,15,abs(p.z-1453)));
                    base=lerp(base,max(base,half3(.735,.53,.512)),nose);
                    complexion=lerp(complexion,1,nose);
                    base=lerp(base,sqrt(saturate(base)),.30*complexion*_SkinBounce);
                    base*=1+half3(.1,-.12,-.065)*complexion*(cheek+lip)*_CheekWarmth;
                    FaceShadow(p,l,faceLight,contact);
                    // 콧방울의 작은 그늘은 광원의 좌우와 높이에 맞춰 움직인다.
                    half side=dot(l,_HeadRight.xyz);
                    half elevation=dot(l,cross(_HeadForward.xyz,_HeadRight.xyz));
                    half noseShade=Bell((p.x-3.8*side)/3.0)*Bell((p.z-1453+3.2*elevation)/3.2);
                    faceLight*=1-.91*nose*noseShade;
                    shadow=face*_FaceStrength;
                    contact*=face*_FringeStrength;
                #endif
                // 적색 계열의 홍채와 장식은 머리카락 가림에서 제외한다.
                half hair=(1-skin)*smoothstep(.0005,.009,paint.b-paint.g);
                half cavity=saturate(i.fogAO.y*_Occlusion*hair);
                half band=lerp(smoothstep(-.42,.76,nl),smoothstep(-.21,.31,nl),hair*_HairShadow);
                band=lerp(band,faceLight,shadow);
                half3 shade=lerp(lerp(half3(.54,.53,.64),_HairShade.rgb,hair*_HairShadow),
                                 lerp(half3(.85,.71,.74),_FaceShade.rgb,shadow),skin);
                half3 edge=lerp(half3(.084,.088,.132),half3(.13,.081,.068),skin);
                half3 gloss=lerp(.010,.002,skin)*pow(nh,24)*half3(.81,.84,1.0);
                // 기준 좌표를 사용해 UV 경계나 스킨 변형을 지나도 모발 결이 이어진다.
                float d=1385-p.z;
                float curve=p.x+.04*d+7*sin(.017*d+.026*p.x);
                float lockPhase=.18*curve+.042*p.y;
                float fibre=1.35*curve+.37*p.y+1.7*sin(lockPhase);
                half fine=cos(fibre)*(1-smoothstep(.9,3.1,fwidth(fibre)));
                half lockLight=.5+.5*cos(lockPhase+.52*sin(.051*curve));
                half ribbon=Bell((d+102-19*sin(.044*curve)-25*n.y)/39)
                           +.72*Bell((d-126+26*cos(.035*curve)-31*n.y)/56);
                half sheen=(.28+.72*lockLight)*(.75+.25*fine);
                half mask=_HairFlow*hair*smoothstep(22,84,p.y)*(1-smoothstep(1550,1640,p.z));
                base*=1+mask*(.35*lockLight+.11*fine);
                base+=mask*half3(.024,.021,.045)*sheen*(.33+.95*ribbon);
                gloss+=mask*half3(.036,.032,.058)*sheen*ribbon*(.28+.72*facing);

                half3 sh=SampleSH(n);
                half3 ambient=max(sh,.09);
                half3 direct=key.color*key.distanceAttenuation*lerp(.26,1,key.shadowAttenuation);
                half3 fill=0;
                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                #if defined(_ADDITIONAL_LIGHTS)
                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);++lightIndex)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        fill+=lamp.color*lamp.distanceAttenuation*saturate(dot(n,lamp.direction));
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        fill+=lamp.color*lamp.distanceAttenuation*saturate(dot(n,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                half3 light=ambient*.64+direct*lerp(shade,1,band)+.5*fill;
                half3 bounce=half3(1.04,.982,.95)*(.73+.27*band+.06*facing);
                light+=max(0,bounce-light)*complexion*_SkinBounce;
                half rim=pow(1-facing,3)*smoothstep(-.6,.6,nl)*_Rim;
                half3 color=base*light+(gloss*_Gloss+edge*rim)*direct*lerp(1,band,.7*hair);
                #if defined(_SILK_INK) && defined(_SILK_FACE_SDF)
                if (i.fogAO.z > .01)
                    color = InkIris(p,paint,light);
                else
                    color = InkFace(p,dot(n,view),i.pigment.a,paint,color,light,l,view,skin,ambient*.55+direct*.77+fill*.33);
                #elif defined(_SILK_INK)
                color = InkHair(tex,i.pigment.rgb,ambient,direct,fill,nl,facing,PlayerDim(key.color*key.distanceAttenuation,sh));
                #elif defined(_SILK_FACE_SDF)
                // UV3.y 양수는 홍채, 음수는 앞머리 끝이다. 기준 영역이 없는 재질은 건너뛴다.
                if (_IrisFrame.w > 0)
                {
                    half fringe=saturate(-i.fogAO.z)*hair;
                    half strand=.5+.5*cos(.62*p.x+.105*p.z+.09*p.y);
                    half shine=pow(saturate(1-abs(dot(n,h)-.88)),12);
                    color+=fringe*(.3+.7*strand)*half3(.029,.026,.052)*(ambient+direct*shine);

                    float2 eye=(p.xz-float2(p.x<0?_IrisFrame.x:_IrisFrame.y,_IrisFrame.z))/_IrisFrame.w;
                    // 눈꺼풀이 닫혀 기준 높이가 한 줄로 압축되면 반사광도 사라진다.
                    float pixelSpan=fwidth(p.z);
                    half iris=saturate(i.fogAO.z)*(1-smoothstep(1.6,5.5,pixelSpan));
                    half2 ray=half2(-dot(h,_HeadRight.xyz),dot(h,cross(_HeadForward.xyz,_HeadRight.xyz)));
                    float2 offset=eye-.68*ray;
                    half glint=exp2(-64*dot(offset,offset))*saturate(dot(h,_HeadForward.xyz));
                    half lower=saturate(-eye.y+.18)*saturate(1-dot(eye,eye));
                    color+=iris*(half3(.17,.024,.036)*lower*(ambient+direct)+
                                 half3(.74,.81,.94)*glint*direct);
                }
                #else
                // 가닥의 기존 명암과 반사 띠를 살린 뒤 다발 사이 차폐를 적용한다.
                half3 pigment=base+gloss*_Gloss*hair;
                half reflection=saturate(mask*sheen*ribbon*_Gloss+hair*(1-facing)*_Rim);
                color=PlayerFabric(color,pigment,PlayerDim(key.color*key.distanceAttenuation,sh),nl,facing,reflection);
                #endif
                half visibility=saturate(dot(key.color,half3(.2126,.7152,.0722))*key.distanceAttenuation);
                color*=lerp(1,_FringeTint.rgb,contact*visibility*lerp(.28,1,key.shadowAttenuation));
                color*=1-cavity;
                UNITY_BRANCH if (_HairJoin.y > 0)
                    color=PlayerHairJoin(color,_HairJoin.xy,p.z,i.pigment,i.fogAO.y,sh,key,nl,facing,fill);
                return half4(MixFog(color+dissolve*_ActorDissolveEdgeColor.rgb,i.fogAO.x),1);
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
