// QB-6: hard-edged particle shapes drawn from the quad's UVs (no texture): a diamond facet (arcane geometry), a
// six-pointed frost flake (the Mark's and the Touched's frost) and a pointed leaf (primal growth, falling leaves).
// "Additive" adds the shape as light (magic); off, it is blended (a real leaf). Particle colors tint it and fade it.
Shader "Crpg/Effects/HardFleck"
{
    Properties
    {
        [HDR] _Color("Tint", Color) = (1, 1, 1, 1)
        [Enum(Diamond,0,Flake,1,Leaf,2)] _Shape("Shape", Float) = 0
        _Edge("Edge softness", Range(0.01, 0.4)) = 0.08
        [Toggle] _Additive("Additive", Float) = 1
        [HideInInspector] _SrcBlend("Src", Float) = 1
        [HideInInspector] _DstBlend("Dst", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Fleck"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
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
                float _Shape, _Edge, _Additive, _SrcBlend, _DstBlend;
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

            // Signed "inside" amount for each shape: positive inside, 0 at the edge.
            float Inside(float2 p)
            {
                if (_Shape < 0.5)
                {
                    // A long diamond: a cut facet.
                    return 1.0 - (abs(p.x) * 1.7 + abs(p.y));
                }

                if (_Shape < 1.5)
                {
                    // Six thin arms: the distance to the nearest of three lines through the centre, cut off at the tips.
                    float a = atan2(p.y, p.x);
                    float r = length(p);
                    float arm = abs(sin(3.0 * a)) * r;
                    return min(0.12 - arm, 0.95 - r) * 4.0;
                }

                // A leaf: a lens pointed at both ends, a little curved.
                float2 q = float2(p.x + 0.15 * p.y * p.y, p.y);
                return 1.0 - (q.x * q.x * 6.0 + abs(q.y) * 1.05);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float shape = smoothstep(0.0, _Edge, Inside(p));
                if (_Additive > 0.5)
                {
                    return half4(_Color.rgb * input.color.rgb * shape * input.color.a, 1);
                }

                return half4(_Color.rgb * input.color.rgb, saturate(shape * input.color.a * _Color.a));
            }
            ENDHLSL
        }
    }
}
