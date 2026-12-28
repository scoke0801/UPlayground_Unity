#ifndef UPLAYGROUND_SKIN_PORTRAIT_INCLUDED
#define UPLAYGROUND_SKIN_PORTRAIT_INCLUDED

float PortraitSpot(float2 q)
{
    return exp2(-dot(q,q));
}

float PortraitStroke(float d, float w)
{
    float aa = max(.045, .58*fwidth(d));
    return saturate((w+aa-abs(d))/(2*aa))-saturate((aa-w-abs(d))/(2*aa));
}

half3 PortraitDetails(half3 color, float3 p, half front, half nl, half nv, half3 view, half turn)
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
    half shine = PortraitSpot((q+float2(.21*orient,.1))/float2(.17,.414));
    half noseView = smoothstep(.12,.81,view.x)*front;
    half shadow = facet*smoothstep(-1.02,-.62,q.y)*smoothstep(_Nose.y-15,_Nose.y+1,p.y);
    color *= lerp(1,half3(.79,.666,.684),shadow*(.88-.12*nl)*smoothstep(.08,.62,nv)*noseView);
    color += half3(.173,.245,.231)*shine*_Gloss*smoothstep(.031,.4,nv)*noseView;
    // 옆으로 돌아갈 때 콧등의 짧은 선과 밝은 쪽 경계가 함께 보이도록 한다.
    float ridge = q.x*orient+.142*q.y*q.y-.101*q.y;
    half bevel = oblique*noseView*smoothstep(.56,.94,abs(orient))*smoothstep(.08,.39,nv);
    half mark = PortraitStroke(ridge+.084,.053)*PortraitSpot(float2(0,(q.y+.043)/.62));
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
    float curve = .2*PortraitSpot((abs(d.x)-4.4)*float2(.42,0))-.23*PortraitSpot(d*float2(.57,0))
                  +(1.32+.46*turn)*u*u+(1.07+.30*turn)*corners;
    float w = _Lip.w*(.825+.54*corners);
    half lipStroke = PortraitStroke(d.y-curve,w)*(1-smoothstep(.96,1.04,u))*front;
    lipStroke *= 1-farCorner*smoothstep(.27,.94,u);
    half flush = PortraitSpot(d/float2(14.25,4.4))*front;
    color *= lerp(1,half3(1,.798,.811),flush);
    half3 pigment = lerp(half3(.455,.155,.158),half3(.023,.006,.005),smoothstep(.38,.99,u));
    pigment += half3(.072,.016,.014)*turn;
    color = lerp(color,pigment,lipStroke*(.79+.2*corners));
    half sheen = PortraitSpot((d+float2(2.4,3.47))/float2(1.56,.47)) +
                 .83*PortraitSpot((d+float2(-2.62,3.22))/float2(1.11,.44));
    return color+half3(.139,.224,.213)*sheen*front*_Gloss;
}

half3 PortraitLipTint(half3 skin, float2 q)
{
    // 입꼬리가 꺾인 면을 지나도 한 줄로 가늘게 닫히도록 폭과 끝의 경사를 함께 줄인다.
    float u = min(1.25,abs(q.x)/max(_Lips.z,.01));
    float center = exp2(-u*u*24);
    float cupid = exp2(-pow(abs(u-.31)*5.4,2));
    float y = q.y+.418*center-.076*cupid-.907*smoothstep(.53,1.09,u);
    float taper = smoothstep(.79,1.03,u);
    float width = _Lips.w*(.91+.15*smoothstep(.64,.85,u)-.42*taper);
    float lipLine = PortraitStroke(y,width)*(1-smoothstep(.93,1.025,u));
    // 윗입술과 아랫입술의 채도 차이와 아랫입술의 반사만 남기고 입 바깥의 번짐은 줄인다.
    half upper = PortraitSpot(float2(u*1.66,(y-.81)*.82));
    half lower = PortraitSpot(float2(u*1.48,(y+1.42)*.54));
    skin *= lerp(1,half3(.985,.885,.883),upper);
    skin *= lerp(1,half3(1.021,.727,.72),lower);
    skin *= lerp(1,half3(.979,.911,.903),PortraitSpot(float2(u*2.5,(y+3.42)*1.18)));
    half3 ink = lerp(_LipColor.rgb,half3(.091,.021,.037),smoothstep(.64,.94,u));
    skin = lerp(skin,ink,lipLine*(1-.22*center));
    half glint = PortraitSpot(float2((q.x-1.36)*1.50,(q.y+2.23)*4.2))
               +.68*PortraitSpot(float2((q.x+2.05)*2.36,(q.y+1.99)*4.7));
    return skin+half3(.235,.37,.311)*glint*_Gloss;
}

