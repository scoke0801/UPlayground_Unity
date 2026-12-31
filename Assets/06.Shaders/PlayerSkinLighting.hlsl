#include "PlayerLowLight.hlsl"
#include "CharacterHairJoin.hlsl"
#include "PlayerSkinPortrait.hlsl"
#include "PlayerSkinRest.hlsl"

// 월드 조명이 없는 프리뷰에서는 기준광 비율이 0이다.
float4 _PlayerSkinKey; // 방향 XYZ, 기준광 비율
float3 _PlayerSkinDirect;
float3 _PlayerSkinAmbient;

half3 SkinLamp(Light lamp,half3 n)
{
    half wrap=saturate(.28+.72*dot(n,lamp.direction));
    return lamp.color*(lamp.distanceAttenuation*lamp.shadowAttenuation*wrap);
}

half3 SkinAdditional(Varyings i,half3 n,half dim,inout half3 sky,inout half occlusion)
{
    half3 fill=i.fogLights.yzw;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData=(InputData)0;
        inputData.positionWS=i.world;
        inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
        #if USE_CLUSTER_LIGHT_LOOP
        [loop] for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);++lightIndex)
        {
            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
            // Forward+에서 달이 추가 방향광으로 넘어가도 같은 확산광·그림자 응답을 유지한다.
            Light lamp=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
            half3 extra=lamp.color*lamp.distanceAttenuation*dim;
            half weight=Luminance(extra)/max(.001,Luminance(sky+extra));
            occlusion=lerp(occlusion,1-lamp.shadowAttenuation,weight);
            sky+=extra;
            fill+=SkinLamp(lamp,n)*(1-dim);
        }
        #endif
        LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
            fill+=SkinLamp(GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1)),n);
        LIGHT_LOOP_END
    #endif
    return fill;
}

// 최대 채널로 한 번만 압축해 밝은 피부의 색상 차이를 남긴다.
half3 SoftPeak(half3 c,half start,half room)
{
    half peak=Max3(c.r,c.g,c.b);
    half excess=max(peak-start,0);
    return c*((min(peak,start)+room*excess/(room+excess))/max(.0001,peak));
}

// 턱 아래 접촉 영역을 두 재질에 걸쳐 연속적으로 정의한다.
// R은 조명과 안료 전환, G는 가림, B는 혈색, A는 작은 반사다.
inline half4 SkinZones(Varyings i, float3 p)
{
    if(_UseZones==2) return half4(i.uv3.xy,0,0);
    if(_UseZones==1) return SAMPLE_TEXTURE2D(_ZoneMap,sampler_ZoneMap,i.uv);
    if(_Layout==0) return half4(0,0,0,0);
    float3 pos=0;
    float chin=0;
    float depth=0;
    if(_Layout==1)
    {
        pos=(i.uv1.xyz-_FaceFrame.xyz)*_FaceFrame.w;
        chin=_Chin.x+31;
        depth=_Chin.w+26;
    }
    else if(_Layout==2)
    {
        pos=float3(i.uv1.xy,i.uv2.x);
        chin=_Jaw.x+20;
        depth=_Jaw.w+44;
    }
    else
    {
        pos=_Layout==4?float3(p.x,p.z,-p.y):p;
        chin=_FaceWindow.y-94;
        depth=_Layout==4?50:4;
    }
    float side=abs(pos.x);
    float level=pos.y-chin-.37*side;
    half throat=(1-smoothstep(depth-13,depth+10,pos.z))*(1-smoothstep(8,38,level));
    throat*=smoothstep(-101,-46,pos.y-chin)*(1-smoothstep(38,68,side));
    half cover=smoothstep(-61,-5,level)*(.78+.22*smoothstep(-25,14,pos.z));
    // 투영·정점·거리장 채색은 각자의 코, 입술, 눈매를 이미 갖고 있다.
    return half4(throat,cover*throat,0,0);
}

