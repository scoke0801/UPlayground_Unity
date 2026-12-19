Shader "UPlayground/Character/Silk"
{
    Properties
    {
        [MainTexture] _BaseMap("기본 텍스처",2D)="white"{}
        [MainColor] _BaseColor("기본색",Color)=(1,1,1,1)
        [Enum(Fabric,0,Hair,1,Face,2,Neck,3,Limbs,4,Silver,5,Gem,6,Leather,7,Trim,8)] _SurfaceID("소재",Float)=0
        [Toggle(_SILK_PORTRAIT)] _Portrait("얼굴·머리카락 전용 UV",Float)=0
        _Gloss("광택",Range(0,2))=1
        _Rim("윤곽광",Range(0,2))=1
        _Iris("홍채 중심과 반경 (mm)",Vector)=(39,1485,10,10)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("컬링",Float)=0
        [HideInInspector] _ActorCameraVisibility("카메라 가시도",Float)=1
        [HideInInspector] _DitherTex("디더",2D)="white"{}
        [Toggle] _UseActorDissolve("머터리얼 유지 사망 디졸브",Float)=1
        [HDR] _ActorDissolveEdgeColor("디졸브 경계색",Color)=(1.3,.83,.42,1)
        [HideInInspector] _ActorDissolve("디졸브",Vector)=(0,0,1,0)
        [HideInInspector] _Cutoff("불투명도",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Name "SilkForward"
            Tags { "LightMode"="UniversalForwardOnly" }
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DitherTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Iris, _ActorDissolve, _DitherTex_TexelSize;
            float _SurfaceID, _Gloss, _Rim, _ActorCameraVisibility;
            float4 _ActorDissolveEdgeColor;
            float _UseActorDissolve, _Portrait;
            CBUFFER_END
            // 깊이 및 그림자 패스와 같은 위치에서 자른다.
            float DissolveHash(float3 cell)
            {
             cell=frac(cell*0.3183099+0.17);
             cell*=19;
             return frac(cell.x*cell.y*cell.z*(cell.x+cell.y+cell.z));
            }
            half ClipDeathDissolve(float3 positionWS)
            {
             half edgeIntensity=0;
             UNITY_BRANCH if (_ActorDissolve.x > 0)
             {
                 float3 grid=positionWS*12;
                 float3 cell=floor(grid);
                 float3 t=frac(grid);
                 t=t*t*(3-2*t);
                 float2 row0=lerp(float2(DissolveHash(cell),DissolveHash(cell+float3(0,1,0))),
                                  float2(DissolveHash(cell+float3(1,0,0)),DissolveHash(cell+float3(1,1,0))),t.x);
                 float2 row1=lerp(float2(DissolveHash(cell+float3(0,0,1)),DissolveHash(cell+float3(0,1,1))),
                                  float2(DissolveHash(cell+float3(1,0,1)),DissolveHash(cell+float3(1,1,1))),t.x);
                 float noise=lerp(lerp(row0.x,row0.y,t.y),lerp(row1.x,row1.y,t.y),t.z);
                 float height=saturate((positionWS.y-_ActorDissolve.y)*_ActorDissolve.z);
                 float distanceToEdge=height+noise*0.22-lerp(-0.06,1.24,_ActorDissolve.x);
                 clip(distanceToEdge);
                 edgeIntensity=1-smoothstep(0,0.06,distanceToEdge);
             }
             return edgeIntensity;
            }
            void ClipCameraFade(float2 pixel)
            {
             if (_ActorCameraVisibility < 1)
             {
              int2 cell=int2(fmod(floor(pixel),max(_DitherTex_TexelSize.zw,1)));
              half threshold=(LOAD_TEXTURE2D(_DitherTex,cell).r*255+1)/257;
              clip(_ActorCameraVisibility-threshold);
             }
            }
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
                half3 l=key.direction;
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
                if(id==1)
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
                half3 ambient=max(SampleSH(n),.09);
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
                half3 color=base*light+(gloss*_Gloss+edge*rim)*direct;
                return half4(MixFog(color+dissolveEdge*_ActorDissolveEdgeColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "UPlayground/Character/CharacterToon/DepthOnly"
        UsePass "UPlayground/Character/CharacterToon/DepthNormalsOnly"
        UsePass "UPlayground/Character/CharacterToon/ShadowCaster"
    }
}

