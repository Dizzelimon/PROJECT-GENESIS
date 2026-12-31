using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    public sealed class Atmosphere : IDisposable
    {
        public const int MaxPools = 16;
        const byte BrushSurfaceTag = 13;

        struct LightCandidate
        {
            public Vector4 posRadius;
            public Vector4 colorIntensity;
            public float distSq;
        }

        readonly World world;
        readonly WorldView view;
        readonly Mesh mist, darkSmoke, sparks, drops, flakes, splash, ashFlake, dustMote;
        readonly Mesh brushRain, brushFire, brushPlant, brushTerrain, brushHeal;
        readonly Matrix4x4[] poses = new Matrix4x4[512];
        readonly Matrix4x4[] smokePoses = new Matrix4x4[512];
        readonly Matrix4x4[] emberPoses = new Matrix4x4[256];
        readonly Vector4[] pools = new Vector4[MaxPools];
        readonly Vector4[] poolColors = new Vector4[MaxPools];
        readonly LightCandidate[] candidates = new LightCandidate[128];

        Vector4 season, sky;
        bool initialized;
        float time;
        float wetness;
        float drought;
        float frost;
        float flood;
        float ash;

        // Nature God-mode target brush preview state (zero heap allocation, instanced rendering).
        Cell brushCenter;
        int brushRadius;
        string brushKey = "";
        bool brushActive;

        public float Rain => sky.x;
        public float Snow => sky.y;
        public float Fog => sky.z;
        public float Cloud => sky.w;
        public float Wetness => wetness;
        public float Drought => drought;
        public float Frost => frost;
        public float Ash => ash;

        public Atmosphere(World w, WorldView view)
        {
            world = w;
            this.view = view;
            Mesh Cube(int tint, byte surface, byte mat = 0)
            {
                var m = new Voxels { surface = surface, mat = mat };
                m.Box(0, 0, 0, 1, 1, 1, tint);
                return Geometry.Upload(m);
            }
            Mesh BrushTile(int tint)
            {
                // Stepped voxel perimeter curb + inner corner highlight (self-luminous tag=13 in Clay.shader).
                var m = new Voxels { surface = BrushSurfaceTag, mat = Voxels.MatDefault };
                int bright = Voxels.Dye(tint, 1.15f);
                m.Box(0f, 0f, -0.43f, 0.94f, 0.12f, 0.12f, tint);
                m.Box(0f, 0f, 0.43f, 0.94f, 0.12f, 0.12f, tint);
                m.Box(-0.43f, 0f, 0f, 0.12f, 0.12f, 0.76f, tint);
                m.Box(0.43f, 0f, 0f, 0.12f, 0.12f, 0.76f, tint);
                // Stepped corner pegs for crisp voxel silhouette readability from high zoom.
                m.Box(-0.43f, 0.12f, -0.43f, 0.15f, 0.10f, 0.15f, bright);
                m.Box(0.43f, 0.12f, -0.43f, 0.15f, 0.10f, 0.15f, bright);
                m.Box(-0.43f, 0.12f, 0.43f, 0.15f, 0.10f, 0.15f, bright);
                m.Box(0.43f, 0.12f, 0.43f, 0.15f, 0.10f, 0.15f, bright);
                return Geometry.Upload(m);
            }

            mist = Cube(0xd4dae0, 0, Voxels.MatDefault);
            darkSmoke = Cube(0x302c2e, 0, Voxels.MatDefault);
            sparks = Cube(0xffa430, Voxels.Flame, Voxels.MatDefault);
            drops = Cube(0xcde3f5, 0, Voxels.MatGlass);
            flakes = Cube(0xf2f7fc, 0, Voxels.MatDefault);
            ashFlake = Cube(0x524c4d, 0, Voxels.MatDefault);
            dustMote = Cube(0xe2c788, 0, Voxels.MatDefault);

            brushRain = BrushTile(0x38d8ff);
            brushFire = BrushTile(0xff7b24);
            brushPlant = BrushTile(0x44df6c);
            brushTerrain = BrushTile(0xf5c84c);
            brushHeal = BrushTile(0x6af2c8);

            // Thin hollow splash ring mesh (4 slim quads around perimeter) for raindrop hits on ground.
            var ring = new Voxels { surface = 0, mat = Voxels.MatGlass };
            const int ringCol = 0xdbeeff;
            ring.Top(-0.5f, 0.02f, -0.5f, 1.0f, 0.14f, ringCol);
            ring.Top(-0.5f, 0.02f, 0.36f, 1.0f, 0.14f, ringCol);
            ring.Top(-0.5f, 0.02f, -0.36f, 1.0f, 0.72f, ringCol);
            ring.Top(0.36f, 0.02f, -0.36f, 1.0f, 0.72f, ringCol);
            splash = Geometry.Upload(ring);
        }

        public void SetBrushPreview041(Cell center, int radius, string key, bool active)
        {
            brushCenter = center;
            brushRadius = Mathf.Clamp(radius, 0, 5);
            brushKey = key ?? "";
            brushActive = active && radius >= 0;
        }

        void Draw(Mesh mesh, Matrix4x4[] buffer, int count)
        {
            if (count > 0 && mesh)
                Graphics.DrawMeshInstanced(mesh, 0, view.solid, buffer, count, null, ShadowCastingMode.Off, false);
        }

        void Draw(Mesh mesh, int count) => Draw(mesh, poses, count);

        public void Frame(PresentationFrame frame, Tile tile, Vector3 focus, float dt, int quality)
        {
            // Strictly freeze simulation/weather/hazard animation when paused or in photo mode (dt == 0).
            if (dt > 0f)
                time += dt;

            float f = initialized ? (dt > 0f ? 1f - Mathf.Exp(-dt * 1.7f) : 0f) : 1f;
            initialized = true;

            Vector4 nextSeason = Vector4.zero;
            nextSeason[Mathf.Clamp(frame.season, 0, 3)] = 1f;
            season = f > 0f ? Vector4.Lerp(season, nextSeason, f) : season;

            float a = Mathf.Clamp01(frame.intensity);
            bool dry = tile.biome == Habitat.Dune || tile.biome == Habitat.Savannah;
            bool storm = frame.weatherKey == "Storm";
            bool snow = frame.weatherKey == "Snow" || storm && (tile.biome == Habitat.Snow || frame.season == 3);
            float rain = !snow && (storm || frame.weatherKey == "Rain") ? a * (dry ? 0.45f : 1f) : 0f;
            float fog = frame.weatherKey == "Fog" ? a : storm ? a * 0.72f : a * 0.22f;

            // Evaluate live 0.4.1 Nature hazards near focus (zero allocations, origin-shift safe).
            float targetDrought = 0f, targetFrost = 0f, targetFlood = 0f, targetAsh = 0f;
            int candCount = 0;
            int smoke = 0;
            int darkSmokeCount = 0;
            int emberCount = 0;

            // Unified wind vector shared across foliage, crops, banners, chimney smoke, hazard plumes & precipitation slant.
            float windAngle = 0.58f + Mathf.Sin(time * 0.09f) * 0.26f + Mathf.Cos(time * 0.04f) * 0.14f;
            float gustBase = storm ? 0.85f : rain > 0.1f ? 0.52f : snow ? 0.38f : fog > 0.2f ? 0.14f : 0.24f;
            float gustWave = gustBase + (storm ? 0.35f : 0.12f) * (0.5f + 0.5f * Mathf.Sin(time * 1.15f));
            Vector2 windXZ = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));

            var n04 = world.nature04;
            if (n04 != null)
            {
                if (n04.dry > 15)
                    targetDrought = Mathf.Max(targetDrought, Mathf.Clamp01((n04.dry - 15f) / 30f) * 0.45f);

                int hazCount = n04.hazards.Count;
                for (int i = 0; i < hazCount; i++)
                {
                    var h = n04.hazards[i];
                    if (h.end != 0)
                        continue;

                    Vector3 hPos = view.Local(h.at.x + 0.5, h.at.z + 0.5, view.Height(h.at));
                    float distSq = (hPos - focus).sqrMagnitude;
                    if (distSq > 165f * 165f)
                        continue;

                    float dist = Mathf.Sqrt(distSq);
                    float prox = 1f - Mathf.Clamp01((dist - 22f) / 135f);
                    float str = Mathf.Clamp01(h.strength / 850f);
                    float wFactor = prox * (0.45f + 0.55f * str);

                    if (h.kind == "drought")
                    {
                        targetDrought = Mathf.Max(targetDrought, wFactor);
                    }
                    else if (h.kind == "frost")
                    {
                        targetFrost = Mathf.Max(targetFrost, wFactor);
                    }
                    else if (h.kind == "flood")
                    {
                        targetFlood = Mathf.Max(targetFlood, wFactor);
                    }
                    else if (h.kind == "fire" || h.kind == "eruption")
                    {
                        bool erupt = h.kind == "eruption";
                        targetAsh = Mathf.Max(targetAsh, wFactor * (erupt ? 1.0f : 0.82f));
                        EmitFireHazardCell(h.at, h.id * 13, str, erupt, focus, windXZ, gustWave, quality,
                            ref candCount, ref darkSmokeCount, ref emberCount);

                        int frontLimit = Mathf.Min(h.front.Count, quality == 0 ? 4 : quality == 1 ? 8 : 12);
                        for (int fi = 0; fi < frontLimit; fi++)
                        {
                            var fc = h.front[fi];
                            if (fc.Equals(h.at))
                                continue;
                            EmitFireHazardCell(fc, h.id * 31 + fi * 7, str * 0.85f, erupt, focus, windXZ, gustWave, quality,
                                ref candCount, ref darkSmokeCount, ref emberCount);
                        }
                    }
                }

                // Active burning & smoldering ash cells in sparse Nature04 land overlay near camera.
                int landCount = n04.land.Count;
                int burnPicks = 0;
                int burnLimit = quality == 0 ? 4 : quality == 1 ? 8 : 14;
                for (int i = 0; i < landCount; i++)
                {
                    var g = n04.land[i];
                    if (g.burn <= 0 && g.ash < 20 && g.water <= 0)
                        continue;

                    Vector3 gp = view.Local(g.at.x + 0.5, g.at.z + 0.5, view.Height(g.at));
                    float distSq = (gp - focus).sqrMagnitude;
                    if (distSq > 95f * 95f)
                        continue;

                    if (g.burn > 0 && burnPicks < burnLimit)
                    {
                        burnPicks++;
                        float bStr = Mathf.Clamp01(g.burn / 75f);
                        targetAsh = Mathf.Max(targetAsh, (1f - Mathf.Sqrt(distSq) / 95f) * 0.65f);
                        EmitFireHazardCell(g.at, (g.at.x * 73 ^ g.at.z * 19), bStr, false, focus, windXZ, gustWave, quality,
                            ref candCount, ref darkSmokeCount, ref emberCount);
                    }
                    else if (g.ash >= 20)
                    {
                        targetAsh = Mathf.Max(targetAsh, (1f - Mathf.Sqrt(distSq) / 95f) * 0.35f);
                    }
                    if (g.water > 0)
                    {
                        targetFlood = Mathf.Max(targetFlood, (1f - Mathf.Sqrt(distSq) / 95f) * 0.72f);
                    }
                }
            }

            if (f >= 1f)
            {
                drought = targetDrought;
                frost = targetFrost;
                flood = targetFlood;
                ash = targetAsh;
            }
            else if (dt > 0f)
            {
                float hf = 1f - Mathf.Exp(-dt * 1.4f);
                drought = Mathf.Lerp(drought, targetDrought, hf);
                frost = Mathf.Lerp(frost, targetFrost, hf);
                flood = Mathf.Lerp(flood, targetFlood, hf);
                ash = Mathf.Lerp(ash, targetAsh, hf);
            }

            float visualSnow = Mathf.Clamp01(Mathf.Max(snow ? a : 0f, frost * 0.65f));
            Vector4 nextSky = new Vector4(rain, visualSnow, fog, a);
            sky = f > 0f ? Vector4.Lerp(sky, nextSky, f) : sky;

            // Ground wetness builds during rain/storm/flood and dries faster under active drought.
            float targetWet = Mathf.Clamp01(Mathf.Max(
                rain > 0.05f ? 0.42f + rain * 0.58f : 0f,
                flood * 0.85f));
            if (drought > 0.25f && rain < 0.05f)
                targetWet = 0f;
            if (f >= 1f)
            {
                wetness = targetWet;
            }
            else if (dt > 0f)
            {
                float rate = targetWet > wetness ? 0.55f : (drought > 0.25f ? 0.24f : 0.08f);
                wetness = Mathf.MoveTowards(wetness, targetWet, dt * rate);
            }

            Shader.SetGlobalVector("_Season", season);
            Shader.SetGlobalVector("_Weather", sky);
            Shader.SetGlobalFloat("_Motion", time);
            Shader.SetGlobalFloat("_Art03Wetness", wetness);
            Shader.SetGlobalVector("_WindDir", new Vector4(windXZ.x, windXZ.y, gustWave, time));

            // Collect & prioritize up to 16 closest warm light pools across village buildings + active hazards.
            Vector3 hearthFirePos = Vector3.zero;
            bool hasHearth = false;

            var center = view.Local(world.center.x, world.center.z, 0);
            if ((center - focus).sqrMagnitude < 175f * 175f)
            {
                int houseCount = world.houses.Count;
                for (int i = 0; i < houseCount; i++)
                {
                    var h = world.houses[i];
                    if (h.kind == Structure.Field || h.kind == Structure.Well || h.kind == Structure.Site)
                        continue;
                    bool fire = h.kind == Structure.Hearth;
                    // Ruined buildings stay dark and cold until repaired!
                    if (!fire && h.integrity041 < 50)
                        continue;

                    var point = view.Local(h.at.x + 0.5, h.at.z + 0.5, view.Height(h.at));
                    float distSq = (point - focus).sqrMagnitude;

                    if (candCount < candidates.Length)
                    {
                        Vector3 lampOffset;
                        float rad;
                        float intensity;
                        if (fire)
                        {
                            lampOffset = new Vector3(0f, 0.92f, 0f);
                            rad = 6.5f;
                            intensity = 2.75f;
                        }
                        else if (h.kind == Structure.Watchtower)
                        {
                            lampOffset = new Vector3(0f, 3.55f, -0.70f);
                            rad = 6.0f;
                            intensity = 2.40f;
                        }
                        else if (h.kind == Structure.Hall)
                        {
                            lampOffset = new Vector3(0f, 2.15f, -1.75f);
                            rad = 5.8f;
                            intensity = 2.35f;
                        }
                        else if (h.kind == Structure.Depot || h.kind == Structure.Granary)
                        {
                            lampOffset = new Vector3(-0.54f, 1.60f, -1.72f);
                            rad = 5.2f;
                            intensity = 2.25f;
                        }
                        else if (h.kind == Structure.Bakery || h.kind == Structure.Workshop)
                        {
                            lampOffset = new Vector3(-0.45f, 1.45f, -1.65f);
                            rad = 4.9f;
                            intensity = 2.20f;
                        }
                        else
                        {
                            lampOffset = new Vector3(-0.54f, 1.56f, -1.70f);
                            rad = 4.2f;
                            intensity = 1.95f;
                        }

                        Vector3 lamp = point + lampOffset;
                        float flicker = fire
                            ? 0.88f + 0.12f * Mathf.Sin(time * 10.5f + h.id * 1.7f)
                            : 0.94f + 0.06f * Mathf.Sin(time * 5.8f + h.id * 2.3f);
                        candidates[candCount++] = new LightCandidate
                        {
                            posRadius = new Vector4(lamp.x, lamp.y, lamp.z, rad),
                            colorIntensity = fire
                                ? new Vector4(1.0f, 0.44f, 0.10f, intensity * flicker)
                                : (h.kind == Structure.Workshop || h.kind == Structure.Bakery)
                                    ? new Vector4(1.0f, 0.50f, 0.14f, intensity * flicker)
                                    : new Vector4(1.0f, 0.62f, 0.19f, intensity * flicker),
                            distSq = fire ? distSq * 0.45f : distSq
                        };
                    }

                    // Secondary warm window light spill on Medium/High quality for close houses
                    if (!fire && h.kind == Structure.Home && quality >= 1 && distSq < 45f * 45f && candCount < candidates.Length)
                    {
                        Vector3 win = point + new Vector3(0.84f, 1.15f, -1.52f);
                        float wf = 0.95f + 0.05f * Mathf.Sin(time * 4.2f + h.id * 3.1f);
                        candidates[candCount++] = new LightCandidate
                        {
                            posRadius = new Vector4(win.x, win.y, win.z, 3.2f),
                            colorIntensity = new Vector4(1.0f, 0.56f, 0.15f, 1.35f * wf),
                            distSq = distSq + 36f
                        };
                    }

                    if (fire && !hasHearth)
                    {
                        hasHearth = true;
                        hearthFirePos = point + Vector3.up * 0.95f;
                    }

                    // Chimney & hearth smoke plumes driven by unified _WindDir
                    bool hasChimney = fire || h.kind == Structure.Home || h.kind == Structure.Bakery ||
                                      h.kind == Structure.Workshop || h.kind == Structure.Hall;
                    if (!hasChimney || (quality == 0 && !fire))
                        continue;
                    int puffs = quality == 2 ? 6 : 4;
                    var chimney = point + (fire ? Vector3.up * 0.95f : new Vector3(0.83f, Models.Eaves(h, world.seed) + 1.72f, 0.52f));
                    for (int j = 0; j < puffs && smoke < poses.Length; j++)
                    {
                        float t = Mathf.Repeat(time * 0.28f + j / (float)puffs + h.id * 0.37f, 1f);
                        float drift = (0.75f + 1.45f * gustWave) * t * t;
                        float swirl = Mathf.Sin(time * 1.4f + h.id + t * 5.2f) * 0.14f;
                        var p = chimney + new Vector3(
                            windXZ.x * drift - windXZ.y * swirl,
                            (fire ? 2.15f : 2.65f) * t,
                            windXZ.y * drift + windXZ.x * swirl);
                        float scale = (0.06f + 0.23f * Mathf.Sin(t * Mathf.PI)) * (fire ? 0.92f : 1.0f);
                        poses[smoke++] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * scale);
                    }
                }
            }

            // Select up to budget closest lights without heap allocations (partial selection sort).
            int budget = quality == 0 ? 6 : quality == 1 ? 10 : MaxPools;
            int selected = Mathf.Min(budget, candCount);
            for (int i = 0; i < selected; i++)
            {
                int best = i;
                for (int j = i + 1; j < candCount; j++)
                {
                    if (candidates[j].distSq < candidates[best].distSq)
                        best = j;
                }
                if (best != i)
                {
                    var tmp = candidates[i];
                    candidates[i] = candidates[best];
                    candidates[best] = tmp;
                }
            }

            Array.Clear(pools, 0, pools.Length);
            Array.Clear(poolColors, 0, poolColors.Length);
            for (int i = 0; i < selected; i++)
            {
                pools[i] = candidates[i].posRadius;
                poolColors[i] = candidates[i].colorIntensity;
            }
            Shader.SetGlobalVectorArray("_Pools", pools);
            Shader.SetGlobalVectorArray("_PoolColors", poolColors);
            Shader.SetGlobalFloat("_PoolCount", selected);

            // Render village chimney smoke + live hazard dark smoke plumes
            Draw(mist, smoke);
            Draw(darkSmoke, smokePoses, darkSmokeCount);

            // Combine hearth sparks & live fire-hazard rising embers
            if (hasHearth)
            {
                int sparkCount = quality == 0 ? 8 : 14;
                for (int i = 0; i < sparkCount && emberCount < emberPoses.Length; i++)
                {
                    float t = Mathf.Repeat(time * 0.72f + i / (float)sparkCount, 1f);
                    float drift = gustWave * 0.55f * t * t;
                    Vector3 p = hearthFirePos + new Vector3(
                        0.28f * Mathf.Cos(i * 4.7f + time * 1.3f) + windXZ.x * drift,
                        t * 1.65f,
                        0.30f * Mathf.Sin(i * 4.7f + time * 1.1f) + windXZ.y * drift);
                    emberPoses[emberCount++] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * (0.048f * (1f - t * 0.85f)));
                }
            }
            Draw(sparks, emberPoses, emberCount);

            var eye = view.eye;
            // Localized rain streaks around camera (slanted along unified wind!)
            if (sky.x > 0.02f)
            {
                int rainCount = Mathf.Min(poses.Length, (int)(sky.x * (140 + quality * 170)));
                Quaternion rainRot = Quaternion.FromToRotation(Vector3.down,
                    new Vector3(windXZ.x * gustWave * 0.34f, -1f, windXZ.y * gustWave * 0.34f).normalized);
                Vector3 anchor = eye.transform.position + eye.transform.forward * 11f;
                for (int i = 0; i < rainCount; i++)
                {
                    float dx = Mathf.Repeat(i * 17.12f + time * windXZ.x * (2.6f + 3.0f * gustWave), 30f) - 15f;
                    float dz = Mathf.Repeat(i * 7.119f + time * windXZ.y * (2.6f + 3.0f * gustWave), 30f) - 15f;
                    float dy = Mathf.Repeat(i * 3.17f - time * (13.5f + 4.5f * gustWave), 20f) - 10f;
                    poses[i] = Matrix4x4.TRS(anchor + new Vector3(dx, dy, dz), rainRot, new Vector3(0.013f, 0.34f, 0.013f));
                }
                Draw(drops, rainCount);

                // Expanding raindrop ground splash rings around camera focus (Medium/High quality)
                if (quality >= 1)
                {
                    int splashCount = Mathf.Min(96, (int)(sky.x * (quality == 2 ? 72 : 36)));
                    int drawn = 0;
                    for (int i = 0; i < splashCount; i++)
                    {
                        float life = Mathf.Repeat(time * 2.1f + i * 0.371f, 1f);
                        float ox = (Mathf.Repeat(i * 13.37f + Mathf.Floor(time * 2.1f + i * 0.371f) * 3.7f, 18f) - 9f);
                        float oz = (Mathf.Repeat(i * 29.13f + Mathf.Floor(time * 2.1f + i * 0.371f) * 5.3f, 18f) - 9f);
                        int wx = view.origin.x + Mathf.FloorToInt(focus.x + ox);
                        int wz = view.origin.z + Mathf.FloorToInt(focus.z + oz);
                        float gy = view.SurfaceHeight(new Cell(wx, wz)) + 0.025f;
                        float rad = 0.06f + life * 0.24f;
                        float hScale = Mathf.Max(0.002f, 0.012f * (1f - life));
                        poses[drawn++] = Matrix4x4.TRS(
                            new Vector3(focus.x + ox, gy, focus.z + oz),
                            Quaternion.identity,
                            new Vector3(rad, hScale, rad));
                    }
                    Draw(splash, drawn);
                }
            }

            // Localized drifting snowflakes & crisp frost ice crystals around camera
            float flakeStrength = Mathf.Clamp01(Mathf.Max(sky.y, frost * 0.72f));
            if (flakeStrength > 0.02f)
            {
                int snowCount = Mathf.Min(poses.Length, (int)(flakeStrength * (120 + quality * 150)));
                Vector3 anchor = eye.transform.position + eye.transform.forward * 12f;
                for (int i = 0; i < snowCount; i++)
                {
                    float flutter = Mathf.Sin(time * 2.1f + i * 1.7f) * 0.45f;
                    float dx = Mathf.Repeat(i * 17.12f + time * (windXZ.x * (0.9f + 1.4f * gustWave)) + flutter, 32f) - 16f;
                    float dz = Mathf.Repeat(i * 7.119f + time * (windXZ.y * (0.9f + 1.4f * gustWave)) - flutter * 0.7f, 32f) - 16f;
                    float dy = Mathf.Repeat(i * 3.17f - time * (1.45f + 0.65f * gustWave), 22f) - 11f;
                    poses[i] = Matrix4x4.TRS(anchor + new Vector3(dx, dy, dz), Quaternion.identity, Vector3.one * 0.048f);
                }
                Draw(flakes, snowCount);
            }

            // Falling ash flakes during active fire / volcanic eruption hazards
            if (ash > 0.03f)
            {
                int ashCount = Mathf.Min(poses.Length, (int)(ash * (70 + quality * 95)));
                Vector3 anchor = eye.transform.position + eye.transform.forward * 12f;
                for (int i = 0; i < ashCount; i++)
                {
                    float flutter = Mathf.Sin(time * 1.8f + i * 2.3f) * 0.55f;
                    float dx = Mathf.Repeat(i * 19.31f + time * (windXZ.x * (1.2f + 1.6f * gustWave)) + flutter, 30f) - 15f;
                    float dz = Mathf.Repeat(i * 11.47f + time * (windXZ.y * (1.2f + 1.6f * gustWave)) - flutter * 0.6f, 30f) - 15f;
                    float dy = Mathf.Repeat(i * 4.13f - time * (0.95f + 0.45f * gustWave), 20f) - 10f;
                    poses[i] = Matrix4x4.TRS(anchor + new Vector3(dx, dy, dz), Quaternion.identity, new Vector3(0.055f, 0.018f, 0.042f));
                }
                Draw(ashFlake, ashCount);
            }

            // Subtle dry golden dust motes floating through parched drought air
            if (drought > 0.08f && sky.x < 0.05f)
            {
                int dustCount = Mathf.Min(poses.Length, (int)(drought * (48 + quality * 56)));
                Vector3 anchor = eye.transform.position + eye.transform.forward * 11f;
                for (int i = 0; i < dustCount; i++)
                {
                    float drift = Mathf.Sin(time * 0.9f + i * 1.9f) * 0.6f;
                    float dx = Mathf.Repeat(i * 13.71f + time * (windXZ.x * (1.5f + gustWave)) + drift, 28f) - 14f;
                    float dz = Mathf.Repeat(i * 9.23f + time * (windXZ.y * (1.5f + gustWave)), 28f) - 14f;
                    float dy = Mathf.Repeat(i * 5.09f + Mathf.Sin(time * 0.6f + i) * 0.8f, 14f) - 7f;
                    poses[i] = Matrix4x4.TRS(anchor + new Vector3(dx, dy, dz), Quaternion.identity, Vector3.one * 0.032f);
                }
                Draw(dustMote, dustCount);
            }

            // Nature God-mode stepped voxel target brush ring (0 extra GameObjects, terrain-conforming!)
            if (brushActive)
                DrawBrushPreview();
        }

        void EmitFireHazardCell(Cell at, int seed, float strength, bool eruption, Vector3 focus,
            Vector2 windXZ, float gustWave, int quality,
            ref int candCount, ref int darkSmokeCount, ref int emberCount)
        {
            Vector3 p = view.Local(at.x + 0.5, at.z + 0.5, view.Height(at));
            float distSq = (p - focus).sqrMagnitude;
            if (distSq > 145f * 145f)
                return;

            // Warm flickering firelight pool on surrounding buildings/terrain
            if (candCount < candidates.Length)
            {
                float flicker = 0.84f + 0.16f * Mathf.Sin(time * 12.2f + seed * 1.3f);
                float rad = (eruption ? 9.5f : 6.8f) * (0.75f + 0.35f * strength);
                candidates[candCount++] = new LightCandidate
                {
                    posRadius = new Vector4(p.x, p.y + 1.15f, p.z, rad),
                    colorIntensity = new Vector4(1.0f, eruption ? 0.32f : 0.38f, 0.07f, (eruption ? 3.2f : 2.55f) * flicker),
                    distSq = distSq * 0.35f // Active fire glow gets high lighting priority
                };
            }

            // Dark rising smoke column synced to unified wind
            int puffs = quality == 0 ? 3 : quality == 1 ? 5 : 7;
            float riseH = eruption ? 5.6f : 3.8f;
            for (int j = 0; j < puffs && darkSmokeCount < smokePoses.Length; j++)
            {
                float t = Mathf.Repeat(time * 0.34f + j / (float)puffs + seed * 0.173f, 1f);
                float drift = (1.1f + 2.1f * gustWave) * t * t;
                float swirl = Mathf.Sin(time * 1.8f + seed + t * 6.0f) * 0.24f;
                Vector3 sp = p + new Vector3(
                    windXZ.x * drift - windXZ.y * swirl,
                    0.45f + riseH * t,
                    windXZ.y * drift + windXZ.x * swirl);
                float sc = (0.14f + (eruption ? 0.56f : 0.38f) * Mathf.Sin(t * Mathf.PI)) * (0.7f + 0.4f * strength);
                smokePoses[darkSmokeCount++] = Matrix4x4.TRS(sp, Quaternion.identity, Vector3.one * sc);
            }

            // Glowing embers shooting upward from burning front
            int embers = quality == 0 ? 2 : quality == 1 ? 4 : 6;
            for (int j = 0; j < embers && emberCount < emberPoses.Length; j++)
            {
                float t = Mathf.Repeat(time * 0.85f + j / (float)embers + seed * 0.29f, 1f);
                float drift = (0.7f + 1.4f * gustWave) * t * t;
                Vector3 ep = p + new Vector3(
                    0.42f * Mathf.Cos(seed + j * 3.7f + time * 1.7f) + windXZ.x * drift,
                    0.35f + (eruption ? 3.2f : 2.1f) * t,
                    0.42f * Mathf.Sin(seed + j * 3.7f + time * 1.5f) + windXZ.y * drift);
                emberPoses[emberCount++] = Matrix4x4.TRS(ep, Quaternion.identity, Vector3.one * (0.065f * (1f - t * 0.8f)));
            }
        }

        void DrawBrushPreview()
        {
            Mesh mesh = brushKey == "rain" ? brushRain
                : brushKey == "fire" ? brushFire
                : brushKey == "plant" ? brushPlant
                : brushKey == "heal" ? brushHeal
                : brushTerrain;
            int r = brushKey == "heal" ? 0 : brushRadius;
            int r2 = r * r;
            int count = 0;
            float hover = 0.08f + 0.025f * Mathf.Sin(time * 4.5f);

            for (int dx = -r; dx <= r && count < poses.Length; dx++)
            {
                for (int dz = -r; dz <= r && count < poses.Length; dz++)
                {
                    if (dx * dx + dz * dz > r2)
                        continue;
                    bool isCenter = dx == 0 && dz == 0;
                    bool isEdge = r == 0 ||
                        ((dx + 1) * (dx + 1) + dz * dz > r2) ||
                        ((dx - 1) * (dx - 1) + dz * dz > r2) ||
                        (dx * dx + (dz + 1) * (dz + 1) > r2) ||
                        (dx * dx + (dz - 1) * (dz - 1) > r2);
                    if (!isEdge && !isCenter)
                        continue;

                    Cell c = brushCenter.Offset(dx, dz);
                    Vector3 pos = view.Local(c.x + 0.5, c.z + 0.5, view.SurfaceHeight(c) + hover);
                    Vector3 scale = isCenter && r > 0 ? new Vector3(0.56f, 1.35f, 0.56f) : Vector3.one;
                    poses[count++] = Matrix4x4.TRS(pos, Quaternion.identity, scale);
                }
            }
            Draw(mesh, count);
        }

        public void Dispose()
        {
            if (mist) UnityEngine.Object.Destroy(mist);
            if (darkSmoke) UnityEngine.Object.Destroy(darkSmoke);
            if (sparks) UnityEngine.Object.Destroy(sparks);
            if (drops) UnityEngine.Object.Destroy(drops);
            if (flakes) UnityEngine.Object.Destroy(flakes);
            if (splash) UnityEngine.Object.Destroy(splash);
            if (ashFlake) UnityEngine.Object.Destroy(ashFlake);
            if (dustMote) UnityEngine.Object.Destroy(dustMote);
            if (brushRain) UnityEngine.Object.Destroy(brushRain);
            if (brushFire) UnityEngine.Object.Destroy(brushFire);
            if (brushPlant) UnityEngine.Object.Destroy(brushPlant);
            if (brushTerrain) UnityEngine.Object.Destroy(brushTerrain);
            if (brushHeal) UnityEngine.Object.Destroy(brushHeal);
        }
    }
}
