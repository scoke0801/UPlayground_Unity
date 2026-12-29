Shader "UPlayGround/UI/WeaponReady"
{
    Properties
    {
        [PerRendererData] _MainTex ("무기", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        _Strength ("빛의 세기", Range(0,1)) = .65
        _Period ("주기", Range(1,8)) = 3.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _ClipRect;
            float _Period, _Strength;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                // 먹선의 명암과 바깥 알파를 보존하고 밝은 면에만 금빛을 흘린다.
                float phase = frac(_Time.y / _Period) * 3.6 - .3;
                float dist = abs(dot(i.uv, float2(.43,.57)) - phase);
                half band = 1 - smoothstep(.015, .18, dist);
                half paper = smoothstep(.06, .65, c.g);
                c.rgb = lerp(c.rgb, half3(1,.76,.32), paper * .48 * _Strength);
                c.rgb = lerp(c.rgb, half3(1,.98,.81), band * _Strength * (.18 + .82 * paper));
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return c * i.color;
            }
            ENDCG
        }
    }
}
