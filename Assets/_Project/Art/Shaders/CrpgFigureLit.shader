// CC-1 (Batch 11, the art switch): the lit successor of Crpg/Art/MaskTint for characters and creatures. The same
// surface (a base texture tinted per region by the Polytope masks, or the base texture as it is for the Meshy
// characters, with the optional clothes-only tint), lit by URP's physically based lighting: no bands, no shadow
// tint and NO outline. It keeps MaskTint's property names, so a material moves over by changing the shader only.
//
// A Meshy character has only a colour texture, so its surface is judged from the colour: skin-hued pixels are soft
// (_SkinSmoothness), everything else is matte cloth (_BaseSmoothness), and with _MetalGuess above 0 the bright
// grey pixels are treated as worn metal (armour). Nothing is glossy.
//
// The readable-figures aid (Batch 9 found figures hard to pick out without the outline, most of all at night) is a
// soft rim of light on the figure's edges, not a toon outline. One global strength, _CrpgFigureRim, is set from the
// FigureRimSettings asset (Crpg.Unity.Art.FigureRimSettings); _RimScale scales it per material.
//
// The forward pass still marks the stencil (bit 2) where a figure is seen: Crpg/Effects/BehindSilhouette needs it.
// It has no _BaseColor on purpose: CombatantView tints a placeholder capsule through that name and must not tint
// a real figure.
Shader "Crpg/Art/FigureLit"
{
    Properties
    {
        [Toggle(_BASE_ONLY)] _BaseOnly("Base texture only (no masks: Meshy characters)", Float) = 0
        _BaseSmoothness("Base only: cloth smoothness", Range(0, 1)) = 0.12
        _SkinSmoothness("Base only: skin smoothness (soft, not glossy)", Range(0, 1)) = 0.3
        _MetalGuess("Base only: treat bright grey as worn metal", Range(0, 1)) = 0
        _MetalSmoothness("Base only: worn metal smoothness", Range(0, 1)) = 0.42
        [Toggle(_CLOTH_TINT)] _ClothTintOn("Base only: tint the clothes", Float) = 0
        _ClothTint("Cloth tint (alpha = strength)", Color) = (0.5, 0.5, 0.5, 0)
        _ClothTintGreyKeep("Cloth tint: keep greys (metal, linen)", Range(0, 1)) = 0.6
        _SkinHue("Skin hue centre (0-1)", Range(0, 1)) = 0.065
        _SkinHueRange("Skin hue half-width", Range(0, 0.25)) = 0.05
        _SmoothnessScale("Masks: scale the pack's smoothness (worn, not polished)", Range(0, 1)) = 0.7
        _RimScale("Rim: this material's share of the global rim", Range(0, 2)) = 1

        [HDR] _SKINCOLOR("Skin", Color) = (2.02193, 1.0081, 0.6199315, 0)
        _SKINSMOOTHNESS("Skin smoothness", Range(0, 1)) = 0.3
        [HDR] _EYESCOLOR("Eyes", Color) = (0.0734529, 0.1320755, 0.05046281, 1)
        _EYESSMOOTHNESS("Eyes smoothness", Range(0, 1)) = 0.7
        [HDR] _HAIRCOLOR("Hair", Color) = (0.5943396, 0.3518379, 0.1093361, 0)
        _HAIRSMOOTHNESS("Hair smoothness", Range(0, 1)) = 0.1
        [HDR] _SCLERACOLOR("Sclera", Color) = (0.9056604, 0.8159487, 0.8159487, 0)
        _SCLERASMOOTHNESS("Sclera smoothness", Range(0, 1)) = 0.5
        [HDR] _LIPSCOLOR("Lips", Color) = (0.8301887, 0.3185886, 0.2780349, 0)
        _LIPSSMOOTHNESS("Lips smoothness", Range(0, 1)) = 0.4
        [HDR] _SCARSCOLOR("Scars", Color) = (0.8490566, 0.5037117, 0.3884835, 0)
        _SCARSSMOOTHNESS("Scars smoothness", Range(0, 1)) = 0.3
        [HDR] _METAL1COLOR("Metal 1", Color) = (2, 0.682353, 0.1960784, 0)
        _METAL1METALLIC("Metal 1 metallic", Range(0, 1)) = 0.65
        _METAL1SMOOTHNESS("Metal 1 smoothness", Range(0, 1)) = 0.7
        [HDR] _METAL2COLOR("Metal 2", Color) = (0.4674706, 0.4677705, 0.5188679, 0)
        _METAL2METALLIC("Metal 2 metallic", Range(0, 1)) = 0.65
        _METAL2SMOOTHNESS("Metal 2 smoothness", Range(0, 1)) = 0.7
        [HDR] _METAL3COLOR("Metal 3", Color) = (0.4383232, 0.4383232, 0.4716981, 0)
        _METAL3METALLIC("Metal 3 metallic", Range(0, 1)) = 0.65
        _METAL3SMOOTHNESS("Metal 3 smoothness", Range(0, 1)) = 0.7
        [HDR] _LEATHER1COLOR("Leather 1", Color) = (0.4811321, 0.2041155, 0.08851016, 1)
        _LEATHER1SMOOTHNESS("Leather 1 smoothness", Range(0, 1)) = 0.3
        [HDR] _LEATHER2COLOR("Leather 2", Color) = (0.4245283, 0.190437, 0.09011215, 1)
        _LEATHER2SMOOTHNESS("Leather 2 smoothness", Range(0, 1)) = 0.3
        [HDR] _LEATHER3COLOR("Leather 3", Color) = (0.1698113, 0.04637412, 0.02963688, 1)
        _LEATHER3SMOOTHNESS("Leather 3 smoothness", Range(0, 1)) = 0.3
        [HDR] _CLOTH1COLOR("Cloth 1", Color) = (0.1465379, 0.282117, 0.3490566, 0)
        [HDR] _CLOTH2COLOR("Cloth 2", Color) = (1, 0, 0, 0)
        [HDR] _CLOTH3COLOR("Cloth 3", Color) = (0.8773585, 0.6337318, 0.3434941, 0)
        [HDR] _GEMS1COLOR("Gems 1", Color) = (0.3773585, 0, 0.06650025, 0)
        _GEMS1SMOOTHNESS("Gems 1 smoothness", Range(0, 1)) = 1
        [HDR] _GEMS2COLOR("Gems 2", Color) = (0.2023368, 0, 0.4339623, 0)
        _GEMS2SMOOTHNESS("Gems 2 smoothness", Range(0, 1)) = 0
        [HDR] _GEMS3COLOR("Gems 3", Color) = (0, 0.1132075, 0.01206957, 0)
        _GEMS3SMOOTHNESS("Gems 3 smoothness", Range(0, 1)) = 0
        [HDR] _FEATHERS1COLOR("Feathers 1", Color) = (0.7735849, 0.492613, 0.492613, 0)
        [HDR] _FEATHERS2COLOR("Feathers 2", Color) = (0.6792453, 0, 0, 0)
        [HDR] _FEATHERS3COLOR("Feathers 3", Color) = (0, 0.1793142, 0.7264151, 0)
        [HDR] _CUSTOM1COLOR("Custom 1", Color) = (0.0734529, 0.1320755, 0.05046281, 1)
        _CUSTOM1SMOOTHNESS("Custom 1 smoothness", Range(0, 1)) = 0.7
        [HDR] _CUSTOM2COLOR("Custom 2", Color) = (0.5943396, 0.3518379, 0.1093361, 0)
        _CUSTOM2SMOOTHNESS("Custom 2 smoothness", Range(0, 1)) = 0.1
        [HDR] _CUSTOM3COLOR("Custom 3", Color) = (2.02193, 1.0081, 0.6199315, 0)
        _CUSTOM3SMOOTHNESS("Custom 3 smoothness", Range(0, 1)) = 0.3

        // The pack's texture slots, same names: 2 = base, 0 = skin/eyes/hair, 1 = sclera/lips/scars, 3 = leather,
        // 4 = feathers, 5 = cloth, 6 = metal, 7 = gems, 8 = custom.
        _Texture2("Base", 2D) = "white" {}
        _Texture0("Mask skin eyes hair", 2D) = "white" {}
        _Texture1("Mask sclera lips scars", 2D) = "white" {}
        _Texture3("Mask leather", 2D) = "white" {}
        _Texture4("Mask feathers", 2D) = "white" {}
        _Texture5("Mask cloth", 2D) = "white" {}
        _Texture6("Mask metal", 2D) = "white" {}
        _Texture7("Mask gems", 2D) = "white" {}
        _Texture8("Mask custom", 2D) = "white" {}
        _OCCLUSION("Occlusion", Range(0, 1)) = 0.5
    }

    SubShader
    {
        // Figures draw after the walls and props (still with the opaque things), so the mark they leave in the
        // stencil buffer is only where they can really be seen (as Crpg/Art/MaskTint).
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "AlphaTest+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // One block for every pass, so the SRP Batcher takes the shader.
        CBUFFER_START(UnityPerMaterial)
            float _OCCLUSION, _BaseSmoothness, _SkinSmoothness, _MetalGuess, _MetalSmoothness, _SmoothnessScale, _RimScale;
            float _ClothTintGreyKeep, _SkinHue, _SkinHueRange;
            float4 _ClothTint;
            float4 _SKINCOLOR, _EYESCOLOR, _HAIRCOLOR, _SCLERACOLOR, _LIPSCOLOR, _SCARSCOLOR;
            float4 _METAL1COLOR, _METAL2COLOR, _METAL3COLOR, _LEATHER1COLOR, _LEATHER2COLOR, _LEATHER3COLOR;
            float4 _CLOTH1COLOR, _CLOTH2COLOR, _CLOTH3COLOR, _GEMS1COLOR, _GEMS2COLOR, _GEMS3COLOR;
            float4 _FEATHERS1COLOR, _FEATHERS2COLOR, _FEATHERS3COLOR, _CUSTOM1COLOR, _CUSTOM2COLOR, _CUSTOM3COLOR;
            float _SKINSMOOTHNESS, _EYESSMOOTHNESS, _HAIRSMOOTHNESS, _SCLERASMOOTHNESS, _LIPSSMOOTHNESS, _SCARSSMOOTHNESS;
            float _METAL1METALLIC, _METAL2METALLIC, _METAL3METALLIC, _METAL1SMOOTHNESS, _METAL2SMOOTHNESS, _METAL3SMOOTHNESS;
            float _LEATHER1SMOOTHNESS, _LEATHER2SMOOTHNESS, _LEATHER3SMOOTHNESS;
            float _GEMS1SMOOTHNESS, _GEMS2SMOOTHNESS, _GEMS3SMOOTHNESS;
            float _CUSTOM1SMOOTHNESS, _CUSTOM2SMOOTHNESS, _CUSTOM3SMOOTHNESS;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            // Marks every pixel where a figure is seen. The "behind a wall" outline (CrpgBehindSilhouette) skips those
            // pixels: without this a figure's far arm and its weapon, hidden by its own body, lit up as a blob.
            Stencil
            {
                Ref 2
                WriteMask 2
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _BASE_ONLY
            #pragma shader_feature_local_fragment _CLOTH_TINT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Texture0); TEXTURE2D(_Texture1); TEXTURE2D(_Texture2); TEXTURE2D(_Texture3); TEXTURE2D(_Texture4);
            TEXTURE2D(_Texture5); TEXTURE2D(_Texture6); TEXTURE2D(_Texture7); TEXTURE2D(_Texture8);
            SAMPLER(sampler_Texture2);

            // Set for every figure at once from the FigureRimSettings asset (0 until the game or the editor sets them).
            half _CrpgFigureRim;
            half _CrpgFigureRimPower;
            half _CrpgFigureRimFloor;
            half4 _CrpgFigureRimColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 vertexSH : TEXCOORD4;
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion : TEXCOORD5;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                half fogFactor = 0;
            #if !defined(_FOG_FRAGMENT)
                fogFactor = ComputeFogFactor(positions.positionCS.z);
            #endif
                output.fogFactor = fogFactor;
                OUTPUT_SH4(positions.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(positions.positionWS), output.vertexSH, output.probeOcclusion);
                return output;
            }

            // The pack's masks are white, with black where a region is: a channel under 0.1 selects the region.
            float Region(float channel) { return step(channel, 0.1); }

            // Hue (0-1) and saturation of a colour, for telling skin, cloth and steel apart without a mask.
            void HueAndSaturation(float3 c, out float hue, out float sat)
            {
                float4 k = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, k.wz), float4(c.gb, k.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float chroma = q.x - min(q.w, q.y);
                hue = abs(q.z + (q.w - q.y) / (6.0 * chroma + 1e-5));
                sat = chroma / (q.x + 1e-5);
            }

            // A pixel counts as skin by its own colour: a hue near _SkinHue (orange-pink) that is neither grey nor fully
            // saturated (the same test as Crpg/Art/MaskTint). Brown, tan and orange cloth, leather, wood and fair or red
            // hair share skin's hue, so they count as skin too.
            float SkinAmount(float hue, float sat)
            {
                float away = abs(frac(hue - _SkinHue + 0.5) - 0.5);
                return (1.0 - smoothstep(_SkinHueRange, _SkinHueRange + 0.025, away)) * smoothstep(0.1, 0.2, sat) * (1.0 - smoothstep(0.9, 0.98, sat));
            }

            // Recolours clothes and leaves skin alone: everything that isn't skin is repainted in the tint at the pixel's
            // own brightness, so folds and painted shading stay. _ClothTintGreyKeep holds back near-grey pixels.
            float3 ClothTinted(float3 c, float skin, float sat)
            {
                float colored = lerp(1.0, smoothstep(0.08, 0.22, sat), _ClothTintGreyKeep);
                float grey = dot(c, float3(0.299, 0.587, 0.114));
                float3 tinted = saturate(grey * _ClothTint.rgb * 2.2);
                return lerp(c, tinted, _ClothTint.a * (1.0 - skin) * colored);
            }

            void Layer(inout float3 albedo, inout float smoothness, float3 baseColor, float4 tint, float mask, float regionSmoothness)
            {
                albedo = lerp(albedo, baseColor * tint.rgb, mask);
                smoothness = lerp(smoothness, regionSmoothness, mask);
            }

            void Surface(float2 uv, out float3 albedo, out float metallic, out float smoothness)
            {
                float3 baseColor = SAMPLE_TEXTURE2D(_Texture2, sampler_Texture2, uv).rgb;
            #if defined(_BASE_ONLY)
                // An AI-made character (Meshy) has its colours painted into one base texture and no region masks.
                float hue; float sat;
                HueAndSaturation(baseColor, hue, sat);
                float skin = SkinAmount(hue, sat);
                albedo = baseColor;
                #if defined(_CLOTH_TINT)
                albedo = ClothTinted(baseColor, skin, sat);
                #endif
                float brightness = dot(baseColor, float3(0.299, 0.587, 0.114));
                float metal = (1.0 - smoothstep(0.08, 0.2, sat)) * smoothstep(0.2, 0.5, brightness) * _MetalGuess;
                metallic = metal * 0.7;
                smoothness = lerp(lerp(_BaseSmoothness, _SkinSmoothness, skin), _MetalSmoothness, metal);
            #else
                float4 gems = SAMPLE_TEXTURE2D(_Texture7, sampler_Texture2, uv);
                float4 feathers = SAMPLE_TEXTURE2D(_Texture4, sampler_Texture2, uv);
                float4 cloth = SAMPLE_TEXTURE2D(_Texture5, sampler_Texture2, uv);
                float4 leather = SAMPLE_TEXTURE2D(_Texture3, sampler_Texture2, uv);
                float4 metal = SAMPLE_TEXTURE2D(_Texture6, sampler_Texture2, uv);
                float4 face = SAMPLE_TEXTURE2D(_Texture1, sampler_Texture2, uv);
                float4 skin = SAMPLE_TEXTURE2D(_Texture0, sampler_Texture2, uv);
                float4 custom = SAMPLE_TEXTURE2D(_Texture8, sampler_Texture2, uv);

                albedo = 0;
                smoothness = 0;
                // Same layering order as the pack (later regions win where masks overlap).
                Layer(albedo, smoothness, baseColor, _GEMS3COLOR, Region(gems.b), _GEMS3SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _GEMS2COLOR, Region(gems.g), _GEMS2SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _GEMS1COLOR, Region(gems.r), _GEMS1SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _FEATHERS3COLOR, Region(feathers.b), smoothness);
                Layer(albedo, smoothness, baseColor, _FEATHERS2COLOR, Region(feathers.g), smoothness);
                Layer(albedo, smoothness, baseColor, _FEATHERS1COLOR, Region(feathers.r), smoothness);
                Layer(albedo, smoothness, baseColor, _CLOTH3COLOR, Region(cloth.b), smoothness);
                Layer(albedo, smoothness, baseColor, _CLOTH2COLOR, Region(cloth.g), smoothness);
                Layer(albedo, smoothness, baseColor, _CLOTH1COLOR, Region(cloth.r), smoothness);
                Layer(albedo, smoothness, baseColor, _LEATHER3COLOR, Region(leather.b), _LEATHER3SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _LEATHER2COLOR, Region(leather.g), _LEATHER2SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _LEATHER1COLOR, Region(leather.r), _LEATHER1SMOOTHNESS);
                float m3 = Region(metal.b), m2 = Region(metal.g), m1 = Region(metal.r);
                Layer(albedo, smoothness, baseColor, _METAL3COLOR, m3, _METAL3SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _METAL2COLOR, m2, _METAL2SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _METAL1COLOR, m1, _METAL1SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _SCARSCOLOR, Region(face.b), _SCARSSMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _LIPSCOLOR, Region(face.g), _LIPSSMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _SCLERACOLOR, Region(face.r), _SCLERASMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _EYESCOLOR, Region(skin.b), _EYESSMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _HAIRCOLOR, Region(skin.g), _HAIRSMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _SKINCOLOR, Region(skin.r), _SKINSMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _CUSTOM1COLOR, Region(custom.b), _CUSTOM1SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _CUSTOM2COLOR, Region(custom.g), _CUSTOM2SMOOTHNESS);
                Layer(albedo, smoothness, baseColor, _CUSTOM3COLOR, Region(custom.r), _CUSTOM3SMOOTHNESS);
                metallic = lerp(lerp(lerp(0, _METAL3METALLIC, m3), _METAL2METALLIC, m2), _METAL1METALLIC, m1);
                albedo = saturate(albedo);
                // The pack's metals and gems are polished; ours are worn.
                smoothness *= _SmoothnessScale;
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 albedo; float metallic; float smoothness;
                Surface(input.uv, albedo, metallic, smoothness);
                float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewWS;
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
            #endif
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);
            #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                inputData.bakedGI = SAMPLE_GI(input.vertexSH,
                    GetAbsolutePositionWS(inputData.positionWS),
                    inputData.normalWS,
                    inputData.viewDirectionWS,
                    input.positionCS.xy,
                    input.probeOcclusion,
                    inputData.shadowMask);
            #else
                inputData.bakedGI = SampleSHPixel(input.vertexSH, inputData.normalWS);
            #endif

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metallic;
                surface.specular = half3(0, 0, 0);
                surface.smoothness = smoothness;
                surface.occlusion = lerp(1.0, 0.5, _OCCLUSION);
                surface.emission = half3(0, 0, 0);
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.clearCoatMask = 0.0;
                surface.clearCoatSmoothness = 0.0;
                half4 color = UniversalFragmentPBR(inputData, surface);

                // The readable-figures rim: a soft light on the edges that face away from the camera, stronger on
                // upward faces (as if from the sky). It follows the scene's light, with a small floor so a figure
                // keeps a faint edge in the dark. It adds light; it never draws a line.
                half fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), max(_CrpgFigureRimPower, 0.5));
                half upward = saturate(normalWS.y * 0.5 + 0.75);
                half sceneLight = dot(inputData.bakedGI + _MainLightColor.rgb * 0.35, half3(0.299, 0.587, 0.114));
                half3 rim = _CrpgFigureRimColor.rgb * (fresnel * upward * _CrpgFigureRim * _RimScale * (_CrpgFigureRimFloor + saturate(sceneLight)));
                color.rgb += rim * lerp(half3(1, 1, 1), albedo, 0.35);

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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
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
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Ambient occlusion reads the scene's depth and normals from this pass.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
