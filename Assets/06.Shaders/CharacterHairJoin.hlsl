// 두상과 이어지는 모발은 접합면에서 정점 안료와 다발 가림을 공유한다.
// 기준 자세 높이를 써서 고개를 돌려도 같은 가닥에 같은 조명이 이어지게 한다.
half3 PlayerHairJoin(half3 color, float2 region, float height, half4 pigment, half cavity,
                     half3 sh, Light key, half nl, half facing, half3 fill)
{
    half weight = 1-smoothstep(0,region.y,abs(height-region.x));
    // 정점 채색 중 밝은 피부와 텍스처를 읽는 부분은 원래 색을 유지한다.
    weight *= (1-pigment.a)*(1-smoothstep(.45,.55,pigment.r));
    half3 dye = pigment.rgb*pigment.rgb;
    half3 sun = key.color*key.distanceAttenuation;
    half3 direct = sun*lerp(.26,1,key.shadowAttenuation);
    half band = smoothstep(-.3,.5,nl);
    half3 light = max(sh,.09)*.64+direct*lerp(half3(.51,.49,.65),1,band)+.5*fill;
    half3 strand = dye*light*(1-.44*saturate(cavity));
    strand = PlayerFabric(strand,dye,PlayerDim(sun,sh),nl,facing,1-facing);
    return lerp(color,strand,weight);
}
