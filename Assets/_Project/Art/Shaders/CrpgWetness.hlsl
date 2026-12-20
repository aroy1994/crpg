#ifndef CRPG_WETNESS_INCLUDED
#define CRPG_WETNESS_INCLUDED

// QB-2: wet surfaces after rain. _CrpgWetness (0 dry, 1 soaked) is the weather's wetness, set each frame by
// Crpg.Unity.World.SurfaceWetness (0 indoors and in scenes without weather). The sums are
// Crpg.Game.World.WetSurfaces's: tops catch the rain, walls a little, undersides none; porous surfaces darken as they
// soak it up; everything gains a sheen; hollows in the mud hold puddles.
float _CrpgWetness;

half CrpgWetExposure(half up)
{
    return saturate(_CrpgWetness) * saturate(up * 1.25 + 0.35);
}

void CrpgApplyWetness(inout half3 albedo, inout half smoothness, half up, half porosity)
{
    half exposure = CrpgWetExposure(up);
    albedo *= 1.0 - 0.45 * saturate(porosity) * exposure;
    half wet = max(smoothness, 0.55 + 0.30 * (1.0 - saturate(porosity)));
    smoothness = lerp(smoothness, wet, exposure);
}

// How much of a puddle shows where the ground holds water (hollow 0..1).
half CrpgPuddle(half hollow)
{
    return saturate((saturate(hollow) * 2.0 - 0.6) * saturate(_CrpgWetness) * 1.6);
}

#endif
