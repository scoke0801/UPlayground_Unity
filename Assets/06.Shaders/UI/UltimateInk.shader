Shader "UPlayGround/UI/UltimateInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("붓결", 2D) = "white" {}
        _Ink ("먹색", Color) = (.035,.086,.10,.87)
        _Light ("물빛", Color) = (.24,.70,.63,.24)
        _Speed ("흐름 속도", Float) = .23
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Ink, _Light;
            float _Speed;
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                // 붓 끝을 좌우로 펼치고 중앙의 글자와 조작키 뒤는 어둡게 남긴다.
                float x = abs(i.uv.x * 2 - 1);
                float y = i.uv.y;
                half stroke = tex2D(_MainTex, float2(.5 + .5*x, .37 + .26*y)).a;
                half edge = 1 - smoothstep(.62, 1, x);
                // 양쪽으로 번지는 물빛을 한 주기씩 반복한다. 모션 축소 시 중간 밝기로 고정한다.
                float phase = 6.2831853 * (_Time.y * _Speed - .62*x);
                half wave = .5 + .5*cos(phase)*i.color.r;
                half sides = smoothstep(.22, .66, x);
                half wash = 1 - smoothstep(.06, .50, abs(y - .42));
                half inkBand = 1 - smoothstep(0, .065, abs(y - .18 - .026*sin(8*x)));
                half glow = sides * wash * (.24 + .70*wave) + inkBand * (.32 + .64*wave);
                half3 tint = lerp(_Ink.rgb, _Light.rgb, saturate(glow * _Light.a));
                // 아래쪽 붓선을 따라 번지는 금빛. 모션 축소 시 밝기를 고정한다.
                half thread = 1 - smoothstep(.004, .024, abs(y - .212 - .012*sin(8*x)));
                half gleam = wave * wave * wave;
                tint = lerp(tint, half3(1, .73, .32), thread * (.14 + .35*gleam));
                return half4(tint, stroke*edge*_Ink.a*i.color.a);
            }
            ENDCG
        }
    }
}
