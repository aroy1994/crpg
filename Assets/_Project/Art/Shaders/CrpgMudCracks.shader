// QB-2: the tailings ponds' grey mud banks, laid over the ground as a thin skin round each pond: mud drying into
// cracked plates (a cell pattern in world space, the cracks dark and the plates curling pale at their rims) and the
// settling stains, rings of ochre, rust and pale grey left as the water level fell. Wetter and smoother at the water.
// Per vertex: colour r how far from the water (0 at the waterline, 1 at the skin's outer edge), a how much shows.
Shader "Crpg/MudCracks"
{
    Properties
    {
        _MudColor("Dry mud", Color) = (0.53, 0.52, 0.48, 1)
        _WetColor("Wet mud", Color) = (0.30, 0.30, 0.29, 1)
        _CrackColor("Cracks", Color) = (0.17, 0.16, 0.15, 1)
        _StainOchre("Stain: ochre", Color) = (0.62, 0.49, 0.30, 1)
        _StainRust("Stain: rust", Color) = (0.45, 0.30, 0.20, 1)
        _StainPale("Stain: pale", Color) = (0.70, 0.70, 0.66, 1)
        _CellSize("Crack plate size (m)", Float) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }

        Pass
        {
            Name "MudCracks"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CrpgWetness.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _MudColor, _WetColor, _CrackColor, _StainOchre, _StainRust, _StainPale;
                float _CellSize;
            CBUFFER_END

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

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash2(i).x, b = Hash2(i + float2(1, 0)).x, c = Hash2(i + float2(0, 1)).x, d = Hash2(i + float2(1, 1)).x;
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Distance to the nearest crack: the gap between the nearest and second-nearest cell centres.
            float CrackDistance(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float first = 8.0, second = 8.0;
                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float2 r = o + Hash2(cell + o) * 0.85 - f;
                        float d = dot(r, r);
                        if (d < first) { second = first; first = d; }
                        else if (d < second) { second = d; }
                    }
                }

                return sqrt(second) - sqrt(first);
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
                float fromWater = saturate(input.color.r);
                float warp = Noise(p.xz * 0.9) - 0.5;

                // Drying: wet, dark and smooth at the water; cracking into plates further up.
                float dry = smoothstep(0.08, 0.35, fromWater + warp * 0.15);
                // Irregular plates (run B read as paving): the cell pattern is bent by two scales of noise, plates grow
                // larger where the mud is thicker, cracks vary in width, and some stretches are only half cracked.
                float warp2 = Noise(p.xz * 2.7 + 5.0) - 0.5;
                float2 bent = p.xz / (_CellSize * (0.75 + 0.6 * Noise(p.xz * 0.35 + 3.0))) + float2(warp, warp2) * 1.3;
                float crack = CrackDistance(bent);
                float fine = CrackDistance(bent * 2.6 + 13.0);
                float width = 0.45 + 0.9 * Noise(p.xz * 1.9 + 21.0);
                float patchy = smoothstep(0.22, 0.5, Noise(p.xz * 0.7 + 9.0));
                float cracks = (1.0 - smoothstep(0.012 * width, 0.05 * width, crack)) * dry * lerp(0.45, 1.0, patchy);
                cracks = max(cracks, (1.0 - smoothstep(0.01, 0.035, fine)) * dry * 0.3 * patchy);
                float rim = smoothstep(0.06, 0.12, crack) * (1.0 - smoothstep(0.12, 0.22, crack)) * dry * 0.4;

                half3 colour = lerp(_WetColor.rgb, _MudColor.rgb, dry) * (0.9 + 0.2 * Noise(p.xz * 3.0));
                colour *= 1.0 + rim * 0.12;

                // The settling stains: tide rings at the levels the water stood, broken by the warp.
                float level = fromWater * 9.0 + warp * 1.6;
                float ring = frac(level);
                float band = smoothstep(0.0, 0.12, ring) * (1.0 - smoothstep(0.22, 0.4, ring));
                float which = frac(floor(level) * 0.618);
                half3 stain = which < 0.33 ? _StainOchre.rgb : which < 0.66 ? _StainRust.rgb : _StainPale.rgb;
                colour = lerp(colour, stain * (0.85 + 0.3 * Noise(p.xz * 2.2)), band * 0.55 * (1.0 - fromWater * 0.6));
                colour = lerp(colour, _CrackColor.rgb, cracks);

                half smoothness = lerp(0.62, 0.12, dry);
                half3 normalWS = normalize(input.normalWS);
                CrpgApplyWetness(colour, smoothness, normalWS.y, 0.8);

                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                float shadow = sun.shadowAttenuation * sun.distanceAttenuation;
                float3 viewDir = GetWorldSpaceNormalizeViewDir(p);
                float3 lit = colour * (SampleSH(normalWS) + sun.color * shadow * saturate(dot(normalWS, sun.direction)));
                float3 halfway = normalize(sun.direction + viewDir);
                lit += sun.color * shadow * pow(saturate(dot(normalWS, halfway)), 8.0 + smoothness * 120.0) * smoothness * 0.35;
                lit = MixFog(lit, input.fogFactor);

                // The skin fades out at its outer edge into the grey ground under it.
                float alpha = saturate(input.color.a) * (0.75 + 0.25 * Noise(p.xz * 1.7 + 5.0));
                return half4(lit, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
