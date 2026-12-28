// 수묵 채색용 전용 키워드를 켠 재질에서만 사용한다.
// 스킨 좌표계의 X는 화면 오른쪽, -Y는 얼굴 전방, Z는 높이(mm)다.
#if defined(_SILK_FACE_SDF)

half3 InkIris(float3 p, half3 paint, half3 light)
{
    float2 uv = (p.xz - float2(p.x < 0 ? _IrisFrame.x : _IrisFrame.y, _IrisFrame.z)) / max(_IrisFrame.w, .1);
    float radius = length(uv);
    float pixel = clamp(max(fwidth(uv.x), fwidth(uv.y)), .008, 1);
    half ring = smoothstep(.80, .97, radius);
    half bottom = smoothstep(-.025, .66, -uv.y);
    half3 umber = half3(.026, .015, .021);
    // 위쪽 텍스처에 구워진 반사를 걷어 내고 한 점만 남긴다.
    half3 dye = lerp(umber, _IrisAmber.rgb, bottom);
    half3 original = min(paint, half3(.43,.225,.105));
    dye = lerp(dye, original, .26 * smoothstep(.08,.34,-uv.y));
    half pupil = 1 - smoothstep(.264 - .53*pixel, .281 + .53*pixel,
                                length((uv-float2(0,.015))*float2(1.11,.95)));
    half3 dark = half3(.008, .0048, .01);
    dye = lerp(dye, dark, max(.93*pupil,.79*ring));
    // 홍채 아랫부분에만 짧은 결을 두고 축소될 때에는 평균색으로 수렴시킨다.
    float2 ray = uv * rsqrt(max(dot(uv,uv),.001));
    half fine = sin(24*ray.x+ray.y*11) * (1-smoothstep(.04,.17,pixel)) * smoothstep(.30,.48,radius);
    half crescent = Bell((radius-.545)/(.038+pixel*.44)) * bottom * (1-ring);
    half fleck = Bell((abs(uv.x)-.685)/.085)*Bell((uv.y+.255-.8*(abs(uv.x)-.685))/(.024+pixel*.44));
    dye += _IrisAmber.rgb * (.10*crescent + .078*fine*bottom*(1-ring)) + half3(.32,.19,.12)*fleck;
    float pinDistance = length(uv-float2(.022,.208));
    half pin = (1-smoothstep(.103-.52*pixel,.103+.52*pixel,pinDistance)) * saturate(.21/pixel);
    half3 result = dye * clamp(light,.68,1.17);
    return lerp(result,half3(1,.959,.934)*clamp(light,.87,1.04),pin*_IrisGlint) * _BaseColor.rgb;
}

