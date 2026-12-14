Shader "UPlayGround/FX/BladeWake"
{
    Properties
    {
        _Displacement ("굴절 폭 (화면 높이 기준)", Range(0,0.02)) = 0.006
        [HDR] _Edge ("검날 잔광", Color) = (0.34,0.56,0.85,0.6)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Edge;
                float _Displacement;
            CBUFFER_END
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half alpha : TEXCOORD1; };
            Varyings Vert(Vertex v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv * 2 - 1;
                o.alpha = v.color.a;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                half rim = 1 - smoothstep(0.0, 0.14, abs(r - 0.66));
                half fade = (1 - smoothstep(0.36, 1.0, r)) * i.alpha;
                if (_CameraOpaqueTexture_TexelSize.z <= 2)
                    return half4(_Edge.rgb, rim * fade * _Edge.a);
                float2 uv = GetNormalizedScreenSpaceUV(i.position);
                float2 delta = i.uv * float2(_ScreenParams.y / _ScreenParams.x, 1);
                half3 scene = SampleSceneColor(saturate(uv + delta * _Displacement * fade));
                return half4(scene + _Edge.rgb * rim * _Edge.a, fade);
            }
            ENDHLSL
        }
    }
}
