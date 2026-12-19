Shader "UPlayGround/UI/PartyGaugeWater"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Deep ("깊은 물", Color) = (.025,.32,.34,1)
        _Water ("청록 물결", Color) = (.05,.92,.85,1)
        _Foam ("물빛", Color) = (.84,1,.96,1)
        _Radius ("붓결 중심", Range(.3,.46)) = .434
        _Width ("물빛 분산 폭", Range(.01,.045)) = .034
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; half4 color:COLOR; };
            sampler2D _MainTex;
            float4 _ClipRect;
            float _Radius, _Width, _UPlayPartyWaterPhase;
            half4 _Deep, _Water, _Foam;

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.local = v.pos.xy;
                o.uv = v.uv - .5;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // 선택 원과 같은 먹선의 투명도를 따라간다. 반지름은 내부 물빛에만 쓴다.
                half4 ink = tex2D(_MainTex, i.uv + .5);
                clip(ink.a - .005);
                float d = (length(i.uv) - _Radius) / _Width;
                float a = atan2(i.uv.y, i.uv.x);
                float t = _UPlayPartyWaterPhase;
                // 선두는 짧고 꼬리는 길게 번진다. 정수 주파수로 각도 경계에서 이어진다.
                float grain = saturate(dot(ink.rgb, half3(.3,.6,.1)) * 1.6);
                float swell = sin(3*a + 2*t + .6*sin(2*a + t));
                float eddy = sin(8*a + 5*t + .9*swell + 1.7*d);
                float p = a + t + .16*swell + .10*eddy - .14*d;
                float wake = pow(saturate(.5 + .5*cos(p - .64)), 3);
                float head = pow(saturate(.5 + .5*cos(p)), 19);
                float wash = saturate(.8*wake + .6*head);
                float thread = d - .31*swell - .18*eddy;
                float caustic = exp2(-7*thread*thread) * (.64 + .36*sin(5*a + 7*t + eddy));
                float light = saturate(.22 + .62*wash + .28*grain + .13*eddy - .18*abs(d));
                half3 water = lerp(_Deep.rgb, _Water.rgb, light);
                half3 rgb = lerp(water, _Foam.rgb, saturate((.68*grain + caustic) * (.22 + .78*head)));
                half4 color = half4(rgb, ink.a * (.48 + .52*wash)) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