half3 InkFace(float3 p, half facing, half pigmentAlpha, half3 paint, half3 color, half3 light, half3 l, half3 view, half skin, half3 softLight)
{
    // 밝은 피부만 조절해 눈썹과 속눈썹 먹선을 보존한다.
    half front = smoothstep(32,62,-p.y);
    half complexion = smoothstep(.25,.58,paint.r) * smoothstep(.11,.29,paint.g);
    half center = Bell(p.x/51) * Bell((p.z-1466)/54) * front;
    half3 tone = lerp(color, dot(color,half3(.33,.53,.14)).xxx, .135);
    tone *= half3(.977,1.039,1.049) * (1-.031*center);
    color = lerp(color,tone,complexion);

    // 얼굴 기준 좌표에서 짧은 두 면을 만든다. 코의 실제 실루엣과 옆얼굴은 그대로 둔다.
    float2 tip = float2(p.x, p.z - 1452.3);
    float aaNose = clamp(max(fwidth(tip.x), fwidth(tip.y)), .16, 2.8);
    float across = tip.x - .08 * tip.y;
    float facet = abs(across) + max(tip.y * .62, -tip.y * .96);
    half nosePatch = 1 - smoothstep(6.0 - aaNose, 6.0 + aaNose, facet);
    half litSide = 1 - smoothstep(-aaNose, aaNose, across);
    half midFace = (1 - smoothstep(6., 12., abs(tip.x))) * (1 - smoothstep(8., 15., abs(tip.y)));
    midFace *= smoothstep(57., 69., -p.y) * complexion;
    half3 noseBase = half3(.89,.635,.59) * clamp(light,.65,1.1);
    half3 planeColor = lerp(half3(.692,.606,.62), half3(1.10,1.18,1.19),litSide);
    half3 noseTone = noseBase * lerp(half3(1,1,1), planeColor, nosePatch);
    color = lerp(color,noseTone * _BaseColor.rgb,midFace * .87);

    // 목에는 채색된 정점색을 사용한다. 머리의 방향과 광원 높이에 맞춰 턱 그림자를 이동한다.
    half neck = (1-smoothstep(.005,.08,pigmentAlpha))*skin;
    float side = dot(l,_HeadRight.xyz);
    float up = dot(l,cross(_HeadForward.xyz,_HeadRight.xyz));
    float dx = p.x - _JawBand.w*side;
    float edge = _JawBand.x + _JawBand.y * (sqrt(dx*dx+20)-4.47) - 5*up + 23*smoothstep(2,33,p.y);
    float width = max(_JawBand.z, fwidth(p.z-edge)*.62);
    // 3/4 시점에서 얼굴과 목이 교차하는 곳도 동일한 단색을 사용한다.
    float jaw = 1390.0 + .009*min(p.x*p.x,2304.) + .32*max(0,50+p.y);
    float jawWidth = max(.72, .62*fwidth(p.z-jaw));
    half cast = smoothstep(edge-width,edge+width,p.z)
              * (1-smoothstep(jaw-jawWidth,jaw+jawWidth,p.z))
              * (1-smoothstep(13,37,p.y)) * skin;
    half3 indirect = min(light*half3(1,.99,1),half3(1.04,1.025,1.04));
    indirect += .43*max(0,half3(1,.998,.992)-indirect);
    half3 neckTone = lerp(paint, dot(paint,half3(.35,.5,.15)).xxx,.14) * indirect;
    color = lerp(color,neckTone*half3(1.005,1.055,1.072)*_BaseColor.rgb,neck);
    half3 jawTone = half3(.875,.606,.592)*_JawShade.rgb * (.39+.54*saturate(softLight*1.6));
    color = lerp(color,jawTone*_BaseColor.rgb,cast);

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
    float aa = clamp(fwidth(d)*.57,.055,3);
    float span = _LipFrame.z;
    half mouth = smoothstep(42,50,-p.y)*(1-smoothstep(span-.35,span+.75,u))*(1-smoothstep(3,5,abs(y)));
    // 적분 폭을 픽셀 크기로 제한해 원거리의 반짝임과 입꼬리 계단을 줄인다.
    float widthLip = _LipFrame.w * (1.02+.14*Bell(u/3.5));
    half crease = saturate((widthLip+aa-abs(d))/(2*aa)) - saturate((aa-widthLip-abs(d))/(2*aa));
    half cover = (1-smoothstep(.64,1.65,abs(y))) * smoothstep(38,46,-p.y)*(1-smoothstep(span+3.35,span+5.5,abs(x)));
    half3 litLip = _BaseColor.rgb * clamp(light,.58,1.09);
    color=lerp(color,lerp(half3(.79,.49,.455),half3(.88,.601,.558),smoothstep(span-1,span+3,abs(x)))*litLip,cover);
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
#else
half3 InkHair(half3 tex, half3 volume, half3 ambient, half3 direct, half3 fill, half nl, half facing, half dim)
{
    // 정점의 R은 외곽 부피, G는 정수리의 넓은 반사대, B는 뿌리에서 끝까지의 높이다.
    half luminance = dot(tex,half3(.27,.60,.13));
    half pigment = luminance / (1+8.5*luminance);
    half3 dye = half3(.0032,.0037,.0067) + _HairDye.rgb * pigment;
    half outer = volume.r;
    half high = volume.b;
    half band = lerp(smoothstep(-.68,.83,nl),smoothstep(-.30,.36,nl),_HairShadow);
    half3 light = ambient*.56 + direct*lerp(_HairShade.rgb,1,band) + fill*.34;
    half3 key = clamp(light,.44,1.21);
    half cavity = 1-_Occlusion*(1-outer);
    dye *= (.84+.18*high)*cavity;
    half broad = volume.g * smoothstep(.13,.9,outer) * (.54+.46*band);
    half rim = (1-smoothstep(.04,.38,facing)) * smoothstep(-.18,.68,nl) * outer;
    half3 sheen = half3(.018,.024,.038) * (broad*_Gloss + rim*_Rim);
    // 기존 정점색으로 그린 반사 띠와 외곽 부피가 암부에서도 함께 남는다.
    half3 lit = dye*key + sheen*min(direct,1);
    half reflection = saturate(broad*_Gloss + outer*(1-facing)*_Rim);
    return PlayerFabric(lit,dye+sheen,dim,nl,facing,reflection) * _BaseColor.rgb;
}
#endif
