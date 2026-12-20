// QB-2: the valley's water (the Silverrun, the Clearspring, the mill race, the tailings ponds).
// One draw per body of water, after the opaque world, reading the camera's depth and colour (both on in PC_RPAsset):
//  - depth colour: how much water the eye looks through (scene depth less the surface's), absorbed fast in grey
//    water, slowly in clear water, which shows its stony bed bent a little by the ripples;
//  - flow: ripples and foam streaks drift downstream (the vertex's flow direction and speed), foam gathers at stones,
//    riffles, the wheel and the shore; mine water carries a grey crust where it slows at its edges;
//  - reflections: the reflection probe (the sky) by a Fresnel term with an art floor, and the sun's glint. Cheap: no
//    second camera, no screen-space pass.
// Per vertex (see GreyboxBuilder.Water.cs and Crpg.Game.World.WaterLook): colour r grey water (0 clear, 1 below the mine),
// g foam (riffles, the wheel), b flow (1 = 1.6 m/s), a crust; uv0 x across (0..1), y along (m); uv1 x the Clearspring's
// clear tongue, y which bank it hugs; uv2 the flow direction on the ground (x, z); uv3 x how far across the grey has
// spread from the bank the tailings seep in on (1.25: all of it), y which bank that is. Stones in the water (foam
// behind them) come from WaterStones, as an array: x, z, radius, strength.
Shader "Crpg/Water"
{
    Properties
    {
        _ClearShallow("Clear water, shallow", Color) = (0.38, 0.37, 0.22, 1)
        _ClearDeep("Clear water, deep", Color) = (0.10, 0.14, 0.09, 1)
        _GreyShallow("Grey water, shallow", Color) = (0.44, 0.47, 0.41, 1)
        _GreyDeep("Grey water, deep", Color) = (0.24, 0.28, 0.25, 1)
        _ClearAbsorb("Clear water: absorption per metre", Float) = 0.6
        _GreyAbsorb("Grey water: absorption per metre", Float) = 4.5
        _FoamColor("Foam", Color) = (0.86, 0.86, 0.80, 1)
        _CrustColor("Crust", Color) = (0.56, 0.55, 0.50, 1)
        _RippleScale("Ripple scale", Float) = 1.6
        _RippleStrength("Ripple strength", Range(0, 2)) = 1.4
        _Reflection("Reflection floor", Range(0, 1)) = 0.13
        _Still("Still water (ponds)", Range(0, 1)) = 0
        _SkyTint("Sky when no reflection probe is rendered", Color) = (0.52, 0.58, 0.62, 1)
        _BedDepth("Depth in the middle (m), when the camera's depth can't be read", Float) = 0.95
        [Enum(Off,0,Depth,1,SceneColour,2,Reflection,3,Body,4,NaN,5,VertexData,6,Magenta,7)] _Debug("Debug view", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Back
            // The water composites what lies under it itself (from the opaque colour), so it is written whole.
            Blend Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ClearShallow, _ClearDeep, _GreyShallow, _GreyDeep, _FoamColor, _CrustColor;
                float _ClearAbsorb, _GreyAbsorb, _RippleScale, _RippleStrength, _Reflection, _Still;
                half4 _SkyTint;
                float _Debug;
                float _BedDepth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 tongue : TEXCOORD1;
                float2 flowDir : TEXCOORD2;
                float2 outflow : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 color : TEXCOORD1;
                float4 uvTongue : TEXCOORD2;
                float3 flowEye : TEXCOORD3; // flow direction (x, z) and the surface's eye depth
                float fogFactor : TEXCOORD4;
                float2 outflow : TEXCOORD5;
            };

            // QB-2: the stones standing in this water (set by WaterStones): x, z, radius, strength.
            float4 _Stones[16];
            float _StoneCount;
            // Set by Crpg.Editor.WaterProbe for its swatches (a global reaches every water material at once).
            float _CrpgWaterDebug;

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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.color = input.color;
                output.uvTongue = float4(input.uv, input.tongue);
                float2 dir = input.flowDir;
                dir = dot(dir, dir) > 1e-4 ? normalize(dir) : float2(0, 1);
                output.flowEye = float3(dir, -TransformWorldToView(positionWS).z);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                output.outflow = input.outflow;
                return output;
            }

            // The ripples' height at a point: a long swell drifting downstream and a fine chop over it, both carried by
            // the flow; still water gets only a faint wind shiver.
            //
            // Round 3: everything the flow carries drifts in two phases (the usual flow-map trick). One drift that grows
            // with time smears the pattern wherever the flow turns or changes speed (the race's bends drew out into long
            // streaks after a minute); each phase here drifts for one period and starts again, the two half a period
            // apart and cross-faded, so the smear never grows past one period's worth.
            void FlowPhases(float t, float period, out float d0, out float d1, out float w0)
            {
                float ph0 = frac(t / period);
                d0 = ph0 * period;
                d1 = frac(t / period + 0.5) * period;
                w0 = 1.0 - abs(1.0 - 2.0 * ph0);
            }

            float RippleLayer(float2 p, float2 drift)
            {
                float swell = Noise((p - drift) * (_RippleScale * 0.45));
                float chop = Noise((p - drift * 1.35) * (_RippleScale * 1.7) + float2(17.0, 3.0));
                return swell * 0.65 + chop * 0.35;
            }

            float Ripples(float2 p, float2 dir, float speed, float t)
            {
                float d0, d1, w0;
                FlowPhases(t, 1.6, d0, d1, w0);
                float2 v = dir * speed;
                float layer = lerp(RippleLayer(p + float2(13.7, 5.3), v * d1), RippleLayer(p, v * d0), w0);
                // The cross-fade flattens the pattern midway between the phases: give that contrast back.
                layer = 0.5 + (layer - 0.5) * (1.0 + 0.4 * (1.0 - abs(2.0 * w0 - 1.0)));
                float wind = Noise(p * 2.3 + float2(t * 0.21, t * 0.13));
                float flowing = saturate(speed * 2.0);
                return layer * flowing + wind * lerp(0.35, 0.08, flowing);
            }

            // Foam streaks, drawn out downstream a little (round 3: rounder than before, 1.7 to 1 rather than 4 to 1).
            float StreakLayer(float across, float along, float shift)
            {
                return Noise(float2(across * 2.4, along * 1.4 - shift * 1.1)) * 0.6
                     + Noise(float2(across * 5.1, along * 2.6 - shift * 1.4) + 9.0) * 0.4;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float debugView = max(_Debug, _CrpgWaterDebug);
                if (debugView > 6.5)
                {
                    // Proves the water is drawn at all: flat magenta, nothing read.
                    return half4(1.0, 0.0, 1.0, 1.0);
                }

                float3 p = input.positionWS;
                float2 dir = input.flowEye.xy;
                float surfaceEye = input.flowEye.z;
                float4 vc = input.color;
                // Below the mine the grey spreads across from the bank the tailings seep in on, then fills the river.
                float fromSeep = input.outflow.y < 0.5 ? input.uvTongue.x : 1.0 - input.uvTongue.x;
                float silt = saturate(vc.r) * saturate((input.outflow.x - fromSeep) / 0.25 + (Noise(input.positionWS.xz * 0.5) - 0.5) * 0.3);
                float speed = vc.b * 1.6 * (1.0 - _Still);
                float t = _Time.y;

                // The clear tongue (QB-2 "the grey line"): on its own bank, out to a wavy line that narrows as it fades.
                float2 uv = input.uvTongue.xy;
                float fromBank = input.uvTongue.w < 0.5 ? uv.x : 1.0 - uv.x;
                float tongueLine = 0.5 * input.uvTongue.z + (Noise(p.xz * 0.6 + t * 0.05) - 0.5) * 0.08;
                float tongue = step(0.001, input.uvTongue.z) * (1.0 - smoothstep(tongueLine - 0.035, tongueLine + 0.035, fromBank));
                silt *= 1.0 - 0.85 * tongue;

                // Ripple normal from the height's slope.
                const float e = 0.06;
                float h0 = Ripples(p.xz, dir, speed, t);
                float hx = Ripples(p.xz + float2(e, 0), dir, speed, t);
                float hz = Ripples(p.xz + float2(0, e), dir, speed, t);
                float strength = _RippleStrength * lerp(0.05, 0.22, saturate(speed)) * lerp(1.0, 0.25, _Still);
                float3 n = normalize(float3(-(hx - h0) / e * strength, 1.0, -(hz - h0) / e * strength));

                // How much water the eye looks through, and how deep that is straight down.
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(p);
                // When the camera's depth can't be read (cleared, or not made for this camera) the water would come out
                // as its deep colour everywhere: then the bed's shape across the channel (uv0 x, 0 and 1 at the banks)
                // gives the depth instead.
                float acrossBed = input.uvTongue.x * 2.0 - 1.0;
                float geometric = (_BedDepth - 0.05) * saturate(1.0 - acrossBed * acrossBed) + 0.05;
                bool depthValid = rawDepth > 1e-6 && rawDepth < 0.999999 && sceneEye > surfaceEye - 0.05 && sceneEye - surfaceEye < 25.0;
                float through = depthValid ? max(0.0, sceneEye - surfaceEye) : geometric / max(saturate(viewDir.y), 0.25);
                float depth = depthValid ? through * saturate(viewDir.y) : geometric;

                // What lies under it, bent by the ripples (never pulling in something in front of the water).
                float2 bentUV = screenUV + n.xz * 0.035 * saturate(depth * 3.0);
                float bentEye = LinearEyeDepth(SampleSceneDepth(bentUV), _ZBufferParams);
                bentUV = bentEye < surfaceEye ? screenUV : bentUV;
                float3 under = SampleSceneColor(bentUV);
                bool colourValid = dot(under, float3(1, 1, 1)) > 0.0005;

                // The water's own colour and how much of the bed shows through it.
                float absorb = lerp(_ClearAbsorb, _GreyAbsorb, silt);
                float seen = exp(-depth * absorb);
                float3 shallow = lerp(_ClearShallow.rgb, _GreyShallow.rgb, silt);
                float3 deep = lerp(_ClearDeep.rgb, _GreyDeep.rgb, silt);
                float3 body = lerp(deep, shallow, exp(-depth * absorb * 0.45));

                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                float shadow = sun.shadowAttenuation * sun.distanceAttenuation;
                float3 ambient = SampleSH(n);
                float3 diffuse = ambient + sun.color * shadow * saturate(dot(n, sun.direction)) * 0.55;
                float3 seenUnder = colourValid ? under * lerp(float3(1, 1, 1), shallow * 1.8, 0.35) : shallow * diffuse;
                float3 colour = lerp(body * diffuse, seenUnder, seen);

                // Reflections: the probe by Fresnel (with a floor, or the iso angle would hide them), and the sun.
                float nv = saturate(dot(n, viewDir));
                // Round 3: the floor is low on running water (WaterLook.FlowingReflection: about 0.13 at the game's 50
                // degrees), so the colour and the bed carry it; a soft sheen grows toward the top of the picture, where
                // the far bank is.
                float fresnel = _Reflection * (1.0 - 0.6 * silt) + (1.0 - _Reflection) * pow(1.0 - nv, 5.0);
                fresnel += 0.06 * smoothstep(0.35, 1.0, screenUV.y) * (1.0 - _Still);
                float roughness = lerp(0.05, 0.22, silt);
                float3 probe = GlossyEnvironmentReflection(reflect(-viewDir, n), roughness, 1.0);
                // Realtime probes refreshed by script are never rendered in an editor capture (and can hold garbage before
                // their first render): a black or invalid probe falls back to a sky tint lit like the fog.
                bool probeBad = any(isnan(probe)) || any(isinf(probe)) || dot(probe, float3(1, 1, 1)) < 0.03;
                float3 sky = probeBad ? lerp(_SkyTint.rgb, unity_FogColor.rgb, 0.4) : probe;
                // At the game's steep angle the Fresnel term alone is nearly flat, so the ripples also lift and dim the
                // reflection (crests catch the sky, troughs show the water), which is what makes the flow read.
                float flowing = saturate(speed * 2.0);
                float crest = (h0 - 0.5) * lerp(0.9, 0.35, _Still);
                // Running water mirrors the sky itself; only the still ponds keep the fog-lifted milky sheen.
                float3 skyLift = lerp(sky, max(sky, unity_FogColor.rgb * 0.8), _Still);
                float crestGain = lerp(lerp(0.12, 0.16, flowing), 0.35, _Still);
                colour = lerp(colour, skyLift, saturate(fresnel + crest * crestGain));
                float3 halfway = normalize(sun.direction + viewDir);
                colour += sun.color * shadow * pow(saturate(dot(n, halfway)), lerp(90.0, 40.0, silt)) * lerp(0.9, 0.35, silt);
                // Sparkle: tiny glints on the chop where the flow is quick.
                float g0, g1, gw;
                FlowPhases(t, 1.0, g0, g1, gw);
                float glint = step(0.93, Noise(p.xz * 9.0 - dir * speed * g0 * 2.0)) * gw
                            + step(0.93, Noise(p.xz * 9.0 + 3.3 - dir * speed * g1 * 2.0)) * (1.0 - gw);
                float sparkle = glint * flowing * (1.0 - silt * 0.7);
                colour += sun.color * shadow * sparkle * 0.35;

                // Foam: at the shore where the water thins out, at stones and riffles (streaks drawn out downstream), at
                // the wheel. None on still water.
                float2 side = float2(-dir.y, dir.x);
                float along = dot(p.xz, dir);
                float across = dot(p.xz, side);
                float s0, s1, sw;
                FlowPhases(t, 3.0, s0, s1, sw);
                float streak = lerp(StreakLayer(across + 7.1, along, speed * s1), StreakLayer(across, along, speed * s0), sw);
                float shore = saturate(1.0 - depth / 0.22) * (0.55 + 0.45 * Noise(p.xz * 3.1 + float2(0, t * 0.4)));
                // Behind each stone a tail of foam, drawn out downstream.
                float stoneFoam = 0.0;
                for (int i = 0; i < 16; i++)
                {
                    if (i >= (int)_StoneCount) break;
                    float4 stone = _Stones[i];
                    float2 off = p.xz - stone.xy;
                    float behind = dot(off, dir);
                    float beside = abs(dot(off, side));
                    float ring = saturate(1.3 - length(off) / stone.z);
                    float spread = stone.z * (0.6 + 0.25 * max(behind, 0.0) / stone.z);
                    float tail = step(0.0, behind) * saturate(1.0 - beside / spread) * saturate(1.0 - behind / (stone.z * 5.0));
                    stoneFoam = max(stoneFoam, max(ring, tail) * stone.w);
                }

                float foamAmount = saturate(max(vc.g, stoneFoam) * (0.6 + streak)) * step(0.01, speed) + shore * lerp(0.9, 0.25, _Still);
                float foam = smoothstep(0.55, 0.78, foamAmount * (0.55 + 0.6 * streak));
                float3 foamColour = lerp(_FoamColor.rgb, _CrustColor.rgb * 1.15, silt * 0.6) * diffuse;
                colour = lerp(colour, foamColour, foam);

                // The grey crust: slow rafts of scum where mine water slows, thickest at its edges.
                float edge = pow(abs(uv.x * 2.0 - 1.0), 2.0);
                float r0, r1, rw;
                FlowPhases(t, 12.0, r0, r1, rw);
                float drifted = lerp(Noise((p.xz + float2(5.9, 2.2) - dir * speed * r1 * 0.12) * 1.4), Noise((p.xz - dir * speed * r0 * 0.12) * 1.4), rw);
                float raft = drifted * 0.7 + Noise(p.xz * 4.3 + 31.0) * 0.3;
                float crust = smoothstep(0.62, 0.7, raft * vc.a * (0.55 + 0.75 * edge) + vc.a * 0.18);
                float3 crustColour = _CrustColor.rgb * (0.8 + 0.3 * Noise(p.xz * 7.0)) * diffuse;
                colour = lerp(colour, crustColour, crust);

                colour = MixFog(colour, input.fogFactor);
            #if !defined(SHADER_API_MOBILE)
                if (debugView > 0.5)
                {
                    int mode = (int)round(debugView);
                    if (mode == 1) colour = depthValid ? float3(saturate(depth / 2.0), saturate(through / 20.0), saturate(sceneEye / 200.0)) : float3(1, 0, 1);
                    else if (mode == 2) colour = colourValid ? under : float3(1, 0, 1);
                    else if (mode == 3) colour = probeBad ? float3(1, 0, 1) : probe;
                    else if (mode == 4) colour = body * diffuse;
                    else if (mode == 5) colour = any(isnan(colour)) || any(isinf(colour)) ? float3(1, 0, 1) : float3(0, 0.4, 0);
                    else if (mode == 6) colour = float3(silt, speed / 1.6, seen);
                }
            #endif
                // Never hand the frame a NaN (bloom spreads it as a black blot).
                colour = any(isnan(colour)) ? float3(0, 0, 0) : colour;
                return half4(max(colour, 0.0), 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