half4 Frag(Varyings i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
{
    ClipCameraFade(i.positionCS.xy);
    half edge=ClipDeathDissolve(i.world);
    // 안구 전용 텍스처와 얼굴에 함께 담긴 정점 채색 모두 피부 조명 전에 분리한다.
    UNITY_BRANCH if(_Part==1 || (_Layout==4 && _InkLighting>.5 && _IrisFrame.w>0 && IsInkEye(i)))
    {
        half3 eye=_Part==1 ? SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb : InkEye(i);
        eye*=_BaseColor.rgb*_Color.rgb;
        return half4(MixFog(eye+edge*_ActorDissolveEdgeColor.rgb,i.fogLights.x),1);
    }
    half3 n=SafeNormalize(i.normal)*IS_FRONT_VFACE(front,1,-1);
    half3 view=GetWorldSpaceNormalizeViewDir(i.world);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        float4 sc=ComputeScreenPos(TransformWorldToHClip(i.world));
    #else
        float4 sc=TransformWorldToShadowCoord(i.world);
    #endif
    Light key=GetMainLight(sc,i.world,half4(1,1,1,1));
    half3 sun=key.color*key.distanceAttenuation;
    half3 sh=max(0,SampleSH(n));
    half dim=PlayerDim(sun,sh);
    half3 l=PlayerKeyDirection(key.direction);
    // 얼굴 거리장과 투영 채색에도 같은 방향을 쓴다. 반사와 역광은 실제 광원을 따른다.
    half3 portrait=SafeNormalize(lerp(l,_PlayerSkinKey.xyz,_PlayerSkinKey.w));
    key.direction=portrait;
    half facing=saturate(dot(n,view));
    half nl=dot(n,l);
    half3 paint=1;
    UNITY_BRANCH if(_Layout!=1)paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half jawMask=0;
    UNITY_BRANCH if(_DetailUV>0)
    {
        float2 uv=_DetailUV==1?i.uv:(_DetailUV==2?i.uv1.xy:i.uv3.xy);
        half4 detail=SAMPLE_TEXTURE2D(_DetailMap,sampler_DetailMap,uv)*_DetailColor;
        // 원본 덧칠의 색을 두 번 곱하지 않고 기준 자세와 같은 턱 마스크로 환산한다.
        if(_JawMap>.5)
        {
            jawMask=detail.a*(1-smoothstep(_JawLevels.x,_JawLevels.y,detail.r));
            paint=lerp(paint,_SourceTone.rgb,detail.a);
        }
        else paint=lerp(paint,detail.rgb*lerp(1,paint,_Multiply),detail.a);
    }
    half skin=smoothstep(.08,.42,paint.r);
    half blush=_Face*saturate((paint.r-paint.g)*.7);
    half neck=jawMask,contact=0,faceLight=-1;
    float3 p=0;
    UNITY_BRANCH if(_Layout==1)
        paint=DecodeProjectedPaint(i,key,dim,skin,blush,neck);
    else if(_Layout==2)
        paint=DecodeVertexPaint(i,paint,skin,blush,neck);
    else if(_Layout>=3)
        DecodeRest(i,portrait,paint,skin,blush,neck,faceLight,contact,p);
    UNITY_BRANCH if(_Masked>.5)
    {
        half4 mask=SAMPLE_TEXTURE2D(_SkinMask,sampler_BaseMap,i.uv);
        skin=mask.r;
        blush=mask.g;
        neck=mask.b;
        contact=mask.a;
    }

    half4 zones=SkinZones(i,p);
    // 얼굴과 머리카락이 한 슬롯을 쓰는 모델에서 어두운 모발과 홍채는 보존한다.
    if(_Layout==4) zones*=skin*(1-step(.01,i.uv3.y));
    // 정점 채색은 기준 자세의 mm 좌표를 쓴다. 광원만 머리 기준으로 변환한다.
    UNITY_BRANCH if(_Layout==2)
    {
        float3 rest=float3(i.uv1.xy,i.uv2.x);
        float3 relative=float3(i.uv1.w,i.uv2.zw);
        float3 localKey=RestLight(rest*.001,relative,portrait);
        if(_Part==3)
        {
            half jaw=PortraitJawSDF(rest,localKey);
            zones.g=lerp(zones.g,.14+.86*jaw,smoothstep(1145,1178,rest.y)*(1-smoothstep(39,60,abs(rest.x))));
        }
        else
        {
            half lit=PortraitFaceSDF(rest,localKey);
            half front=smoothstep(25,57,rest.z)*(1-smoothstep(.1,.5,i.uv2.y));
            faceLight=lerp(.58,.28+.72*lit,front);
        }
    }
    half joinWeight=zones.r;
    if(_UseZones>.5 || _Layout>0)
    {
        neck=zones.g;
        if(_UseZones>.5) blush=zones.b;
        // 교차하는 재질의 구운 가림과 먹선을 조명 전에 걷는다.
        paint=lerp(paint,_SourceTone.rgb,joinWeight);
        skin=lerp(skin,1,joinWeight);
    }
    half3 ratio=paint/max(_SourceTone.rgb,.05);
    ratio=lerp(ratio,1,.28*_Face*smoothstep(.64,.93,paint.r)*skin);
    half3 albedo=_SkinTone.rgb*ratio;
    albedo=lerp(Luminance(albedo).xxx,albedo,_Saturation)*_Brightness;
    albedo*=1+_Warmth*half3(.08,.01,-.12);
    half trans=saturate(-nl)*saturate(1-facing);
    half flush=saturate(_Blood+_Blush*blush+_Scatter*trans);
    albedo*=lerp(1,_BloodColor.rgb,flush);
    albedo=lerp(paint,max(0,albedo),skin);

    // 눈과 입의 안료 보호 경계가 안와와 인중의 조명에 찍히지 않게 한다.
    half litSkin=(_Layout==1 || _Layout==2) ? smoothstep(.06,.38,paint.r) : skin;
    half preserve=litSkin*_PlayerSkinKey.w;
    half band=smoothstep(-_Softness-.13,_Softness+.05,lerp(nl,dot(n,portrait),litSkin));
    half faceBand=faceLight<0?lerp(.55,1,band):faceLight;
    // 투영 채색의 눈·입 보호 범위는 안료 전용이다. 조명은 얼굴 면 전체에서 연속이어야 한다.
    half faceWeight=(1-joinWeight)*_Face*((_Layout==1 || _Layout==2)?1:skin);
    band=lerp(band,faceBand,faceWeight*_FaceStrength);
    half cast=1-key.shadowAttenuation;
    half3 fill=SkinAdditional(i,n,dim,sun,cast);
    // 한낮의 그늘에서 측정한 기준광에도 재질 고유의 가림과 얼굴 감쇠를 적용한다.
    half referenceCast=1-.53*faceWeight;
    UNITY_BRANCH if(_UseOcclusion>.5)
        referenceCast*=SAMPLE_TEXTURE2D(_OcclusionMap,sampler_BaseMap,i.uv).r;
    cast*=referenceCast;
    half visibility=saturate(Luminance(sun));
    half shape=lerp(visibility,sqrt(visibility),dim);
    // 달빛에서도 코와 앞머리의 그늘이 사라지지 않게 한다.
    half skinDim=dim*(1-preserve);
    half skinCast=lerp(cast,referenceCast,preserve);
    half skinShape=lerp(shape,1,preserve);
    half shade=saturate(1-band*(1-skinCast*.64)+contact*(.52-.19*skinDim))*skinShape;
    half3 ambient=sh*_Ambient;
    half3 light=ambient+_Direct*(sun*(1-.51*cast)+fill*.78);
    light+=max(0,_Bounce*half3(1,.89,.94)-light)*.92;
    // 선형 공간에서 광량을 먼저 재구성한다. 근접 카메라 보조광과 전투광은 색 비율을 유지해 압축한다.
    half3 local=SoftPeak(fill,.13,.54);
    half wrap=saturate(.55+.45*nl);
    half3 diffuse=ambient+_Direct*(sun*(.57+.43*wrap)*(1-.36*cast)+.69*local);
    half y=Luminance(diffuse);
    half3 neutral=lerp(diffuse,y.xxx,_PlayerDimRange.w);
    half skyWrap=.8+.2*n.y;
    half softness=rcp(1+1.5*y);
    half support=_Bounce*.65+_PlayerDimRange.z*(skyWrap+.14*faceWeight+.23*wrap);
    neutral+=support*softness;
    // 따뜻한 국소광은 파란 카메라 보조광보다 원래 광색을 더 남긴다.
    half warm=saturate(2*(local.r-local.b));
    neutral+=.24*warm*(local-Luminance(local));
    neutral*=1+.07*(n.y-.12)+.06*(band-.5);
    neutral*=1+_PlayerDimDetail.x*half3(1,.05,-.27)*(1-.5*n.y);
    light=SoftPeak(lerp(light,neutral,dim),.87,.34);
    half shadowScale=lerp(1,_PlayerDimDetail.y,skinDim);
    // 목의 서로 다른 법선과 그림자 맵이 겹치는 곳은 반구 확산광으로 인계한다.
    // 턱 아래를 비추는 국소광도 피부가 실제 광원을 받는 비율만큼만 그늘을 채운다.
    half lift=saturate(.85*max(0,-portrait.y)+1.6*max(0,Luminance(local)-.14)*(1-preserve));
    half cover=neck*_NeckStrength*(1-.76*lift);
    half occluded=lerp(shade,.30*skinShape,joinWeight);
    half3 throatDay=SoftPeak(max(_Bounce*.92,ambient+_Direct*(sun*.84+local*.78)),.87,.34);
    half3 throatNight=SoftPeak(neutral,.87,.34);
    light=lerp(light,lerp(throatDay,throatNight,dim),joinWeight);
    // 얼굴과 몸의 선형 확산광만 맞추고 혈색, 턱 그늘과 국소 반사를 남긴다.
    half3 reference=_Ambient*_PlayerSkinAmbient+_Direct*_PlayerSkinDirect*lerp(1-.51*referenceCast,.84,joinWeight);
    light=lerp(light,SoftPeak(reference,.87,.34),preserve);
    light+=_LightFloor*litSkin*max(0,1-light)*lerp(1.,.88,skinDim);
    light*=lerp(1,_ShadowColor.rgb,saturate(occluded*_ShadowStrength+cover)*shadowScale);
    light*=1-half3(.20,.275,.246)*cover;
    half3 h=SafeNormalize(view+l);
    half gloss=pow(saturate(dot(n,h)),20)*_Highlight;
    half rim=Pow4(1-facing)*smoothstep(-.35,.15,nl)*_Rim;
    half3 sheen=lerp(sun,sun+half3(.16,.19,.26)*shape,dim);
    gloss+=zones.a*_Gloss*.024*(.45+.55*facing);
    rim*=1-joinWeight;
    gloss*=1-joinWeight;
    half3 color=albedo*light+(gloss+rim)*min(1.5,sheen)*(1-cast)*skin;
    color+=albedo*_BloodColor.rgb*trans*_Scatter*visibility*(1-joinWeight);
    UNITY_BRANCH if(_Layout==4 && _IrisFrame.w>0)
    {
        if(_InkLighting>.5)
        {
            color=LipStroke(p,view,color,light,facing,skin,i.pigment.a);
        }
        else
        {
            float2 eye=(p.xz-float2(p.x<0?_IrisFrame.x:_IrisFrame.y,_IrisFrame.z))/_IrisFrame.w;
            half iris=saturate(i.uv3.y)*(1-smoothstep(1.6,5.5,fwidth(p.z)));
            half2 ray=half2(-dot(h,_HeadRight.xyz),dot(h,cross(_HeadForward.xyz,_HeadRight.xyz)));
            float2 offset=eye-.68*ray;
            half glint=exp2(-64*dot(offset,offset))*saturate(dot(h,_HeadForward.xyz));
            half lower=saturate(-eye.y+.18)*saturate(1-dot(eye,eye));
            color+=iris*(half3(.17,.024,.036)*lower*light+half3(.74,.81,.94)*glint*min(1,sheen+dim*_PlayerDimDetail.z));
        }
    }
    if(_Lining>.5 && abs(i.uv1.x)<_Hem.z && i.uv1.y<_Hem.x)
    {
        float hem=i.uv1.y-_Hem.y-_Hem.w*smoothstep(.095,.16,abs(i.uv1.x));
        half trim=smoothstep(0,.002,hem)*(1-smoothstep(.008,.010,hem));
        color=lerp(color,_Fabric.rgb*(.62+.38*band+.32*trim)*light,smoothstep(-.001,.001,hem));
    }
    UNITY_BRANCH if(_InkWidth>0)
    {
        half pixel=clamp(fwidth(facing),.008,.16);
        half width=min(pixel*_InkWidth,.18);
        half ink=1-smoothstep(.015+width,.015+width+pixel,facing);
        color*=lerp(1,_InkTint.rgb,ink*(1-joinWeight)*SAMPLE_TEXTURE2D(_InkMask,sampler_BaseMap,i.uv).r*_InkTint.a);
    }
    color=SoftPeak(color,.84,.16);
    UNITY_BRANCH if (_Layout==4 && _HairJoin.y>0)
        color=PlayerHairJoin(color,_HairJoin.xy,p.z,i.pigment,i.uv3.x,sh,key,nl,facing,fill);
    color*=_BaseColor.rgb*_Color.rgb;
    return half4(MixFog(color+edge*_ActorDissolveEdgeColor.rgb,i.fogLights.x),1);
}
