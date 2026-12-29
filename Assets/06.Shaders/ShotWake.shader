Shader "UPlayGround/ShotWake"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
   Varyings Vert(float4 pos:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
   {
    Varyings o;
    o.pos = TransformObjectToHClip(pos.xyz);
    o.uv = uv;
    o.color = color;
    return o;
   }
   half4 Frag(Varyings i):SV_Target
   {
    float y = abs(i.uv.y * 2 - 1);
    float aa = max(0.005, fwidth(y));
    float core = 1 - smoothstep(.085, .14 + aa, y);
    float taper = smoothstep(0, .58, i.uv.x);
    float halo = exp2(-4.5 * y) * saturate(1 - y);
    float3 ink = i.color.rgb;
    return half4((ink + .58) * core + ink * .73 * halo,
                 saturate(halo + core * .4)) * (i.color.a * lerp(1, .08, taper));
   }
   ENDHLSL
  }
 }
}
