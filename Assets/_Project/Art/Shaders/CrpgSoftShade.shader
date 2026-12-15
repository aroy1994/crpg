// BB-4: shadow for effects (void spells, the dark around the Touched horror). The same soft dot as SoftGlow, but
// blended over the scene instead of added to it, so it can darken: particle colors give its tint and how thick it is.
// Kept thin by the effects that use it, so it dims what's behind without hiding it.
Shader "Crpg/Effects/SoftShade"
{
    Properties
    {
        _Color("Tint", Color) = (1, 1, 1, 1)
        _Softness("Softness", Range(0.5, 4)) = 1.6
        [Toggle] _Trail("Trail (fade across the width)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Shade"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Softness, _Trail;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2.0 - 1.0;
                float distance = _Trail > 0.5 ? abs(centered.y) : length(centered);
                float glow = pow(saturate(1.0 - distance), _Softness);
                // Blended: the dot's softness and the particle's alpha say how much of the scene it covers.
                return half4(_Color.rgb * input.color.rgb, saturate(glow * input.color.a * _Color.a));
            }
            ENDHLSL
        }
    }
}
