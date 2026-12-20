// QB-3: the mist that lies thicker toward a level's edge. Sheets draped a little above the land round the walkable
// ground; per vertex colour a is how thick the mist is there (Crpg.Game.World.WorldEdge.MistDensity: none on the
// playable ground, thickest out in the backdrop). Slow drifting noise breaks it into banks, and it fades softly where it
// meets the ground or a tree (the camera's depth), so no sheet ever shows a hard line. Its colour is the scene's fog
// colour, lit a little by the sun, so it follows the time of day with the area looks (owned by the lighting pass).
Shader "Crpg/EdgeMist"
{
    Properties
    {
        _Density("Density", Range(0, 1)) = 0.65
        _Scale("Bank size", Float) = 0.035
        _Drift("Drift (m/s)", Float) = 0.35
        _SoftDepth("Soft fade at the ground (m)", Float) = 3
        _Lift("Sunlit share", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "EdgeMist"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Density, _Scale, _Drift, _SoftDepth, _Lift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 densityEye : TEXCOORD1;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.densityEye = float2(input.color.a, -TransformWorldToView(positionWS).z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float t = _Time.y * _Drift;
                float banks = Noise(p.xz * _Scale + float2(t * 0.031, t * 0.017)) * 0.6
                            + Noise(p.xz * _Scale * 2.9 - float2(t * 0.047, -t * 0.029) + 11.0) * 0.4;
                // Round 3: always in banks with gaps between (it filled in solid where it was thick, a flat pale sheet).
                float density = input.densityEye.x * _Density * smoothstep(0.35, 0.8, banks + input.densityEye.x * 0.2);

                // Soft where the sheet meets the ground or a crown.
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                density *= saturate((sceneEye - input.densityEye.y) / _SoftDepth);

                Light sun = GetMainLight();
                float3 colour = lerp(unity_FogColor.rgb, unity_FogColor.rgb + sun.color * 0.35, _Lift);
                return half4(colour, saturate(density));
            }
            ENDHLSL
        }
    }

    Fallback Off
}