half3 PortraitNoseTint(half3 skin, float2 d, float depth, half facing, half side, half viewY)
{
    // 삼각형으로 읽히는 작은 코끝 반사면과 반대편 볼에 이어지는 옅은 그림자
    float2 q = (d-float2(-.94,0))/max(_Nose.zw,.01);
    float left = max(max(-.056*q.y-q.x,q.x+.86*q.y-.88),.68*q.x-q.y-.60);
    float right = max(max(q.x+.13*q.y-.015,-q.x+.98*abs(q.y+.27)-1.04),abs(q.y+.27)-.59);
    float aa = max(.117,.79*fwidth(left));
    half frontal = 1-smoothstep(.157,.538,abs(side));
    half reflection = (1-smoothstep(-aa,aa,left))*smoothstep(.12,.91,facing)*frontal;
    half shadow = (1-smoothstep(-.152,.198,right))*smoothstep(.04,.89,facing)*.81;
    skin *= lerp(1,half3(.902,.715,.779),shadow*frontal);
    skin = lerp(skin,half3(1,.878,.852),saturate(reflection*_Gloss*(.21+.79*frontal)));
    float dot1 = PortraitSpot((d-float2(-.13,-6.18))/float2(.254,1.13));
    float dot2 = PortraitSpot((d-float2(-3.26,-5.88))/float2(.449,.608));
    float2 wing = d-float2(side*6.6,-6.35);
    wing.y += .14*side*wing.x;
    float nostril = PortraitSpot(wing/float2(1.34,.405));
    half crease = saturate((dot1*.64+dot2*.39)*frontal*frontal+nostril*.52*(1-frontal));
    skin *= 1-half3(.73,1,.944)*crease*saturate(1.12/max(.1,fwidth(d.x)));

    // 코끝을 지나는 수직면에서 빛과 그림자의 경계를 한 번만 구한다.
    // 사선에서는 코 아래의 짧은 모서리를 유지하고, 측면에 닿으며 외곽선에 합친다.
    float yaw = abs(side);
    half turn = (1-frontal)*(1-smoothstep(.731,.876,yaw))*(1-smoothstep(19,34,abs(d.x)));
    // 낮은 카메라에서는 코 밑의 실제 면이 드러나므로 수직으로 그렸던 선을 걷는다.
    half belowView = smoothstep(.06,.51,-viewY);
    turn *= 1-.78*belowView;
    float lateral = d.x*sqrt(saturate(1-side*side))-side*(depth-102.8);
    float apex = d.y+1.92;
    float tip = 9.88*smoothstep(.12,.461,yaw)*(1-.93*smoothstep(.514,.797,yaw));
    float slope = .42*apex-.96*sqrt(apex*apex+.42)+.008*pow(clamp(apex,0,20),2);
    float ridge = -sign(side)*lateral-yaw*tip-lerp(.60,.73,smoothstep(.45,.72,yaw))*slope;
    half area = smoothstep(-12,-6,d.y)*(1-smoothstep(6,18,d.y));
    half edge = PortraitStroke(ridge,.24)*area*(1-.6*belowView);
    half soft = PortraitSpot(float2(ridge*.24,(apex+1)*.127));
    half lit = smoothstep(-.17,.74,ridge)*(1-smoothstep(.64,12,ridge))*area;
    half plane = (1-smoothstep(-.64,1.34,ridge))*soft;
    half below = PortraitSpot(float2((ridge+3)*.16,(apex+3.3)*.19));
    skin *= 1-half3(.21,.29,.28)*turn*(1.36*edge+.46*plane+.27*below);
    half highlight = PortraitStroke(ridge-.72,.38)*area;
    skin += half3(.141,.172,.155)*turn*(lit+highlight*_Gloss);
    return skin;
}

