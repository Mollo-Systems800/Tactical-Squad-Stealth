Shader "Blackout/SelectionOutline"
{
    Properties { [MainColor] _BaseColor("Color", Color) = (0.2,1,0.8,1) _Width("Width", Float) = 0.025 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass
        {
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Width;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world=TransformObjectToWorld(input.positionOS.xyz);
                world+=TransformObjectToWorldNormal(input.normalOS)*_Width;
                output.positionCS=TransformWorldToHClip(world);
                return output;
            }
            half4 Frag(Varyings input):SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
