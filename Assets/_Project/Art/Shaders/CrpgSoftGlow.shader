// U-5: combat effects (sparks, bolts, bursts, whiffs). An additive soft dot drawn from the quad's UVs, so it needs no
// texture; particle and trail colors tint it. With "Trail" on it fades across the strip's width instead, for trails.
Shader "Crpg/Effects/SoftGlow"
{
    Properties
    {
        [HDR] _Color("Tint", Color) = (1, 1, 1, 1)
        _Softness("Softness", Range(0.5, 4)) = 1.6
        [Toggle] _Trail("Trail (fade across the width)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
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
                // Additive: alpha only scales the light, so particles fade out by fading their color's alpha.
                return half4(_Color.rgb * input.color.rgb * glow * input.color.a, 1);
            }
            ENDHLSL
        }
    }
}
