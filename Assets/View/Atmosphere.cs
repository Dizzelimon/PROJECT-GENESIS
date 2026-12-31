using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    public sealed class Atmosphere : IDisposable
    {
        public const int MaxPools = 16;

        struct LightCandidate
        {
            public Vector4 posRadius;
            public Vector4 colorIntensity;
            public float distSq;
        }

        readonly World world;
        readonly WorldView view;
        readonly Mesh mist, sparks, drops, flakes, splash;
        readonly Matrix4x4[] poses = new Matrix4x4[512];
        readonly Vector4[] pools = new Vector4[MaxPools];
        readonly Vector4[] poolColors = new Vector4[MaxPools];
        readonly LightCandidate[] candidates = new LightCandidate[128];

        Vector4 season, sky;
        bool initialized;
        float time;
        float wetness;

        public float Rain => sky.x;
        public float Snow => sky.y;
        public float Fog => sky.z;
        public float Cloud => sky.w;
        public float Wetness => wetness;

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
            mist = Cube(0xd4dae0, 0, Voxels.MatDefault);
            sparks = Cube(0xffa430, Voxels.Flame, Voxels.MatDefault);
            drops = Cube(0xcde3f5, 0, Voxels.MatGlass);
            flakes = Cube(0xf2f7fc, 0, Voxels.MatDefault);

            // Thin hollow splash ring mesh (4 slim quads around perimeter) for raindrop hits on ground.
            var ring = new Voxels { surface = 0, mat = Voxels.MatGlass };
            const int ringCol = 0xdbeeff;
            ring.Top(-0.5f, 0.02f, -0.5f, 1.0f, 0.14f, ringCol);
            ring.Top(-0.5f, 0.02f, 0.36f, 1.0f, 0.14f, ringCol);
            ring.Top(-0.5f, 0.02f, -0.36f, 0.14f, 0.72f, ringCol);
            ring.Top(0.36f, 0.02f, -0.36f, 0.14f, 0.72f, ringCol);
            splash = Geometry.Upload(ring);
        }

        void Draw(Mesh mesh, int count)
        {
            if (count > 0 && mesh)
                Graphics.DrawMeshInstanced(mesh, 0, view.solid, poses, count, null, ShadowCastingMode.Off, false);
        }

        public void Frame(PresentationFrame frame, Tile tile, Vector3 focus, float dt, int quality)
        {
            // Strictly freeze simulation/weather animation when paused or in photo mode (dt == 0).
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

            Vector4 nextSky = new Vector4(rain, snow ? a : 0f, fog, a);
            sky = f > 0f ? Vector4.Lerp(sky, nextSky, f) : sky;

            // Ground wetness builds fast during rain/storm and dries gently afterward (post-rain evening sheen!).
            if (f >= 1f)
            {
                wetness = rain > 0.05f ? Mathf.Clamp01(0.45f + rain * 0.55f) : 0f;
            }
            else if (dt > 0f)
            {
                float targetWet = rain > 0.05f ? Mathf.Clamp01(0.42f + rain * 0.58f) : 0f;
                float rate = targetWet > wetness ? 0.55f : 0.08f;
                wetness = Mathf.MoveTowards(wetness, targetWet, dt * rate);
            }

            // Unified wind vector shared across foliage, crops, banners, smoke plumes & precipitation slant.
            float windAngle = 0.58f + Mathf.Sin(time * 0.09f) * 0.26f + Mathf.Cos(time * 0.04f) * 0.14f;
            float gustBase = storm ? 0.85f : rain > 0.1f ? 0.52f : snow ? 0.38f : fog > 0.2f ? 0.14f : 0.24f;
            float gustWave = gustBase + (storm ? 0.35f : 0.12f) * (0.5f + 0.5f * Mathf.Sin(time * 1.15f));
            Vector2 windXZ = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));

            Shader.SetGlobalVector("_Season", season);
            Shader.SetGlobalVector("_Weather", sky);
            Shader.SetGlobalFloat("_Motion", time);
            Shader.SetGlobalFloat("_Art03Wetness", wetness);
            Shader.SetGlobalVector("_WindDir", new Vector4(windXZ.x, windXZ.y, gustWave, time));

            // Collect & prioritize up to 16 closest warm light pools (relative to view.origin -> origin-shift invariant!).
            int candCount = 0;
            int smoke = 0;
            Vector3 hearthFirePos = Vector3.zero;
            bool hasHearth = false;

            var center = view.Local(world.center.x, world.center.z, 0);
            if ((center - focus).sqrMagnitude < 165f * 165f)
            {
                foreach (var h in world.houses)
                {
                    bool fire = h.kind == Structure.Hearth;
                    if (!fire && h.kind != Structure.Home && h.kind != Structure.Depot)
                        continue;

                    var point = view.Local(h.at.x + 0.5, h.at.z + 0.5, view.Height(h.at));
                    float distSq = (point - focus).sqrMagnitude;

                    if (candCount < candidates.Length)
                    {
                        Vector3 lamp = point + (fire ? new Vector3(0f, 0.92f, 0f) : new Vector3(-0.54f, 1.56f, -1.70f));
                        float flicker = fire
                            ? 0.88f + 0.12f * Mathf.Sin(time * 10.5f + h.id * 1.7f)
                            : 0.94f + 0.06f * Mathf.Sin(time * 5.8f + h.id * 2.3f);
                        candidates[candCount++] = new LightCandidate
                        {
                            posRadius = new Vector4(lamp.x, lamp.y, lamp.z, fire ? 6.5f : (h.kind == Structure.Depot ? 5.2f : 4.2f)),
                            colorIntensity = fire
                                ? new Vector4(1.0f, 0.44f, 0.10f, 2.75f * flicker)
                                : new Vector4(1.0f, 0.62f, 0.19f, (h.kind == Structure.Depot ? 2.35f : 1.95f) * flicker),
                            distSq = fire ? distSq * 0.45f : distSq // Hearth stays high priority
                        };
                    }

                    // Secondary warm window light spill on Medium/High quality for close houses
                    if (!fire && quality >= 1 && distSq < 45f * 45f && candCount < candidates.Length)
                    {
                        Vector3 win = point + new Vector3(0.84f, 1.15f, -1.52f);
                        float wf = 0.95f + 0.05f * Mathf.Sin(time * 4.2f + h.id * 3.1f);
                        candidates[candCount++] = new LightCandidate
                        {
                            posRadius = new Vector4(win.x, win.y, win.z, 3.2f),
                            colorIntensity = new Vector4(1.0f, 0.56f, 0.15f, 1.35f * wf),
                            distSq = distSq + 36f // Prioritize primary door lanterns first
                        };
                    }

                    if (fire && !hasHearth)
                    {
                        hasHearth = true;
                        hearthFirePos = point + Vector3.up * 0.95f;
                    }

                    // Chimney & hearth smoke plumes driven by unified _WindDir
                    if (h.kind == Structure.Depot || (quality == 0 && !fire))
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

            // Select up to budget closest lights without heap allocations (simple partial selection sort).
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

            Draw(mist, smoke);

            // Hearth rising embers/sparks synced to wind
            if (hasHearth)
            {
                int sparkCount = quality == 0 ? 8 : 14;
                for (int i = 0; i < sparkCount; i++)
                {
                    float t = Mathf.Repeat(time * 0.72f + i / (float)sparkCount, 1f);
                    float drift = gustWave * 0.55f * t * t;
                    Vector3 p = hearthFirePos + new Vector3(
                        0.28f * Mathf.Cos(i * 4.7f + time * 1.3f) + windXZ.x * drift,
                        t * 1.65f,
                        0.30f * Mathf.Sin(i * 4.7f + time * 1.1f) + windXZ.y * drift);
                    poses[i] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * (0.048f * (1f - t * 0.85f)));
                }
                Draw(sparks, sparkCount);
            }

            // Localized rain streaks around camera (slanted along unified wind!)
            var eye = view.eye;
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
                        float gy = view.Height(new Cell(wx, wz)) + 0.025f;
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

            // Localized drifting snowflakes around camera
            if (sky.y > 0.02f)
            {
                int snowCount = Mathf.Min(poses.Length, (int)(sky.y * (120 + quality * 150)));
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
        }

        public void Dispose()
        {
            if (mist) UnityEngine.Object.Destroy(mist);
            if (sparks) UnityEngine.Object.Destroy(sparks);
            if (drops) UnityEngine.Object.Destroy(drops);
            if (flakes) UnityEngine.Object.Destroy(flakes);
            if (splash) UnityEngine.Object.Destroy(splash);
        }
    }
}
