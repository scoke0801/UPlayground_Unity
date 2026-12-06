Shader "UPlayGround/Environment/Sandworm Ground Dust"
{
    Properties { _Tint ("모래 먼지색", Color) = (0.67,0.51,0.34,0.26) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 p : POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 p : SV_POSITION; float3 uvAge : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.p = TransformObjectToHClip(v.p.xyz);
                o.uvAge = v.uv.xyz;
                o.color = v.color;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(cell), Hash(cell+float2(1,0)), f.x),
                            lerp(Hash(cell+float2(0,1)), Hash(cell+1), f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uvAge.xy*2-1;
                float age = i.uvAge.z;
                float2 flow = p*2.8 + float2(age*0.7,-age*0.9);
                float dust = Noise(flow)*0.64 + Noise(flow*2.13+4.1)*0.36;
                float edge = saturate((1-dot(p,p))*1.45 - (1-dust)*0.64);
                float alpha = edge*edge*dust*smoothstep(0,0.18,age)*(1-smoothstep(0.4,1,age));
                half3 up = half3(0,1,0);
                Light sun = GetMainLight();
                half3 color = _Tint.rgb * i.color.rgb * (SampleSH(up) + sun.color * saturate(sun.direction.y));
                return half4(MixFog(color,i.fog), alpha * _Tint.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
