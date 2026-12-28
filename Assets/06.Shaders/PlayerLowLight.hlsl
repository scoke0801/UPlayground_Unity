#ifndef UPLAYGROUND_PLAYER_LOW_LIGHT
#define UPLAYGROUND_PLAYER_LOW_LIGHT

// WorldLightingController가 소유한다. 월드 밖과 원래 셰이더 프리뷰는 그대로 둔다.
float4 _PlayerSkyKey; // 두 방향광의 대표 방향, 합산 선형 휘도
float4 _PlayerDimRange; // 시작, 전환 폭, 보조광, 보존율
float4 _PlayerDimDetail; // 반사광, 음영, 눈, 머리

half PlayerDim(half3 mainRGB, half3 sh)
{
    half incident = max(_PlayerSkyKey.w, Luminance(mainRGB)) + .25 * Luminance(max(0,sh));
    half dim=1-smoothstep(_PlayerDimRange.x-max(.01,_PlayerDimRange.y),_PlayerDimRange.x,incident);
    // 강한 유색 역광도 채널 편차가 큰 경우에만 같은 압축 곡선을 사용한다.
    half cast=abs(mainRGB.r-mainRGB.b)/max(.01,Luminance(mainRGB));
    return max(dim,.74*smoothstep(.62,1.08,cast)*step(.001,_PlayerDimRange.x));
}

half3 PlayerKeyDirection(half3 original)
{
    return _PlayerSkyKey.w>0 ? _PlayerSkyKey.xyz : original;
}

// 기존 주름, 재질 광택과 채색을 남기면서 차가운 반사를 모발의 빛 받는 가장자리에 한정한다.
half3 PlayerFabric(half3 litColor,half3 pigment,half dim,half nl,half nv,half hair)
{
    half dye=Luminance(pigment);
    half value=Luminance(litColor);
    half3 balanced=pigment*(value/max(.015,dye));
    half3 fabric=lerp(litColor,balanced,.47*_PlayerDimRange.w);
    half diffuse=saturate(.5+.5*nl);
    half depth=saturate(1-1.2*dye);
    half edge=Pow4(1-saturate(nv))*smoothstep(-.35,.4,nl);
    half reflection=(edge+.24*diffuse*diffuse)*depth*hair*_PlayerDimDetail.w;
    half energy=saturate(_PlayerSkyKey.w*5);
    fabric+=half3(.62,.77,1)*reflection*energy;
    return lerp(litColor,fabric,dim);
}

half3 PlayerEye(half3 litColor,half3 pigment,half dim)
{
    half y=Luminance(pigment);
    half3 dye=pigment*(Luminance(litColor)/max(.008,y));
    half3 eye=lerp(litColor,dye,.6*_PlayerDimRange.w);
    // 반사점과 홍채의 내적 대비는 원본에 있다. 흰자까지 들어 올리지 않는다.
    eye+=pigment*(_PlayerDimDetail.z*(1-smoothstep(.15,.55,y)));
    return lerp(litColor,eye,dim);
}
#endif
