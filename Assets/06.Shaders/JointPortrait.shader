Shader "UPlayGround/UI/JointPortrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("초상", 2D) = "white" {}
        _Ink ("HUD 먹선", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Ink;
            struct Vertex { float4 position:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Interpolator { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            Interpolator Vert(Vertex v)
            {
                Interpolator o;
                o.pos = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Interpolator i):SV_Target
            {
                float2 uv = i.uv;
                float x = uv.x - .155*(uv.y-.5);
                float edge = min(x-.084,.916-x);
                float aa = max(.001,fwidth(x));
                float mask = smoothstep(0,aa,edge);
                float4 ink = tex2D(_Ink,float2(.13+.74*x,.276+.397*uv.y));
                float2 crop = (uv-.5)*float2(.77,.47)+float2(.56,.537);
                float4 face = tex2D(_MainTex,crop);
                float3 shadow = ink.rgb*.64 + float3(.009,.012,.018);
                float3 color = lerp(shadow,face.rgb,face.a);
                float rim = min(uv.y,1-uv.y);
                color *= .42+.58*smoothstep(0,.22,rim);
                color *= .52+.48*smoothstep(.005,.17,edge);
                float3 gold = float3(.96,.71,.34);
                float bevel = (1-smoothstep(aa,aa*2,abs(x-.094)))*smoothstep(.03,.24,rim);
                float rule = (1-smoothstep(.003,.01,abs(uv.y-.94)))*smoothstep(0,.32,edge);
                float glint = 1-i.color.b;
                color += gold*(.86*bevel+.64*rule + glint*(.19+bevel));
                return half4(color,mask*ink.a*i.color.a);
            }
            ENDHLSL
        }
    }
}