// UV1.xyz는 기준 자세의 mm 좌표, UV1.w는 채색 또는 입안 마스크다.
// 홍채 채색은 원본 투영을 유지하고 피부 음영과 턱밑 처리는 공용 조명에 넘긴다.
half3 DecodeProjectedPaint(Varyings i, Light key, half dim, out half skinMask, out half blush, out half neck)
{
    float3 p = (i.uv1.xyz-_FaceFrame.xyz)*_FaceFrame.w;
    float side = abs(p.x);
    half3 v = GetWorldSpaceNormalizeViewDir(i.world);
    half3 n = SafeNormalize(i.normal);
    half nv = abs(dot(n,v));
    half nl = dot(n,key.direction);

    // 스킨 변형 후의 접선과 색 채널로 시선을 머리 기준 좌표로 옮긴다.
    float axial = i.pigment.a*2-1;
    float3 tangent = SafeNormalize(i.tangent.xyz);
    float extent = sqrt(saturate(1-axial*axial));
    float3 axis = n*axial+tangent*extent;
    float3 radial = n*extent-tangent*axial;
    float s,c;
    sincos((i.pigment.g*2-1)*PI,s,c);
    float3 right = c*radial-s*cross(axis,radial)*GetOddNegativeScale();
    half viewFront = saturate(dot(axis,v));
    half viewRight = dot(right,v);
    half viewUp = dot(cross(axis,right),v)*GetOddNegativeScale();
    half front = smoothstep(32,64,p.z);
    half cheek = PortraitSpot((float2(side,p.y)-_Cheek.xy)/max(_Cheek.zw,.01))*front;
    half brow = smoothstep(3,56,p.y+.23*side)*smoothstep(22,65,p.z);
    half temple = smoothstep(52,87,side)*(1-smoothstep(45,83,abs(p.y-1)))*smoothstep(-13,30,p.z);
    half3 skin = _SourceTone.rgb;
    skin *= lerp(1,half3(.672,.507,.551),saturate((.227*brow+.57*temple)*_Fringe));
    // 4면도에서 본 눈의 깊이로 같은 홍채 채색을 구부린다. 정면과 반대편 눈은 원래 UV를 쓴다.
    half turn = pow(saturate(abs(viewRight)),7);
    float lateral = saturate(viewRight*sign(p.x));
    float wrap = smoothstep(.53,.993,lateral)*lerp(.18,1,pow(lateral,6));
    float eyeRegion = smoothstep(9,24,side)*smoothstep(33,46,p.z)*(1-smoothstep(21,32,abs(p.y)));
    float offset = (_ProfileEye.x+_ProfileEye.y*p.y-p.z)/max(.01,_ProfileEye.z);
    float across = .1565+.00687*offset-.00359*max(0,offset-5);
    float fanning = smoothstep(5.4,18.3,offset);
    float contour = p.y*(1+.73*fanning)-2.21*fanning;
    float2 profileUV = float2(.52-sign(p.x)*across,.5105+.00249*contour/max(.01,_ProfileEye.w));
    // 비스듬히 보았을 때 눈썹 아래의 윗눈꺼풀에 눌리는 홍채를 완만하게 보정한다.
    float aperture = smoothstep(.09,.50,abs(viewRight))*(1-smoothstep(.56,.88,abs(viewRight)));
    float farEye = smoothstep(.07,.44,-viewRight*sign(p.x))*aperture*eyeRegion;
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
    paint *= 1+dim*_PlayerDimDetail.z*(1.5*sparkle*eyes+iris*saturate(-.14*p.y));
    // 눈꼬리가 관자놀이에 닿는 쪽으로 속눈썹의 먹색을 옅게 이어 준다.
    paint *= lerp(1,half3(.951,.939,.945),eyes*(1-.78*dark)*smoothstep(-24,4,p.y));
    paint *= lerp(1,half3(.852,.853,.894),outerEye*(1-.31*dark));
    paint *= lerp(1,half3(.593,.621,.677),eyebrow*(1-smoothstep(.225,.506,tex.g)));
    float2 mouth = p.xy-_Lip.xy;
    mouth.x /= 1+1.036*turn;
    half lips = (1-smoothstep(20.4,26,abs(mouth.x)))*(1-smoothstep(4,9,abs(mouth.y)))*front;
    // 눈가의 원화 채색을 눈꺼풀 곡선 안에 남기고 아래쪽은 볼의 피부색에 연결한다.
    float2 socket = float2((side-40)/28,(p.y-.10*(side-40))/15);
    half paintedEye = eyes*max(wrap,1-smoothstep(.68,1.65,dot(socket,socket)));
    half pigmentWeight = lerp(.31,1,max(max(dark,paintedEye),1-front))*(1-lips);
    half3 color = lerp(skin,paint,saturate(i.uv1.w)*pigmentWeight);
    half occlusion = saturate((.98*i.pigment.r+.55*i.pigment.b-.11)*_Fringe);
    half hairShadow = occlusion*smoothstep(-66,23,p.y)*(1-smoothstep(74,100,side));
    color *= lerp(1,half3(.585,.37,.419),hairShadow*(1-.50*sideEye)*(1-.27*dim));
    // 눈 아래에서 바깥 볼로 이어지는 온기와 안쪽으로 돌아드는 빛을 나눈다.
    half warmth = PortraitSpot(float2((side-60)/20,(p.y+19)/11))*front;
    blush = saturate(cheek+warmth*.15);
    color = PortraitDetails(color,p,front,nl,nv,half3(viewFront,viewRight,viewUp),turn);
    // 두 재질 모두 같은 좌표로 턱 그림자를 계산한다. 옆목에서는 귀 뒤로 올라간다.
    float y0 = _Chin.x+_Chin.y*(sqrt(p.x*p.x+32)-5.66)+.77*max(0,_Chin.w-p.z);
    float d = p.y-y0;
    float penumbra = max(max(_Chin.z,.01),.55*fwidth(d));
    penumbra += 5*dim;
    half cover = smoothstep(-penumbra,penumbra,d);
    half throat = 1-smoothstep(20,38,p.z);
    half jaw = (1-smoothstep(-98,-64,p.y))*(1-smoothstep(32,49,side))*throat;
    neck = cover*jaw;
    half lower = (1-smoothstep(-115,-87,p.y))*throat;
    color = lerp(color,_SourceTone.rgb,lower);
    half scalp = (1-smoothstep(-38,-3,p.z))*smoothstep(4,37,p.y);
    scalp = max(scalp,(1-smoothstep(-59,-19,p.z))*smoothstep(-71,-14,p.y));
    scalp = max(scalp,(1-smoothstep(22,40,p.z))*smoothstep(18,31,p.y));
    color = lerp(color,half3(.041,.024,.028),scalp);
    // 빛과 거리에 따라 턱의 유색 윤곽을 가늘게 유지한다.
    float distanceToEdge = nv/(.001+2.26*max(.049,fwidth(dot(n,v))));
    float ink = 1-smoothstep(.43,1.98,distanceToEdge/max(.01,_LineWidth));
    half outline = ink*smoothstep(7,27,p.z)*(1-smoothstep(-45,-9,p.y));
    half earInk = smoothstep(67,84,side)*(1-smoothstep(2,20,p.z))*(1-smoothstep(42,58,abs(p.y+22)));
    outline += earInk*ink*.73;
    color *= lerp(1,half3(.88,.749,.792),earInk*(.23+.63*i.pigment.r));
    half silhouette = 1-smoothstep(.07,.5,viewFront);
    half profile = silhouette*smoothstep(69,78,p.z)*(1-smoothstep(9,20,side))*
                   (1-smoothstep(59,85,abs(p.y+27)));
    outline *= (1-lips)*(1-smoothstep(82,88,p.z));
    outline = max(outline,profile*ink*(1-lips*smoothstep(2,7,side)));
    half nostril = (1-smoothstep(8,18,side))*(1-smoothstep(4,9,abs(p.y-_Nose.y+8)));
    outline *= 1-.68*nostril*smoothstep(.16,.62,nv);
    color = lerp(color,_LineColor.rgb,saturate(outline*.94*_LineWidth));
    // 닫힌 입술 사이에서는 기존 입 안쪽의 깊이를 따라 짙어지게 한다.
    half3 cavity = lerp(half3(.145,.031,.036),half3(.33,.105,.092),smoothstep(5,70,p.z));
    color = lerp(color,cavity,saturate(-i.uv1.w)*(1-.71*turn));
    half lipInk=PortraitSpot(mouth/float2(17,2.6))*front;
    skinMask = saturate(1-scalp)*(1-saturate(-i.uv1.w))*(1-lipInk)*(1-saturate(outline));
    skinMask *= 1-saturate(i.uv1.w)*max(paintedEye,dark)*(1-lower);
    return color;
}

