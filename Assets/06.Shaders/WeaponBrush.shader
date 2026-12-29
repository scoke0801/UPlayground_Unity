Shader "UPlayGround/WeaponBrush"
{
    Properties
    {
        _Form ("형태", Float) = 0
        _Bend ("곡률", Float) = 0.32
        _Width ("붓 폭", Float) = 0.045
        _Light ("발광", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Form, _Bend, _Width, _Light;
            CBUFFER_END
            struct Interpolators { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Interpolators Vert(float4 vertex:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR)
            {
                Interpolators o;
                o.pos = TransformObjectToHClip(vertex.xyz);
                o.uv = uv;
                o.color = color;
                return o;
            }

            // 순방향으로 흐르는 결. 선이 한 픽셀보다 가늘 때에는 평균 밝기로 수렴시킨다.
            float grain(float s, float v)
            {
                float phase = v * 113 + 2.4 * sin(19 * v + 3 * s) + 4 * s;
                float alias = 1 - smoothstep(1, 5, fwidth(phase));
                return .69 + alias * (.2 * sin(phase) + .11 * sin(phase * 1.79 + s * 7));
            }

            half4 Frag(Interpolators i):SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float a = i.color.a;
                float3 ink = i.color.rgb;
                float core, mist;
                if (_Form < .5)
                {
                    // 단일 칼날 메시. 날에서 등 쪽으로 갈수록 결만 남긴다.
                    float v = i.uv.y;
                    float silk = grain(i.uv.x, v);
                    float edge = smoothstep(.86, .98, v);
                    float body = lerp(.19 + silk * silk * .71, 1, edge);
                    return half4((ink * (body + .28 * edge) + .39 * edge) * _Light, body * .82) * a;
                }
                if (_Form < 1.5)
                {
                    // 휘어진 절선의 두 끝을 서로 다른 속도로 가늘게 끊는다.
                    float axis = p.x;
                    float taper = saturate(1 - axis * axis);
                    float d = p.y + _Bend * (axis * axis - .43);
                    float w = _Width * taper * (1 + axis * .44);
                    float aa = max(.001, fwidth(d));
                    core = 1 - smoothstep(0, w + aa, abs(d));
                    float body = exp2(-abs(d) / max(.001, 2.6 * w));
                    mist = body * (.42 + grain(axis, d) * .54) + .14 * exp2(-abs(d) * 5);
                    a *= smoothstep(0, .31, taper);
                }
                else if (_Form < 2.5)
                {
                    // 지면을 따라 번지는 물결은 바깥 둘레만 끊어 가며 표현한다.
                    float r = length(p);
                    float d = abs(r - .77);
                    float wave = sin(dot(p,float2(12,5))) * cos(p.y * 9 - p.x * 3);
                    core = (1 - smoothstep(0, _Width + fwidth(r), d)) * (.56 + .44 * wave);
                    mist = (.27 + .22 * wave) * exp2(-d * 8) * grain(p.x, r);
                    a *= 1 - smoothstep(.83, 1, r);
                }
                else if (_Form < 3.5)
                {
                    float r = dot(p,p);
                    core = exp2(-r * 28);
                    mist = exp2(-r * 5.5);
                }
                else if (_Form < 4.5)
                {
                    // 비대칭 꽃잎과 작은 쇳조각
                    p.x += _Bend * (p.y * p.y - .35);
                    float leaf = abs(p.x) + .74 * abs(p.y) + .25 * p.y * p.y;
                    core = saturate(1 - leaf * 1.45);
                    mist = (1 - smoothstep(.25, .86, leaf)) * (.67 + .28 * p.y);
                }
                else if (_Form < 5.5)
                {
                    // 손에서 멀어질수록 좁아지는 창끝과 공기층.
                    float t = i.uv.x;
                    float d = abs(p.y);
                    float w = max(.001, (1 - t) * _Width * 2);
                    core = 1 - smoothstep(0, w + fwidth(d), d);
                    mist = exp2(-d / (w * 2)) * (.52 + .48 * grain(t, d));
                    a *= smoothstep(0, .33, t) * (1 - smoothstep(.9, 1, t));
                }
                else
                {
                    float d = abs(length(p) - .76);
                    float gap = .56 + .44 * sin(5 * atan2(p.y, p.x) + .3);
                    core = gap * (1 - smoothstep(0, _Width + fwidth(d), d));
                    mist = gap * exp2(-d * 12) * .51;
                }
                return half4((ink * (mist + core) + .8 * core) * _Light, saturate(mist * .75 + core * .6)) * a;
            }
            ENDHLSL
        }
    }
}

