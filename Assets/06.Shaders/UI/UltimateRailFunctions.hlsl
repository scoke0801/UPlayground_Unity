#ifndef UPLAYGROUND_ULTIMATE_RAIL_INCLUDED
#define UPLAYGROUND_ULTIMATE_RAIL_INCLUDED

// 칸 번호로 고정 난수를 만든다. 불티 위치·위상이 프레임마다 흔들리지 않게 한다.
float UltimateRailHash(float n)
{
    return frac(sin(n * 127.1) * 43758.5453);
}

// 연속된 광선 대신 작은 밝기 덩어리가 흐르도록 보간한 2차원 노이즈를 쓴다.
float UltimateRailNoise(float2 position)
{
    float2 cell = floor(position);
    float2 blend = frac(position);
    blend = blend * blend * (3.0 - 2.0 * blend);
    float seed = cell.x + cell.y * 157.0;
    return lerp(lerp(UltimateRailHash(seed), UltimateRailHash(seed + 1.0), blend.x),
        lerp(UltimateRailHash(seed + 157.0), UltimateRailHash(seed + 158.0), blend.x), blend.y);
}

// UV.x는 레일 전체 기준 0~1이며 Image Filled가 채움 밖을 잘라 낸다.
// Aspect는 사각형 가로/세로 비로, 파형과 광택 주기를 레일 길이와 무관하게 픽셀 기준으로 맞춘다.
// Ready는 0(평상시 띠)~1(준비 발광) 사이를 스크립트가 보간한다.
// SweepPosition은 큰 충전 직후 지나가는 빛의 UV 위치이며 음수면 꺼진다.
void UltimateRailEnergy_float(float4 UV, float Clock, float FlowSpeed, float Aspect,
    float Ready, float WaveFrequency, float WaveAmplitude, float SweepPosition, float Intensity,
    out float3 Color, out float Alpha)
{
    float x = UV.x * Aspect;
    float y = UV.y * 2.0 - 1.0;

    float phase = Clock * FlowSpeed;
    float2 flowUv = float2(x * WaveFrequency, y * 2.5);
    float broad = UltimateRailNoise(flowUv + float2(-phase * 0.35, 0.0));
    float detail = UltimateRailNoise(flowUv * float2(1.7, 1.3) + float2(-phase * 0.57, 9.3));
    float noiseValue = broad * 0.6 + detail * 0.4;
    float glow = smoothstep(0.35, 0.8, noiseValue);
    // 작은 화면에서도 잔량 경계는 고정하고, 밝기만 채움 안에서 움직인다.
    float contrast = saturate(WaveAmplitude);
    float ready = saturate(Ready);

    float sweep = (1.0 - smoothstep(0.0, 0.06, abs(UV.x - SweepPosition))) * step(0.0, SweepPosition);

    // 속성색은 Canvas가 곱한다. 두 물줄기의 간격을 바꿔 붓 안에 밝은 결을 남긴다.
    float bend = sin(x * WaveFrequency - phase * 1.8) * contrast;
    float crest = y - bend - (broad - 0.5) * 0.32;
    float silk = 1.0 - smoothstep(0.04, 0.46, abs(crest));
    float ripple = 1.0 - smoothstep(0.0, 0.32, abs(y + bend * 0.65 - 0.44));
    float wash = 0.48 + glow * contrast + silk * 0.46 + ripple * 0.21;
    // 준비되면 짧은 물마루가 흘러간다. 모션 축소 시에도 결의 대비는 유지한다.
    float front = frac(phase * 0.38) * 1.5 - 0.25;
    float wave = 1.0 - smoothstep(0.0, 0.22, abs(UV.x - front + crest * 0.035));
    float light = sweep + ready * (0.12 + silk * 0.55 + wave * (0.55 + silk * 3.2));
    Color = (wash + light) * Intensity;

    // 양 끝을 구름 안으로 가늘게 모은다. 충전 중인 선두 위치는 Filled에 맡긴다.
    float tip = smoothstep(0.0, 0.045, min(UV.x, 1.0 - UV.x));
    float edge = 0.44 + 0.48 * tip + (detail - 0.5) * 0.2;
    Alpha = 1.0 - smoothstep(edge - 0.16, edge + 0.1, abs(y));
}

// 좌우 구름의 소용돌이를 따라 도는 빛과 바깥으로 흩어지는 불티.
void UltimateRailSparks_float(float4 UV, float Clock, float Aspect, float Density,
    float RiseSpeed, float Intensity, out float3 Color, out float Alpha)
{
    // 396×48 영역에서 별빛 중심은 양끝에서 27, 바닥에서 20만큼 안쪽이다.
    // 정사각형 눈금은 중앙에 한 개, 가로로 긴 레일은 양끝에 한 개씩 그린다.
    bool singleSeal = Aspect < 2.0;
    float2 p = float2(singleSeal ? UV.x - 0.5 : 27.0 / 48.0 - min(UV.x, 1.0 - UV.x) * Aspect,
        UV.y - 20.0 / 48.0);
    if (abs(p.x) > 0.55)
    {
        Color = 0.0;
        Alpha = 0.0;
        return;
    }
    float phase = Clock * RiseSpeed;
    float r = length(p);
    float2 axis = float2(cos(phase * 5.0 - r * 9.0), sin(phase * 5.0 - r * 9.0));
    float arc = saturate(dot(axis, p) / max(r, 0.001));
    float core = (1.0 - smoothstep(0.01, 0.065, abs(r - 0.17))) * arc * arc;
    float glow = (1.0 - smoothstep(0.0, 0.38, r)) * (0.52 + 0.14 * sin(phase * 8.0));
    [unroll]
    for (int i = 0; i < 5; i++)
    {
        float seed = UltimateRailHash(i + 7.0 + (singleSeal ? 0.0 : step(0.5, UV.x) * 13.0));
        float t = frac(phase * (1.0 + seed) + i * 0.2);
        float2 spark = float2(lerp(-0.16, 0.39, seed) * (0.5 + t * 0.5)
            + sin(t * 5.0 + seed * 6.28) * 0.07, 0.06 + t * 0.46);
        float d = length(p - spark);
        float fade = sin(t * 3.14159) * saturate(Density * 10.0 - i);
        glow += (1.0 - smoothstep(0.0, 0.09, d)) * fade * 0.55;
        core += (1.0 - smoothstep(0.01, 0.042, d)) * fade;
    }
    Color = (1.0 + 4.0 * saturate(core)) * Intensity;
    Alpha = saturate(core + glow);
}
#endif
