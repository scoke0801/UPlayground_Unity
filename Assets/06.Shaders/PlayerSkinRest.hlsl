// UV1·2에 기록된 기준 자세가 있을 때만 방향 거리장을 사용한다.
half Bell(float d) { return exp2(-d*d); }
half3 InkIris(float3 p, half3 paint)
{
    float2 uv = (p.xz - float2(p.x < 0 ? _IrisFrame.x : _IrisFrame.y, _IrisFrame.z)) / max(_IrisFrame.w, .1);
    float radius = length(uv);
    float pixel = clamp(max(fwidth(uv.x), fwidth(uv.y)), .008, 1);
    // 채색 모드 2는 윗눈꺼풀 아래의 먹빛을 넓히고 아래쪽에만 호박색을 남긴다.
    bool layered = _InkLighting > 1.5;
    half ring = layered ? smoothstep(.755,.962,radius) : smoothstep(.80,.97,radius);
    half bottom = layered ? smoothstep(.01,.757,-uv.y+.087*uv.x*uv.x) : smoothstep(-.025,.66,-uv.y);
    half3 umber = layered ? half3(.016,.009,.013) : half3(.026,.015,.021);
    // 위쪽 텍스처에 구워진 반사를 걷어 내고 한 점만 남긴다.
    half3 dye = lerp(umber, _IrisAmber.rgb, bottom);
    half3 original = min(paint, half3(.43,.225,.105));
    dye = lerp(dye, original, (layered ? .16 : .26) * smoothstep(.08,.34,-uv.y));
    half pupil = 1 - smoothstep(.264 - .53*pixel, .281 + .53*pixel,
                                length((uv-float2(0,.015))*float2(1.11,.95)));
    half3 dark = half3(.008, .0048, .01);
    dye = lerp(dye, dark, max(.93*pupil,(layered ? .92 : .79)*ring));
    // 홍채 아랫부분에만 짧은 결을 두고 축소될 때에는 평균색으로 수렴시킨다.
    float2 ray = uv * rsqrt(max(dot(uv,uv),.001));
    half fine = sin(24*ray.x+ray.y*11) * (1-smoothstep(.04,.17,pixel)) * smoothstep(.30,.48,radius);
    half crescent = Bell((radius-.545)/(.038+pixel*.44)) * bottom * (1-ring);
    half fleck = Bell((abs(uv.x)-.685)/.085)*Bell((uv.y+.255-.8*(abs(uv.x)-.685))/(.024+pixel*.44));
    dye += _IrisAmber.rgb * (.10*crescent + .078*fine*bottom*(1-ring)) + half3(.32,.19,.12)*fleck;
    float pinDistance = length(uv-(layered ? float2(.043,.258) : float2(.022,.208)));
    float pinRadius = layered ? .087 : .103;
    half pin = (1-smoothstep(pinRadius-.52*pixel,pinRadius+.52*pixel,pinDistance)) * saturate(.21/pixel);
    return lerp(dye,half3(1,.959,.934),pin*_IrisGlint);
}

// 안구와 얼굴이 재질을 공유하는 정점 채색에서는 UV0 중심과 알파 0이 흰자, UV3.y 양수가 홍채다.
bool IsInkEye(Varyings i)
{
    float2 delta=abs(i.uv-.5);
    return i.uv3.y>.01 || (_InkLighting>1.5 && i.pigment.a<.01 && max(delta.x,delta.y)<.001);
}

half3 InkEye(Varyings i)
{
    float3 p=float3(i.uv1.xy,i.uv2.x)*1000;
    half3 paint=i.pigment.rgb*i.pigment.rgb;
    half lid=(.10+.90*smoothstep(-3.6,5.3,p.z-_IrisFrame.z))*smoothstep(24.,36.,-p.y);
    half3 sclera=paint*(1-lid*half3(.22,.29,.34));
    return i.uv3.y>.01 ? InkIris(p,paint) : sclera;
}

