Shader "UPlayGround/FX/GroundShockwave"
{
    // 메시의 uv.x는 둘레, uv.y는 반지름 또는 높이 비율이다. uv2.x가 1이면 파동 앞면에 선 벽이다.
    Properties
    {
        _Progress ("진행", Range(0,1)) = 0.35
        _Radius ("최대 반지름 (m)", Float) = 8
        _WallHeight ("파동 벽 높이 (m)", Float) = 1.1
        [HDR] _Hot ("파동 앞면", Color) = (2.4,3.6,5.2,1)
        _Dust ("쓸려 가는 먼지", Color) = (0.42,0.47,0.58,0.75)
        _CrackRadius ("균열 반지름 (m)", Float) = 2.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1,-1
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Hot, _Dust;
                float _Progress, _Radius, _WallHeight, _CrackRadius;
            CBUFFER_END
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float3 plane : TEXCOORD0; float2 uv : TEXCOORD1; };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            // 두 가장 가까운 셀 경계까지의 거리로 갈라진 틈을 만든다.
            float CellEdge(float2 p)
            {
                float2 cell = floor(p), local = frac(p);
                float first = 8, second = 8;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 o = float2(x, y);
                    float2 site = o + float2(Hash(cell + o), Hash(cell + o + 17.3)) - local;
                    float d = dot(site, site);
                    if (d < first) { second = first; first = d; }
                    else second = min(second, d);
                }
                return sqrt(second) - sqrt(first);
            }
            float Front() { return _Radius * (1 - pow(1 - _Progress, 2.4)); }

            Varyings Vert(Vertex v)
            {
                Varyings o;
                float angle = v.uv.x * TWO_PI;
                float2 direction = float2(cos(angle), sin(angle));
                float wall = v.kind.x;
                float height = _WallHeight * (1 - _Progress) * (.65 + .7 * Noise(float2(v.uv.x * 40, 3)));
                float radius = lerp(v.uv.y * _Radius, Front() + v.uv.y * height * .35, wall);
                float3 p = float3(direction.x * radius, wall * v.uv.y * height, direction.y * radius);
                o.position = TransformObjectToHClip(p);
                o.plane = float3(direction * radius, wall);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float fade = 1 - smoothstep(.55, 1, _Progress);
                float front = Front();
                float streak = Noise(float2(i.uv.x * 90, length(i.plane.xy) * .7));
                if (i.plane.z > .5)
                {
                    float body = pow(saturate(1 - i.uv.y), 1.6);
                    float alpha = body * (.35 + .65 * streak) * fade;
                    float3 color = lerp(_Dust.rgb, _Hot.rgb, pow(body, 5) * .7);
                    return half4(color * alpha, alpha * _Dust.a);
                }
                float r = length(i.plane.xy);
                float behind = front - r;
                float edge = exp(-abs(behind) * 9);
                float second = exp(-abs(behind - front * .22) * 7) * .35;
                float wake = step(0, behind) * exp(-behind * .9) * smoothstep(.25, .8, streak);
                // 좌표를 흔들고 중심에서 멀수록 셀을 늘려 벌집 대신 방사형으로 갈라지게 한다.
                float2 warp = float2(Noise(i.plane.xy * 3.1), Noise(i.plane.xy * 3.1 + 9.7)) - .5;
                float2 cracked = i.plane.xy / (.55 + .45 * r) * 2.1 + warp * .9;
                float crack = 1 - smoothstep(.0, .055, CellEdge(cracked));
                crack *= .35 + .65 * smoothstep(.3, .7, Noise(i.plane.xy * 2.3 + 4));
                float reach = _CrackRadius * (.6 + .6 * Noise(float2(i.uv.x * 14, 7)));
                crack *= step(0, behind) * (1 - smoothstep(reach * .5, reach, r));
                float heat = saturate(1 - _Progress * 1.5);
                float glow = (edge + second) * fade + crack * heat * .55;
                float dust = wake * _Dust.a * fade;
                float dark = crack * .8 * fade;
                float alpha = saturate(dust + dark + edge * fade * .5);
                return half4(_Hot.rgb * glow + _Dust.rgb * dust, alpha);
            }
            ENDHLSL
        }
    }
}
