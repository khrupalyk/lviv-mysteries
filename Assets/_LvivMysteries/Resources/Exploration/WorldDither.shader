Shader "Lviv Mysteries/World Pixel Dither"
{
    Properties
    {
        [MainTexture] _BaseMap("Original pixel texture",2D)="white"{}
        [MainColor] _BaseColor("Original palette",Color)=(1,1,1,1)
        _SpecColor("Original specular",Color)=(0,0,0,0)
        _SpecGlossMap("Original specular map",2D)="white"{}
        _BumpMap("Original normal",2D)="bump"{}
        _EmissionMap("Original emission map",2D)="white"{}
        _EmissionColor("Original emission",Color)=(0,0,0,0)
        _Cutoff("Pixel coverage",Range(0,1))=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertexSimple
            #pragma fragment PixelDitherFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _ _SPECGLOSSMAP _SPECULAR_COLOR
            #pragma shader_feature_local_fragment _GLOSSINESS_FROM_BASE_ALPHA
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #define LitPassFragmentSimple EngineSimpleLitFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitForwardPass.hlsl"
            #undef LitPassFragmentSimple
            void PixelDitherFragment(Varyings input,out half4 outColor:SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // _Cutoff is already in URP's material cbuffer. Alpha-test is not
                // enabled: this value is solely our opaque world-pixel coverage.
                uint2 screenPixel=uint2(input.positionCS.xy),cell=screenPixel>>2;
                // Keep four covered pixels per4x4 tile at the final level, but
                // vary tile phase so fractional display scaling cannot form bands.
                uint phase=cell.x*1664525u+cell.y*1013904223u;
                phase^=phase>>16;phase*=2246822519u;phase^=phase>>13;
                uint2 pixel=(screenPixel+uint2(phase&3,(phase>>2)&3))&3;
                const half bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                clip(_Cutoff-(bayer[pixel.y*4+pixel.x]+.5h)/16.0h);
                EngineSimpleLitFragment(input,outColor);
            }
            ENDHLSL
        }
    }
}
