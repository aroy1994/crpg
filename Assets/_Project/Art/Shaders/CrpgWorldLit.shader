// CC-1 (Batch 11, the art switch): the world's lit shader. It is URP Lit's physically based lighting (shadows, extra
// lights, ambient occlusion, fog, light probes, lightmaps, decals) with the few extras URP Lit doesn't have and the
// game needs. A material uses this shader only when it needs one of them; everything else is on URP Lit itself.
//
//   _Fade            the dithered see-through of walls and roofs (WallFader sets it per renderer, as on the old
//                    Crpg/World/Painted shader; a faded wall keeps its shadow)
//   _VERTEX_COLORS   the mesh's vertex colours tint the surface (the flat-coloured Blender kit, painted ground)
//   _WEAR            the vertex colours are the Blender 2 `wear` layer: R damp and mud (darker, smoother),
//                    G soot and grime (darker, duller), B moss or dust (a gentle tint); 0 = clean
//   _SWAY            the vertex colours are the Blender 2 `sway` layer of foliage: R bend, G phase, B leaf flutter
//   _ALPHATEST_ON    alpha clip (the foliage atlas), with _Cull = Off for two-sided cards
//
// The three vertex-colour uses exclude each other: an FBX carries one colour layer.
// Property names and keywords are URP Lit's wherever the idea is the same (_BaseMap, _BaseColor, _BumpMap,
// _MetallicGlossMap, _OcclusionMap, _EmissionMap, _NORMALMAP, _METALLICSPECGLOSSMAP, _OCCLUSIONMAP, _EMISSION,
// _ALPHATEST_ON), so a material moves between this shader and URP Lit by changing the shader only.
// The Mask map of the Blender pieces (R metal, G occlusion, A smoothness) is read from _MetallicGlossMap in ONE
// sample; URP Lit reads the same texture twice (_MetallicGlossMap for R and A, _OcclusionMap for G).
// No bands, no shadow tint, no outline: the painted look is Crpg/World/Painted, kept for the rollback.
Shader "Crpg/World/Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base map", 2D) = "white" {}
        [MainColor] _BaseColor("Colour tint", Color) = (1, 1, 1, 1)

        [KeywordEnum(None, Tint, Wear, Sway)] _VertexColorUse("Vertex colours are", Float) = 0

        [Toggle(_NORMALMAP)] _UseNormalMap("Use normal map", Float) = 0
        [Normal] _BumpMap("Normal map", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0, 2)) = 1

        [Toggle(_METALLICSPECGLOSSMAP)] _UseMaskMap("Use mask map (metal and smoothness)", Float) = 0
        [Toggle(_OCCLUSIONMAP)] _UseOcclusion("Use mask map's occlusion", Float) = 0
        _MetallicGlossMap("Mask (R metal, G occlusion, A smoothness)", 2D) = "white" {}
        [HideInInspector] _OcclusionMap("Occlusion (URP Lit's slot: the same mask)", 2D) = "white" {}
        _Metallic("Metallic (without a mask)", Range(0, 1)) = 0
        _Smoothness("Smoothness (scales the mask's)", Range(0, 1)) = 0.2
        _OcclusionStrength("Occlusion strength", Range(0, 1)) = 1

        [Toggle(_EMISSION)] _UseEmission("Glows (fire, lamps, spells, ward-light, the Mark only)", Float) = 0
        [HDR] _EmissionColor("Glow colour", Color) = (0, 0, 0, 1)
        _EmissionMap("Glow map", 2D) = "white" {}

        _WearStrength("Wear: strength", Range(0, 1.5)) = 1
        _WearMudColor("Wear R: mud colour (alpha = how much it tints)", Color) = (0.23, 0.17, 0.12, 0.45)
        _WearTopColor("Wear B: moss or dust colour (alpha = how much it tints)", Color) = (0.27, 0.31, 0.17, 0.4)

        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha clip (foliage)", Float) = 0
        _Cutoff("Alpha clip threshold", Range(0, 1)) = 0.5
        _SwayStrength("Sway: bend at the tips (m)", Range(0, 0.5)) = 0.06
        _SwaySpeed("Sway: speed", Range(0, 4)) = 1

        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull (Off for foliage cards)", Float) = 2
        [ToggleOff(_SPECULARHIGHLIGHTS_OFF)] _SpecularHighlights("Specular highlights", Float) = 1
        [ToggleOff(_ENVIRONMENTREFLECTIONS_OFF)] _EnvironmentReflections("Environment reflections", Float) = 1
        _Fade("Fade (set by the game)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

        // One block for every pass, so the SRP Batcher takes the shader.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _WearMudColor;
            half4 _WearTopColor;
            half _Cutoff;
            half _Smoothness;
            half _Metallic;
            half _BumpScale;
            half _OcclusionStrength;
            half _WearStrength;
            half _SwayStrength;
            half _SwaySpeed;
            half _Fade;
        CBUFFER_END

        TEXTURE2D(_MetallicGlossMap);
        SAMPLER(sampler_MetallicGlossMap);

        // QB-2: wet timber, thatch and stone after rain (the weather sets _CrpgWetness).
        #include "CrpgWetness.hlsl"

        // A 4x4 ordered-dither threshold: a pixel is dropped when the fade is above its cell's threshold
        // (the same pattern as Crpg/World/Painted, so fading walls look as they did).
        void CrpgDitherClip(float4 positionCS, half fade)
        {
            if (fade <= 0.001) return;
            static const float matrix4[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };
            uint2 cell = uint2(positionCS.xy) % 4;
            float threshold = (matrix4[cell.y * 4 + cell.x] + 0.5) / 16.0;
            clip(threshold - fade);
        }

        // Wind on foliage: a slow bend that grows towards the tips (R), out of step per limb (G), and a small quick
        // flutter at the leaves' far edges (B). World space, so every pass moves the vertex the same way.
        // FF-1: the scene's one wind (set by NatureDirector): x, z the way it blows, z its strength (0.35 a breeze),
        // w how fast things flutter. Unset (indoors, old scenes): the material's own sway, as before.
        // Playtest 2026-12-19 #1: with the wind on, the sway runs on _CrpgWindClock (WindState: it only moves on, at
        // about 1 a second in a breeze), never _Time times a changing speed, which jumped whenever a gust rose or fell.
        float4 _CrpgWind;
        float _CrpgWindClock;

        float3 CrpgSway(float3 positionWS, float4 sway)
        {
        #if defined(_VERTEXCOLORUSE_SWAY)
            float windOn = step(0.001, _CrpgWind.z);
            float strength = lerp(1.0, _CrpgWind.z / 0.35, windOn);
            float2 way = lerp(float2(0.8, 0.6), _CrpgWind.xy, windOn);
            float clock = lerp(_Time.y, _CrpgWindClock, windOn);
            float t = clock * _SwaySpeed + sway.g * 6.2831853;
            float bend = (sin(t) * 0.6 + sin(t * 2.3 + 1.7) * 0.25 + 0.15) * sway.r * _SwayStrength * strength;
            positionWS.xz += way * bend;
            positionWS.y += sin(t * 5.0 + (positionWS.x + positionWS.z) * 3.0) * sway.b * _SwayStrength * 0.15;
        #endif
            return positionWS;
        }

        // The same as URP's GetVertexPositionInputs, with the sway added in world space.
        VertexPositionInputs CrpgVertexPositions(float3 positionOS, float4 color)
        {
            VertexPositionInputs positions = GetVertexPositionInputs(positionOS);
        #if defined(_VERTEXCOLORUSE_SWAY)
            positions.positionWS = CrpgSway(positions.positionWS, color);
            positions.positionVS = TransformWorldToView(positions.positionWS);
            positions.positionCS = TransformWorldToHClip(positions.positionWS);
            float4 ndc = positions.positionCS * 0.5f;
            positions.positionNDC.xy = float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w;
            positions.positionNDC.zw = positions.positionCS.zw;
        #endif
            return positions;
        }

        // Alpha clip only: what the depth and shadow passes need of the surface.
        void CrpgAlphaClip(float2 uv)
        {
        #if defined(_ALPHATEST_ON)
            half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
            clip(alpha - _Cutoff);
        #endif
        }

        void CrpgSurface(float2 uv, half4 vertexColor, out SurfaceData surface)
        {
            surface = (SurfaceData)0;
            half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
        #if defined(_ALPHATEST_ON)
            clip(base.a - _Cutoff);
        #endif
            half3 albedo = base.rgb;
        #if defined(_VERTEXCOLORUSE_TINT)
            // The kit's vertex colours are stored linear (see GreyboxBuilder.PaintedGround).
            albedo *= vertexColor.rgb;
        #endif

        #if defined(_METALLICSPECGLOSSMAP)
            half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
            half metallic = mask.r;
            half smoothness = mask.a * _Smoothness;
        #else
            half4 mask = half4(0, 1, 0.5, 0);
            half metallic = _Metallic;
            half smoothness = _Smoothness;
        #endif
        #if defined(_OCCLUSIONMAP) && defined(_METALLICSPECGLOSSMAP)
            half occlusion = LerpWhiteTo(mask.g, _OcclusionStrength);
        #else
            half occlusion = 1.0;
        #endif

        #if defined(_VERTEXCOLORUSE_WEAR)
            half3 wear = saturate(vertexColor.rgb * _WearStrength);
            // B, moss on old roofs and stone or dust on new timber: a tint at the surface's own brightness.
            half grey = dot(albedo, half3(0.299, 0.587, 0.114));
            albedo = lerp(albedo, _WearTopColor.rgb * (0.5 + grey), wear.b * _WearTopColor.a);
            smoothness *= 1.0 - wear.b * 0.4;
            // G, soot and grime: darker and duller.
            albedo *= 1.0 - wear.g * 0.5;
            smoothness *= 1.0 - wear.g * 0.35;
            // R, damp and mud: darker, towards the mud colour, and a little wet (never glossy).
            albedo = lerp(albedo * (1.0 - wear.r * 0.3), _WearMudColor.rgb, wear.r * _WearMudColor.a);
            smoothness = lerp(smoothness, max(smoothness, 0.38), wear.r * 0.6);
            metallic *= 1.0 - wear.r * 0.6;
        #endif

            surface.albedo = albedo;
            surface.metallic = metallic;
            surface.specular = half3(0, 0, 0);
            surface.smoothness = smoothness;
            surface.occlusion = occlusion;
            surface.alpha = 1.0;
        #if defined(_NORMALMAP)
            surface.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        #else
            surface.normalTS = half3(0, 0, 1);
        #endif
        #if defined(_EMISSION)
            surface.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
        #else
            surface.emission = half3(0, 0, 0);
        #endif
            surface.clearCoatMask = 0.0;
            surface.clearCoatSmoothness = 0.0;
        }

        // The lightmapper's meta pass (URP's UniversalMetaPass.hlsl) asks for the surface under this name.
        void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData surface)
        {
            CrpgSurface(uv, half4(1, 1, 1, 1), surface);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitVert
            #pragma fragment LitFrag

            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _ _VERTEXCOLORUSE_TINT _VERTEXCOLORUSE_WEAR _VERTEXCOLORUSE_SWAY
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // What follows is URP's LitForwardPass.hlsl (17.6) with the vertex colour, the sway and the fade added.
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            #if defined(_NORMALMAP)
                half4 tangentWS : TEXCOORD3; // xyz: tangent, w: sign
            #endif
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half4 fogFactorAndVertexLight : TEXCOORD5; // x: fogFactor, yzw: vertex light
            #else
                half fogFactor : TEXCOORD5;
            #endif
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD6;
            #endif
                half4 color : TEXCOORD7;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 8);
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion : TEXCOORD10;
            #endif
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings LitVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = CrpgVertexPositions(input.positionOS.xyz, input.color);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);

                half fogFactor = 0;
            #if !defined(_FOG_FRAGMENT)
                fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
            #endif

                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.normalWS = normalInput.normalWS;
            #if defined(_NORMALMAP)
                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);
            #endif

                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
                OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
            #else
                output.fogFactor = fogFactor;
            #endif
                output.positionWS = vertexInput.positionWS;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(vertexInput);
            #endif
                output.color = input.color;
                output.positionCS = vertexInput.positionCS;
                return output;
            }

            void InitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
            {
                inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
            #if defined(_NORMALMAP)
                float sgn = input.tangentWS.w; // should be either +1 or -1
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
                inputData.tangentToWorld = tangentToWorld;
                inputData.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
            #else
                inputData.normalWS = input.normalWS;
            #endif
                inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS);
                inputData.viewDirectionWS = viewDirWS;

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
            #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
            #endif
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
            #else
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
            #endif
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
            }

            void InitializeBakedGIData(Varyings input, inout InputData inputData)
            {
            #if !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
                inputData.bakedGI = SAMPLE_GI(input.vertexSH,
                    GetAbsolutePositionWS(inputData.positionWS),
                    inputData.normalWS,
                    inputData.viewDirectionWS,
                    input.positionCS.xy,
                    input.probeOcclusion,
                    inputData.shadowMask);
            #else
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
            #endif
            }

            half4 LitFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                CrpgDitherClip(input.positionCS, _Fade);

                SurfaceData surfaceData;
                CrpgSurface(input.uv, input.color, surfaceData);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                // QB-2: rain on tops more than walls; metal soaks nothing up, it only shines.
                CrpgApplyWetness(surfaceData.albedo, surfaceData.smoothness, inputData.normalWS.y, 0.75 * (1.0 - surfaceData.metallic));
            #if defined(_DBUFFER)
                ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
            #endif
                InitializeBakedGIData(input, inputData);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, 1.0);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _ _VERTEXCOLORUSE_TINT _VERTEXCOLORUSE_WEAR _VERTEXCOLORUSE_SWAY
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                float3 positionWS = CrpgSway(TransformObjectToWorld(input.positionOS.xyz), input.color);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                return output;
            }

            // No fade here: a faded wall keeps its shadow, so the room behind it doesn't suddenly light up.
            half4 ShadowFrag(Varyings input) : SV_Target
            {
                CrpgAlphaClip(input.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _ _VERTEXCOLORUSE_TINT _VERTEXCOLORUSE_WEAR _VERTEXCOLORUSE_SWAY
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.positionCS = CrpgVertexPositions(input.positionOS.xyz, input.color).positionCS;
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                CrpgDitherClip(input.positionCS, _Fade);
                CrpgAlphaClip(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Ambient occlusion and the decals read the scene's depth and normals from this pass.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _ _VERTEXCOLORUSE_TINT _VERTEXCOLORUSE_WEAR _VERTEXCOLORUSE_SWAY
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
            #if defined(_NORMALMAP)
                half4 tangentWS : TEXCOORD4;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.positionCS = CrpgVertexPositions(input.positionOS.xyz, input.color).positionCS;
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.normalWS = half3(normalInput.normalWS);
            #if defined(_NORMALMAP)
                float sign = input.tangentOS.w * float(GetOddNegativeScale());
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);
            #endif
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                CrpgDitherClip(input.positionCS, _Fade);
                CrpgAlphaClip(input.uv);
            #if defined(_NORMALMAP)
                float sgn = input.tangentWS.w;
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                float3 normalWS = TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz));
            #else
                float3 normalWS = input.normalWS;
            #endif
                return half4(NormalizeNormalPerPixel(normalWS), 0.0);
            }
            ENDHLSL
        }

        // Baked lighting reads the surface's colour and glow from this pass.
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UniversalVertexMeta
            #pragma fragment MetaFrag
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature EDITOR_VISUALIZATION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

            half4 MetaFrag(Varyings input) : SV_Target
            {
                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);

                BRDFData brdfData;
                InitializeBRDFData(surfaceData.albedo, surfaceData.metallic, surfaceData.specular, surfaceData.smoothness, surfaceData.alpha, brdfData);

                MetaInput metaInput;
                metaInput.Albedo = brdfData.diffuse + brdfData.specular * brdfData.roughness * 0.5;
                metaInput.Emission = surfaceData.emission;
                return UniversalFragmentMeta(input, metaInput);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
