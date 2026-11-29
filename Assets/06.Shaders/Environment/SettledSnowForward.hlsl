#ifndef UPG_SETTLED_SNOW_FORWARD_INCLUDED
#define UPG_SETTLED_SNOW_FORWARD_INCLUDED

#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

TEXTURE2D(_SnowAlbedo);
SAMPLER(sampler_SnowAlbedo);
float4 _LW_BuildingWeather;

float WeatherHash(float2 cell)
{
    float3 p = frac(cell.xyx * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float SnowNoise(float2 position)
{
    float2 cell = floor(position);
    float2 uv = frac(position);
    uv = uv * uv * (3.0 - 2.0 * uv);
    return lerp(lerp(WeatherHash(cell), WeatherHash(cell + float2(1, 0)), uv.x),
                lerp(WeatherHash(cell + float2(0, 1)), WeatherHash(cell + 1), uv.x), uv.y);
}

void ApplySettledSnow(float3 positionWS, half3 geometricNormal, half deposit,
                      inout SurfaceData surface, inout InputData lighting)
{
    float2 ground = positionWS.xz;
    float drift = SnowNoise(ground * 0.43) * 0.68 + SnowNoise(ground * 1.38) * 0.24;
    float grains = SnowNoise(ground * 6.5) * 0.08;
    float exposure = drift + grains + geometricNormal.y * 0.13;
    float edge = max(0.12, fwidth(drift + grains));
    float threshold = lerp(0.51, 0.26, deposit);
    half settled = smoothstep(threshold - edge, threshold + edge, exposure)
                 * smoothstep(0.16, 0.53, geometricNormal.y);
    half3 snow = SAMPLE_TEXTURE2D(_SnowAlbedo, sampler_SnowAlbedo, ground * 0.37).rgb;
    surface.albedo = lerp(surface.albedo, snow * lerp(0.76, 1.0, saturate(drift * 2.5)), settled);
    surface.metallic = lerp(surface.metallic, 0.0, settled);
    surface.specular = lerp(surface.specular, half3(0.045, 0.045, 0.045), settled);
    surface.smoothness = lerp(surface.smoothness, 0.19, settled);
    surface.occlusion = lerp(surface.occlusion, 1.0, settled * 0.7);
    lighting.normalWS = normalize(lerp(lighting.normalWS, geometricNormal, settled * 0.82));
}

#if defined(_BUILDING_WEATHER_RAIN)
void ApplyBuildingRain(float3 positionWS, half3 geometricNormal, inout SurfaceData surface)
{
    half wetness = _LW_BuildingWeather.y;
    half rain = _LW_BuildingWeather.x;
    UNITY_BRANCH
    if (max(wetness, rain) <= 0.001h) return;

    half upward = saturate(geometricNormal.y);
    half wet = wetness * (0.32h + 0.68h * upward);
    surface.albedo *= 1.0h - wet * 0.24h;
    surface.smoothness = lerp(surface.smoothness, max(surface.smoothness, 0.76h), wet);

    float3 toCamera = GetCameraPositionWS() - positionWS;
    float distanceSq = dot(toCamera, toCamera);
    UNITY_BRANCH
    if (rain <= 0.001h || distanceSq >= 1600.0 || upward <= 0.3h) return;

    // 화면에 가까운 지붕에서만 세계 좌표에 고정된 낙수 자국을 짧게 퍼뜨린다.
    float2 grid = positionWS.xz * 2.4;
    float seed = WeatherHash(floor(grid));
    float phase = frac(_Time.y * (1.7 + seed * 0.7) + seed);
    float2 center = 0.28 + 0.44 * frac(seed * float2(17.13, 51.79));
    float2 delta = frac(grid) - center;
    float radius = lerp(0.035, 0.28, phase);
    half ring = 1.0h - smoothstep(0.003, 0.018, abs(dot(delta, delta) - radius * radius));
    half splash = ring * (1.0h - phase) * smoothstep(0.3h, 0.7h, upward)
                * (1.0h - smoothstep(324.0, 1600.0, distanceSq)) * smoothstep(0.0h, 0.4h, rain);
    surface.albedo = lerp(surface.albedo, half3(0.64h, 0.74h, 0.81h), splash * 0.48h);
    surface.smoothness = lerp(surface.smoothness, 0.92h, splash);
}
#elif defined(_BUILDING_WEATHER_SAND)
void ApplyBuildingSand(float3 positionWS, half3 geometricNormal, inout SurfaceData surface)
{
    half deposit = _LW_BuildingWeather.z;
    UNITY_BRANCH
    if (deposit <= 0.001h || geometricNormal.y <= 0.18h) return;

    half drift = SnowNoise(positionWS.xz * float2(0.43, 1.15));
    half coverage = smoothstep(0.18h, 0.76h, geometricNormal.y)
                  * smoothstep(0.51h - deposit * 0.30h, 0.78h, drift) * deposit;
    surface.albedo = lerp(surface.albedo, half3(0.58h, 0.39h, 0.21h), coverage);
    surface.smoothness = lerp(surface.smoothness, 0.15h, coverage);
    surface.metallic *= 1.0h - coverage;
}
#endif

void SettledSnowFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    half3 geometricNormal = normalize(input.normalWS);
#if defined(_BUILDING_WEATHER_RAIN)
    ApplyBuildingRain(input.positionWS, geometricNormal, surfaceData);
#elif defined(_BUILDING_WEATHER_SAND)
    ApplyBuildingSand(input.positionWS, geometricNormal, surfaceData);
#elif defined(_BUILDING_WEATHER_SNOW)
    ApplySettledSnow(input.positionWS, geometricNormal, _LW_BuildingWeather.z, surfaceData, inputData);
#else
    ApplySettledSnow(input.positionWS, geometricNormal, 0.0h, surfaceData, inputData);
#endif
    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
