// EE-2: ground cover (grass, flowers, ferns, weeds, moss, reeds, crops), drawn instanced by Crpg.Unity.World.GroundCover.
//
// FF-18 (r3 pieces): colour comes from the shared painted atlas (_BaseMap on UV0, alpha-clipped at _Cutoff), with a
// small brightness and warmth change per clump from where it stands, so a meadow never repeats. Lit by URP's main
// light (with shadows), extra lights, ambient and fog, like Crpg/World/Ground; the normal leans towards straight up, so
// thin blades shade like the ground under them instead of flickering.
//
// Wind: each vertex sways by its bend weight (vertex colour R, "sway": 0 at the root, 1 at the tip), in a slow swell with a quicker
// flutter on top, from globals the GroundCover component sets: _GroundCoverWind = (direction x, direction z, bend at the
// tip in metres, sway rate) and _GroundCoverWindClock (radians, only ever moving on). _Wind scales it per material (0 for moss).
//
// Distance: beyond the drawn radius around the camera's focus (_GroundCoverFocus = (x, y, z, radius)) clumps dither
// out over _GroundCoverFadeBand metres, so the edge of the drawn area never shows as a line.
Shader "Crpg/World/GroundCover"
{
    Properties
    {
        _BaseMap("Atlas", 2D) = "white" {}
        _Cutoff("Alpha clip", Range(0, 1)) = 0.5
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Wind("Wind", Range(0, 2)) = 1
        _Variation("Variation per clump", Range(0, 0.4)) = 0.14
        _UpNormal("Lean normals up", Range(0, 1)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Wind, _Variation, _UpNormal, _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        float4 _GroundCoverWind;
        float _GroundCoverWindClock;
        // FF-1: frost on cold dawns (0 none, 1 white), set by NatureDirector.
        float _CrpgFrost;
        float4 _GroundCoverFocus;
        float _GroundCoverFadeBand;

        float CoverHash(float2 p)
        {
            p = frac(p * float2(123.34, 345.45));
            p += dot(p, p + 34.345);
            return frac(p.x * p.y);
        }

        // Where the clump stands (its object origin in the world).
        float3 Root()
        {
            return float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
        }

        // The vertex in the world, swayed by the wind.
        float3 Sway(float3 positionOS, float weight)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float height = max(positionOS.y, 0.0);
            float3 root = Root();
            float phase = CoverHash(root.xz) * 6.2832 + dot(root.xz, float2(0.13, 0.17));
            // Playtest 2026-12-19 #1: the wind clock (GroundCover sets it from WindState), never _Time times a speed
            // that follows the gusts: that jumped the phase every time a gust rose or fell. Nature.GroundCoverSway
            // mirrors this for the tests.
            float t = _GroundCoverWindClock;
            float swell = sin(t + phase) * 0.6 + 0.4;
            float flutter = sin(t * 2.7 + phase * 1.9) * 0.25;
            float bend = _GroundCoverWind.z * _Wind * (swell + flutter) * weight;
            float2 dir = _GroundCoverWind.xy;
            positionWS.xz += dir * bend;
            positionWS.y -= abs(bend) * 0.25 * saturate(height * 2.0);
            return positionWS;
        }

        // The atlas's alpha: a card's cut-out shape.
        void AlphaClip(float2 uv)
        {
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
        }

        // A 4x4 ordered dither, as Crpg/World/Ground's fade.
        void DitherClip(float4 positionCS, float fade)
        {
            if (fade <= 0.001) return;
            static const float matrix4[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };
            uint2 cell = uint2(positionCS.xy) % 4;
            float threshold = (matrix4[cell.y * 4 + cell.x] + 0.5) / 16.0;
            clip(threshold - fade);
        }

        // 0 inside the drawn radius, 1 at its edge.
        float DistanceFade(float3 root)
        {
            float band = max(_GroundCoverFadeBand, 0.01);
            float d = distance(root.xz, _GroundCoverFocus.xz);
            return saturate((d - (_GroundCoverFocus.w - band)) / band);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;   // rgb = tint for this clump, a = distance fade
                float fog : TEXCOORD3;
                float2 uv : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = Sway(input.positionOS.xyz, input.color.r);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                float3 meshNormal = TransformObjectToWorldNormal(input.normalOS);
                output.normalWS = normalize(lerp(meshNormal, float3(0.0, 1.0, 0.0), _UpNormal));

                float3 root = Root();
                float h = CoverHash(root.xz + 7.31);
                float bright = 1.0 + (h - 0.5) * 2.0 * _Variation;
                float3 warm = lerp(float3(0.96, 1.0, 1.04), float3(1.06, 1.0, 0.92), CoverHash(root.zx + 3.7));
                output.color = float4(_BaseColor.rgb * bright * lerp(float3(1, 1, 1), warm, _Variation * 4.0), DistanceFade(root));
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                DitherClip(input.positionCS, input.color.a);
                half4 atlas = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(atlas.a - _Cutoff);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(atlas.rgb * input.color.rgb, half3(0.78, 0.82, 0.86), _CrpgFrost * 0.7);
                surface.specular = half3(0, 0, 0);
                surface.smoothness = 0.12;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;
                surface.normalTS = half3(0, 0, 1);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fog;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, input.fog);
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float fade : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                float3 positionWS = Sway(input.positionOS.xyz, input.color.r);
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
                output.fade = DistanceFade(Root());
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS, input.fade);
                AlphaClip(input.uv);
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float fade : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionCS = TransformWorldToHClip(Sway(input.positionOS.xyz, input.color.r));
                output.fade = DistanceFade(Root());
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS, input.fade);
                AlphaClip(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float fade : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionCS = TransformWorldToHClip(Sway(input.positionOS.xyz, input.color.r));
                output.normalWS = normalize(lerp(TransformObjectToWorldNormal(input.normalOS), float3(0.0, 1.0, 0.0), _UpNormal));
                output.fade = DistanceFade(Root());
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS, input.fade);
                AlphaClip(input.uv);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
