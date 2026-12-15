// P-2 fix 7: laid over a party member or creature so it still shows, as a soft tinted silhouette, where a prop or wall
// hides it from the camera. It draws only where the scene's depth is clearly nearer the camera than the figure, so
// a figure's own arm in front of its body doesn't tint it. Needs the camera depth texture (on in PC_RPAsset).
Shader "Crpg/Effects/BehindSilhouette"
{
    Properties
    {
        _Color("Color", Color) = (0.95, 0.82, 0.45, 0.6)
        _Margin("Depth margin (m)", Float) = 0.4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }

        Pass
        {
            Name "Behind"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back

            // AA-1: never over a pixel where a figure is already seen (Crpg/Art/MaskTint marks those).
            Stencil
            {
                Ref 2
                ReadMask 2
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Margin;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screen : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screen = ComputeScreenPos(positions.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.screen.xy / input.screen.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float figureEye = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                clip(figureEye - sceneEye - _Margin);

                // Brighter at the edges, so it reads as an outline more than a fill.
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = 1.0 - saturate(dot(normalize(input.normalWS), view));
                return half4(_Color.rgb, _Color.a * (0.25 + 0.75 * rim * rim));
            }
            ENDHLSL
        }
    }
}