// 기준 자세의 mm 좌표에서 빛을 향한 면은 양수, 그늘은 음수로 둔다.
// 코 아래에서 턱끝까지는 직선의 부호 거리, 위쪽은 콧등을 감싸는 면으로 이어진다.
half PortraitFaceSDF(float3 p, float3 light)
{
    float horizontal = length(light.xz);
    float side = light.x < 0 ? -p.x : p.x;
    float az = light.z/max(.001,horizontal);
    float2 q = float2(side,p.y-_Nose.y);
    // 사선에서 입술의 돌출부 때문에 경계가 꺾이지 않도록 깊이까지 포함한 평면을 쓴다.
    float3 plane = normalize(float3(1,-.39,1));
    float lower = dot(float3(q.x,q.y+6.4,p.z-93.65),plane);
    lower = lerp(lower,q.x+1.1,smoothstep(7,23,abs(q.x)));
    float bridge = smoothstep(-5,13,q.y);
    float upper = q.x+4.35+8.2*bridge+10*smoothstep(9,28,q.y);
    float d = lerp(lower,upper,smoothstep(-6,0,q.y));
    // 측광에서 입술을 지나는 경계는 얇게, 볼과 눈가에서는 넓게 푼다.
    d += (az-.36)*85+6*(light.y-.5);
    d -= .63*max(0,63-p.z);
    float width = _Softness*(4.6+14*bridge+17*smoothstep(4,37,abs(p.x)));
    float aa = max(width,.64*fwidth(d));
    half band = smoothstep(-aa,aa,d);
    return lerp(.53+.28*light.y,band,smoothstep(.04,.39,horizontal));
}

