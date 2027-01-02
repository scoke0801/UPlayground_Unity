Shader "UPlayGround/Trials/EclipseRefraction"
{
    SubShader
    {
        // 불투명 배경만 굴절시킨 뒤 다음 핵, 추적선과 파열 입자를 그린다.
        Tags { "Queue"="Transparent-30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float4 _Tint, _Phase;
            struct Varyings { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1; };
            Varyings vert(float3 position:POSITION)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(position);
                o.pos=TransformWorldToHClip(world);
                o.n=position;
                o.view=GetWorldSpaceViewDir(world);
                return o;
            }

            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.n);
                float facing=saturate(dot(n,normalize(i.view)));
                float t=_Phase.y;
                float3 r=n*8+_Phase.x*float3(2,3,-5);
                float ripple=dot(sin(r+sin(r.yzx*1.9)),float3(.5,.31,.19));
                // 충격 이전에는 구의 바깥으로 새어 나오는 불꽃만 그린다.
                if(_Phase.z<0)
                {
                    float filaments=sin(r.y*5+sin(r.x*3)+ripple*3+_Phase.x*6);
                    float heat=smoothstep(.38,.91,facing+.14*ripple+.045*filaments);
                    float flare=heat*heat*(.48+.24*filaments+.29*ripple);
                    return half4(_Tint.rgb*(.12*heat+flare),0);
                }
                float d=facing-.48+.09*ripple;
                float wave=exp2(-d*d*16);
                float fade=(1-smoothstep(.15,1,t))*smoothstep(.05,.34,facing);
                float3 glow=_Tint.rgb*(.046+.04*ripple)*wave*fade;
                if(_CameraOpaqueTexture_TexelSize.z<=2 || _Phase.z<=0) return half4(glow,0);

                // 투영 반경에 맞춰 변위를 줄이고 근접 시 화면 가장자리의 늘어짐을 제한한다.
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float2 axis=mul((float3x3)UNITY_MATRIX_V,n).xy;
                #if UNITY_UV_STARTS_AT_TOP
                    axis.y=-axis.y;
                #endif
                float2 projection=float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11);
                float2 extent=.5*abs(projection)*_Phase.w*min(10,i.pos.w);
                float pulse=.85*wave-.39*exp2(-65*(d-.32)*(d-.32));
                float2 delta=-axis*sign(projection)*min(extent*_Phase.z,.042)*pulse*fade;
                float2 sampleUV=saturate(uv+delta);
                // 앞에 있는 플레이어의 윤곽이 충격파 안으로 끌려 들어오지 않게 한다.
                float depth=LinearEyeDepth(SampleSceneDepth(sampleUV),_ZBufferParams);
                float alpha=smoothstep(0,.08,depth-rcp(i.pos.w))*smoothstep(.0,.07,wave)*fade;
                return half4(SampleSceneColor(sampleUV)*alpha+glow,alpha);
            }
            ENDHLSL
        }
    }
}
