// Malbers Hair Lighting — strand lighting for the MalbersHair Shader Graph (Custom Function node, File mode).
//
// The graph builds the surface with regular nodes (color, masks, normal, strand direction, shift, self shadow).
// This node only does what nodes cannot: loop over the URP lights and evaluate the fiber lobes against each one.
// Every lobe comes out on its own pin so the graph can tint, mask and mix them:
//
//   Primary    R    white highlight reflected off the cuticle
//   Secondary  TRT  wider highlight, shifted toward the tip, colored by the hair pigment
//   Backlight  TT   light passing through the fibers when lit from behind, plus the soft scatter wrap
//   Ambient         anisotropic sky / reflection probe sheen (the only lobe that needs no direct light)
//
// The first three are multiplied by the light color, its distance falloff and its shadow, so they vanish in shade.

#ifndef MALBERS_HAIR_LIGHTING_INCLUDED
#define MALBERS_HAIR_LIGHTING_INCLUDED

#define MHL_F0 0.04652                  // Fresnel at normal incidence for keratin (IOR 1.55)
#define MHL_INV_SQRT_TWO_PI 0.39894228
#define MHL_PI 3.14159265
#define MHL_PRIMARY_GAIN 6.0            // keeps a mid grey Specular Color (0.25) at a natural highlight level
#define MHL_SECONDARY_GAIN 5.0
#define MHL_BACKLIGHT_GAIN 1.0
#define MHL_AMBIENT_GAIN 10.0
#define MHL_ROUGHNESS_SCALE 0.6         // Rough 0.5 on the material = fiber roughness 0.3, a natural mane

struct MHLSurface
{
    float3 albedo;
    float3 N;               // shading normal (normal mapped, face corrected)
    float3 T;               // strand direction, orthogonal to N
    float3 V;
    float roughness;
    float shift;            // cuticle tilt (already jittered per strand by the graph)
    float scatter;          // multiple scattering wrap amount
};

struct MHLLobes
{
    float3 primary;
    float3 secondary;
    float3 backlight;
};

/// <summary>Normalized Gaussian used for the longitudinal lobes.</summary>
float MHL_Gaussian(float width, float x)
{
    return exp(-0.5 * x * x / (width * width)) * MHL_INV_SQRT_TWO_PI / width;
}

/// <summary>Schlick Fresnel for a dielectric fiber.</summary>
float MHL_Fresnel(float cosTheta)
{
    float m = 1.0 - saturate(cosTheta);
    float m2 = m * m;
    return MHL_F0 + (1.0 - MHL_F0) * m2 * m2 * m;
}

/// <summary>Adds the fiber lobes of one light. Radiance is the light color with falloff and shadow already applied.</summary>
void MHL_AddLight(MHLSurface s, float3 L, float3 radiance, float shadow, inout MHLLobes lobes)
{
    float VoL = dot(s.V, L);
    float sinThetaL = clamp(dot(s.T, L), -1.0, 1.0);
    float sinThetaV = clamp(dot(s.T, s.V), -1.0, 1.0);
    float cosThetaD = max(cos(0.5 * abs(asin(sinThetaV) - asin(sinThetaL))), 1e-3);

    float3 Lp = L - sinThetaL * s.T;
    float3 Vp = s.V - sinThetaV * s.T;
    float cosPhi = dot(Lp, Vp) * rsqrt(dot(Lp, Lp) * dot(Vp, Vp) + 1e-4);
    float cosHalfPhi = sqrt(saturate(0.5 + 0.5 * cosPhi));

    float r2 = max(s.roughness * s.roughness, 0.0025);
    float sinSum = sinThetaL + sinThetaV;
    float3 absorb = max(s.albedo, 1e-4);

    // The hair mass behind a card blocks reflections on the side facing away from the light
    float facing = smoothstep(-0.35, 0.25, dot(s.N, L));

    // R — primary highlight
    float Mp = MHL_Gaussian(r2, sinSum + 2.0 * s.shift);
    float Np = 0.25 * cosHalfPhi;
    float Fp = MHL_Fresnel(sqrt(saturate(0.5 + 0.5 * VoL)));
    lobes.primary += radiance * (Mp * Np * Fp * facing * (MHL_PI * MHL_PRIMARY_GAIN));

    // TRT — secondary highlight, refracted, internally reflected, colored by the pigment
    Mp = MHL_Gaussian(r2 * 2.0, sinSum - 4.0 * s.shift);
    float f = MHL_Fresnel(cosThetaD * 0.5);
    Fp = (1.0 - f) * (1.0 - f) * f;
    float3 Tp = pow(absorb, 0.5 / cosThetaD);       // shorter path than a real fiber: keeps the pigment tint readable on dark hair
    Np = exp(17.0 * cosPhi - 16.78);
    lobes.secondary += radiance * Tp * (Mp * Np * Fp * facing * (MHL_PI * MHL_SECONDARY_GAIN));

    // TT — light passing straight through the fiber (back lighting)
    Mp = MHL_Gaussian(r2 * 0.5, sinSum - s.shift);
    float a = 1.0 / (1.19 / cosThetaD + 0.36 * cosThetaD);
    float h = cosHalfPhi * (1.0 + a * (0.6 - 0.8 * cosPhi));
    f = MHL_Fresnel(cosThetaD * sqrt(saturate(1.0 - h * h)));
    Fp = (1.0 - f) * (1.0 - f);
    Tp = pow(absorb, 0.5 * sqrt(saturate(1.0 - h * h * a * a)) / cosThetaD);
    Np = exp(-3.65 * cosPhi - 3.98);
    float3 backlight = Tp * (Mp * Np * Fp * MHL_PI * MHL_BACKLIGHT_GAIN);

    // Multiple scattering — soft pigment colored wrap that fills the card terminator
    float kajiya = 1.0 - abs(sinThetaL);
    float3 fiberN = normalize(Vp + 1e-4 * s.N);
    float wrapNoL = saturate((dot(fiberN, L) + 1.0) * 0.25);
    float luma = max(dot(absorb, float3(0.2126, 0.7152, 0.0722)), 1e-4);
    float3 scatterTint = pow(absorb / luma, 1.0 - shadow);
    backlight += sqrt(absorb) * scatterTint * (lerp(wrapNoL, kajiya, 0.33) * s.scatter);

    lobes.backlight += radiance * backlight;
}

