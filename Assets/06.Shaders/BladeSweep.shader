Shader "UPlayGround/FX/BladeSweep"
{
    Properties
    {
        [HDR] _Fire ("불꽃", Color) = (1,0.18,0.012,1)
        [HDR] _Void ("어둠", Color) = (0.48,0.048,1,1)
        [HDR] _Water ("물", Color) = (0.06,0.58,1,1)
        [HDR] _Leaf ("자연", Color) = (0.24,1,0.36,1)
        [HDR] _Sun ("빛", Color) = (1,0.74,0.25,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Fire, _Void, _Water, _Leaf, _Sun;
            CBUFFER_END
            struct Input { float3 pos : POSITION; float4 uv : TEXCOORD0; };
            struct Pixel { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };
            Pixel Vert(Input v)
            {
                Pixel o;
                o.pos = TransformObjectToHClip(v.pos);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Pixel i) : SV_Target
            {
                float x = i.uv.x;
                float age = saturate(i.uv.y);
                half strength = i.uv.z;
                half element = i.uv.w;
                half dark = step(4.5, element);
                half3 tint = element < 1.5 ? _Fire.rgb : element < 2.5 ? _Water.rgb :
                    element < 3.5 ? _Leaf.rgb : element < 4.5 ? _Sun.rgb : _Void.rgb;
                half3 hot = lerp(half3(1.8,1.25,.42),half3(1.7,.62,1.9),dark);
                if (element > 1.5 && element < 3.5) hot = 1.1 + tint;
                if (strength < 0)
                {
                    half center = saturate(1 - abs(x + age - 1) * 1.8);
                    return half4(lerp(tint * 2,hot,center),.82);
                }
                // 꼬리로 갈수록 갈라지는 칼날 가장자리와 가는 이중 잔광
                float a = age * 23;
                float strand = sin(a + x * 14) * .52 + sin(a * 2.7 - x * 22) * .29 + sin(a * 6 + x * 36) * .19;
                float fracture = abs(frac(a * .39 + x * .61) - .5) * 2 - .5;
                float wave = lerp(strand,fracture,dark);
                float edge = .945 - age * .08 + wave * (.016 + .045 * age);
                float d = x - edge;
                // 어둠은 넓은 먹빛 중심에서 균열 두 줄이 엇갈리며 사라진다.
                float seam = d + .29 + .082 * fracture + .042 * sin(1.35 * a);
                float fork = d + .46 - .09 * fracture + .13 * sin(a * .59);
                float crack = 1 - smoothstep(.004,.026,abs(seam));
                float echo = (1 - smoothstep(.002,.017,abs(fork))) * smoothstep(.08,.54,abs(fracture));
                float corona = exp2(-abs(seam) * 19) + .6 * exp2(-abs(fork) * 25);
                float fall = 1 - smoothstep(.15,1,age);
                float intensity = fall * lerp(strength, sqrt(saturate(strength)), dark);
                float body = smoothstep(.08,.77,x - age * .44 + wave * .19) * (1 - smoothstep(-.08,.018,d));
                body = lerp(body, smoothstep(.055,.46,x - age * .25 + wave * .12) * (1 - smoothstep(-.07,.02,d)),dark);
                float core = 1 - smoothstep(.003,.032 + dark * .017,abs(d));
                float glow = exp2(-abs(d) * 15);
                float thread = 1 - smoothstep(.002,.012,abs(d - .067 - .024 * sin(a * .54)));
                float breakUp = smoothstep(.18,.67,wave + .21);
                float veins = (1 - smoothstep(.002,.015,abs(d + .19 + wave * .095))) * breakUp;
                half3 inside = lerp(tint * half3(1.12,.31,.08),half3(.023,.002,.065),dark);
                if (element > 1.5 && element < 4.5) inside = tint * .56;
                half3 light = inside * body + tint * (glow * 1.38 + veins * 1.6 + thread * .96);
                light += hot * (core + thread * .44 + veins * .27);
                light += dark * (half3(.12,.028,1.05) * corona + half3(.77,.25,1.6) * (crack + echo) + tint * .32 * body * saturate(wave + .24));
                return half4(light * intensity, saturate(body * (.57 + .41 * dark) + glow * .6 + thread * .52) * intensity);
            }
            ENDHLSL
        }
    }
}
