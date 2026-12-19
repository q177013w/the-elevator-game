Shader "LiftOperator/Frost"
{
    Properties { _Tint("Ice",Color)=(.37,.64,.78,.26) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1;};
            V vert(float4 p:POSITION,float3 n:NORMAL)
            {
                V o;
                p.x += sin(36*p.y+_Time.y*3)*.004;
                o.world=TransformObjectToWorld(p.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                half rim=pow(1-saturate(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(i.world))),2);
                float y=i.world.y;
                float2 d=float2(sin(y*27+_Time.y*3),sin(i.world.x*14-_Time.y*2));
                half3 glass=SampleSceneColor(uv+.0028*d+.004*i.n.xy);
                half wave=.56+.25*sin(14*y+_Time.y*2)+.18*sin(43*y-_Time.y);
                return half4(glass*.77+_Tint.rgb*(.07+rim*wave),.48+rim*_Tint.a);
            }
            ENDHLSL
        }
    }
}
