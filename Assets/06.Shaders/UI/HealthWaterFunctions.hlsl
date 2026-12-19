#ifndef UPLAYGROUND_HEALTH_WATER_INCLUDED
#define UPLAYGROUND_HEALTH_WATER_INCLUDED

// 가로로 긴 안료 번짐과 가는 붓털 자국에 같은 격자 잡음을 사용한다.
float HealthInkNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float4 h = frac(dot(cell, float2(0.1031, 0.11369)) + float4(0, 0.1031, 0.11369, 0.21679));
    h *= h + 33.33;
    h = frac(h * (h + h));
    float2 row = lerp(h.xz, h.yw, f.x);
    return lerp(row.x, row.y, f.y);
}

// 체력 경계는 Image.Filled가 담당한다. 붓결은 잔량에 따라 늘어나지 않게 원본 UV에 고정한다.
void HealthWater_float(UnityTexture2D MainTex, float4 UV, float4 SpriteRect,
    float Clock, float Speed, float WaveHeight, float Detail,
    float4 DeepColor, float4 SurfaceColor, out float3 Color, out float Alpha)
{
    float2 localUV = saturate((UV.xy - SpriteRect.xy) / max(SpriteRect.zw, 0.00001));
    float phase = Clock * Speed;
    float x = localUV.x;
    float y = localUV.y + 0.075 * sin(x * 10.0 + 0.8) + 0.03 * sin(x * 23.0);
    float wash = HealthInkNoise(float2(x * 6.0, y * 2.5) + 5.4);
    float strands = HealthInkNoise(float2(x * 11.0, y * 13.0));
    float grain = HealthInkNoise(localUV * float2(170.0, 9.0));
    float drift = WaveHeight * sin(phase - x * 8.0);
    float stroke = smoothstep(0.40, 0.48, y + drift + (wash - 0.5) * 0.45);
    float tone = 0.18 + 0.40 * wash + stroke * 0.23;
    tone += Detail * (strands - 0.5 + (grain - 0.5) * 0.45);
    // 양 끝에 마른 붓 자국을 남기고 중앙 수치 뒤는 살짝 어둡게 한다.
    float ends = smoothstep(0.40, 0.50, abs(x - 0.5));
    tone -= ends * (0.85 - strands);
    tone -= 0.14 * (1.0 - smoothstep(0.0, 0.16, abs(x - 0.5)));
    Color = lerp(DeepColor.rgb, SurfaceColor.rgb, saturate(tone));
    Alpha = SAMPLE_TEXTURE2D(MainTex.tex, MainTex.samplerstate, UV.xy).a;
}
#endif
