Shader "Lviv Mysteries/Authored Static Shadow"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   Stencil {Ref 1 ReadMask 1 WriteMask 1 Comp NotEqual Pass Replace}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 positionOS:POSITION;};
   struct V{float4 positionCS:SV_POSITION;};
   V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);return o;}
   half4 frag(V i):SV_Target{return half4(.17,.16,.24,.23);}
   ENDHLSL
  }
 }
}