#if defined(UNIVERSAL_PIPELINE_CORE_INCLUDED) && !defined(SHADERGRAPH_PREVIEW)

/// <summary>Adds one URP light, honoring its distance falloff, shadow and light layer.</summary>
void MHL_AddURPLight(MHLSurface s, Light light, uint meshRenderingLayers, inout MHLLobes lobes)
{
#ifdef _LIGHT_LAYERS
    if (!IsMatchingLightLayer(light.layerMask, meshRenderingLayers)) return;
#endif
    float shadow = light.shadowAttenuation;
    MHL_AddLight(s, light.direction, light.color * (light.distanceAttenuation * shadow), shadow, lobes);
}

/// <summary>Anisotropic environment reflection: the reflection normal is bent around the strand.</summary>
float3 MHL_Environment(MHLSurface s, float3 positionWS, float2 screenUV)
{
    float sinThetaV = clamp(dot(s.T, s.V), -1.0, 1.0);
    float3 fiberN = normalize(s.V - sinThetaV * s.T + 1e-4 * s.N);       // faces the viewer, perpendicular to the strand
    float3 bentN = normalize(lerp(s.N, fiberN, 0.75));
    float3 R = reflect(-s.V, bentN);
    float3 env = GlossyEnvironmentReflection(R, positionWS, saturate(s.roughness + 0.25), 1.0, screenUV);
    float cosThetaV = sqrt(saturate(1.0 - sinThetaV * sinThetaV));
    return env * (MHL_Fresnel(cosThetaV) * MHL_AMBIENT_GAIN);
}

#endif

/// <summary>Evaluates the hair lobes for every light affecting the pixel. SelfShadow darkens all of them.</summary>
void MalbersHairLighting_float(
    float3 PositionWS, float3 NormalWS, float3 StrandWS, float3 ViewDirWS, float4 ScreenPos,
    float3 HairColor, float Roughness, float Shift, float Scatter, float SelfShadow,
    out float3 Primary, out float3 Secondary, out float3 Backlight, out float3 Ambient)
{
    Primary = 0;
    Secondary = 0;
    Backlight = 0;
    Ambient = 0;

#if defined(SHADERGRAPH_PREVIEW) || (defined(SHADERPASS_META) && SHADERPASS == SHADERPASS_META)
    // No strand lighting in the node preview or when baking lightmaps
#else
    MHLSurface s;
    s.albedo = HairColor;
    s.N = normalize(NormalWS);
    float3 T = StrandWS - s.N * dot(StrandWS, s.N);
    s.T = dot(T, T) > 1e-6 ? normalize(T) : normalize(cross(s.N, float3(1.0, 0.0, 0.0)));
    s.V = normalize(ViewDirWS);
    s.roughness = saturate(Roughness) * MHL_ROUGHNESS_SCALE;
    s.shift = Shift;
    s.scatter = Scatter;

    MHLLobes lobes;
    lobes.primary = 0;
    lobes.secondary = 0;
    lobes.backlight = 0;

#if defined(UNIVERSAL_PIPELINE_CORE_INCLUDED)
    float2 screenUV = ScreenPos.xy;
    uint meshRenderingLayers = GetMeshRenderingLayer();

    half4 shadowMask = half4(1, 1, 1, 1);
#if defined(SHADOWS_SHADOWMASK) && !defined(LIGHTMAP_ON)
    shadowMask = unity_ProbesOcclusion;
#endif

#if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(_SURFACE_TYPE_TRANSPARENT)
    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(PositionWS));
#else
    float4 shadowCoord = TransformWorldToShadowCoord(PositionWS);
#endif

    MHL_AddURPLight(s, GetMainLight(shadowCoord, PositionWS, shadowMask), meshRenderingLayers, lobes);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;     // LIGHT_LOOP_BEGIN reads positionWS + normalizedScreenSpaceUV
    inputData.positionWS = PositionWS;
    inputData.normalizedScreenSpaceUV = screenUV;
    uint pixelLightCount = GetAdditionalLightsCount();

#if USE_FORWARD_PLUS
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
        MHL_AddURPLight(s, GetAdditionalLight(lightIndex, PositionWS, shadowMask), meshRenderingLayers, lobes);
    }
#endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
        MHL_AddURPLight(s, GetAdditionalLight(lightIndex, PositionWS, shadowMask), meshRenderingLayers, lobes);
    LIGHT_LOOP_END
#endif

    Ambient = MHL_Environment(s, PositionWS, screenUV) * (SelfShadow * SelfShadow);
#else
    // Built-in and HDRP: one fixed key light, same convention as MainLight.shadersubgraph
    MHL_AddLight(s, normalize(float3(-0.5, 0.5, -0.5)), float3(1.0, 1.0, 1.0), 1.0, lobes);
#endif

    Primary = lobes.primary * SelfShadow;
    Secondary = lobes.secondary * SelfShadow;
    Backlight = lobes.backlight * SelfShadow;
#endif
}

#endif // MALBERS_HAIR_LIGHTING_INCLUDED
