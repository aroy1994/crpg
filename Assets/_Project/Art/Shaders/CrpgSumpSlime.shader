// U-4: the sump slime, "a grey skin on the flood water that moves". The surface heaves in slow waves (in the vertex
// stage), dull grey-green blotches crawl across it and it catches a little light like a wet skin. Used on the flood
// water's sump and on the Sump Slime itself.
Shader "Crpg/Effects/SumpSlime"
{
    Properties
    {
        _Color("Skin", Color) = (0.27, 0.29, 0.25, 1)
        _Dark("Folds", Color) = (0.1, 0.12, 0.11, 1)
        _Alpha("Opacity", Range(0, 1)) = 0.88
        _Scale("Blotch size (per meter)", Range(0.1, 4)) = 0.8
        _Speed("Crawl speed", Range(0, 1)) = 0.12
        _Heave("Heave height (m)", Range(0, 0.3)) = 0.05
        _Sheen("Wet sheen", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Slime"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Dark;
                float _Alpha, _Scale, _Speed, _Heave, _Sheen;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            float Field(float2 p)
            {
                float t = _Time.y * _Speed;
                return Noise(p + float2(t, t * 0.6)) * 0.6 + Noise(p * 2.3 - float2(t * 0.8, t * 1.3)) * 0.4;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                world.y += (Field(world.xz * _Scale) - 0.5) * 2.0 * _Heave;
                output.positionWS = world;
                output.positionCS = TransformWorldToHClip(world);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz * _Scale;
                float field = Field(p);
                // The slope of the field bends the normal, so the light catches the ridges.
                float e = 0.05;
                float3 bent = normalize(input.normalWS + float3(Field(p + float2(e, 0)) - field, 0, Field(p + float2(0, e)) - field) * -6.0);
                Light light = GetMainLight();
                float lit = 0.45 + 0.55 * saturate(dot(bent, light.direction));
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float sheen = pow(saturate(dot(bent, normalize(light.direction + view))), 24.0) * _Sheen;
                float3 color = lerp(_Dark.rgb, _Color.rgb, smoothstep(0.3, 0.75, field)) * (lit * light.color + SampleSH(bent) * 0.6) + sheen * light.color;
                color = MixFog(color, input.fogFactor);
                return half4(color, _Alpha);
            }
            ENDHLSL
        }
    }
}
