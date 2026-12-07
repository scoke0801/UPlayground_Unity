Shader "UPlayGround/Water/ReedMarshSurface"
{
    Properties
    {
        _Tea ("Tannin", Color) = (0.25,0.17,0.09,1)
        _Leaf ("Duckweed", Color) = (0.47,0.55,0.27,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-40" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tea, _Leaf;
            CBUFFER_END
            TEXTURE2D_X_FLOAT(_WaterSurfaceInfo);
            struct Input { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Vertex { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; half fog : TEXCOORD2; };
            Vertex Vert(Input v)
            {
                Vertex o;
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031,0.1030,0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), t = frac(p);
                t = t*t*(3-2*t);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),t.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),t.x),t.y);
            }
            half4 Frag(Vertex i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float waterFace = SAMPLE_TEXTURE2D_X_LOD(_WaterSurfaceInfo,sampler_PointClamp,uv,0).w;
                clip(waterFace - 0.5);
                float raw = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
                #endif
                float depth = i.world.y - ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP).y;
                float2 p = i.world.xz;
                float bank = Noise(p*0.106);
                float2 extent = abs(i.uv*2-1);
                float footprint = 1-smoothstep(0.72,0.995,max(extent.x,extent.y)+0.08*(bank-0.5));
                float edge = smoothstep(0.006,0.19,depth)*footprint;
                float t = _Time.y;
                float2 warp = float2(Noise(p*0.24),Noise(p*0.29+47));
                float2 flow = p + 1.7*warp;
                float2 slope = float2(Noise(flow*1.85+float2(0.075*t,0)),
                                      Noise(flow*2.36+float2(13,-0.062*t)))-0.5;
                slope += 0.30*(float2(Noise(flow*6.13+t*0.08),Noise(flow*5.37-t*0.07))-0.5);
                float3 n = normalize(float3(0.041*slope.x,1,0.041*slope.y));
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float fresnel = pow(1-saturate(dot(n,v)),3);
                Light sun = GetMainLight();
                float3 sky = GlossyEnvironmentReflection(reflect(-v,n),0.36,1);
                float3 light = max(SampleSH(n),0.035) + sun.color*saturate(sun.direction.y)*0.42;
                // 수심과 수면 바람의 공간 차이에 따라 반사가 모이는 곳을 나눈다.
                float openWater = smoothstep(0.27,0.78,Noise(p*0.074+warp*0.64));
                float absorption = smoothstep(0.12,1.20,depth);
                float3 tea = _Tea.rgb*light*lerp(0.94,0.54,absorption);
                float reflection = (0.012+0.16*openWater)*(0.29+0.71*fresnel);
                float3 water = lerp(tea,sky,reflection);
                water += sun.color * pow(saturate(dot(n,SafeNormalize(v+sun.direction))),160)*0.023;
                // 부평초는 좁은 물가에 뭉친다. 미세한 잎이 한 픽셀보다 작아지면 군락 평균색으로 이어진다.
                float pocket = 0.55*bank+0.32*Noise(flow*0.75)+0.13*Noise(flow*2.3);
                float colony = smoothstep(0.58,0.70,pocket)*(1-smoothstep(0.40,1.45,depth));
                float2 leaves = mul(float2x2(0.82,-0.57,0.57,0.82),flow)*31;
                leaves += 1.7*float2(Noise(flow*6.8),Noise(flow*7.3+12));
                float frond = 0.60*Noise(leaves)+0.40*Noise(leaves*1.71+9);
                frond = smoothstep(0.53,0.68,frond);
                float footprintPx = max(length(ddx(leaves)),length(ddy(leaves)));
                frond = lerp(frond,0.22,smoothstep(0.36,1.20,footprintPx));
                float coverage = colony*frond;
                float3 color = lerp(water,_Leaf.rgb*light*(0.82+bank*0.4),coverage);
                float opacity = lerp(0.74,0.96,smoothstep(0.04,0.62,depth));
                return half4(MixFog(color,i.fog),edge*lerp(opacity,0.98,coverage));
            }
            ENDHLSL
        }
    }
}