half3 LipStroke(float3 p, half3 view, half3 color, half3 light, half facing, half complexion, half pigmentAlpha)
{
    // 입술이 맞물린 홈 안쪽은 깊이가 최대 8mm 급변한다. 시선을 따라 입술 겉면의
    // 포물선에 투영해 위아래를 볼 때에도 먹선이 홈 안으로 가려지지 않도록 한다.
    float x = p.x-_LipFrame.x;
    float y = p.z-_LipFrame.y;
    float forward = dot(view,_HeadForward.xyz);
    float2 slope = float2(-dot(view,_HeadRight.xyz),dot(view,cross(_HeadForward.xyz,_HeadRight.xyz)));
    slope *= smoothstep(.18,.68,forward) / max(.48,forward);
    float depth = clamp(63.15 - .0175*x*x + p.y, -4, 10);
    float stepToLip = depth / max(.55, 1 + .035*x*slope.x);
    float u = abs(x + stepToLip*slope.x);
    float d = y+stepToLip*slope.y-.20*Bell((u-5)/3.8)+.11*Bell(u/2.4)-.06*smoothstep(8,14,u);
    bool layered = _InkLighting > 1.5;
    if(layered) d += .056*Bell(u/2.65)-.096*Bell((u-5.1)/3.1)+.055*Bell((u-10)/2.6);
    float aa = clamp(fwidth(d)*.57,.055,3);
    float span = _LipFrame.z;
    half mouth = smoothstep(42,50,-p.y)*(1-smoothstep(span-.35,span+.75,u))*(1-smoothstep(3,5,abs(y)));
    // 적분 폭을 픽셀 크기로 제한해 원거리의 반짝임과 입꼬리 계단을 줄인다.
    float widthLip = _LipFrame.w * (1.02+.14*Bell(u/3.5));
    if(layered) widthLip *= .86-.18*Bell((u-7.2)/3.7)+.32*Bell((u-13.6)/1.42);
    half crease = saturate((widthLip+aa-abs(d))/(2*aa)) - saturate((aa-widthLip-abs(d))/(2*aa));
    half cover = (1-smoothstep(.64,1.65,abs(y))) * smoothstep(38,46,-p.y)*(1-smoothstep(span+3.35,span+5.5,abs(x)));
    // 입꼬리 밖에 직선 경계가 남지 않게 안료의 폭과 농도를 같이 줄인다.
    if(layered)
    {
        float taper = smoothstep(span-6.,span+1.5,abs(x));
        cover = smoothstep(38,46,-p.y)*(1-smoothstep(.66,2.1,abs(y)*(1+.21*taper)))*(1-smoothstep(span+1.4,span+4.1,abs(x)));
    }
    half3 litLip = clamp(light,.58,1.09);
    half3 corner=layered ? half3(.946,.717,.667) : half3(.88,.601,.558);
    half taperLip=layered ? smoothstep(span-4.,span+1.,abs(x)) : smoothstep(span-1,span+3,abs(x));
    color=lerp(color,lerp(half3(.79,.49,.455),corner,taperLip)*litLip,cover);
    color=lerp(color,_LipInk.rgb*litLip,mouth*crease*.94);
    half gleam = Bell((x+3.3)/2.3)*Bell((y+2.85)/.42);
    // 화면 가장자리에 닿는 살결만 가늘게 눌러 턱과 목의 경계를 분리한다.
    // 얼굴 안쪽과 목의 정점색, 눈썹과 입술은 제외하고 축소 시 경계를 완화한다.
    half outside = 1-smoothstep(1402,1432,p.z);
    half persp = smoothstep(.28,.83,forward);
    half widthInk = lerp(.116,.248,persp);
    half spread = fwidth(facing);
    half aaEdge = clamp(.68*spread,.067,.285);
    half contour = 1-smoothstep(widthInk-aaEdge,widthInk+aaEdge,facing);
    half falloff = 1-smoothstep(.38,.89,spread);
    color = lerp(color,half3(.035,.016,.024)*litLip,contour*outside*complexion*pigmentAlpha*falloff*.92);
    return color + half3(.18,.17,.14)*gleam*mouth*litLip;
}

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
void FaceShadow(float2 pos,float3 localLight,out half lit,out half contact)
{
    float2 uv=clamp((pos-_FaceWindow.xy)/max(_FaceWindow.zw,1)+.5,.003,.997);
    float side=localLight.x;
    float front=localLight.z;
    float up=localLight.y;
    float lateral=length(float2(side,front));
    float yaw=acos(clamp(front/max(lateral,.0001),-1,1));
    float2 mirror=float2(side<0 ? 1-uv.x : uv.x,uv.y);
    float frame=yaw*(15.0/PI);
    float id=min(14,floor(frame));
    float d=lerp(DistanceAt(mirror,id),DistanceAt(mirror,id+1),frame-id);
    float width=max(_Softness*13,min(12.,fwidth(d)*.75));
    half horizon=smoothstep(.035,.32,lateral);
    lit=lerp(.58+.23*up,smoothstep(-width,width,d+2.5*up),horizon);
    contact=0;
    if (_Layout!=4) return;
    float az=clamp(2+sign(side)*yaw*(180.0/(28*PI)),0,4);
    float index=min(3,floor(az));
    half3 angles=lerp(OcclusionAt(uv,index),OcclusionAt(uv,index+1),az-index);
    half elevation=saturate(up);
    half lower=lerp(angles.r,angles.g,smoothstep(.292,.755,elevation));
    contact=lerp(lower,angles.b,smoothstep(.755,.951,elevation));
    contact*=smoothstep(-.12,.31,up)*smoothstep(-.2,.42,front+.4*up);
}

