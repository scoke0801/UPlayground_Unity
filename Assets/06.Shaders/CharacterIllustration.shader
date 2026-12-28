Shader "UPlayground/Character/Illustration"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _BaseMap ("원래 채색", 2D) = "white" {}
        [Toggle(_ILLUSTRATION_HAIR)] _Hair ("모발", Float) = 0
        [Toggle(_ILLUSTRATION_RIBBON)] _Ribbon ("머리 리본", Float) = 0
        [MainColor] _BaseColor ("바탕색", Color) = (.923,.807,.774,1)
        _NeckColor ("목 경계색", Color) = (.907,.788,.761,1)
        _Shade ("턱 아래 그늘", Color) = (.751,.679,.685,1)
        _LineColor ("윤곽선", Color) = (.331,.194,.197,1)
        _LineWidth ("윤곽선 굵기", Range(0,2)) = 1.19
        _FaceFrame ("눈 중심 XYZ (mm), 비례", Vector) = (0,1497.5,0,1)
        _Cheek ("볼 X·높이·반폭·반높이", Vector) = (51,-27,22,14)
        _Blush ("볼 혈색", Range(0,2)) = 1
        _Nose ("코 중심 X·높이·반폭·반높이", Vector) = (0,-33.26,9.25,8.8)
        _ProfileEye ("측면 홍채 깊이·기울기·폭·높이", Vector) = (60.45,.025,.916,1.073)
        _Lip ("입술 중심 X·높이·반폭·선 굵기", Vector) = (-.74,-65.16,19.54,.509)
        _Chin ("턱밑 경계 높이·기울기·부드러움·깊이", Vector) = (-136.6,.78,1.67,16)
        _Bounce ("반사광", Range(0,1)) = .852
        _Fringe ("앞머리 그늘", Range(0,2)) = 1
        _Gloss ("눈과 입술 반사", Range(0,2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("컬링", Float) = 0
        [HideInInspector] _ActorCameraVisibility ("카메라 가시도", Float) = 1
        [HideInInspector] _DitherTex ("디더", 2D) = "white" {}
        [ToggleUI] _UseActorDissolve ("사망 디졸브", Float) = 1
        [HDR] _ActorDissolveEdgeColor ("디졸브 경계색", Color) = (1.3,.83,.42,1)
        [HideInInspector] _ActorDissolve ("디졸브", Vector) = (0,0,1,0)
        [HideInInspector] _Cutoff ("불투명도", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Name "IllustrationForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma shader_feature_local _ _ILLUSTRATION_HAIR _ILLUSTRATION_RIBBON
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
                float4 _BaseColor, _NeckColor, _Shade, _LineColor, _FaceFrame, _Cheek, _Nose, _ProfileEye, _Lip, _Chin;
                float4 _ActorDissolve, _ActorDissolveEdgeColor, _DitherTex_TexelSize, _BaseMap_TexelSize;
                float _ActorCameraVisibility, _UseActorDissolve, _Cull, _Cutoff;
                float _Hair, _Ribbon, _Bounce, _Fringe, _Blush, _LineWidth, _Gloss;
            CBUFFER_END
            #include "CharacterSilkFade.hlsl"

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                #if !defined(_ILLUSTRATION_HAIR) && !defined(_ILLUSTRATION_RIBBON)
                    float4 tangent : TANGENT;
                #endif
                float2 uv : TEXCOORD0;
                // 얼굴 기준 자세의 위치와 UV 절개선까지의 거리로 정한 채색 비중
                float4 rest : TEXCOORD1;
                half4 occlusion : COLOR;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 rest : TEXCOORD3;
                half2 fogPitch : TEXCOORD4;
                half4 occlusion : TEXCOORD5;
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.occlusion = v.occlusion;
                o.fogPitch = half2(ComputeFogFactor(o.pos.z),0);
                #if !defined(_ILLUSTRATION_HAIR) && !defined(_ILLUSTRATION_RIBBON)
                    // 기준 자세의 정면 축을 스키닝된 법선과 접선으로 복원한다.
                    float axial = v.occlusion.a*2-1;
                    float3 tangent = TransformObjectToWorldDir(v.tangent.xyz);
                    float lengthOnPlane = sqrt(saturate(1-axial*axial));
                    float3 axis = o.normal*axial+tangent*lengthOnPlane;
                    float3 radial = o.normal*lengthOnPlane-tangent*axial;
                    float s,c;
                    sincos((v.occlusion.g*2-1)*PI,s,c);
                    float3 lateral = c*radial-s*cross(axis,radial)*GetOddNegativeScale();
                    float3 view = GetWorldSpaceNormalizeViewDir(o.world);
                    o.occlusion.a = saturate(dot(axis,view));
                    o.occlusion.g = dot(lateral,view);
                    o.fogPitch.y = dot(cross(axis,lateral),view)*GetOddNegativeScale();
                #endif
                #if defined(_ILLUSTRATION_RIBBON)
                    o.rest = v.rest;
                #else
                    o.rest = float4((v.rest.xyz-_FaceFrame.xyz)*_FaceFrame.w,v.rest.w);
                #endif
                return o;
            }

            float Spot(float2 q)
            {
                return exp2(-dot(q,q));
            }

            float Stroke(float d, float w)
            {
                float aa = max(.045, .58*fwidth(d));
                return saturate((w+aa-abs(d))/(2*aa))-saturate((aa-w-abs(d))/(2*aa));
            }

            half3 Illumination(Varyings i, half3 n, Light key, half3 sh)
            {
                half3 fill = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for(uint lightIndex=0; lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light lamp = GetAdditionalLight(lightIndex,i.world);
                            fill += lamp.color * lamp.distanceAttenuation * saturate(dot(n,lamp.direction));
                        }
                    #endif
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
                        Light lamp = GetAdditionalLight(lightIndex,i.world);
                        fill += lamp.color * lamp.distanceAttenuation * saturate(dot(n,lamp.direction));
                    LIGHT_LOOP_END
                #endif
                half3 sun = key.color*key.distanceAttenuation*lerp(.49,1,key.shadowAttenuation);
                half3 radiance = sh*.60 + sun*.76 + fill*.38;
                return lerp(clamp(radiance,.12,1.12),1,_Bounce);
            }

            #if !defined(_ILLUSTRATION_HAIR) && !defined(_ILLUSTRATION_RIBBON)
            half3 Details(half3 color, float3 p, half front, half nl, half nv, half3 view, half turn)
            {
                // 코끝의 두 면을 시선에 따라 잇는다. 반대편에서 코 전체가 빛나지 않게 한다.
                float2 q = (p.xy-_Nose.xy)/max(_Nose.zw,.01);
                // 콧등에서 코끝으로 이어지는 그림자 면은 사선에서 짧아지고 옆선에 흡수된다.
                float oblique = smoothstep(.08,.58,abs(view.y));
                q.y -= .138*oblique;
                q.x *= -(1+.397*smoothstep(.045,.53,1-view.x));
                float orient = 1-2*smoothstep(.035,.46,view.y);
                float nearSide = .067*q.y+.042+.108*q.y*q.y;
                float farSide = min(min(1.034-.676*q.y-.362*q.y*q.y,1.074+.679*q.y-.349*q.y*q.y),(q.y+1.02)/.52);
                float mid = (farSide+nearSide)*.5*orient;
                float extent = (farSide-nearSide)*(.19+.31*abs(orient));
                float plane = abs(q.x-mid)-extent;
                float aa = max(.06,.56*fwidth(plane));
                half facet = (1-smoothstep(-aa-.08,aa+.064,plane))*(.67+.33*abs(orient));
                half shine = Spot((q+float2(.21*orient,.1))/float2(.17,.414));
                half noseView = smoothstep(.12,.81,view.x)*front;
                half shadow = facet*smoothstep(-1.02,-.62,q.y)*smoothstep(_Nose.y-15,_Nose.y+1,p.y);
                color *= lerp(1,half3(.79,.666,.684),shadow*(.88-.12*nl)*smoothstep(.08,.62,nv)*noseView);
                color += half3(.173,.245,.231)*shine*_Gloss*smoothstep(.031,.4,nv)*noseView;
                // 옆으로 돌아갈 때 콧등의 짧은 선과 밝은 쪽 경계가 함께 보이도록 한다.
                float ridge = q.x*orient+.142*q.y*q.y-.101*q.y;
                half bevel = oblique*noseView*smoothstep(.56,.94,abs(orient))*smoothstep(.08,.39,nv);
                half mark = Stroke(ridge+.084,.053)*Spot(float2(0,(q.y+.043)/.62));
                color = lerp(color,_LineColor.rgb,bevel*mark*.83);
                // 입꼬리와 아랫입술의 높이를 따로 유지한다. 원거리에서는 선의 면적을 누적한다.
                float2 d = p.xy-_Lip.xy;
                float nearThreeQuarter = oblique * smoothstep(.49,.86,view.x);
                d.x -= 11.35*nearThreeQuarter*view.y;
                d.y -= 2.1*nearThreeQuarter;
                // 코 아래에서 올려다볼 때에도 입술의 돌출 깊이만큼 곡선을 보정한다.
                d.y -= clamp(p.z-88.7,-14,6)*clamp(view.z,-.36,.36)*view.x*.92;
                half farCorner = smoothstep(.42,.91,-view.y*sign(d.x));
                float u = abs(d.x)/max(.1,_Lip.z*(1+1.036*turn));
                float corners = smoothstep(.7,1.0,u);
                float curve = .2*Spot((abs(d.x)-4.4)*float2(.42,0))-.23*Spot(d*float2(.57,0))
                              +(1.32+.46*turn)*u*u+(1.07+.30*turn)*corners;
                float w = _Lip.w*(.825+.54*corners);
                half lipStroke = Stroke(d.y-curve,w)*(1-smoothstep(.96,1.04,u))*front;
                lipStroke *= 1-farCorner*smoothstep(.27,.94,u);
                half flush = Spot(d/float2(14.25,4.4))*front;
                color *= lerp(1,half3(1,.798,.811),flush);
                half3 pigment = lerp(half3(.455,.155,.158),half3(.023,.006,.005),smoothstep(.38,.99,u));
                pigment += half3(.072,.016,.014)*turn;
                color = lerp(color,pigment,lipStroke*(.79+.2*corners));
                half sheen = Spot((d+float2(2.4,3.47))/float2(1.56,.47)) +
                             .83*Spot((d+float2(-2.62,3.22))/float2(1.11,.44));
                return color+half3(.139,.224,.213)*sheen*front*_Gloss;
            }

            #else
            half3 HairColor(Varyings i, float3 p, half nl, half nv, half3 n, half3 l, half3 v)
            {
                // 가닥의 겹침은 정점의 가림값을 따르고 반사 띠는 시선과 표면의 방향을 따른다.
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half cavity = saturate(.67*i.occlusion.r+.52*i.occlusion.g);
                half fringe = i.occlusion.a;
                float side = abs(p.x);
                half top = smoothstep(-7,84,p.y);
                half tip = fringe*(1-smoothstep(12,122,p.y));
                half sun = smoothstep(-.31,.44,nl);
                half broad = smoothstep(-.23,.84,dot(n,SafeNormalize(l+v)));
                float parting = p.x*(1+.29*smoothstep(28,135,p.y))+.051*p.y+sin(p.y*.039+p.x*.023)*5;
                float swept = p.y-.0057*(p.z-11)*(p.z-11)+sin(p.y*.072+p.z*.043)*1.9;
                float grain = cos(parting*.72)*.41+sin(parting*1.87)*.36+sin(parting*.31)*.23;
                float horizontal = sin(swept*.6)*.36+cos(swept*1.68)*.34+sin(swept*.33)*.30;
                float fade = (1-fringe)*smoothstep(43,84,side)*smoothstep(-23,20,p.y);
                float strands = lerp(grain*(1-smoothstep(.24,1.41,fwidth(parting))),
                    horizontal*(1-smoothstep(.2,1.36,fwidth(swept))),fade);
                float dist = p.y-96+.49*side+.18*p.z-15.0*broad;
                half stripe = Spot(float2(dist/19,0))*smoothstep(20,77,p.z);
                half light = .72+.191*sun+.22*broad;
                half3 dye = lerp(tex,dot(tex,half3(.25,.5,.25)).xxx,.235)*_BaseColor.rgb;
                half3 shade = dye*light*(1-.437*cavity)*(1+.061*strands);
                half glint = pow(broad,6)*pow(saturate(nv),.65);
                half sheen = (.022*glint+.071*stripe)*(.55+top)*(.4+.7*sun)*(1-.53*cavity);
                half fine = smoothstep(.29,.86,strands)*smoothstep(.32,.85,broad);
                half edgeLight = smoothstep(39,94,side)*smoothstep(-39,21,p.z)*sun;
                sheen *= .93+.78*fine;
                shade += _Gloss*half3(1,.773,.776)*sheen*(1+.165*strands);
                shade += half3(.036,.022,.023)*edgeLight*(1-.86*cavity)*(.72+.28*strands);
                half liftTint = tip*(.231+.476*tip)*(.949+.119*strands)*(1-.68*smoothstep(41,78,side));
                // 앞머리 중심부는 얇은 모발 사이로 반사광이 더 많이 스며든다.
                half halo = fringe*(1-smoothstep(21,56,side))*Spot(float2((p.y-59)/35,0));
                liftTint += .248*halo*(.8+.2*strands)+.119*halo*(1-smoothstep(6,20,side));
                // 앞머리 아래의 피부 반사광과 잔끝이 같은 밝기로 뭉치지 않도록 끝의 곡률을 남긴다.
                liftTint *= .84+.153*smoothstep(.15,.71,nv);
                shade = lerp(shade,half3(.642,.376,.334),liftTint);
                shade *= 1-.205*fringe*smoothstep(36,61,p.x)*smoothstep(14,51,p.y);
                shade += half3(.024,.012,.011)*fringe*stripe*(.52+.48*sun);
                float crest = p.y-.0068*(p.z-11)*(p.z-11)-.19*side+.086*p.x;
                half sweep = smoothstep(.28,.94,broad)*smoothstep(39,79,side)*smoothstep(-61,13,p.y);
                half stroke = (.75+.25*strands)*Spot(float2((crest-72)/15,0));
                shade += half3(.087,.05,.046)*_Gloss*sweep*stroke*(1-cavity);
                shade *= 1-.126*sweep*(1-smoothstep(.06,.69,nv));
                half rim = pow(1-nv,3)*sun;
                shade += half3(.041,.026,.025)*rim*(1-cavity);
                // 빛이 넓게 번지는 정수리에 얇은 붓결을 남긴다.
                half plume = smoothstep(42,100,p.y)*smoothstep(40,85,p.z);
                half wisp = smoothstep(.06,.85,strands)*plume*(1-cavity);
                shade += half3(.004,.002,.002)*wisp*_Gloss;
                shade *= 1-.061*plume*(1-.3*wisp);
                // 앞쪽 다발은 원래 맵이 거의 단색이다. 곡률을 따라 구한 폭 방향 좌표로 비단결을 잇는다.
                // 폭 방향 좌표에 굵은 결, 얇은 속가닥, 비스듬한 반사 띠를 나눠 넣는다.
                float curl = 2.34*(i.occlusion.b-.55)+.163*sin(.042*p.y+.4*sign(p.x));
                half bundle = smoothstep(.019,.083,i.occlusion.b);
                float rib = curl+.114*sin(p.y*.055+2.26*curl)+.067*sin(.036*p.z+p.y*.021);
                half fiber = Spot(float2((rib+.24)*1.81,0))+.36*Spot(float2((rib-.59)*4.31,0));
                half gleam = Spot(float2((p.y+156+.34*p.z-curl*13)/55,0))+.84*Spot(float2((p.y+322+.34*p.z+curl*15)/42,0));
                float anti = 1-smoothstep(.039,.14,fwidth(rib));
                half ripple = (cos(rib*14)*.59+cos(rib*26+.046*p.z)*.27+sin(rib*47+.03*p.y)*.14)*anti;
                half under = Spot(float2((rib-.298)*4.38,0))+.72*Spot(float2((rib+.79)*4.8,0));
                half glimmer = (.022+.102*gleam)*fiber*(.84+.16*sun)*(1+.34*ripple);
                shade *= 1+bundle*(.148*ripple-.511*under-.166*(1-smoothstep(.03,.54,nv)));
                shade *= 1-.382*bundle*(.71+.29*cos(8*rib));
                shade += half3(1,.64,.63)*bundle*glimmer*_Gloss*(1-.81*cavity);
                // 가르마 양쪽은 바깥으로 넘겨진 큰 다발의 선에 맞춰 반사 띠가 번진다.
                float turnLine = p.y+.49*side+.003*side*side+7.5*sin(side*.099+p.y*.067);
                float frontLock = (1-fringe)*smoothstep(54,103,p.z)*smoothstep(20,43,side)*(1-smoothstep(60,92,side));
                float flare = Spot(float2((turnLine-143)/21,0))+.42*Spot(float2((turnLine-114)/11,0));
                shade += half3(.052,.03,.03)*_Gloss*frontLock*flare*(1-.673*cavity)*(.69+.23*fine+.15*strands);
                shade *= 1-.151*frontLock*smoothstep(30,59,p.x)*smoothstep(12,83,p.y);
                half ink = 1-smoothstep(.028,.31,nv);
                half lift = smoothstep(-74,17,p.y)*tip*(1-.68*smoothstep(43,75,side));
                return lerp(shade,_LineColor.rgb,saturate((.696-.415*lift)*_LineWidth*ink));
            }
            #endif

            #if defined(_ILLUSTRATION_RIBBON)
            // 머리 리본의 UV1은 길이와 폭, 매듭·고리·자락 구분, 접힌 면의 방향이다.
            half3 RibbonColor(float4 fold, half nl, half nv)
            {
                float u=fold.x, v=fold.y;
                float belt=saturate(1-fold.z);
                float tail=saturate(fold.z-1);
                float root=1-smoothstep(.08,.67,u);
                float weave=sin(6.8*v+1.2*sin(6*u)+.6*fold.w);
                float edge=max(abs(v),max(abs(2*u-1)*belt,u*u));
                float inner=smoothstep(.68,.9,edge)*(1-smoothstep(.93,.99,edge));
                float x=v-.2*sin(6*u+.26);
                float broad=Spot(float2((x+.37)*2.45,0));
                float tuck=Spot(float2((x-.17)*4.2,0));
                float knot=sin(17*u+1.8*v+.2*cos(v*4))+.4*cos(26*u-2*v);
                float silk=lerp(.107*weave-.29*tuck+.216*broad,.16*knot,belt);
                half diffuse=smoothstep(-.65,.67,nl);
                half value=.907+.202*diffuse+(1-.69*tail)*silk;
                float pleat=v-.25*sin(7*u+.36)-.321;
                float facet=saturate(.62+1.6*weave)*Spot(float2(pleat*1.9,(u-.55)*2.5));
                value+=.146*facet-.087*(1-belt)*root;
                float curl=v+.255*sin(6.3*u-.15)-.2;
                float mask=smoothstep(-.61,-.43,curl)*(1-smoothstep(-.26,-.18,curl+.16*u));
                float crease=.65*mask+.29*smoothstep(.2,.26,curl-.1*u);
                value-=.227*crease*(1-belt)*(1-tail)*(.92-.26*u);
                value+=.11*inner;
                value-=.135*(1-smoothstep(.013,.068,abs(v+.16-.78*u)))*(1-tail)*(1-u);
                half gloss=saturate(.44*inner+pow(saturate(.47+.5*nl),3)*.74+.23*broad);
                half3 cloth=_BaseColor.rgb*value*(1-.23*root*(1-belt));
                cloth+=half3(.138,.156,.158)*gloss*_Gloss;
                float aa=max(.013,.63*fwidth(edge));
                half hem=smoothstep(.972-aa,.991+aa,edge);
                half ink=max(1-smoothstep(.04,.37,nv),hem*.76);
                return lerp(cloth,_LineColor.rgb,saturate(ink*_LineWidth));
            }
            #endif

            half4 Frag(Varyings i, FRONT_FACE_TYPE frontFace:FRONT_FACE_SEMANTIC) : SV_Target
            {
                ClipCameraFade(i.pos.xy);
                half edge = ClipDeathDissolve(i.world);
                half3 n = SafeNormalize(i.normal)*IS_FRONT_VFACE(frontFace,1,-1);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 sc = ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 sc = TransformWorldToShadowCoord(i.world);
                #endif
                Light key = GetMainLight(sc);
                #if defined(_ILLUSTRATION_HAIR) || defined(_ILLUSTRATION_RIBBON)
                    key.direction = PlayerKeyDirection(key.direction);
                #endif
                half nl = dot(n,key.direction);
                half nv = abs(dot(n,v));
                float3 p = i.rest.xyz;
                float side = abs(p.x);
                #if defined(_ILLUSTRATION_RIBBON)
                half3 color = RibbonColor(i.rest,nl,nv);
                #elif defined(_ILLUSTRATION_HAIR)
                half3 color = HairColor(i,p,nl,nv,n,key.direction,v);
                #else
                half front = smoothstep(32,64,p.z);
                half cheek = Spot((float2(side,p.y)-_Cheek.xy)/max(_Cheek.zw,.01))*front;
                half brow = smoothstep(3,56,p.y+.23*side)*smoothstep(22,65,p.z);
                half temple = smoothstep(52,87,side)*(1-smoothstep(45,83,abs(p.y-1)))*smoothstep(-13,30,p.z);
                half3 skin = _BaseColor.rgb;
                skin *= lerp(1,half3(.977,.88,.893),cheek*_Blush);
                skin *= lerp(1,half3(.672,.507,.551),saturate((.227*brow+.57*temple)*_Fringe));
                // 4면도에서 본 눈의 깊이로 같은 홍채 채색을 구부린다. 정면과 반대편 눈은 원래 UV를 쓴다.
                half turn = pow(saturate(abs(i.occlusion.g)),7);
                float lateral = saturate(i.occlusion.g*sign(p.x));
                float wrap = smoothstep(.53,.993,lateral)*lerp(.18,1,pow(lateral,6));
                float eyeRegion = smoothstep(9,24,side)*smoothstep(33,46,p.z)*(1-smoothstep(21,32,abs(p.y)));
                float offset = (_ProfileEye.x+_ProfileEye.y*p.y-p.z)/max(.01,_ProfileEye.z);
                float across = .1565+.00687*offset-.00359*max(0,offset-5);
                float fanning = smoothstep(5.4,18.3,offset);
                float contour = p.y*(1+.73*fanning)-2.21*fanning;
                float2 profileUV = float2(.52-sign(p.x)*across,.5105+.00249*contour/max(.01,_ProfileEye.w));
                // 비스듬히 보았을 때 눈썹 아래의 윗눈꺼풀에 눌리는 홍채를 완만하게 보정한다.
                float aperture = smoothstep(.09,.50,abs(i.occlusion.g))*(1-smoothstep(.56,.88,abs(i.occlusion.g)));
                float farEye = smoothstep(.07,.44,-i.occlusion.g*sign(p.x))*aperture*eyeRegion;
                i.uv.x += .0043*sign(p.x)*farEye;
                i.uv.y -= .00257*aperture*eyeRegion*lerp(1.04,1.195,smoothstep(-.1,.33,lateral));
                i.uv = lerp(i.uv,profileUV,wrap*eyeRegion);
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                // 눈가만 원본의 가는 속눈썹과 작은 반사점을 복원한다.
                half eyes = (1-smoothstep(16,27,abs(p.y)))*smoothstep(14,26,side)*max(front,wrap*eyeRegion);
                float2 pixel = _BaseMap_TexelSize.xy;
                float2 dx = ddx(i.uv);
                float2 dy = ddy(i.uv);
                float footprint = max(length(dx*_BaseMap_TexelSize.zw),length(dy*_BaseMap_TexelSize.zw));
                UNITY_BRANCH if(eyes>.01 && footprint<2)
                {
                    half3 neighbours = SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv+float2(pixel.x,0),dx,dy).rgb
                               + SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv-float2(pixel.x,0),dx,dy).rgb
                               + SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv+float2(0,pixel.y),dx,dy).rgb
                               + SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,i.uv-float2(0,pixel.y),dx,dy).rgb;
                    tex = max(tex*.70, tex+.48*(tex-.25*neighbours)*eyes*(1-smoothstep(.97,2,footprint)));
                }
                half dark = 1-smoothstep(.21,.55,tex.g);
                half3 smoke = lerp(tex,dot(tex,half3(.23,.57,.20)),.154*eyes);
                tex = lerp(tex,smoke,dark);
                half3 wash = tex*half3(.876,.834,.843);
                half3 paint = lerp(wash,tex*half3(.957,1.017,1.085),dark);
                half lid = smoothstep(1,9,p.y)*(1-smoothstep(36,53,p.y))*front;
                // 위쪽 홍채에는 옅은 하늘색이 비치고, 눈꼬리에서 관자놀이 쪽으로 빛이 줄어든다.
                half outerEye = smoothstep(48,69,side)*eyes;
                half eyebrow = smoothstep(24,34,p.y)*(1-smoothstep(47,58,p.y))*front;
                half iris = (1-smoothstep(.065,.255,tex.g))*eyes*(1-smoothstep(9,17,abs(p.y)));
                paint *= lerp(1,half3(1.015,.995,1.015),dark*lid);
                paint *= 1+.22*aperture*lateral*eyes;
                paint *= 1-.022*farEye*dark*eyes;
                // 정측면에서 안와와 옆머리의 겹그림자가 홍채와 흰자에 과하게 얹히지 않도록 한다.
                float2 ellipse = float2((offset-4.3)/13.4,(p.y-.17*offset)/13.65);
                half sideEye = wrap*eyes*(1-smoothstep(.79,1.42,dot(ellipse,ellipse)));
                half brown = (1-smoothstep(.05,.30,tex.g))*(1-smoothstep(6.1,9.2,abs(offset)));
                half3 tint = lerp(half3(1.341,1.4,1.325),half3(1.625,1.372,1.149),brown);
                paint *= lerp(1,tint,sideEye);
                paint += half3(.006,.004,.0038)*aperture*lateral*eyes;
                // 눈의 작은 반사점은 위쪽의 탁한 흰자와 분리한다.
                half sparkle = smoothstep(.42,.78,tex.g)*smoothstep(.01,.29,dark+tex.b-tex.r+.1);
                paint += half3(.065,.061,.058)*sparkle*eyes*_Gloss;
                paint += half3(.0008,.0039,.0071)*iris;
                // 눈꼬리가 관자놀이에 닿는 쪽으로 속눈썹의 먹색을 옅게 이어 준다.
                paint *= lerp(1,half3(.951,.939,.945),eyes*(1-.78*dark)*smoothstep(-24,4,p.y));
                paint *= lerp(1,half3(.852,.853,.894),outerEye*(1-.31*dark));
                paint *= lerp(1,half3(.593,.621,.677),eyebrow*(1-smoothstep(.225,.506,tex.g)));
                float2 mouth = p.xy-_Lip.xy;
                mouth.x /= 1+1.036*turn;
                half lips = (1-smoothstep(20.4,26,abs(mouth.x)))*(1-smoothstep(4,9,abs(mouth.y)))*front;
                half pigmentWeight = lerp(.31,1,max(max(dark,eyes),1-front))*(1-lips);
                half3 color = lerp(skin,paint,saturate(i.rest.w)*pigmentWeight);
                half occlusion = saturate((.98*i.occlusion.r+.55*i.occlusion.b-.11)*_Fringe);
                half hairShadow = occlusion*smoothstep(-66,23,p.y)*(1-smoothstep(74,100,side));
                color *= lerp(1,half3(.585,.37,.419),hairShadow*(1-.50*sideEye));
                // 눈 아래에서 바깥 볼로 이어지는 온기와 안쪽으로 돌아드는 빛을 나눈다.
                half warmth = Spot(float2((side-60)/20,(p.y+19)/11))*front;
                color *= lerp(1,half3(.997,.987,.986),warmth*_Blush);
                color = Details(color,p,front,nl,nv,half3(i.occlusion.a,i.occlusion.g,i.fogPitch.y),turn);
                // 두 재질 모두 같은 좌표로 턱 그림자를 계산한다. 옆목에서는 귀 뒤로 올라간다.
                float y0 = _Chin.x+_Chin.y*(sqrt(p.x*p.x+32)-5.66)+.77*max(0,_Chin.w-p.z);
                float d = p.y-y0;
                float penumbra = max(_Chin.z,.55*fwidth(d));
                half cover = smoothstep(-penumbra,penumbra,d);
                half throat = 1-smoothstep(20,38,p.z);
                half jaw = (1-smoothstep(-98,-64,p.y))*(1-smoothstep(32,49,side))*throat;
                half cast = cover*jaw;
                half band = smoothstep(-.52,.04,nl);
                color *= lerp(1,half3(.922,.855,.879),(1-band)*(.63-.42*front));
                half lower = (1-smoothstep(-115,-87,p.y))*throat;
                color = lerp(color,_NeckColor.rgb,lower);
                color *= lerp(1,_Shade.rgb,cast);
                half scalp = (1-smoothstep(-38,-3,p.z))*smoothstep(4,37,p.y);
                scalp = max(scalp,(1-smoothstep(-59,-19,p.z))*smoothstep(-71,-14,p.y));
                scalp = max(scalp,(1-smoothstep(22,40,p.z))*smoothstep(18,31,p.y));
                color = lerp(color,half3(.041,.024,.028),scalp);
                // 빛과 거리에 따라 턱의 유색 윤곽을 가늘게 유지한다.
                float distanceToEdge = nv/(.001+2.26*max(.049,fwidth(dot(n,v))));
                float ink = 1-smoothstep(.43,1.98,distanceToEdge/max(.01,_LineWidth));
                half rim = (1-smoothstep(.04,.46,nv))*smoothstep(.22,.64,nl);
                color += half3(.154,.13,.103)*rim*front*(1-lips)*(1-eyes)*(1-brow);
                half outline = ink*smoothstep(7,27,p.z)*(1-smoothstep(-45,-9,p.y));
                half earInk = smoothstep(67,84,side)*(1-smoothstep(2,20,p.z))*(1-smoothstep(42,58,abs(p.y+22)));
                outline += earInk*ink*.73;
                color *= lerp(1,half3(.88,.749,.792),earInk*(.23+.63*i.occlusion.r));
                half silhouette = 1-smoothstep(.07,.5,i.occlusion.a);
                half profile = silhouette*smoothstep(69,78,p.z)*(1-smoothstep(9,20,side))*
                               (1-smoothstep(59,85,abs(p.y+27)));
                outline *= (1-lips)*(1-smoothstep(82,88,p.z));
                outline = max(outline,profile*ink*(1-lips*smoothstep(2,7,side)));
                half nostril = (1-smoothstep(8,18,side))*(1-smoothstep(4,9,abs(p.y-_Nose.y+8)));
                outline *= 1-.68*nostril*smoothstep(.16,.62,nv);
                color = lerp(color,_LineColor.rgb,saturate(outline*.94*_LineWidth));
                // 닫힌 입술 사이에서는 기존 입 안쪽의 깊이를 따라 짙어지게 한다.
                half3 cavity = lerp(half3(.145,.031,.036),half3(.33,.105,.092),smoothstep(5,70,p.z));
                color = lerp(color,cavity,saturate(-i.rest.w)*(1-.71*turn));
                #endif
                half3 sh = max(0,SampleSH(n));
                half3 light = Illumination(i,n,key,sh);
                #if !defined(_ILLUSTRATION_HAIR) && !defined(_ILLUSTRATION_RIBBON)
                    // 목 통합선의 아래쪽은 같은 색을 조명 독립적으로 채색한다.
                    light = lerp(light,1,lower);
                    color *= light;
                #else
                    half dim = PlayerDim(key.color*key.distanceAttenuation,sh);
                    color = PlayerFabric(color*light,color,dim,nl,nv,_Hair);
                #endif
                return half4(MixFog(color+edge*_ActorDissolveEdgeColor.rgb,i.fogPitch.x),1);
            }
            ENDHLSL
        }
        UsePass "UPlayground/Character/CharacterToon/DepthOnly"
        UsePass "UPlayground/Character/CharacterToon/DepthNormalsOnly"
        UsePass "UPlayground/Character/CharacterToon/ShadowCaster"
    }
}
