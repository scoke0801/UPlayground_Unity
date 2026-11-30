Shader "UPlayground/Guide/ButterflyDissolve"
{
    Properties
    {
        [MainTexture] _BaseMap("기본 텍스처", 2D) = "white" {}
        [MainColor] _BaseColor("기본색", Color) = (1, 1, 1, 1)
        _Cutoff("알파 임계값", Range(0, 1)) = 0
        _Metallic("금속성", Range(0, 1)) = 0
        _Smoothness("매끄러움", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("컬링", Float) = 2
        [HideInInspector] _GuideDissolve("디졸브 진행도", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull [_Cull]
        ZWrite On

        HLSLINCLUDE
        #define _ALPHATEST_ON 1
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        float _GuideDissolve;

        void ClipGuideDissolve(float2 pixel)
        {
            if (_GuideDissolve > 0.0)
                clip(1.0 - _GuideDissolve - InterleavedGradientNoise(floor(pixel * 0.5), 0) - 0.0001);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment GuideFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 GuideFragment(Varyings input) : SV_Target
            {
                ClipGuideDissolve(input.positionCS.xy);
                half4 color;
                LitPassFragment(input, color);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment GuideDepthFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            half GuideDepthFragment(Varyings input) : SV_Target
            {
                ClipGuideDissolve(input.positionCS.xy);
                return DepthOnlyFragment(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment GuideDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            half4 GuideDepthNormalsFragment(Varyings input) : SV_Target
            {
                ClipGuideDissolve(input.positionCS.xy);
                half4 normal;
                DepthNormalsFragment(input, normal);
                return normal;
            }
            ENDHLSL
        }
    }
}
