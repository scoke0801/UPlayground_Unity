Shader "UPlayGround/Effects/Circular Telegraph"
{
    Properties
    {
        _MainTex ("장식 문양 (선택)", 2D) = "black" {}
        _FlowStrength ("문양 흐름", Range(0,1)) = 0
        _Progress ("진행률", Range(0,1)) = 0
        _Angle ("문양 회전", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _Progress, _Angle, _FlowStrength;
            CBUFFER_END
            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                return o;
            }

            float4 frag(Output i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float aa = max(fwidth(r), 0.002);
                float outer = 1 - smoothstep(1-aa, 1, r);
                float outline = smoothstep(0.956-aa, 0.956+aa, r);
                float light = smoothstep(0.965-aa, 0.965+aa, r) *
                              (1-smoothstep(0.985-aa, 0.985+aa, r));
                float reach = _Progress * 0.96;
                float filled = (1-smoothstep(reach-aa, reach+aa, r)) * step(0.001, _Progress);
                float s, c;
                // 반경별 위상차를 주어 바람결이 흐르게 한다. 문양의 크기는 게이지와 독립적이다.
                float wave = sin(8.0*r - 3.0*_Time.y);
                sincos(_Angle + _FlowStrength * (0.48*_Time.y + 0.22*wave), s, c);
                float2 uv = float2(c*p.x-s*p.y, s*p.x+c*p.y) * (0.5 + 0.014*_FlowStrength*wave) + 0.5;
                float4 motif = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv));
                float decor = motif.a * saturate(5 * max(motif.r, max(motif.g, motif.b))) * 0.72;
                float front = smoothstep(reach-0.024-aa, reach-0.024+aa, r);
                float gauge = filled * lerp(0.51, 0.95, front);
                float3 red = lerp(float3(0.84,0.012,0.019), float3(1,0.085,0.06), front);
                // 직선 알파로 출력하기 전에 붉은 바탕, 장식, 게이지를 차례로 합성한다.
                float alpha = decor + 0.13 * (1-decor);
                float3 rgb = motif.rgb * decor + float3(0.76,0.015,0.018) * 0.13 * (1-decor);
                rgb = red * gauge + rgb * (1-gauge);
                alpha = gauge + alpha * (1-gauge);
                float3 rim = lerp(float3(0.20,0.008,0.01), float3(1,0.24,0.13), light);
                return float4(lerp(rgb / max(alpha,0.001), rim, outline), outer * lerp(alpha,1,outline));
            }
            ENDHLSL
        }
    }
}
