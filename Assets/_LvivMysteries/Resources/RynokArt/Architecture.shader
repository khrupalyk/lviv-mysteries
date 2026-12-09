Shader "Lviv Mysteries/Painted Architecture"
{
    Properties
    {
        [MainTexture] _BaseMap("Original painted pixels",2D)="white"{}
        [MainColor] _BaseColor("Palette tint",Color)=(1,1,1,1)
        _EmissionColor("Local warm accent",Color)=(0,0,0,0)
        _RynokVertexColors("Authored ambient shading",Float)=0
        _RynokBakedLight("Prepared fixed afternoon light",Float)=0
        _RynokCutaway("Localized visibility",Float)=0
        _Cutoff("Visibility transition",Range(0,1))=1
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode"="UniversalForward"}
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ RYNOK_CUTAWAY
            #pragma shader_feature_local _ RYNOK_BAKED_LIGHT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;half4 _BaseColor,_EmissionColor;
                half _RynokVertexColors,_RynokCutaway,_Cutoff,_RynokBakedLight;
            CBUFFER_END
            float4 _RynokCutawayCenters[8],_RynokCutawayExtents[8];
            float _RynokCutawayCount,_RynokPixelSize;
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 positionCS:SV_POSITION;float3 positionVS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
            V vert(A a)
            {
                V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_TRANSFER_INSTANCE_ID(a,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(positionWS);o.positionVS=TransformWorldToView(positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.color=a.color;return o;
            }
            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(RYNOK_CUTAWAY)
                if(_Cutoff<.999h)
                {
                    float progress=saturate((1-_Cutoff)/.75);float edgeDistance=10000;
                    float edge=max(.005,_RynokPixelSize*1.5);
                    for(int k=0;k<8;k++)
                    {
                        if(k>=_RynokCutawayCount)break;
                        float3 delta=i.positionVS-_RynokCutawayCenters[k].xyz;
                        if(delta.z<=.15)continue; // Only geometry in front of the subject.
                        float2 size=max(.01,_RynokCutawayExtents[k].xy*progress);
                        float shortest=min(size.x,size.y);float outer=1+edge/shortest;
                        if(any(abs(delta.xy)>size*outer))continue;
                        float2 normalized=delta.xy/size;
                        // Only the narrow transition needs a square root. This
                        // is the same ellipse and Bayer edge as the full formula.
                        float squared=dot(normalized,normalized);
                        if(squared<=1)clip(-1);
                        if(squared>=outer*outer)continue;
                        edgeDistance=min(edgeDistance,(sqrt(squared)-1)*shortest);
                    }
                    if(edgeDistance<0)clip(-1);
                    if(edgeDistance<edge)
                    {
                        uint2 p=uint2(i.positionCS.xy)&3;
                        const half bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                        clip(edgeDistance/edge-(bayer[p.y*4+p.x]+.5)/16);
                    }
                }
                #endif
                half3 ambient=lerp(half3(1,1,1),i.color.rgb,_RynokVertexColors);
                #if defined(RYNOK_BAKED_LIGHT)
                half3 light=half3(1,1,1);
                #else
                half3 n=normalize(i.normalWS);Light sun=GetMainLight();
                half3 light=SampleSH(n)+sun.color*saturate(dot(n,sun.direction));
                #endif
                half3 color=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb*ambient*light+_EmissionColor.rgb;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
