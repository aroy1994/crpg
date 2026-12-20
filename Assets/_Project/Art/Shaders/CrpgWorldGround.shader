// CC-1.3 (Batch 11): ground and floors from the Blender 2 material library, under URP's standard lighting
// (main light and shadows, extra lights, ambient occlusion, fog; a DepthNormals pass for SSAO).
//
// The textures are laid in WORLD space, in metres, so a 4 m tile is 4 m wide on any mesh and neighbouring floor
// pieces continue each other: the top of a surface is mapped from above (x, z), a wall face from its side with v = world
// height (so the whitewash's damp band sits at the floor). _TilingN is 1 / tile size (library.json).
//
// Three ways to keep the tiling from showing, all optional:
//   _GROUND_SPLAT  up to six layers mixed by the mesh's vertex colours (R, G, B = layers 1 to 3; QB-1: 1 - A = layer 4,
//                  1 - UV1.w = layer 5; the rest layer 0; an old mesh with A = 1 and no UV1.w shows no layer 4 or 5),
//                  the edges between them broken up by noise; UV1 carries a tint per vertex (GreyboxBuilder's painted
//                  ground: grass, trodden earth, wet mud, gravel).
//   _GROUND_PATCH  layer 1 in soft noise patches over layer 0 (mine floors: rock with gravel or silt), no mesh data.
//   macro variation  always on: two scales of slow brightness and warm/cool drift (_MacroStrength, 0 turns it off).
// _GROUND_EDGE cuts a ragged edge into a strip laid over other ground (cobbles): UV0 = metres along and across the
// strip, UV1 = its length and width.
// Layers that a pixel doesn't show are not sampled. One sampler serves all eighteen maps.
// _Fade is WallFader's dithered fade, as in Crpg/World/Painted (a tall box with this material can still fade).
Shader "Crpg/World/Ground"
{
    Properties
    {
        _BaseColor("Layer 0 tint", Color) = (1, 1, 1, 1)
        _BaseMap("Layer 0 colour", 2D) = "white" {}
        [Normal] _BumpMap("Layer 0 normal", 2D) = "bump" {}
        _MetallicGlossMap("Layer 0 mask (R metal, G occlusion, A smoothness)", 2D) = "white" {}
        _Tiling0("Layer 0 tiles per metre", Float) = 0.25

        [Toggle(_GROUND_SPLAT)] _Splat("Mix layers by vertex colour", Float) = 0
        [Toggle(_GROUND_PATCH)] _Patch("Layer 1 in noise patches", Float) = 0
        _PatchAmount("Patch amount", Range(0, 1)) = 0.35
        _PatchScale("Patch size (1 / metres)", Float) = 0.18

        _Layer1Tint("Layer 1 tint", Color) = (1, 1, 1, 1)
        _Layer1Map("Layer 1 colour", 2D) = "white" {}
        [Normal] _Layer1Normal("Layer 1 normal", 2D) = "bump" {}
        _Layer1Mask("Layer 1 mask", 2D) = "white" {}
        _Tiling1("Layer 1 tiles per metre", Float) = 0.25

        _Layer2Tint("Layer 2 tint", Color) = (1, 1, 1, 1)
        _Layer2Map("Layer 2 colour", 2D) = "white" {}
        [Normal] _Layer2Normal("Layer 2 normal", 2D) = "bump" {}
        _Layer2Mask("Layer 2 mask", 2D) = "white" {}
        _Tiling2("Layer 2 tiles per metre", Float) = 0.25

        _Layer3Tint("Layer 3 tint", Color) = (1, 1, 1, 1)
        _Layer3Map("Layer 3 colour", 2D) = "white" {}
        [Normal] _Layer3Normal("Layer 3 normal", 2D) = "bump" {}
        _Layer3Mask("Layer 3 mask", 2D) = "white" {}
        _Tiling3("Layer 3 tiles per metre", Float) = 0.25

        // QB-1: leaf litter and bare stone for the painted ground (splat only).
        _Layer4Tint("Layer 4 tint", Color) = (1, 1, 1, 1)
        _Layer4Map("Layer 4 colour", 2D) = "white" {}
        [Normal] _Layer4Normal("Layer 4 normal", 2D) = "bump" {}
        _Layer4Mask("Layer 4 mask", 2D) = "white" {}
        _Tiling4("Layer 4 tiles per metre", Float) = 0.25

        _Layer5Tint("Layer 5 tint", Color) = (1, 1, 1, 1)
        _Layer5Map("Layer 5 colour", 2D) = "white" {}
        [Normal] _Layer5Normal("Layer 5 normal", 2D) = "bump" {}
        _Layer5Mask("Layer 5 mask", 2D) = "white" {}
        _Tiling5("Layer 5 tiles per metre", Float) = 0.25

        _NormalStrength("Normal strength", Range(0, 2)) = 1
        _Smoothness("Smoothness scale", Range(0, 1.5)) = 1
        _OcclusionStrength("Occlusion strength", Range(0, 1)) = 1
        _MacroStrength("Macro variation", Range(0, 0.4)) = 0.12
        _MacroScale("Macro size (1 / metres)", Float) = 0.045

        [Toggle(_GROUND_EDGE)] _Edge("Ragged strip edge", Float) = 0
        _EdgeWidth("Edge raggedness (m)", Range(0, 2)) = 0.45
        _Fade("Fade", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Layer1Tint, _Layer2Tint, _Layer3Tint, _Layer4Tint, _Layer5Tint;
            float4 _BaseMap_ST, _BumpMap_ST, _MetallicGlossMap_ST;
            float4 _Layer1Map_ST, _Layer1Normal_ST, _Layer1Mask_ST;
            float4 _Layer2Map_ST, _Layer2Normal_ST, _Layer2Mask_ST;
            float4 _Layer3Map_ST, _Layer3Normal_ST, _Layer3Mask_ST;
            float4 _Layer4Map_ST, _Layer4Normal_ST, _Layer4Mask_ST;
            float4 _Layer5Map_ST, _Layer5Normal_ST, _Layer5Mask_ST;
            float _Tiling0, _Tiling1, _Tiling2, _Tiling3, _Tiling4, _Tiling5;
            float _Splat, _Patch, _PatchAmount, _PatchScale;
            float _NormalStrength, _Smoothness, _OcclusionStrength, _MacroStrength, _MacroScale;
            float _Edge, _EdgeWidth, _Fade;
        CBUFFER_END

        // FF-1: frost on cold dawns (0 none, 1 white), set by NatureDirector.
        float _CrpgFrost;
        // QB-2: wet ground after rain (the weather sets _CrpgWetness).
        #include "CrpgWetness.hlsl"

        // A 4x4 ordered-dither threshold, the same pattern as Crpg/World/Painted.
        void DitherClip(float4 positionCS, float fade)
        {
            if (fade <= 0.001) return;
            static const float matrix4[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };
            uint2 cell = uint2(positionCS.xy) % 4;
            float threshold = (matrix4[cell.y * 4 + cell.x] + 0.5) / 16.0;
            clip(threshold - fade);
        }

        float GroundHash(float2 p)
        {
            p = frac(p * float2(123.34, 345.45));
            p += dot(p, p + 34.345);
            return frac(p.x * p.y);
        }

        // Smooth value noise, 0..1.
        float GroundNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            // QB-4 round 2: the quintic fade (C2), so thresholds of the noise don't follow the lattice in steps.
            f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
            float a = GroundHash(i);
            float b = GroundHash(i + float2(1.0, 0.0));
            float c = GroundHash(i + float2(0.0, 1.0));
            float d = GroundHash(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        // The ragged edge of a strip: pixels nearer the strip's edge than a noisy width are dropped.
        void EdgeClip(float2 strip, float2 size, float2 worldXZ)
        {
        #if defined(_GROUND_EDGE)
            // QB-4 round 2: a rounded rectangle, and noise on turned, unrelated lattices, three octaves: the mine's scree
            // and rubble strips read as squares with stepped, grid-aligned edges (the noise's lattice ran with the strip).
            float2 halfSize = size * 0.5;
            float2 q = abs(strip - halfSize);
            float corner = min(halfSize.x, halfSize.y) * 0.85;
            float2 k = q - (halfSize - corner);
            float fromEdge = corner - length(max(k, 0.0)) - min(max(k.x, k.y), 0.0);
            float2 r1 = float2(worldXZ.x * 0.80 - worldXZ.y * 0.60, worldXZ.x * 0.60 + worldXZ.y * 0.80);
            float2 r2 = float2(worldXZ.x * 0.31 + worldXZ.y * 0.95, -worldXZ.x * 0.95 + worldXZ.y * 0.31);
            float2 r3 = float2(worldXZ.x * 0.97 + worldXZ.y * 0.26, -worldXZ.x * 0.26 + worldXZ.y * 0.97);
            float ragged = GroundNoise(r1 * 0.9 + 3.7) * 0.5 + GroundNoise(r2 * 2.3 + 11.3) * 0.32 + GroundNoise(r3 * 6.1 + 29.1) * 0.18;
            clip(fromEdge - _EdgeWidth * ragged);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _GROUND_SPLAT
            #pragma shader_feature_local _GROUND_PATCH
            #pragma shader_feature_local _GROUND_EDGE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            TEXTURE2D(_BumpMap);
            TEXTURE2D(_MetallicGlossMap);
            TEXTURE2D(_Layer1Map);
            TEXTURE2D(_Layer1Normal);
            TEXTURE2D(_Layer1Mask);
            TEXTURE2D(_Layer2Map);
            TEXTURE2D(_Layer2Normal);
            TEXTURE2D(_Layer2Mask);
            TEXTURE2D(_Layer3Map);
            TEXTURE2D(_Layer3Normal);
            TEXTURE2D(_Layer3Mask);
            TEXTURE2D(_Layer4Map);
            TEXTURE2D(_Layer4Normal);
            TEXTURE2D(_Layer4Mask);
            TEXTURE2D(_Layer5Map);
            TEXTURE2D(_Layer5Normal);
            TEXTURE2D(_Layer5Mask);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 strip : TEXCOORD2;   // xy = UV0, zw = UV1.xy (the strip's size, for _GROUND_EDGE)
                float4 tint : TEXCOORD3;    // rgb = UV1's tint (for _GROUND_SPLAT), a = fog
                float2 extra : TEXCOORD4;   // QB-1: layer 4 and 5 shares (for _GROUND_SPLAT)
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
                output.strip = float4(input.uv, input.uv1.xy);
                output.tint = float4(input.uv1.xyz, ComputeFogFactor(positions.positionCS.z));
                output.color = input.color;
                output.extra = float2(1.0 - input.color.a, 1.0 - input.uv1.w);
                return output;
            }

            // Adds one layer's share. Gradients are passed in, so the sampling may sit inside a branch.
            void AddLayer(TEXTURE2D_PARAM(colourMap, colourSampler), TEXTURE2D(normalMap), TEXTURE2D(maskMap),
                float2 uv, float2 dx, float2 dy, float tiling, float3 tint, float weight,
                inout float3 albedo, inout float3 normalTS, inout float4 mask)
            {
                float2 u = uv * tiling;
                float2 gx = dx * tiling;
                float2 gy = dy * tiling;
                albedo += weight * tint * SAMPLE_TEXTURE2D_GRAD(colourMap, colourSampler, u, gx, gy).rgb;
                normalTS += weight * UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(normalMap, colourSampler, u, gx, gy), _NormalStrength);
                mask += weight * SAMPLE_TEXTURE2D_GRAD(maskMap, colourSampler, u, gx, gy);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                EdgeClip(input.strip.xy, input.strip.zw, input.positionWS.xz);
                DitherClip(input.positionCS, _Fade);

                float3 normalWS = normalize(input.normalWS);
                float3 facing = abs(normalWS);
                float3 p = input.positionWS;

                // Which way the textures are laid: from above, or onto the side the face looks out of.
                float2 uv = p.xz;
                float3 tangentWS = float3(1.0, 0.0, 0.0);
                float3 bitangentWS = float3(0.0, 0.0, 1.0);
                if (facing.y < 0.5)
                {
                    bitangentWS = float3(0.0, 1.0, 0.0);
                    if (facing.x > facing.z)
                    {
                        uv = p.zy;
                        tangentWS = float3(0.0, 0.0, 1.0);
                    }
                    else
                    {
                        uv = p.xy;
                    }
                }

                float2 dx = ddx(uv);
                float2 dy = ddy(uv);

                // Layer weights.
                float4 w = float4(1.0, 0.0, 0.0, 0.0);
                float2 w2 = float2(0.0, 0.0);
            #if defined(_GROUND_SPLAT)
                float3 c = saturate(input.color.rgb);
                float2 e = saturate(input.extra);
                w = float4(saturate(1.0 - c.r - c.g - c.b - e.x - e.y), c.r, c.g, c.b);
                w2 = e;
                // Break the borders up: each layer is pushed or held back by its own noise, then the strongest wins more.
                float4 breakup = float4(
                    GroundNoise(p.xz * 1.31 + 11.0), GroundNoise(p.xz * 1.17 + 47.0),
                    GroundNoise(p.xz * 0.83 + 83.0), GroundNoise(p.xz * 1.49 + 129.0));
                float2 breakup2 = float2(GroundNoise(p.xz * 1.73 + 171.0), GroundNoise(p.xz * 0.97 + 211.0));
                w *= 0.55 + 0.9 * breakup;
                w2 *= 0.55 + 0.9 * breakup2;
                w = w * w * w;
                w2 = w2 * w2 * w2;
                float total = max(dot(w, float4(1.0, 1.0, 1.0, 1.0)) + w2.x + w2.y, 0.0001);
                w /= total;
                w2 /= total;
            #elif defined(_GROUND_PATCH)
                float patchNoise = GroundNoise(p.xz * _PatchScale) * 0.6 + GroundNoise(p.xz * _PatchScale * 3.1 + 19.0) * 0.4;
                float patchEdge = 1.0 - _PatchAmount;
                w.y = smoothstep(patchEdge - 0.12, patchEdge + 0.12, patchNoise) * step(0.001, _PatchAmount);
                w.x = 1.0 - w.y;
            #endif

                float3 albedo = float3(0.0, 0.0, 0.0);
                float3 normalTS = float3(0.0, 0.0, 0.0);
                float4 mask = float4(0.0, 0.0, 0.0, 0.0);
                UNITY_BRANCH
                if (w.x > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MetallicGlossMap, uv, dx, dy, _Tiling0, _BaseColor.rgb, w.x, albedo, normalTS, mask);
                }

            #if defined(_GROUND_SPLAT) || defined(_GROUND_PATCH)
                UNITY_BRANCH
                if (w.y > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_Layer1Map, sampler_BaseMap), _Layer1Normal, _Layer1Mask, uv, dx, dy, _Tiling1, _Layer1Tint.rgb, w.y, albedo, normalTS, mask);
                }
            #endif

            #if defined(_GROUND_SPLAT)
                UNITY_BRANCH
                if (w.z > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_Layer2Map, sampler_BaseMap), _Layer2Normal, _Layer2Mask, uv, dx, dy, _Tiling2, _Layer2Tint.rgb, w.z, albedo, normalTS, mask);
                }

                UNITY_BRANCH
                if (w.w > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_Layer3Map, sampler_BaseMap), _Layer3Normal, _Layer3Mask, uv, dx, dy, _Tiling3, _Layer3Tint.rgb, w.w, albedo, normalTS, mask);
                }

                UNITY_BRANCH
                if (w2.x > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_Layer4Map, sampler_BaseMap), _Layer4Normal, _Layer4Mask, uv, dx, dy, _Tiling4, _Layer4Tint.rgb, w2.x, albedo, normalTS, mask);
                }

                UNITY_BRANCH
                if (w2.y > 0.004)
                {
                    AddLayer(TEXTURE2D_ARGS(_Layer5Map, sampler_BaseMap), _Layer5Normal, _Layer5Mask, uv, dx, dy, _Tiling5, _Layer5Tint.rgb, w2.y, albedo, normalTS, mask);
                }

                albedo *= input.tint.rgb;
            #endif

                // Slow drift in brightness and warmth, so one tile never looks quite like the next.
                float macroA = GroundNoise(p.xz * _MacroScale);
                float macroB = GroundNoise(p.xz * _MacroScale * 3.7 + 31.0);
                float drift = (macroA * 0.6 + macroB * 0.4) - 0.5;
                albedo *= 1.0 + 2.0 * _MacroStrength * drift;
                albedo *= lerp(float3(1.0, 1.0, 1.0), lerp(float3(0.95, 1.0, 1.06), float3(1.05, 1.0, 0.94), macroB), saturate(_MacroStrength * 4.0));
                albedo = lerp(albedo, float3(0.74, 0.78, 0.82), _CrpgFrost * 0.6 * saturate(normalWS.y * 1.5 - 0.5));

                normalTS = normalize(normalTS + float3(0.0, 0.0, 0.0001));
                float3 bumpedWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                // QB-2: the wet-mud hollows hold puddles after rain: smooth, dark and flat like water.
                half puddle = CrpgPuddle((w.z + 0.3 * w.y) * (0.55 + 0.9 * GroundNoise(p.xz * 0.31 + 5.0)));
                bumpedWS = normalize(lerp(bumpedWS, normalWS, puddle));

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = mask.r;
                surface.specular = half3(0, 0, 0);
                surface.smoothness = saturate(mask.a * _Smoothness);
                half wetSmoothness = surface.smoothness;
                half3 wetAlbedo = surface.albedo;
                // Rain soaks in: darker and with a sheen; bare rock (layer 5) soaks less.
                CrpgApplyWetness(wetAlbedo, wetSmoothness, normalWS.y, 1.0 - 0.6 * w2.y);
                surface.albedo = lerp(wetAlbedo, wetAlbedo * 0.55, puddle);
                surface.smoothness = lerp(wetSmoothness, 0.93, puddle);
                surface.occlusion = lerp(1.0, mask.g, _OcclusionStrength);
                surface.emission = half3(0, 0, 0);
                surface.alpha = 1.0;
                surface.normalTS = half3(0, 0, 1);
                surface.clearCoatMask = 0.0;
                surface.clearCoatSmoothness = 0.0;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = bumpedWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.tint.a;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(bumpedWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, input.tint.a);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _GROUND_EDGE
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float4 strip : TEXCOORD0; float2 worldXZ : TEXCOORD1; };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.strip = float4(input.uv, input.uv1.xy);
                output.worldXZ = positionWS.xz;
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                EdgeClip(input.strip.xy, input.strip.zw, input.worldXZ);
                DitherClip(input.positionCS, _Fade);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Ambient occlusion reads the scene's depth and normals from this pass (the mesh normal: the ground's bumps
        // are too fine to matter to SSAO).
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma shader_feature_local _GROUND_EDGE
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float4 strip : TEXCOORD1; float2 worldXZ : TEXCOORD2; };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.strip = float4(input.uv, input.uv1.xy);
                output.worldXZ = positionWS.xz;
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                EdgeClip(input.strip.xy, input.strip.zw, input.worldXZ);
                DitherClip(input.positionCS, _Fade);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
