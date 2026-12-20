// QB-3: the land beyond a level's walkable edge (the Ironbacks, the Wealdheart, the vale): one low-detail mesh,
// coloured per vertex (rock, forest canopy, fields and hedges), lit by the sun and the sky, and fading into the
// scene's own fog colour with distance (the haze follows the time of day because the area looks set that colour).
// The crowns of the forest get a soft lumpy breakup and lighter tops so they read as trees from the game camera.
// Per vertex: colour rgb the land's colour, a how much is canopy (0 rock and field, 1 forest).
Shader "Crpg/Backdrop"
{
    Properties
    {
        _HazeStart("Haze starts (m from the camera)", Float) = 45
        _HazeDensity("Haze density", Float) = 0.011
        _HazeMost("Haze at most", Range(0, 1)) = 0.82
        _CanopyScale("Canopy breakup scale", Float) = 0.33
        _CrownBump("Crown bulge", Float) = 2.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _HazeStart, _HazeDensity, _HazeMost, _CanopyScale, _CrownBump;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CrpgWetness.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float fogFactor : TEXCOORD3;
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

            float Crowns(float2 xz)
            {
                return Noise(xz * _CanopyScale) * 0.6 + Noise(xz * _CanopyScale * 2.7 + 7.0) * 0.4;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float3 n = normalize(input.normalWS);
                half3 albedo = input.color.rgb;
                float canopy = saturate(input.color.a);
                // Crowns: clumps a few metres across, darker in the gaps between them, lit on top.
                // QB-13: sampled on x, z shifted by the height, so the clumps carry on up a steep face of crowns.
                float2 q = p.xz + p.y * float2(0.55, -0.45);
                float crowns = Crowns(q);
                // Round 3: each crown bulges (a normal from the clumps' slope) and has its own shade, so the wood reads
                // as trees close up too, not as a smooth painted slab (run C, the map's west edge).
                const float e = 0.35;
                float cx = Crowns(q + float2(e, 0.0));
                float cz = Crowns(q + float2(0.0, e));
                n = normalize(n + float3(-(cx - crowns), 0.0, -(cz - crowns)) * (_CrownBump / e) * canopy);
                float tree = Hash(floor(q * _CanopyScale * 1.3));
                albedo *= lerp(1.0, (0.4 + 0.9 * crowns) * (0.8 + 0.4 * tree) * 0.85, canopy);
                // Rock and field: a little broken colour so the far land isn't flat paint.
                albedo *= lerp(0.9 + 0.2 * Noise(p.xz * 0.21 + 3.0), 1.0, canopy);

                half smoothness = 0.05;
                CrpgApplyWetness(albedo, smoothness, n.y, 0.6);

                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                float shadow = lerp(1.0, sun.shadowAttenuation, 0.7) * sun.distanceAttenuation;
                // A wrapped light, so slopes facing away from the sun fall into soft shade, not black.
                float wrap = saturate((dot(n, sun.direction) + 0.35) / 1.35);
                float3 colour = albedo * (SampleSH(n) + sun.color * shadow * wrap * 0.9);

                // Distance haze toward the fog colour (the area look's), over and above the scene's own fog.
                float far = distance(p.xz, GetCameraPositionWS().xz);
                float haze = (1.0 - exp(-max(0.0, far - _HazeStart) * _HazeDensity)) * _HazeMost;
                colour = lerp(colour, unity_FogColor.rgb, haze);
                colour = MixFog(colour, input.fogFactor);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag

            struct NormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            NormalsVaryings NormalsVert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                NormalsVaryings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 NormalsFrag(NormalsVaryings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
