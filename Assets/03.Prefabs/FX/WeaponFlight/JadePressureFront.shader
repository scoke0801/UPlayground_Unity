Shader "UPlayGround/FX/Jade Pressure Front"
{
    Properties
    {
        [NoScaleOffset] _Brush ("Brush coverage", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Brush);
            SAMPLER(sampler_Brush);
            struct Attributes { float4 p : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half2 envelope : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.p = TransformObjectToHClip(i.p.xyz);
                o.uv = i.uv;
                // 본체 파티클의 적색 그라디언트는 발사 후 경과율, 알파는 발광의 세기다.
                o.envelope = i.color.ra;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float u = i.uv.x, v = i.uv.y;
                float age = i.envelope.x;
                float phase = u * 10.0 - age * 6.0;
                // 뒤쪽 먹선만 움직이고 하얀 날의 방향은 자세에 고정한다.
                float brushU = .10 + .78*u + .055*sin(phase) * (1-v);
                float brushV = v + .065*(1-v)*sin(phase + 1.8*sin(u*17.0));
                brushV -= smoothstep(.35,1.0,age) * (.55 + .16*sin(phase*1.7)) * (1-v);
                half mask = SAMPLE_TEXTURE2D(_Brush, sampler_Brush, float2(brushU, brushV)).r;
                half coverage = smoothstep(.12, .78, mask);
                float edge = .865;
                float edgeDistance = v - edge + .045 + .024*sin(phase + u*6.0);
                float aa = max(fwidth(edgeDistance), .006);
                half core = smoothstep(-.17 + age*.10-aa, -.015+aa, edgeDistance);
                half3 ink = lerp(half3(.008,.23,.32), half3(.012,1.34,1.04),
                                 smoothstep(.06,.64,v));
                half3 color = lerp(ink, half3(2.9,3.9,3.7),core);
                float glow = exp2(-28.0*abs(v-edge)) * sin(PI*saturate(u));
                half intensity = i.envelope.y;
                half alpha = coverage * smoothstep(.02,.21,v) * intensity;
                half3 radiance = color*alpha + half3(.03,.83,.74)*glow*intensity;
                return half4(radiance, saturate(alpha + glow*.16*intensity));
            }
            ENDHLSL
        }
    }
}
