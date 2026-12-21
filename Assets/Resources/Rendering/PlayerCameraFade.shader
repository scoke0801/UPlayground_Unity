Shader "Hidden/UPlayGround/PlayerCameraFade"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _ActorCameraVisibility;
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 background = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord).rgb;
                // 1단계 안에서만 양자화 오차를 분산한다. 프레임마다 패턴을 바꾸지 않는다.
                float noise = InterleavedGradientNoise(input.positionCS.xy, 0) - 0.5;
                return half4(background, saturate(1 - _ActorCameraVisibility + noise / 255.0));
            }
            ENDHLSL
        }
    }
}
