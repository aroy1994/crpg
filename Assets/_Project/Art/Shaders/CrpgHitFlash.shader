// U-5: laid over a creature's own materials for a blink when it's struck: an additive light, stronger at the edges,
// whose strength the game fades out through a property block (_Intensity).
Shader "Crpg/Effects/HitFlash"
{
    Properties
    {
        [HDR] _FlashColor("Flash color", Color) = (1, 0.92, 0.85, 1)
        _Intensity("Intensity", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Flash"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FlashColor;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz + input.normalOS * 0.004);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = 1.0 - saturate(abs(dot(normalize(input.normalWS), view)));
                return half4(_FlashColor.rgb * (0.35 + rim * rim * 0.9) * _Intensity, 1);
            }
            ENDHLSL
        }
    }
}
