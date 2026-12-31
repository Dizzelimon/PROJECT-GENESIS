using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Genesis
{
    // Smooth 24-hour color temperature, hemisphere ambient, aerial fog, valley mist,
    // and quantized zoom-aware URP shadow tuning anchored to 01-Morning (07:40) & 02-Evening (18:20).
    public sealed class Art03Lighting
    {
        struct Keyframe
        {
            public float hour;
            public Color sunColor;
            public float sunIntensity;
            public Color zenith;
            public Color horizon;
            public Color groundBounce;
            public Color fogFar;
            public Color sunScatter;
            public float scatterStrength;
            public float mistDensity;
            public float nightGlow;
            public float dayFactor;
            public float twilight;
        }

        // Cyclic 24-hour palette keyframes (sRGB authoring colors converted cleanly to Linear for shaders).
        static readonly Keyframe[] Keys =
        {
            // 00:00 — Deep moonlit night (clear readability of trees, roads, water & villagers!)
            new Keyframe
            {
                hour = 0.0f,
                sunColor = Hex(0x7BA6E8),
                sunIntensity = 0.48f,
                zenith = Hex(0x1B2D52),
                horizon = Hex(0x283E66),
                groundBounce = Hex(0x1D2A3F),
                fogFar = Hex(0x182947),
                sunScatter = Hex(0x46689E),
                scatterStrength = 0.14f,
                mistDensity = 0.24f,
                nightGlow = 1.0f,
                dayFactor = 0.08f,
                twilight = 0.0f
            },
            // 04:45 — Pre-dawn violet-blue awakening
            new Keyframe
            {
                hour = 4.75f,
                sunColor = Hex(0x9FB2DE),
                sunIntensity = 0.44f,
                zenith = Hex(0x253862),
                horizon = Hex(0x6D6288),
                groundBounce = Hex(0x283147),
                fogFar = Hex(0x2A3D63),
                sunScatter = Hex(0xC97D63),
                scatterStrength = 0.28f,
                mistDensity = 0.34f,
                nightGlow = 0.88f,
                dayFactor = 0.16f,
                twilight = 0.45f
            },
            // 06:15 — Early rose-gold sunrise
            new Keyframe
            {
                hour = 6.25f,
                sunColor = Hex(0xFFBC74),
                sunIntensity = 0.98f,
                zenith = Hex(0x4F7EB8),
                horizon = Hex(0xF5B982),
                groundBounce = Hex(0x7D6748),
                fogFar = Hex(0x7D97BC),
                sunScatter = Hex(0xFFC272),
                scatterStrength = 0.62f,
                mistDensity = 0.36f,
                nightGlow = 0.36f,
                dayFactor = 0.58f,
                twilight = 0.72f
            },
            // 07:40 — 01-Morning.png Golden Dawn Anchor (Summer panorama)
            new Keyframe
            {
                hour = 7.67f,
                sunColor = Hex(0xFFE2B0),
                sunIntensity = 1.32f,
                zenith = Hex(0x5E94CA),
                horizon = Hex(0xDFDCC8),
                groundBounce = Hex(0x8B7A5A),
                fogFar = Hex(0x769BC2),
                sunScatter = Hex(0xFFD998),
                scatterStrength = 0.52f,
                mistDensity = 0.26f,
                nightGlow = 0.08f,
                dayFactor = 0.90f,
                twilight = 0.18f
            },
            // 12:30 — Crisp sunlit midday
            new Keyframe
            {
                hour = 12.5f,
                sunColor = Hex(0xFFF6E4),
                sunIntensity = 1.38f,
                zenith = Hex(0x4D88CA),
                horizon = Hex(0xBDDCEE),
                groundBounce = Hex(0x8F8C65),
                fogFar = Hex(0x84ADCF),
                sunScatter = Hex(0xFFF1CF),
                scatterStrength = 0.28f,
                mistDensity = 0.12f,
                nightGlow = 0.0f,
                dayFactor = 1.0f,
                twilight = 0.0f
            },
            // 16:45 — Warm golden sunset afternoon
            new Keyframe
            {
                hour = 16.75f,
                sunColor = Hex(0xFFB870),
                sunIntensity = 1.16f,
                zenith = Hex(0x426BA6),
                horizon = Hex(0xEEAB79),
                groundBounce = Hex(0x906944),
                fogFar = Hex(0x6D86AE),
                sunScatter = Hex(0xFFB368),
                scatterStrength = 0.56f,
                mistDensity = 0.22f,
                nightGlow = 0.34f,
                dayFactor = 0.68f,
                twilight = 0.55f
            },
            // 18:20 — 02-Evening.png Iconic Blue-Hour Twilight Anchor
            new Keyframe
            {
                hour = 18.33f,
                sunColor = Hex(0xB4A4D4),
                sunIntensity = 0.56f,
                zenith = Hex(0x273964),
                horizon = Hex(0x9979A8),
                groundBounce = Hex(0x273752),
                fogFar = Hex(0x2D446D),
                sunScatter = Hex(0xDA8D7A),
                scatterStrength = 0.44f,
                mistDensity = 0.30f,
                nightGlow = 0.96f,
                dayFactor = 0.22f,
                twilight = 0.92f
            },
            // 20:15 — Transition into readable moonlit night
            new Keyframe
            {
                hour = 20.25f,
                sunColor = Hex(0x7DA6E4),
                sunIntensity = 0.50f,
                zenith = Hex(0x1D3056),
                horizon = Hex(0x2E436E),
                groundBounce = Hex(0x1F2D44),
                fogFar = Hex(0x1B2E4E),
                sunScatter = Hex(0x5270A6),
                scatterStrength = 0.16f,
                mistDensity = 0.24f,
                nightGlow = 1.0f,
                dayFactor = 0.10f,
                twilight = 0.10f
            }
        };

        static readonly int PropHaze = Shader.PropertyToID("_Haze");
        static readonly int PropFocus = Shader.PropertyToID("_Focus");
        static readonly int PropSkyZenith = Shader.PropertyToID("_Art03SkyZenith");
        static readonly int PropSkyHorizon = Shader.PropertyToID("_Art03SkyHorizon");
        static readonly int PropGroundBounce = Shader.PropertyToID("_Art03GroundBounce");
        static readonly int PropFogFar = Shader.PropertyToID("_Art03FogFar");
        static readonly int PropSunScatter = Shader.PropertyToID("_Art03SunScatter");
        static readonly int PropMistParams = Shader.PropertyToID("_Art03MistParams");
        static readonly int PropLightParams = Shader.PropertyToID("_Art03LightParams");
        static readonly int PropWorldOrigin = Shader.PropertyToID("_WorldOrigin");

        int lastShadowTier = -1;
        int lastQuality = -1;

        static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 255) / 255f,
            ((rgb >> 8) & 255) / 255f,
            (rgb & 255) / 255f,
            1f);

        static Color ToShaderColor(Color srgb) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? srgb.linear : srgb;

        static Keyframe EvaluateCurve(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            int n = Keys.Length;
            int idx = n - 1;
            for (int i = 0; i < n; i++)
            {
                if (Keys[i].hour <= hour) idx = i;
                else break;
            }
            int next = (idx + 1) % n;
            float h0 = Keys[idx].hour;
            float h1 = Keys[next].hour;
            if (h1 <= h0) h1 += 24f;
            float cur = hour < h0 ? hour + 24f : hour;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cur - h0) / Mathf.Max(0.001f, h1 - h0)));

            var a = Keys[idx];
            var b = Keys[next];
            return new Keyframe
            {
                hour = hour,
                sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                zenith = Color.Lerp(a.zenith, b.zenith, t),
                horizon = Color.Lerp(a.horizon, b.horizon, t),
                groundBounce = Color.Lerp(a.groundBounce, b.groundBounce, t),
                fogFar = Color.Lerp(a.fogFar, b.fogFar, t),
                sunScatter = Color.Lerp(a.sunScatter, b.sunScatter, t),
                scatterStrength = Mathf.Lerp(a.scatterStrength, b.scatterStrength, t),
                mistDensity = Mathf.Lerp(a.mistDensity, b.mistDensity, t),
                nightGlow = Mathf.Lerp(a.nightGlow, b.nightGlow, t),
                dayFactor = Mathf.Lerp(a.dayFactor, b.dayFactor, t),
                twilight = Mathf.Lerp(a.twilight, b.twilight, t)
            };
        }

        static Quaternion SunRotation(float hour)
        {
            // Continuous smooth solar/lunar arc matching Dawn low-left golden light (07:40 ~26 deg)
            // and Midday high key (~58 deg), avoiding abrupt 180-deg shadow flips at twilight.
            float phase = (hour * 60f - 360f) * Mathf.PI / 720f;
            float sinP = Mathf.Sin(phase);
            float pitch = 17f + Mathf.Abs(sinP) * 41f;
            float yaw = phase * Mathf.Rad2Deg - 52f;
            return Quaternion.Euler(pitch, yaw, 0f);
        }

        void TuneShadows(Light sun, float range, int quality)
        {
            if (sun)
            {
                sun.shadows = quality == 0 ? LightShadows.None : quality == 1 ? LightShadows.Hard : LightShadows.Soft;
            }

            // Hysteresis-quantized zoom tiers prevent shadow-texel shimmer when camera slowly zooms/pans.
            int tier;
            if (lastShadowTier < 0)
            {
                tier = range < 12f ? 0 : range < 28f ? 1 : range < 56f ? 2 : 3;
            }
            else
            {
                tier = lastShadowTier;
                if (tier == 0 && range > 14f) tier = 1;
                else if (tier == 1 && range < 10f) tier = 0;
                else if (tier == 1 && range > 31f) tier = 2;
                else if (tier == 2 && range < 25f) tier = 1;
                else if (tier == 2 && range > 60f) tier = 3;
                else if (tier == 3 && range < 52f) tier = 2;
            }

            if (tier == lastShadowTier && quality == lastQuality)
                return;
            lastShadowTier = tier;
            lastQuality = quality;

            var urp = (GraphicsSettings.currentRenderPipeline ?? QualitySettings.renderPipeline) as UniversalRenderPipelineAsset;
            if (!urp)
                return;

            float dist = tier == 0 ? 44f : tier == 1 ? 82f : tier == 2 ? 132f : 185f;
            float depthBias = tier == 0 ? 0.80f : tier == 1 ? 0.92f : tier == 2 ? 1.05f : 1.18f;
            float normalBias = tier == 0 ? 0.72f : tier == 1 ? 0.82f : tier == 2 ? 0.92f : 1.02f;

            if (quality == 1)
            {
                urp.shadowCascadeCount = 2;
                urp.cascade2Split = 0.28f;
                urp.shadowDistance = Mathf.Min(dist, 108f);
            }
            else if (quality >= 2)
            {
                urp.shadowCascadeCount = 4;
                urp.cascade4Split = tier == 0
                    ? new Vector3(0.11f, 0.28f, 0.56f)
                    : tier == 1
                        ? new Vector3(0.095f, 0.25f, 0.53f)
                        : new Vector3(0.08f, 0.22f, 0.50f);
                urp.cascadeBorder = 0.18f;
                urp.shadowDistance = dist;
            }
            urp.shadowDepthBias = depthBias;
            urp.shadowNormalBias = normalBias;
        }

        public void Frame(Light sun, Camera eye, int minute, int radius, float range, Vector3 target,
            float focusElevation, PresentationFrame frame, Atmosphere air, int quality, Cell origin)
        {
            float hour = (minute % 1440) / 60f;
            float rain = air.Rain;
            float snow = air.Snow;
            float fogWeather = air.Fog;
            float cloud = air.Cloud;
            float drought = air.Drought;
            float frost = air.Frost;
            float ash = air.Ash;
            float fogRange = Mathf.Max(24f, radius * Atlas.Size);

            TuneShadows(sun, range, quality);
            ApplyCore(sun, eye, hour, rain, snow, fogWeather, cloud, drought, frost, ash, target, focusElevation, fogRange, quality, origin);
        }

        static void ApplyCore(Light sun, Camera eye, float hour, float rain, float snow, float fogWeather, float cloud,
            float drought, float frost, float ash, Vector3 target, float focusElevation, float fogRange, int quality, Cell origin)
        {
            var k = EvaluateCurve(hour);
            float storminess = Mathf.Clamp01(Mathf.Max(rain, cloud * 0.85f));
            float winterAir = Mathf.Clamp01(Mathf.Max(snow, frost * 0.85f));

            // Weather & 0.4.1 live hazard atmosphere modulation over base time-of-day palette
            Color overcastSky = Color.Lerp(Hex(0x2B3B54), Hex(0x6D7E92), k.dayFactor);
            Color snowSky = Color.Lerp(Hex(0x314566), Hex(0xB4C8DC), k.dayFactor);
            Color fogTint = Color.Lerp(Hex(0x2B3F5E), Hex(0xB8CCDC), k.dayFactor);
            Color droughtHaze = Color.Lerp(Hex(0x4C3D2D), Hex(0xDEC089), k.dayFactor);
            Color frostAir = Color.Lerp(Hex(0x28436A), Hex(0xC2DCF2), k.dayFactor);
            Color ashPall = Color.Lerp(Hex(0x262223), Hex(0x685B55), k.dayFactor);

            Color zenith = Color.Lerp(k.zenith, overcastSky * 0.86f, storminess * 0.62f);
            zenith = Color.Lerp(zenith, snowSky * 0.92f, winterAir * 0.55f);
            zenith = Color.Lerp(zenith, fogTint, fogWeather * 0.50f);
            zenith = Color.Lerp(zenith, droughtHaze * 0.92f, drought * 0.34f);
            zenith = Color.Lerp(zenith, frostAir * 0.94f, frost * 0.36f);
            zenith = Color.Lerp(zenith, ashPall * 0.88f, ash * 0.46f);

            Color horizon = Color.Lerp(k.horizon, overcastSky, storminess * 0.66f);
            horizon = Color.Lerp(horizon, snowSky, winterAir * 0.55f);
            horizon = Color.Lerp(horizon, fogTint * 1.06f, fogWeather * 0.62f);
            horizon = Color.Lerp(horizon, droughtHaze * 1.05f, drought * 0.48f);
            horizon = Color.Lerp(horizon, frostAir * 1.06f, frost * 0.42f);
            horizon = Color.Lerp(horizon, ashPall, ash * 0.52f);

            Color groundBounce = Color.Lerp(k.groundBounce, overcastSky * 0.58f, storminess * 0.55f);
            groundBounce = Color.Lerp(groundBounce, snowSky * 0.72f, winterAir * 0.50f);
            groundBounce = Color.Lerp(groundBounce, droughtHaze * 0.76f, drought * 0.36f);
            groundBounce = Color.Lerp(groundBounce, ashPall * 0.64f, ash * 0.35f);

            Color fogFar = Color.Lerp(k.fogFar, overcastSky, storminess * 0.65f);
            fogFar = Color.Lerp(fogFar, snowSky * 0.96f, winterAir * 0.55f);
            fogFar = Color.Lerp(fogFar, fogTint, fogWeather * 0.72f);
            fogFar = Color.Lerp(fogFar, droughtHaze, drought * 0.52f);
            fogFar = Color.Lerp(fogFar, frostAir, frost * 0.45f);
            fogFar = Color.Lerp(fogFar, ashPall, ash * 0.55f);

            Color sunCol = Color.Lerp(k.sunColor, Color.Lerp(Hex(0x9BB0CA), Hex(0xDCE6F2), k.dayFactor), storminess * 0.48f);
            sunCol = Color.Lerp(sunCol, Hex(0xE8F1FA), winterAir * 0.35f);
            sunCol = Color.Lerp(sunCol, Hex(0xFFD78C), drought * 0.32f * k.dayFactor);
            sunCol = Color.Lerp(sunCol, Hex(0xE8B48A), ash * 0.38f);
            float sunInt = k.sunIntensity * (1f - 0.46f * storminess) * (1f - 0.25f * fogWeather) * (1f - 0.22f * ash);
            sunInt *= (1f + 0.08f * drought * k.dayFactor);

            if (sun)
            {
                sun.transform.rotation = SunRotation(hour);
                sun.color = sunCol;
                sun.intensity = Mathf.Max(0.28f, sunInt);
                // Soften shadow contrast slightly in overcast / night so shadows stay rich colored, never pitch black.
                sun.shadowStrength = Mathf.Lerp(0.80f, 0.48f, Mathf.Max(storminess * 0.75f, (1f - k.dayFactor) * 0.55f));
            }

            Color skyBackdrop = Color.Lerp(fogFar, horizon, 0.42f);
            if (eye)
                eye.backgroundColor = skyBackdrop;

            // Keep night glow active slightly earlier during dark storms or heavy volcanic ash so village lanterns welcome the viewer
            float nightGlow = Mathf.Clamp01(Mathf.Max(k.nightGlow, Mathf.Max(storminess, ash) * 0.45f * (1f - k.dayFactor * 0.5f)));
            float scatterStr = (k.scatterStrength + drought * 0.24f) * (1f - 0.70f * storminess) * (1f - 0.45f * fogWeather);
            float mistDensity = Mathf.Clamp01(k.mistDensity + fogWeather * 0.58f + rain * 0.16f + winterAir * 0.14f + drought * 0.16f + ash * 0.26f);

            // World origin modulo 256 prevents float precision loss at extreme coordinates while keeping tiling seamless
            int ox = ((origin.x % 256) + 256) % 256;
            int oz = ((origin.z % 256) + 256) % 256;

            Shader.SetGlobalColor(PropHaze, ToShaderColor(fogFar));
            Shader.SetGlobalVector(PropFocus, new Vector4(target.x, target.z, fogRange, k.dayFactor));
            Shader.SetGlobalColor(PropSkyZenith, ToShaderColor(zenith));
            Shader.SetGlobalColor(PropSkyHorizon, ToShaderColor(horizon));
            Shader.SetGlobalColor(PropGroundBounce, ToShaderColor(groundBounce));
            Shader.SetGlobalColor(PropFogFar, ToShaderColor(fogFar));
            Color scatterCol = Color.Lerp(k.sunScatter, Hex(0xF6C978), drought * 0.45f);
            Color scatterLin = ToShaderColor(scatterCol);
            Shader.SetGlobalVector(PropSunScatter, new Vector4(scatterLin.r, scatterLin.g, scatterLin.b, scatterStr));
            Shader.SetGlobalVector(PropMistParams, new Vector4(focusElevation - 2.5f, 1f / 14f, mistDensity, nightGlow));
            Shader.SetGlobalVector(PropLightParams, new Vector4(k.dayFactor, k.twilight, 1f, quality));
            Shader.SetGlobalVector(PropWorldOrigin, new Vector4(ox, 0f, oz, 0f));
        }

        // Standalone showcase lighting hook (used by -art03Showcase without requiring a full World).
        // Anchors Morning directly to 01-Morning.png (07:40 Summer Clear) and Evening to 02-Evening.png (18:20 Autumn Post-Rain).
        static readonly Vector4[] ShowcasePools = new Vector4[Atmosphere.MaxPools];
        static readonly Vector4[] ShowcaseColors = new Vector4[Atmosphere.MaxPools];

        public static void ApplyShowcase(Light sun, Camera cam, bool evening, float wetness, Vector4[] pools, float motion)
        {
            ApplyShowcaseQuality(sun, cam, evening, wetness, pools, motion, 2);
        }

        public static void ApplyShowcaseQuality(Light sun, Camera cam, bool evening, float wetness, Vector4[] pools, float motion, int quality)
        {
            float hour = evening ? 18.33f : 7.67f;
            float rain = evening ? Mathf.Clamp01(wetness * 0.45f) : 0f;
            float wet = Mathf.Clamp01(wetness);
            Vector4 season = evening ? new Vector4(0f, 0f, 1f, 0f) : new Vector4(0f, 1f, 0f, 0f);
            Vector4 weather = new Vector4(rain, 0f, evening ? 0.24f : 0.10f, evening ? 0.35f : 0.20f);

            var helper = new Art03Lighting();
            helper.TuneShadows(sun, cam ? Vector3.Distance(cam.transform.position, Vector3.zero) : 12f, quality);
            ApplyCore(sun, cam, hour, rain, 0f, evening ? 0.22f : 0.08f, evening ? 0.30f : 0.08f,
                0f, 0f, 0f, Vector3.zero, 0f, 96f, quality, default);

            // Showcase-specific lighting angles matched to Art03ShowcasePreview camera quadrant (-X, -Z):
            // Morning: warm golden dawn key from upper-left (-X, -Z -> illuminates mill facade, waterwheel & villager!)
            // Evening: cool twilight rim & distant sunset glow behind the arched bridge (+X, +Z)
            if (sun)
                sun.transform.rotation = evening ? Quaternion.Euler(20f, 202f, 0f) : Quaternion.Euler(28f, 45f, 0f);

            Shader.SetGlobalVector("_Season", season);
            Shader.SetGlobalVector("_Weather", weather);
            Shader.SetGlobalFloat("_Motion", motion);
            Shader.SetGlobalFloat("_Art03Wetness", wet);
            Shader.SetGlobalVector("_WindDir", new Vector4(0.84f, 0.54f, evening ? 0.38f : 0.24f, motion));

            System.Array.Clear(ShowcasePools, 0, ShowcasePools.Length);
            System.Array.Clear(ShowcaseColors, 0, ShowcaseColors.Length);
            int count = 0;
            if (pools != null)
            {
                int limit = Mathf.Min(pools.Length, Atmosphere.MaxPools);
                for (int i = 0; i < limit; i++)
                {
                    if (pools[i].w <= 0.001f)
                        continue;
                    ShowcasePools[count] = pools[i];
                    float flicker = 0.94f + 0.06f * Mathf.Sin(motion * 6.5f + count * 2.1f);
                    // Balanced warm honey-amber lantern pools (rich evening contrast without cream plaster blowout!)
                    ShowcaseColors[count] = new Vector4(1.0f, 0.54f, 0.15f, (evening ? 1.62f : 0.42f) * flicker);
                    count++;
                }
            }
            Shader.SetGlobalVectorArray("_Pools", ShowcasePools);
            Shader.SetGlobalVectorArray("_PoolColors", ShowcaseColors);
            Shader.SetGlobalFloat("_PoolCount", count);
        }
    }
}
