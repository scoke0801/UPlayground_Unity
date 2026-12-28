Shader "UPlayground/Character/Silk"
{
    Properties
    {
        [MainTexture] _BaseMap("기본 텍스처",2D)="white"{}
        [MainColor] _BaseColor("기본색",Color)=(1,1,1,1)
        [Enum(Fabric,0,Hair,1,Face,2,Neck,3,Limbs,4,Silver,5,Gem,6,Leather,7,Trim,8,BakedPortrait,9)] _SurfaceID("소재",Float)=0
        [Toggle(_SILK_PORTRAIT)] _Portrait("얼굴·머리카락 전용 UV",Float)=0
        _Gloss("광택",Range(0,2))=1
        _SkinBounce("피부 반사광",Range(0,1))=0
        _CheekWarmth("볼 혈색",Range(0,1))=0
        _HairFlow("측후면 모발 결",Range(0,1))=0
        _Rim("윤곽광",Range(0,2))=1
        _Iris("홍채 중심과 반경 (mm)",Vector)=(39,1485,10,10)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("컬링",Float)=0
        [HideInInspector] _ActorCameraVisibility("카메라 가시도",Float)=1
        [HideInInspector] _DitherTex("디더",2D)="white"{}
        [Toggle] _UseActorDissolve("머터리얼 유지 사망 디졸브",Float)=1
        [HDR] _ActorDissolveEdgeColor("디졸브 경계색",Color)=(1.3,.83,.42,1)
        [HideInInspector] _ActorDissolve("디졸브",Vector)=(0,0,1,0)
        [HideInInspector] _Cutoff("불투명도",Float)=0
        [Enum(Off,0,Footwear,2)] _TrailStencilMask("흙길 덧칠 방지",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Name "SilkForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            // 깊이 검사에 통과한 신발만 표시한다. 눈과 카메라 가림용 비트는 보존한다.
            Stencil { Ref 2 WriteMask [_TrailStencilMask] Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma shader_feature_local_fragment _SILK_PORTRAIT
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/06.Shaders/PlayerLowLight.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DitherTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Iris, _ActorDissolve, _DitherTex_TexelSize;
            float _SurfaceID, _Gloss, _Rim, _ActorCameraVisibility;
            float4 _ActorDissolveEdgeColor;
            float _UseActorDissolve, _Portrait;
            float _SkinBounce, _CheekWarmth, _HairFlow;
            CBUFFER_END
            #include "CharacterSilkFade.hlsl"
            struct Input
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float2 restXY : TEXCOORD1;
                float2 restZRegion : TEXCOORD2;
                half4 pigment : COLOR;
            };
            struct Interp
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 strand : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 rest : TEXCOORD4;
                half4 pigment : COLOR;
                half fog : TEXCOORD5;
            };
            Interp Vert(Input v)
            {
                Interp o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.pos=TransformWorldToHClip(o.world);
                VertexNormalInputs b=GetVertexNormalInputs(v.normal,v.tangent);
                o.normal=b.normalWS;
                o.strand=b.bitangentWS;
                o.uv=v.uv;
                o.rest=float4(v.restXY,v.restZRegion);
                o.pigment=v.pigment;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            float bell(float x) {return exp2(-x*x);}
            #if defined(_SILK_PORTRAIT)
            #include "CharacterPortrait.hlsl"
            #endif
            half4 Frag(Interp i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                ClipCameraFade(i.pos.xy);
                half dissolveEdge=ClipDeathDissolve(i.world);
                float3 p=i.rest.xyz*1000;
                float u=abs(p.x);
                half3 n=SafeNormalize(i.normal)*IS_FRONT_VFACE(front,1,-1);
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sc=ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 sc=TransformWorldToShadowCoord(i.world);
                #endif
                Light key=GetMainLight(sc);
                half3 l=PlayerKeyDirection(key.direction);
                half3 h=SafeNormalize(l+view);
                half facing=saturate(dot(n,view));
                half nl=dot(n,l);
                half nh=saturate(dot(n,h));
                half band=smoothstep(-.04,.14,nl);
                half rim=pow(1-facing,3)*smoothstep(-.6,.6,nl)*_Rim;
                half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 base=tex*_BaseColor.rgb;
                half3 shade=half3(.50,.48,.62);
                half3 gloss=0;
                half3 edge=half3(.09,.10,.16);
                int id=(int)_SurfaceID;
                half complexion=0;
                // 원형의 명암과 색이 이미 들어 있는 표면. 부위별 눈·코 보정은 적용하지 않는다.
                if(id==9)
                {
                    // 두 텍스처의 경계에서는 양쪽에 공유한 정점색으로 이어 준다.
                    half3 paint=lerp(i.pigment.rgb*i.pigment.rgb,tex,i.pigment.a);
                    base=paint*_BaseColor.rgb;
                    half skin=smoothstep(.085,.32,paint.r);
                    // 구운 명암이 있는 피부만 보정한다. 홍채와 무채색 장식은 제외한다.
                    if (_SkinBounce>0 || _CheekWarmth>0)
                    {
                        complexion=smoothstep(.12,.39,paint.g)*smoothstep(.006,.064,paint.r-paint.b);
                        half frontMask=smoothstep(36,65,-p.y);
                        half cheek=bell((u-45)/25)*bell((p.z-1457)/15)*frontMask;
                        half lip=bell(u/15)*bell((p.z-1427)/5)*frontMask;
                        base=lerp(base,sqrt(saturate(base)),.30*complexion*_SkinBounce);
                        base*=1+half3(.1,-.12,-.065)*complexion*(cheek+lip)*_CheekWarmth;
                    }
                    band=smoothstep(-.42,.76,nl);
                    shade=lerp(half3(.54,.53,.64),half3(.85,.71,.74),skin);
                    edge=lerp(half3(.084,.088,.132),half3(.13,.081,.068),skin);
                    gloss=lerp(.010,.002,skin)*pow(nh,24)*half3(.81,.84,1.0);
                    // 두 UV 사이에서도 연속인 기준 자세의 좌표를 쓴다. 앞머리와 피부는 제외한다.
                    if (_HairFlow>0)
                    {
                        half mask=_HairFlow*smoothstep(22,84,p.y)*(1-skin)
                            *smoothstep(.001,.012,paint.b-paint.g)*(1-smoothstep(1550,1640,p.z));
                        float d=1385-p.z;
                        float curve=p.x+.04*d+7*sin(.017*d+.026*p.x);
                        float lockPhase=.18*curve+.042*p.y;
                        float fibre=1.35*curve+.37*p.y+1.7*sin(lockPhase);
                        half fine=cos(fibre)*(1-smoothstep(.9,3.1,fwidth(fibre)));
                        half lockLight=.5+.5*cos(lockPhase+.52*sin(.051*curve));
                        half ribbon=bell((d+102-19*sin(.044*curve)-25*n.y)/39)
                                   +.72*bell((d-126+26*cos(.035*curve)-31*n.y)/56);
                        half sheen=(.28+.72*lockLight)*(.75+.25*fine);
                        base*=1+mask*(.35*lockLight+.11*fine);
                        base+=mask*half3(.024,.021,.045)*sheen*(.33+.95*ribbon);
                        gloss+=mask*half3(.036,.032,.058)*sheen*ribbon*(.28+.72*facing);
                    }
                }
                else if(id==1)
                {
                    #if defined(_SILK_PORTRAIT)
                    PortraitHair(p,i.uv,i.rest.w,i.pigment.rgb,tex,i.strand,h,facing,nh,base,gloss,edge,shade);
                    #else
                    // 가닥별 농도는 정점색에서, 섬유 방향은 UV의 세로축에서 읽는다.
                    half3 ink=max(i.pigment.rgb,.003);
                    base=ink*(.47+.51*tex);
                    half s=dot(SafeNormalize(i.strand),h);
                    half lobe=pow(saturate(1-s*s),28)*smoothstep(.05,.8,nh);
                    float arc=p.z-1592-.19*u-3*sin(p.x*.23+i.uv.x*26);
                    half streak=bell(arc/10)*smoothstep(.4,.9,facing);
                    half grain=saturate(.45+tex.r*.75);
                    gloss=(.032*lobe+.042*streak)*half3(.76,.78,1.18)*grain;
                    edge=half3(.17,.19,.32);
                    shade=half3(.44,.43,.58);
                    #endif
                }
                else if(id==2 || id==3 || (id==4 && p.z>700))
                {
                    shade=half3(.83,.625,.66);
                    band=smoothstep(-.27,.26,nl);
                    edge=half3(.24,.14,.11);
                    if(id==2)
                    {
                        #if defined(_SILK_PORTRAIT)
                        PortraitFace(p,i.rest.w,i.pigment.rgb,tex,nl,facing,band,base,gloss,edge,shade);
                        #else
                        // 뒷머리 사이로 드러나는 모근 부분만 어둡게 한다.
                        float scalp=smoothstep(33,53,p.y)*smoothstep(1438,1463,p.z);
                        base=lerp(base,half3(.013,.010,.024),scalp);
                        edge*=1-scalp;
                        float2 iris=(float2(u,p.z)-_Iris.xy)/_Iris.zw;
                        float mask=smoothstep(.035,.115,tex.r-tex.g)*smoothstep(.08,.54,.59-tex.g)*step(p.y,-45);
                        float radial=length(iris);
                        float eye=(1-smoothstep(.94,1.17,radial))*mask;
                        float2 gleam=iris-float2(-sign(p.x)*.34,.26);
                        float pin=1-smoothstep(.085,.15,length(gleam));
                        float spark=1-smoothstep(.035,.079,length(gleam+float2(-.60*sign(p.x),.56)));
                        base+=half3(.21,.024,.035)*eye*bell((iris.y+.49)*4);
                        gloss+=eye*(pin+.48*spark)*half3(1,.94,.92);
                        float fringe=smoothstep(1492,1543,p.z)*(1-smoothstep(57,91,u));
                        base*=lerp(1,half3(.8,.64,.73),fringe);
                        base*=1-.09*bell((p.z-1426)/10);
                        gloss+=.12*bell((p.z-1467)/1.55)*bell((p.x-3)/2.9)*step(p.y,-83);
                        #endif
                    }
                    if(id==3)base*=i.pigment.rgb*lerp(1,half3(.76,.57,.65),smoothstep(1350,1418,p.z));
                    if(id==4)base*=lerp(half3(1,.83,.81),1,smoothstep(742,829,p.z))*(1-.15*smoothstep(858,903,p.z));
                }
                else if(id==5 || id==6)
                {
                    half metal=pow(nh,38)+.44*pow(nh,8);
                    half stripe=bell((dot(n,half3(.36,.82,.44))-.43)*9);
                    gloss=(metal+.35*stripe)*(id==6?half3(.7,.28,.31):half3(.92,.87,.84));
                    base*=.5+.38*band;
                    if(id==6)base+=half3(.42,.015,.04)*pow(saturate(-n.y),3);
                    #if defined(_SILK_PORTRAIT)
                    PortraitJewel(id,i.rest.w,i.uv,nh,nl,facing,n,base,gloss,edge);
                    #endif
                }
                else if(id==7)
                {
                    base*=.67;
                    gloss=.055*pow(nh,25);
                    edge*=.6;
                }
                else if(id==4)
                {
                    base*=.86-.36*smoothstep(510,635,p.z);
                    // 손과 팔만 얼굴의 반사광에 맞추고 스타킹은 유지한다.
                    complexion=smoothstep(690,790,p.z)*smoothstep(.10,.30,tex.g);
                    gloss=.008*pow(nh,8);
                    edge*=.32;
                }
                else
                {
                    int region=(int)round(i.rest.w);
                    half red=smoothstep(.025,.14,tex.r-tex.g);
                    half thread=id==0?smoothstep(.07,.48,tex.g)*(region==2?1.3:.72):0;
                    half satin=id==0?max(red,region==1?1:0):0;
                    half sparkle=pow(nh,32);
                    half shine=pow(nh,9);
                    half fold=bell((p.z-1090)/7)+bell((p.z-1144)/6);
                    if(id==0)base*=1-.27*fold;
                    if(id==0 && region==3)base*=.74;
                    base*=lerp(1,half3(1.1,.92,.97),satin);
                    // 직물과 공단, 은사 자수에 각각 다른 폭의 반사광을 준다.
                    gloss=half3(.018,.017,.03)*shine+half3(.006,.006,.01)*sparkle;
                    gloss+=satin*(half3(.11,.021,.043)*shine+half3(.12,.042,.055)*sparkle);
                    gloss+=thread*(.22*shine+.38*sparkle)*half3(1,.89,.83);
                    edge=lerp(edge,half3(.34,.08,.12),satin);
                    #if defined(_SILK_PORTRAIT)
                    PortraitFabric(id,p,i.uv,region,satin,shine,facing,base,gloss,edge);
                    #endif
                }
                half3 sh=SampleSH(n);
                half3 ambient=max(sh,.09);
                half3 direct=key.color*key.distanceAttenuation*lerp(.26,1,key.shadowAttenuation);
                half3 fill=0;
                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                #if defined(_ADDITIONAL_LIGHTS)
                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for(uint lightIndex=0; lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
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
                // 어두운 하늘에서도 피부의 혈색을 지키고 밝은 직사광은 그대로 둔다.
                if (complexion>0)
                {
                    half3 bounce=half3(1.04,.982,.95)*(.73+.27*band+.06*facing);
                    light+=max(0,bounce-light)*complexion*_SkinBounce;
                }
                half3 color=base*light;
                // 은과 보석의 직접 반사는 유지하고 염색된 바탕만 보정한다.
                if (id==0 || id==1 || (id>=5 && id<=8))
                    color=PlayerFabric(color,base,PlayerDim(key.color*key.distanceAttenuation,sh),nl,facing,id==1?1:0);
                color+=(gloss*_Gloss+edge*rim)*direct;
                return half4(MixFog(color+dissolveEdge*_ActorDissolveEdgeColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "UPlayground/Character/CharacterToon/DepthOnly"
        UsePass "UPlayground/Character/CharacterToon/DepthNormalsOnly"
        UsePass "UPlayground/Character/CharacterToon/ShadowCaster"
    }
}

