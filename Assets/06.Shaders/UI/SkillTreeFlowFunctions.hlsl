#ifndef UPLAYGROUND_SKILL_TREE_FLOW_INCLUDED
#define UPLAYGROUND_SKILL_TREE_FLOW_INCLUDED

// 해금된 경로만 이 리본을 그린다. Canvas가 UV.z를 생략해도 흐름은 유지된다.
// UV.x는 호 길이, UV.y는 리본을 가로지르는 위치다.
void SkillTreeFlow_float(float4 UV, float Clock, float Speed, float Spacing,
    float Intensity, out float3 Color, out float Alpha)
{
    float side = abs(UV.y * 2.0 - 1.0);
    float period = max(Spacing * 0.66, 1.0);
    float phase = frac((Clock * Speed - UV.x) / period + 0.16);
    float head = (phase - 0.16) * period;
    float tail = smoothstep(-7.0, 1.0, head) * (1.0 - smoothstep(1.0, 48.0, head));
    float radius = length(float2(head * 0.08, side));
    float halo = 1.0 - smoothstep(0.0, 1.0, radius);
    float flare = 1.0 - smoothstep(0.17, 0.52, radius);
    float trail = tail * (1.0 - smoothstep(0.0, 0.45, side));
    float core = 1.0 - smoothstep(0.05, 0.17, side);
    float shine = saturate((flare + trail * 0.48) * Intensity);
    Color = lerp(float3(0.0, 0.48, 0.35), float3(0.12, 0.98, 0.75), tail);
    Color = lerp(Color, float3(1.0, 1.0, 0.76), shine);
    Alpha = saturate(core * 0.64 + (halo + trail + flare) * Intensity);
}
#endif
