Shader "UPlayGround/VFX/StaffBloomBeam"
{
    Properties
    {
        [NoScaleOffset] _Weave ("흐름", 2D) = "white" {}
        _Layer ("광심·기류·나선·방전·반사광", Float) = 0
        _Intensity ("광량", Float) = 1
        _Drift ("진행 속도", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Weave);
            SAMPLER(sampler_Weave);
            CBUFFER_START(UnityPerMaterial)
                float _Layer, _Intensity, _Drift;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 pos : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(pos);
                o.color = color;
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 입자 수명에 따른 적색 채널을 열기 진행도로 쓴다. 발사 때마다 같은 순서로 변한다.
                float u = i.uv.x;
                float v = 2 * i.uv.y - 1;
                float t = _Time.y * _Drift;
                float2 q = float2(u * 1.12 - t, v * .22);
                half3 n = SAMPLE_TEXTURE2D(_Weave, sampler_Weave, q).rgb - .5;
                half3 m = SAMPLE_TEXTURE2D(_Weave, sampler_Weave,
                    float2(.65 * u - .62 * t, .5 * v + n.x * .32 + .29 * sin(6 * u - t))).rgb - .5;
                half heat = saturate(i.color.r);
                half band = smoothstep(.075, .71, heat + u * .54);
                half hot = smoothstep(.48, .91, heat * .67 + u * .96);
                half3 cyan = half3(.015, .52, 1.45);
                half3 violet = half3(.69, .18, 1.34);
                half3 flame = half3(1.68, .43, .036);
                half3 hue = lerp(lerp(cyan, violet, band), flame, hot * smoothstep(.04, .58, heat));
                half3 milky = lerp(half3(.55, .97, 1.35), half3(1.54, .96, .39), hot * heat);
                half grain = saturate(.48 + n.y * .94 + m.y * 1.12 + m.z * .64);
                half gate = saturate(26 * u) * smoothstep(0, .18, 1 - u);
                half d = abs(v + n.x * .31 + n.y * .094 + m.x * .28);
                half fade = saturate(6 * (1 - abs(v)));
                half3 light;
                half coverage;
                if (_Layer < .5)
                {
                    // 연속된 흰 중심과 들쭉날쭉한 바깥 불꽃을 서로 다른 속도로 보낸다.
                    half spine = 1 - smoothstep(.16, .46, d + .12 * m.y);
                    half rim = smoothstep(.1, .61, 1 - d + .39 * n.y + .17 * m.z);
                    half glint = saturate(1 - 12 * abs(d - .58 - .1 * n.y));
                    light = hue * rim * (.49 + grain) + milky * glint * grain + spine * half3(1.15,1.25,1.45);
                    coverage = saturate(.9 * rim + spine);
                }
                else if (_Layer < 1.5)
                {
                    half swell = saturate(1 - d * (1.07 - .26 * m.x));
                    half vapor = saturate(swell * 1.63 + grain * .9 - 1);
                    half crest = saturate(1 - 9 * abs(d - .51 + .46 * m.x + .12 * m.y));
                    light = hue * (.19 * swell + vapor * (.19 + .72 * grain))
                        + milky * crest * grain * grain;
                    coverage = vapor * .42;
                }
                else if (_Layer < 2.5)
                {
                    half silk = saturate(1 - d * 1.26);
                    half strand = saturate(1 - abs(v + .24 + .29 * n.x + .15 * m.x) * 8);
                    half lace = saturate(1 - abs(v - .41 + .41 * m.x) * 16);
                    light = hue * silk * (.33 + grain) + milky * (strand + lace * .66) * (.46 + 1.34 * grain);
                    coverage = saturate(.53 * silk + strand * .49);
                }
                else if (_Layer < 3.5)
                {
                    half arc = saturate(1 - abs(v + .69 * n.x + .47 * m.y) * 5.8);
                    half blink = smoothstep(.23, .75, .5 + .48 * sin(t * 25 + u * 14) + n.x);
                    light = (milky * arc * 2 + .59 * hue * saturate(1 - d)) * blink;
                    coverage = arc * blink;
                }
                else
                {
                    half atten = saturate(1 - abs(v));
                    light = hue * atten * atten * (.46 + grain * .35);
                    coverage = 0;
                }
                half a = i.color.a * gate * fade;
                return half4(light * a * _Intensity, coverage * a);
            }
            ENDHLSL
        }
    }
}
