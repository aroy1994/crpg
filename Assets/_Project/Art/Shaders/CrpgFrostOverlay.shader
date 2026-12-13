// U-4: the Touched. A second material laid over a creature's own: violet frost that gathers at the edges (a rim),
// small cold flecks fixed to the body, and a slow shimmer, so the thing looks frozen still. Additive, so it only adds
// violet light and never hides the body under it.
Shader "Crpg/Effects/FrostOverlay"
{
    Properties
    {
        [HDR] _Color("Frost color", Color) = (0.62, 0.42, 1, 1)
        _Strength("Strength", Range(0, 2)) = 0.9
        _RimPower("Rim sharpness", Range(0.5, 6)) = 2.5
        _Flecks("Flecks", Range(0, 1)) = 0.5
        _FleckScale("Fleck size (per meter)", Range(2, 40)) = 14
        _Shimmer("Shimmer speed", Range(0, 3)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Frost"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Strength, _RimPower, _Flecks, _FleckScale, _Shimmer;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                // Pushed out a hair along the normal, so the overlay sits on the body instead of fighting it.
                float3 grown = input.positionOS.xyz + input.normalOS * 0.004;
                VertexPositionInputs positions = GetVertexPositionInputs(grown);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = pow(1.0 - saturate(abs(dot(normalize(input.normalWS), view))), _RimPower);
                // Flecks follow the body (object space), so they move with it and don't swim.
                float fleck = step(1.0 - _Flecks * 0.18, Hash(floor(input.positionOS * _FleckScale)));
                float shimmer = 0.7 + 0.3 * sin(_Time.y * _Shimmer * 6.2832 + Hash(floor(input.positionOS * _FleckScale)) * 6.2832);
                float amount = (rim + fleck * 0.8 * shimmer) * _Strength;
                return half4(_Color.rgb * amount, 1);
            }
            ENDHLSL
        }
    }
}