float3 RestLight(float3 rest,float3 world,float3 l)
{
    //  기준 자세와 월드 미분의 접평면으로 스키닝된 머리 방향을 복원한다.
    float3 bx=ddx(rest), by=ddy(rest), wx=ddx(world), wy=ddy(world);
    float3 bn=SafeNormalize(cross(bx,by)*1e6);
    float3 wn=SafeNormalize(cross(wx,wy)*1e6);
    bx=SafeNormalize(bx*1000);
    wx=SafeNormalize(wx*1000);
    return bx*dot(wx,l)+bn*dot(wn,l)+cross(bn,bx)*dot(cross(wn,wx),l);
}

void DecodeRest(Varyings i,half3 l,inout half3 paint,inout half skin,out half blush,out half neck,
                out half faceLight,out half contact,out float3 p)
{
    bool xz=_Layout==4;
    float3 rest=float3(i.uv1.xy,i.uv2.x);
    p=rest*1000;
    float3 local=xz ? float3(dot(l,_HeadRight.xyz),dot(l,cross(_HeadForward.xyz,_HeadRight.xyz)),dot(l,_HeadForward.xyz))
                    : RestLight(rest,_RestRelative>.5 ? float3(i.uv1.w,i.uv2.zw) : i.world,l);
    float3 pos=xz?float3(p.x,p.z,-p.y):p;
    float2 q=pos.xy-_FaceWindow.xy;
    if(xz)paint=lerp(i.pigment.rgb*i.pigment.rgb,paint,i.pigment.a);
    skin=smoothstep(.09,.4,paint.r);
    half face=(xz?smoothstep(25,61,pos.z):smoothstep(-12,25,pos.z))*smoothstep(-104,-69,q.y);
    float jaw=pos.y-_JawBand.x-_JawBand.y*length(float2(pos.x+_JawBand.w*local.x,6))+4*local.y;
    float w=max(_JawBand.z,fwidth(jaw)*.6);
    neck=smoothstep(-w,w,jaw)*(1-smoothstep(-86,-61,q.y))*(1-smoothstep(45,58,abs(q.x)));
    if(!xz)neck*=smoothstep(-64,-18,pos.z)*(1-smoothstep(6,27,pos.z));
    // 몸체에도 기준 자세를 기록한 경우에는 턱 아래만 처리한다.
    blush=0;
    faceLight=-1;
    contact=0;
    UNITY_BRANCH if(_Face>.5)
    {
        FaceShadow(pos.xy,local,faceLight,contact);
        contact*=face;
        UNITY_BRANCH if(xz && _IrisFrame.w>0 && (_FringeBelowEyes<1 || _JawPaintLift>0))
        {
            // 눈높이에서 앞머리의 투영을 감쇠해 긴 가닥이 볼까지 찍히지 않게 한다.
            float eyeHeight=(pos.y-_IrisFrame.z)/_IrisFrame.w;
            contact*=lerp(_FringeBelowEyes,1,smoothstep(-1.,.5,eyeHeight));

            // 턱 옆과 귀 밑에서는 구운 명암이 피부 판정과 목 가림에 다시 섞이지 않게 한다.
            // 안구·입술이 있는 앞면과 귀 바깥 테, 차가운 모발과 진한 장신구는 보존한다.
            float2 section=float2(abs(pos.x),pos.z)/max(_FaceWindow.z,1.);
            half side=(1-smoothstep(.33,.42,section.y))*(1-smoothstep(.33,.40,section.x));
            half lower=1-smoothstep(-2.,1.3,eyeHeight);
            half flesh=smoothstep(.025,.07,paint.g)*smoothstep(.005,.027,paint.r-paint.g);
            half lift=_JawPaintLift*side*lower*flesh;
            paint=lerp(paint,_SourceTone.rgb,lift);
            skin=lerp(skin,1,lift);
            // 턱끝에서 귀 방향으로 물러나는 턱선 아래에만 연속된 접촉 그림자를 남긴다.
            float jawDepth=section.y+min(.12,.45*section.x);
            half underJaw=(1-smoothstep(.36,.41,jawDepth))*smoothstep(.05,.21,section.y);
            contact+=underJaw*lift;
        }
        faceLight=lerp(.6,faceLight,face);
        faceLight=lerp(faceLight,1,.8*face*smoothstep(.55,.88,local.z));
        float2 nose=float2(q.x,q.y-_Features.z);
        half tip=PortraitSpot((nose+3*local.xy)/float2(3.4,3.8))*face;
        UNITY_BRANCH if(xz && _InkLighting>1.5)
        {
            // 눈을 감을 때 넓게 펴지는 윗주름은 기준 좌표에서 같은 농도로 제한한다.
            float lidX=abs(p.x)-_Features.x;
            float lidY=p.z-_IrisFrame.z-10.+.007*(lidX+5.)*(lidX+5.);
            half foldArea=(1-smoothstep(1.,4.4,abs(lidY)))*(1-smoothstep(16.,25.,abs(lidX+5.)));
            foldArea*=smoothstep(36.,47.,-p.y)*step(.98,i.pigment.a);
            paint=lerp(paint,max(paint,half3(.74,.413,.385)),(.40+.24*Bell(lidX/7.))*foldArea);

            // 코끝 두 면의 폭은 기준 자세의 높이를 따라 달라진다. 광원이 정면을 지날 때 양쪽을 연속 보간한다.
            float extent=min((10.-nose.y)*.60,(nose.y+6.5)*.96);
            float edge=clamp(.58*max(fwidth(nose.x),fwidth(nose.y)),.46,3.);
            half planeMask=(1-smoothstep(-edge,edge,abs(nose.x)-extent))*face*skin;
            half forwardView=dot(GetWorldSpaceNormalizeViewDir(i.world),_HeadForward.xyz);
            planeMask*=.24+.76*smoothstep(.08,.92,forwardView);
            half rightPlane=smoothstep(-edge,edge,nose.x);
            half shade=lerp(rightPlane,1-rightPlane,smoothstep(-.18,.18,local.x));
            paint*=lerp(1.,lerp(half3(1.13,1.14,1.16),half3(.62,.52,.53),shade),planeMask);
            half fold=Bell((nose.y+4.25)/2.22)*saturate((.32+edge-abs(nose.x))/(2*edge))*face*skin;
            paint*=1-.67*fold;
            tip*=.24;
        }
        faceLight*=1-.77*tip;
        blush=face*PortraitSpot(float2(abs(q.x)-_Features.x,q.y-_Features.y)/float2(23,13))+.32*tip;
        if(!xz)
        {
            float2 lip=float2(q.x,q.y-_Features.w);
            paint*=1-half3(.035,.128,.095)*PortraitSpot(lip/float2(9,2.8))*face;
            paint+=half3(.11,.105,.1)*PortraitSpot((lip+float2(1,1.5))/float2(3.7,.75))*face;
            half diamond=(1-smoothstep(.76,1.1,abs(nose.x)/5.4+abs(nose.y)/7.7))*face*skin;
            paint*=lerp(1.,lerp(.63,1.2,smoothstep(-.65,.65,nose.x*(1-2*smoothstep(-.2,.2,local.x)))),diamond);
            paint*=1-.38*face*smoothstep(-4,3,q.y)*(1-smoothstep(22,34,q.y))*(1-smoothstep(.2,.66,paint.r));
        }
    }
}
