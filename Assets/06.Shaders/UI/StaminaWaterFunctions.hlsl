#ifndef STAMINA_WATER_FUNCTIONS_INCLUDED
#define STAMINA_WATER_FUNCTIONS_INCLUDED

void StaminaWater_float(UnityTexture2D MainTex, float4 UV, float4 SpriteRect,
    float Clock, float Speed, float WaveHeight, float Detail,
    float4 DeepColor, float4 SurfaceColor, float Resource, float4 ArcShape,
    float4 FrameColor, float4 TrackColor, float4 EnergyTint,
    out float3 Color, out float Alpha)
{
    // 원화의 투명 여백을 제외한 붓결을 128px 패널 오른쪽에 맞춘다.
    float2 p = (UV.xy - SpriteRect.xy) / max(SpriteRect.zw, 0.00001);
    float2 brush = (p - float2(0.52, 0.125)) / float2(0.36, 0.75);
    float2 uv = SpriteRect.xy + saturate(ArcShape.xy + brush * ArcShape.zw) * SpriteRect.zw;
    float4 ink = SAMPLE_TEXTURE2D(MainTex.tex, MainTex.samplerstate, uv);
    Alpha = ink.a;
    // 금박은 원본 색을 보존하고 먹선 안쪽의 밝은 안료만 채운다.
    float gold = smoothstep(0.26, 0.46, (ink.r - ink.g) / max(ink.r, 0.01)) * smoothstep(0.1, 0.4, ink.r);
    float pigment = smoothstep(0.016, 0.16, ink.g) * (1.0 - gold);
    float2 q = (brush - float2(-0.18, 0.5)) * float2(0.48, 1);
    float along = atan2(q.y, max(q.x, 0.001)) * 0.355 + 0.5;
    float across = length(q);
    float phase = Clock * Speed;
    float ripple = sin(18.0 * along - phase + 28.0 * across);
    float stream = sin(31.0 * along - phase * 1.65 - 42.0 * across + ripple);
    float flow = 0.5 + 0.32 * ripple + 0.18 * stream;
    float edge = Resource + WaveHeight * stream * saturate(8.0 * min(Resource, 1.0 - Resource));
    float feather = max(fwidth(along), 0.018);
    float filled = smoothstep(-feather, feather, edge - along);
    filled *= smoothstep(0.0, feather, Resource);
    filled = lerp(filled, 1.0, smoothstep(1.0 - feather, 1.0, Resource));
    float3 jade = lerp(ink.rgb, DeepColor.rgb, Detail * (1.0 - flow));
    jade = lerp(jade, SurfaceColor.rgb, Detail * flow * flow);
    float warmth = saturate(1.6 * (1.0 - EnergyTint.b));
    float3 energy = lerp(jade, jade.g * float3(1.35, 0.62, 0.32), warmth) * EnergyTint.rgb;
    float3 empty = TrackColor.rgb * (0.7 + ink.g);
    float3 frame = lerp(ink.rgb, FrameColor.rgb, gold * FrameColor.a * 0.2);
    Color = lerp(frame, lerp(empty, energy, filled), pigment);
}
#endif
