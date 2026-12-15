// A-1 art look test: our own URP shader for the Polytope modular characters. The pack's shader is built-in-pipeline
// only (it draws pink under URP) and we must not edit the pack, so this re-creates its idea from scratch: a shared
// base texture tinted per region by black-on-white mask textures (skin, hair, metal, leather, cloth and so on).
// It keeps the pack's property names so a material copied from the pack's material keeps its colors.
//
// _PAINTED switches the lighting from URP's standard PBR to a cheap "hand-painted" look: soft two-tone light bands,
// warm-cool shadow tint, a gentle rim and a thin ink outline (inverted hull pass).
// _BASE_ONLY skips the masks and uses the base texture (_Texture2) as it is, for characters whose colors are painted
// into one texture (the Meshy characters, docs/art/meshy-pipeline.md).
Shader "Crpg/Art/MaskTint"
{
    Properties
    {
        [Toggle(_PAINTED)] _Painted("Painted look", Float) = 0
        [Toggle(_BASE_ONLY)] _BaseOnly("Base texture only (no masks: Meshy characters)", Float) = 0
        _BaseSmoothness("Base only: smoothness", Range(0, 1)) = 0.15
        // AA-1: optional clothes-only tint for base-only characters (off by default; see docs/art/meshy-characters.md).
        [Toggle(_CLOTH_TINT)] _ClothTintOn("Base only: tint the clothes", Float) = 0
        _ClothTint("Cloth tint (alpha = strength)", Color) = (0.5, 0.5, 0.5, 0)
        _ClothTintGreyKeep("Cloth tint: keep greys (metal, linen)", Range(0, 1)) = 0.6
        _SkinHue("Cloth tint: skin hue centre (0-1)", Range(0, 1)) = 0.065
        _SkinHueRange("Cloth tint: skin hue half-width", Range(0, 0.25)) = 0.05
        _RampSoftness("Painted: band softness", Range(0.01, 0.5)) = 0.12
        _RampMid("Painted: band position", Range(-0.5, 0.8)) = 0.1
        _ShadowTint("Painted: shadow tint", Color) = (0.52, 0.5, 0.62, 1)
        _RimStrength("Painted: rim strength", Range(0, 1)) = 0.18
        _Saturation("Painted: saturation", Range(0, 1.5)) = 0.85
        _OutlineWidth("Painted: outline width", Range(0, 0.02)) = 0.0035
        _OutlineColor("Painted: outline color", Color) = (0.12, 0.08, 0.06, 1)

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
        // AA-1: figures draw after the walls and props (still with the opaque things), so the mark they leave in the
        // stencil buffer below is only where they can really be seen.
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _RampSoftness, _RampMid, _RimStrength, _Saturation, _OutlineWidth, _OCCLUSION, _BaseSmoothness;
            float _ClothTintGreyKeep, _SkinHue, _SkinHueRange;
            float4 _ClothTint;
            float4 _ShadowTint, _OutlineColor;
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

            // AA-1: marks every pixel where a figure is seen. The "behind a wall" outline (CrpgBehindSilhouette) skips
            // those pixels: without this a figure's far arm and its weapon, hidden by its own body, lit up as a blob.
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
            #pragma shader_feature_local_fragment _PAINTED
            #pragma shader_feature_local_fragment _BASE_ONLY
            #pragma shader_feature_local_fragment _CLOTH_TINT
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

            TEXTURE2D(_Texture0); TEXTURE2D(_Texture1); TEXTURE2D(_Texture2); TEXTURE2D(_Texture3); TEXTURE2D(_Texture4);
            TEXTURE2D(_Texture5); TEXTURE2D(_Texture6); TEXTURE2D(_Texture7); TEXTURE2D(_Texture8);
            SAMPLER(sampler_Texture2);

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
                float fogFactor : TEXCOORD3;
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
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            // The pack's masks are white, with black where a region is: a channel under 0.1 selects the region.
            float Region(float channel) { return step(channel, 0.1); }

            // AA-1: recolors clothes and leaves skin alone, without a mask. A pixel counts as skin by its own color: a
            // hue near _SkinHue (orange-pink) that is neither grey nor fully saturated. Everything else is repainted in the
            // tint at the pixel's own brightness, so folds and painted shading stay. _ClothTintGreyKeep holds back
            // near-grey pixels (steel, white linen). Limits: brown, tan and orange cloth, leather, wood and fair or
            // red hair share skin's hue, so they keep their color too.
            float3 ClothTinted(float3 c)
            {
                float4 k = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, k.wz), float4(c.gb, k.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float chroma = q.x - min(q.w, q.y);
                float hue = abs(q.z + (q.w - q.y) / (6.0 * chroma + 1e-5));
                float sat = chroma / (q.x + 1e-5);
                float away = abs(frac(hue - _SkinHue + 0.5) - 0.5);
                float skin = (1.0 - smoothstep(_SkinHueRange, _SkinHueRange + 0.025, away)) * smoothstep(0.1, 0.2, sat) * (1.0 - smoothstep(0.9, 0.98, sat));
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
                // An AI-made character (Meshy) has its colors painted into one base texture and no region masks.
                albedo = baseColor;
                #if defined(_CLOTH_TINT)
                albedo = ClothTinted(baseColor);
                #endif
                metallic = 0;
                smoothness = _BaseSmoothness;
                return;
                #endif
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
            }

            // Soft two-tone band: the painted look's stand-in for N.L.
            float Band(float ndotl)
            {
                return smoothstep(_RampMid - _RampSoftness, _RampMid + _RampSoftness, ndotl);
            }

            float3 PaintedLight(Light light, float3 normalWS)
            {
                float lit = Band(dot(normalWS, light.direction)) * light.shadowAttenuation;
                return light.color * light.distanceAttenuation * lerp(_ShadowTint.rgb * 0.35, 1.0, lit);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 albedo; float metallic; float smoothness;
                Surface(input.uv, albedo, metallic, smoothness);
                float3 normalWS = normalize(input.normalWS);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                float occlusion = lerp(1.0, 0.5, _OCCLUSION);

            #if defined(_PAINTED)
                // Painted: flatten the material into broad strokes; no specular, soft bands, cool shadow tint.
                float grey = dot(albedo, float3(0.299, 0.587, 0.114));
                albedo = lerp(grey.xxx, albedo, _Saturation);
                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                float3 light = PaintedLight(mainLight, normalWS);
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light extra = GetAdditionalLight(lightIndex, inputData.positionWS, inputData.shadowMask);
                    light += PaintedLight(extra, normalWS);
                LIGHT_LOOP_END
            #endif
                float3 ambient = inputData.bakedGI * lerp(_ShadowTint.rgb, 1.0, 0.5);
                float rim = pow(1.0 - saturate(dot(normalWS, viewWS)), 3.0) * _RimStrength;
                float3 color = albedo * (light + ambient) * occlusion + rim * (light * 0.5 + ambient);
                color = MixFog(color, inputData.fogCoord);
                return half4(color, 1);
            #else
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metallic;
                surface.smoothness = smoothness;
                surface.occlusion = occlusion;
                surface.alpha = 1;
                surface.normalTS = float3(0, 0, 1);
                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            #endif
            }
            ENDHLSL
        }

        // Ink outline for the painted look: the back faces pushed out along the normal, drawn in a flat dark color.
        // URP draws "SRPDefaultUnlit" passes alongside the forward pass; the width is 0 in the plain look.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_fog

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float fogFactor : TEXCOORD0; };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output;
                float4 clip = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(input.normalOS));
                // Constant width on screen, whatever the zoom.
                clip.xy += normalize(normalCS.xy) * _OutlineWidth * clip.w * 2.0;
                output.positionCS = _OutlineWidth > 0 ? clip : float4(0, 0, -2, 1);
                output.fogFactor = ComputeFogFactor(clip.z);
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack Off
}
