Shader "LiftOperator/Porcelain"
{
    Properties
    {
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Smoothness("Smoothness",Range(0,1))=0.25
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
            CBUFFER_END
            struct Attr { float4 position:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
            struct Data { float4 position:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 color:COLOR; half3 light:TEXCOORD2; half fog:TEXCOORD3; };
            Data vert(Attr v)
            {
                Data o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.color=v.color;
                o.light=VertexLighting(o.world,o.normal);
                o.fog=ComputeFogFactor(o.position.z);
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalWS=NormalizeNormalPerPixel(i.normal);
                inputData.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
                inputData.shadowCoord=TransformWorldToShadowCoord(i.world);
                inputData.bakedGI=SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.position);
                inputData.vertexLighting=i.light;
                inputData.shadowMask=1;
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=i.color.rgb*_BaseColor.rgb;
                surface.occlusion=1;
                surface.alpha=1;
                surface.smoothness=_Smoothness;
                surface.normalTS=half3(0,0,1);
                half4 c=UniversalFragmentPBR(inputData,surface);
                return half4(MixFog(c.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