// 턱에서 귀를 향해 올라가는 그늘의 높이와 방향은 목의 기준 자세에서 정한다.
half PortraitJawSDF(float3 p, float3 light)
{
    float x = p.x+light.x*8;
    float bend = sqrt(x*x+12)-3.46;
    float rise = _Jaw.y*bend+4*max(0,light.z)-8*light.y;
    float d = (p.y-_Jaw.x-rise+.35*max(0,_Jaw.w-p.z))*rsqrt(1+_Jaw.y*_Jaw.y);
    float width = max(_Jaw.z*.64,.64*fwidth(d));
    return smoothstep(-width,width,d)*(.72+.28*smoothstep(0,19,d));
}

// UV1.xy와 UV2.x는 기준 자세의 mm 좌표, UV1.z는 머리의 우측 축 성분,
// UV2.y는 눈꺼풀과 눈썹을 얼굴과 구분하는 부위 번호다.
half3 DecodeVertexPaint(Varyings i, half3 tex, out half skinMask, out half blush, out half neck)
{
    float3 p = float3(i.uv1.xy,i.uv2.x);
    skinMask = 1;
    neck = 0;
    blush = 0;
    if (_Part == 3)
    {
        float y = p.y-_Jaw.x-_Jaw.y*(sqrt(p.x*p.x+10)-3.16)+.6*max(0,_Jaw.w-p.z);
        float aa = max(max(_Jaw.z,.01),.62*fwidth(y));
        half shade = smoothstep(-aa,aa,y)*(.35+.65*smoothstep(-14,28,y));
        neck = saturate(.6*shade+.4*smoothstep(_Jaw.x-1,_Jaw.x+23,p.y));
        return _SourceTone.rgb;
    }
    half3 pigment = SRGBToLinear(i.pigment.rgb);
    if (i.uv2.y>.5)
    {
        float base = min(i.uv.y,1-i.uv.y);
        float core = smoothstep(.04,.26,base);
        half inkGlint = PortraitSpot((i.uv-float2(.44,.31))*float2(7,10));
        pigment *= lerp(1.54,.90,core);
        pigment += lerp(.027,.012,core)*inkGlint;
        half shine = PortraitSpot((i.uv-float2(.63,.47))*float2(16,23));
        pigment += _Gloss*half3(.041,.028,.046)*shine;
        if (i.uv2.y>1.5)
        {
            // 얇은 눈썹 결은 멀리서 하나의 색면으로 합친다.
            float lines = 6.7*i.uv.y+4.6*i.uv.x;
            pigment *= 1+.154*cos(lines*3.1)*saturate(1-.65*fwidth(lines));
            pigment += half3(.055,.042,.044)*inkGlint;
        }
        skinMask = 0;
        return pigment;
    }
    half3 n = SafeNormalize(i.normal);
    half3 v = GetWorldSpaceNormalizeViewDir(i.world);
    half nv = abs(dot(n,v));
    float3 right = SafeNormalize(i.tangent.xyz)*sqrt(saturate(1-i.uv1.z*i.uv1.z))+n*i.uv1.z;
    half sideView = dot(right,v);
    float front = smoothstep(32,60,p.z);
    float side = abs(p.x);
    float cheek = PortraitSpot((float2(side,p.y)-_Cheek.xy)/max(_Cheek.zw,.01))*front;
    float underEye = PortraitSpot(float2((side-36)*.037,(p.y-1270)*.079))*front;
    half3 skin = _SourceTone.rgb*pigment;
    blush = saturate(cheek+.44*underEye);
    skin *= lerp(half3(.82,.658,.709),1,i.pigment.a);
    half corner = PortraitSpot(float2((side-45)/8,(p.y-1271)/6));
    skin *= 1-half3(.14,.261,.226)*corner*front;
    skin *= lerp(1,half3(.85,.7,.78),smoothstep(1268,1323,p.y)*front);
    // 가까운 쪽의 눈두덩과 관자놀이를 옅은 겹그늘로 잇고, 먼 볼은 코 옆까지 밝게 둔다.
    half angled = smoothstep(.12,.57,abs(sideView))*(1-smoothstep(.82,.995,abs(sideView)));
    float across = p.x*sign(sideView);
    half socket = PortraitSpot(float2((side-34)/20,(p.y-1278-.10*(side-34))/8.4));
    half temple = smoothstep(39,63,side)*smoothstep(1227,1274,p.y);
    half fringe = smoothstep(1271,1308,p.y)*(1-smoothstep(49,66,side));
    half shade = saturate(.88*socket+.76*temple+.52*fringe);
    skin *= 1-half3(.22,.373,.326)*shade*front*(.25+.75*angled);
    half farCheek = (1-smoothstep(-21,6,across))*(1-smoothstep(1246,1277,p.y));
    farCheek *= .48+.52*smoothstep(_Lips.y-5,_Lips.y+14,p.y);
    half glow = PortraitSpot(float2((side-31)/23,(p.y-1237)/17));
    skin += (half3(.094,.118,.117)*farCheek+half3(.033,.028,.026)*glow)*front*angled;
    // 반대편 볼의 가장자리에는 가는 반사광을 남기고 아래턱을 향해 부드럽게 줄인다.
    half bounce = (1-smoothstep(.07,.36,nv))*smoothstep(_Lips.y-2,_Lips.y+16,p.y);
    skin += half3(.15,.24,.224)*bounce*farCheek*angled*front;
    skin *= lerp(1,half3(.967,.974,.936),angled*front);
    skin *= 1-half3(.021,.049,.041)*cheek*angled;
    // 아래 눈꺼풀에 닿는 혈색은 볼 중앙보다 짧고 진하게 이어진다.
    half lid = PortraitSpot(float2((side-32)/16,(p.y-1264.5-.1*(side-32))/3.15));
    skin *= 1-half3(.058,.17,.128)*lid*angled*front;
    // 콧등의 조형과 색면이 겹쳐 두 줄로 보이지 않도록 윤곽 조명을 시점에 따라 인계한다.
    half bridge = (1-smoothstep(7,18,side))*smoothstep(81,90,p.z)*(1-smoothstep(12,23,abs(p.y-_Nose.y)));
    bridge *= 1-smoothstep(.63,.85,abs(sideView));
    // 볼 아래는 둥글게 돌아가고 눈 밑과 광대 가까이에서는 투명한 혈색이 남는다.
    float plane = smoothstep(26,57,side)*smoothstep(1195,1232,p.y)*(1-smoothstep(1252,1279,p.y));
    skin *= lerp(1,half3(.972,.909,.915),plane*.67);
    half ear = (1-smoothstep(14,41,p.z))*smoothstep(46,58,side);
    half castShadow = smoothstep(1238,1278,p.y)*smoothstep(48,65,side);
    half3 cartilage = tex*half3(.673,.564,.628)*lerp(1,half3(.758,.687,.771),castShadow);
    skin = lerp(skin,cartilage,ear);
    // 얼굴과 목이 겹치는 면의 가림 정도만 구한다.
    neck = (1-smoothstep(25,60,p.z))*(1-smoothstep(1204,1240,p.y));
    float stroke = (1-smoothstep(.04,.269,nv))*(1-bridge);
    half profile = smoothstep(.8,.995,abs(sideView))*smoothstep(81,91,p.z);
    skin *= 1-(.22+.49*profile)*stroke*(1-smoothstep(1256,1272,p.y));
    // 옆얼굴의 단면을 코끝, 입가, 턱의 곡률로 나누어 윤곽 안쪽에 가는 반사를 남긴다.
    half silhouette = smoothstep(.953,.999,abs(sideView))*smoothstep(53,77,p.z);
    float tip = PortraitSpot(float2((p.y-_Nose.y)*.14,0));
    float chin = 1-smoothstep(1198,1214,p.y);
    float curvature = .042+.166*tip+.079*chin;
    float offset = p.x+sign(sideView)*sqrt(saturate(1-sideView*sideView))*.5/curvature;
    float dist = curvature*offset*offset;
    float aa = clamp(.56*fwidth(dist),.074,.47);
    float lineWidth = .156+.085*PortraitSpot(float2((p.y-1223)/4.7,0));
    half ink = 1-smoothstep(lineWidth-aa,lineWidth+aa,dist);
    half pearl = (1-smoothstep(.47-aa,.99+aa,dist))*(1-ink);
    half middle = 1-smoothstep(1.25,4,abs(p.y-_Lips.y));
    half edgeLight = exp2(-.24*dist);
    skin += silhouette*(1-.82*middle)*(half3(.094,.124,.122)*edgeLight+half3(.39,.57,.52)*pearl);
    skin = lerp(skin,_LineColor.rgb,ink*.63*silhouette);
    skin = lerp(skin,PortraitNoseTint(skin,p.xy-_Nose.xy,p.z,nv,sideView,v.y),front);
    // 측면에서는 콧방울 아래의 그늘과 입술의 얇은 반사를 분리한다.
    half turn = smoothstep(.62,.96,abs(sideView));
    half underNose = PortraitSpot(float2((side-5.6)/5.7,(p.y-_Nose.y+7.8)/2.66));
    half cheekLight = PortraitSpot(float2((p.z-75)/15,(p.y-1235)/17));
    skin *= 1-half3(.044,.118,.119)*underNose*turn*front;
    skin += half3(.06,.058,.054)*cheekLight*turn*front;
    // 관자놀이와 귀 앞쪽의 그늘, 입술 아래로 접히는 짧은 면을 분리한다.
    half lockShadow = PortraitSpot(float2((p.z-49+.21*(p.y-1247))/14,(p.y-1252)/29));
    half fold = PortraitSpot(float2((side-6)/7,(p.y-_Lips.y+4.1)/1.35));
    skin *= 1-turn*(half3(.176,.236,.209)*lockShadow*smoothstep(36,55,side)+half3(.072,.148,.115)*fold*front);
    float2 lipPoint = p.xy-_Lips.xy;
    lipPoint.x *= 1-.285*turn;
    skin = lerp(skin,PortraitLipTint(skin,lipPoint),front);
    // 입꼬리가 뒤로 돌아가는 깊이를 따라 구강 차폐도 함께 물린다.
    float cornerFade = saturate(side/max(.01,_Lips.z));
    float depth = p.z+4.4*cornerFade*cornerFade;
    half cavity = (1-smoothstep(72,84,depth))*(1-smoothstep(3,8,abs(p.y-_Lips.y)))
                   *(1-smoothstep(9,17,side))*smoothstep(40,54,p.z);
    skin *= 1-.83*cavity;
    half lip = PortraitSpot(lipPoint/float2(max(.01,_Lips.z),3))*front;
    skinMask = 1-max(cavity,lip);
    return skin;
}

#endif
