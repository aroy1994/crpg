// U-4: the Vigil's wardens and sentinels: a translucent blue-white ghost of the old ward-light. Bright at the edges
// (a fresnel rim), faint in the middle, with slow bands rising through it and a gentle flicker. Unlit and additive, so
// it reads in the dark Breach and never needs a light of its own. The mesh's vertex colors shade it a little, so the
// mask and the staff ring stand out from the robe.
Shader "Crpg/Effects/Ghost"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (0.75, 0.85, 1, 1)
        _Alpha("Strength", Range(0, 1)) = 0.55
        _Core("Core (middle of the body)", Range(0, 1)) = 0.25
        _RimPower("Rim sharpness", Range(0.5, 6)) = 2.2
        _BandScale("Bands per meter", Range(0.5, 12)) = 4
        _BandSpeed("Band speed", Range(0, 3)) = 0.45
        _Flicker("Flicker", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Alpha, _Core, _RimPower, _BandScale, _BandSpeed, _Flicker;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = pow(1.0 - saturate(abs(dot(normalize(input.normalWS), view))), _RimPower);
                float bands = 0.75 + 0.25 * sin((input.positionWS.y * _BandScale - _Time.y * _BandSpeed) * 6.2832);
                float flicker = 1.0 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 7.3 + input.positionWS.x * 3.1) * sin(_Time.y * 3.7));
                float shade = 0.6 + 0.4 * dot(input.color.rgb, float3(0.333, 0.333, 0.333));
                float strength = saturate((_Core + rim) * bands * flicker) * _Alpha;
                float3 color = _Color.rgb * shade * (1.0 + rim);
                color = MixFog(color, input.fogFactor);
                return half4(color, strength);
            }
            ENDHLSL
        }
    }
}
