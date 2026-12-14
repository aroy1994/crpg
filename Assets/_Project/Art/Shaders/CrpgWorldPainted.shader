// T-1: the shader for the world (walls, buildings, props, ground). A plain color or texture, multiplied by the
// mesh's vertex colors (the Blender kit paints its gradients there), lit in the same "hand-painted" way as the
// characters' MaskTint shader: soft two-tone light bands, a cool shadow tint and no specular highlight.
//
// _Fade (0 = solid, 1 = gone) is set per renderer by WallFader through a MaterialPropertyBlock. Faded pixels are
// thrown away in a fixed screen-space pattern (ordered dither), so a wall between the camera and the party turns
// see-through without sorting problems, and its shadow stays.
Shader "Crpg/World/Painted"
{
    Properties
    {
        _BaseColor("Color", Color) = (1, 1, 1, 1)
        _BaseMap("Texture", 2D) = "white" {}
        [Toggle(_VERTEX_COLORS)] _VertexColors("Use vertex colors", Float) = 1
        [HDR] _EmissionColor("Glow", Color) = (0, 0, 0, 0)
        _RampSoftness("Band softness", Range(0.01, 0.5)) = 0.18
        _RampMid("Band position", Range(-0.5, 0.8)) = 0.05
        _ShadowTint("Shadow tint", Color) = (0.5, 0.5, 0.62, 1)
        _Saturation("Saturation", Range(0, 1.5)) = 0.9
        _Smoothness("Sheen (water, polished stone)", Range(0, 1)) = 0
        _Fade("Fade", Range(0, 1)) = 0
        // Y-1: optional baked maps for the Blender models. All off by default, so older materials look the same.
        [Toggle(_NORMALMAP)] _UseNormalMap("Use normal map", Float) = 0
        [Normal] _BumpMap("Normal map", 2D) = "bump" {}
        [Toggle(_MASKMAP)] _UseMaskMap("Use mask map", Float) = 0
        _MaskMap("Mask (R metal, G occlusion, A smoothness)", 2D) = "white" {}
        _MaskSheen("Mask sheen strength", Range(0, 1)) = 0.35
        [Toggle(_EMISSIONMAP)] _UseEmissionMap("Use glow map", Float) = 0
        _EmissionMap("Glow map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _EmissionColor, _ShadowTint;
            float _RampSoftness, _RampMid, _Saturation, _Smoothness, _Fade, _MaskSheen;
        CBUFFER_END

        // A 4x4 ordered-dither threshold: a pixel is dropped when the fade is above its cell's threshold.
        void DitherClip(float4 positionCS, float fade)
        {
            if (fade <= 0.001) return;
            static const float matrix4[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };
            uint2 cell = uint2(positionCS.xy) % 4;
            float threshold = (matrix4[cell.y * 4 + cell.x] + 0.5) / 16.0;
            clip(threshold - fade);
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
            #pragma shader_feature_local _VERTEX_COLORS
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature_local_fragment _EMISSIONMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            TEXTURE2D(_MaskMap);
            TEXTURE2D(_EmissionMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            #if defined(_NORMALMAP)
                float4 tangentWS : TEXCOORD4;
            #endif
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
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            #if defined(_NORMALMAP)
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
            #endif
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
            #if defined(_VERTEX_COLORS)
                output.color = input.color;
            #else
                output.color = float4(1, 1, 1, 1);
            #endif
                return output;
            }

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
                DitherClip(input.positionCS, _Fade);

                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb * input.color.rgb;
                float grey = dot(albedo, float3(0.299, 0.587, 0.114));
                albedo = lerp(grey.xxx, albedo, _Saturation);

                float3 normalWS = normalize(input.normalWS);
            #if defined(_NORMALMAP)
                // The baked detail bends the normal, so the light bands follow carved and worn edges.
                float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, input.uv));
                float3 tangentWS = normalize(input.tangentWS.xyz);
                float3 bitangentWS = input.tangentWS.w * cross(normalWS, tangentWS);
                normalWS = normalize(normalTS.x * tangentWS + normalTS.y * bitangentWS + normalTS.z * normalWS);
            #endif
            #if defined(_MASKMAP)
                float4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, input.uv);
            #else
                float4 mask = float4(0, 1, 0, 0);
            #endif
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                half4 shadowMask = half4(1, 1, 1, 1);

                Light mainLight = GetMainLight(shadowCoord, input.positionWS, shadowMask);
                float3 light = PaintedLight(mainLight, normalWS);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS, shadowMask);
                    light += PaintedLight(extra, normalWS);
                LIGHT_LOOP_END
            #endif
                float3 ambient = SampleSH(normalWS) * lerp(_ShadowTint.rgb, 1.0, 0.5) * lerp(1.0, mask.g, 0.85);

                // A soft sheen for wet or polished surfaces: a broad highlight, not a sharp specular dot.
                float3 halfDir = normalize(mainLight.direction + viewWS);
                float sheenAmount = _Smoothness + mask.a * lerp(0.4, 1.0, mask.r) * _MaskSheen;
                float sheen = pow(saturate(dot(normalWS, halfDir)), 24.0) * sheenAmount * mainLight.shadowAttenuation;

                float3 glow = _EmissionColor.rgb;
            #if defined(_EMISSIONMAP)
                glow *= SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb;
            #endif
                float3 color = albedo * (light + ambient) + sheen * mainLight.color + glow;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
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

            // A faded wall keeps its shadow: the room behind it shouldn't suddenly light up.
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
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS, _Fade);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS, _Fade);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
