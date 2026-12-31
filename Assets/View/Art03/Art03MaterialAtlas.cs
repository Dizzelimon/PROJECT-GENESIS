using System;
using UnityEngine;

namespace Genesis
{
    // Reproducible procedural material texture arrays (Albedo sRGB + PBR/Relief Mask Linear)
    // matched 1-to-1 with Voxels.MatDefault (0) .. Voxels.MatGlass (15).
    // Uses Texture2DArray for 0.0% cross-slice mip bleed and native seamless Repeat wrapping.
    public sealed class Art03MaterialAtlas : IDisposable
    {
        public const int TileSize = 256;
        public const int SliceCount = 16;

        static readonly int PropAlbedo = Shader.PropertyToID("_Art03Albedo");
        static readonly int PropMask = Shader.PropertyToID("_Art03Mask");
        static readonly int PropReady = Shader.PropertyToID("_Art03AtlasReady");

        public Texture2DArray AlbedoArray { get; private set; }
        public Texture2DArray MaskArray { get; private set; }
        public bool IsBound => !disposed && AlbedoArray && MaskArray && Shader.GetGlobalFloat(PropReady) > 0.5f;
        bool disposed;

        public Art03MaterialAtlas()
        {
            AlbedoArray = new Texture2DArray(TileSize, TileSize, SliceCount, TextureFormat.RGBA32, true, false)
            {
                name = "Art03_MaterialAlbedoArray",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            MaskArray = new Texture2DArray(TileSize, TileSize, SliceCount, TextureFormat.RGBA32, true, true)
            {
                name = "Art03_MaterialMaskArray",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            var albedo = new Color32[TileSize * TileSize];
            var mask = new Color32[TileSize * TileSize];
            for (int slice = 0; slice < SliceCount; slice++)
            {
                GenerateSlice(slice, TileSize, albedo, mask);
                AlbedoArray.SetPixels32(albedo, slice, 0);
                MaskArray.SetPixels32(mask, slice, 0);
            }
            AlbedoArray.Apply(true, true);
            MaskArray.Apply(true, true);
        }

        public void Apply(Material target)
        {
            if (disposed || !AlbedoArray || !MaskArray)
                return;
            if (target)
            {
                target.SetTexture(PropAlbedo, AlbedoArray);
                target.SetTexture(PropMask, MaskArray);
            }
            Shader.SetGlobalTexture(PropAlbedo, AlbedoArray);
            Shader.SetGlobalTexture(PropMask, MaskArray);
            Shader.SetGlobalFloat(PropReady, 1f);
        }

        public void Bind(Material solidMat) => Apply(solidMat);

        public void Bind(Material solidMat, Material waterMat) => Apply(solidMat);

        public static Material CreateSolidMaterial(Art03MaterialAtlas atlas)
        {
            var template = Resources.Load<Material>("InstancedClay");
            var mat = template ? new Material(template) : new Material(Resources.Load<Shader>("Clay"));
            mat.enableInstancing = true;
            atlas?.Apply(mat);
            return mat;
        }

        public static Material CreateWaterMaterial()
        {
            return new Material(Resources.Load<Shader>("Stream"));
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            Shader.SetGlobalFloat(PropReady, 0f);
            if (AlbedoArray) UnityEngine.Object.Destroy(AlbedoArray);
            if (MaskArray) UnityEngine.Object.Destroy(MaskArray);
            AlbedoArray = null;
            MaskArray = null;
        }

        static uint Hash2(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ ((uint)x * 0x9e3779b9u) ^ ((uint)y * 0x85ebca6bu);
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }

        static float Hash01(int x, int y, int seed) => (Hash2(x, y, seed) & 0x00FFFFFFu) / 16777215f;

        static int WrapMod(int a, int period)
        {
            int r = a % period;
            return r < 0 ? r + period : r;
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        // Strictly tileable periodic value noise over [0,1)^2 with integer periods (px, py).
        static float PNoise(float u, float v, int px, int py, int seed)
        {
            float fx = u * px;
            float fy = v * py;
            int x0 = (int)Math.Floor(fx);
            int y0 = (int)Math.Floor(fy);
            float tx = Smooth(fx - x0);
            float ty = Smooth(fy - y0);
            int ix0 = WrapMod(x0, px);
            int ix1 = WrapMod(x0 + 1, px);
            int iy0 = WrapMod(y0, py);
            int iy1 = WrapMod(y0 + 1, py);
            float a = Hash01(ix0, iy0, seed);
            float b = Hash01(ix1, iy0, seed);
            float c = Hash01(ix0, iy1, seed);
            float d = Hash01(ix1, iy1, seed);
            return (a + (b - a) * tx) * (1f - ty) + (c + (d - c) * tx) * ty;
        }

        static float PFbm(float u, float v, int px, int py, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += PNoise(u, v, px << o, py << o, seed + o * 97) * amp;
                norm += amp;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float SmoothStep(float e0, float e1, float x)
        {
            float t = Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        // Convert linear detail value (centered around 1.0, scaled * 0.5) to sRGB byte.
        static byte DetailLinearToSrgbByte(float linearMult)
        {
            float lin = Clamp01(linearMult * 0.5f);
            float srgb = lin <= 0.0031308f ? lin * 12.92f : 1.055f * (float)Math.Pow(lin, 1.0 / 2.4) - 0.055f;
            return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(Clamp01(srgb) * 255f)));
        }

        static byte LinearByte(float x) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(Clamp01(x) * 255f)));

        // Deterministic procedural generator shared by runtime GPU arrays & offline verification sheets.
        public static void GenerateSlice(int matId, int size, Color32[] albedoOut, Color32[] maskOut)
        {
            const float TwoPi = 6.283185307f;
            float inv = 1f / size;

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) * inv;
                int rowOffset = y * size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * inv;
                    float dr = 1f, dg = 1f, db = 1f;
                    float smooth = 0.20f, metal = 0f, height = 0.50f, puddle = 0.20f;

                    switch (matId)
                    {
                        case Voxels.MatPlaster: // 1: Hand-troweled lime stucco (calm, warm, keeps detail in bright sun)
                        {
                            float trowel = PFbm(u + 0.04f * (float)Math.Sin(v * TwoPi * 2f), v, 4, 4, 3, 101);
                            float arc = (float)Math.Sin((u * 3f + v * 2f + trowel * 1.1f) * TwoPi) * 0.5f + 0.5f;
                            float sand = PNoise(u, v, 32, 32, 137);
                            float speck = PNoise(u, v, 16, 16, 149);
                            float val = 0.96f + (trowel - 0.5f) * 0.14f + (arc - 0.5f) * 0.045f + (sand - 0.5f) * 0.045f;
                            dr = val * (1.005f + (speck - 0.5f) * 0.02f);
                            dg = val * 1.000f;
                            db = val * (0.990f - (trowel - 0.5f) * 0.025f);
                            smooth = 0.10f + 0.07f * arc + 0.03f * (1f - sand);
                            height = 0.44f + 0.20f * trowel + 0.08f * arc + 0.05f * (sand - 0.5f);
                            puddle = 0.10f + 0.12f * (1f - trowel);
                            break;
                        }

                        case Voxels.MatWood: // 2: Architectural oak/pine planks along U with staggered butt joints & grain
                        {
                            const int planks = 4;
                            float pf = v * planks;
                            int row = (int)Math.Floor(pf);
                            float rv = pf - row;
                            float stagger = Hash01(row, 11, 202);
                            float bu = u + stagger;
                            bu -= (float)Math.Floor(bu);
                            int boardId = row * 7 + (bu < 0.5f ? 0 : 1);
                            float tone = 0.92f + Hash01(boardId, row, 211) * 0.18f;

                            float warp = (PFbm(u, v, 4, 8, 2, 223) - 0.5f) * 0.16f;
                            float grain = (float)Math.Sin((v * 28f + warp * 14f) * TwoPi) * 0.5f + 0.5f;
                            float fineFiber = PNoise(u, v, 8, 48, 239);
                            float seamH = SmoothStep(0.0f, 0.045f, rv) * SmoothStep(0.0f, 0.045f, 1f - rv);
                            float buttDist = Math.Min(Math.Abs(bu - 0.5f), Math.Min(bu, 1f - bu));
                            float seamV = SmoothStep(0.0f, 0.014f, buttDist);
                            float seam = Math.Min(seamH, seamV);

                            // Subtle wood knot on 1 of 4 planks
                            float ku = (bu - 0.27f);
                            float kv = (rv - 0.52f) * 0.35f;
                            float kDist = (float)Math.Sqrt(ku * ku + kv * kv);
                            float knot = row == 2 ? (1f - SmoothStep(0.018f, 0.055f, kDist)) : 0f;

                            float shade = tone * (0.88f + 0.16f * grain + 0.08f * (fineFiber - 0.5f));
                            shade *= Lerp(0.58f, 1.0f, seam);
                            shade *= (1f - 0.28f * knot);
                            dr = shade * 1.02f;
                            dg = shade * 0.995f;
                            db = shade * 0.965f;
                            smooth = Lerp(0.10f, 0.22f + 0.14f * grain, seam);
                            height = Lerp(0.14f, 0.52f + 0.24f * grain + 0.08f * (fineFiber - 0.5f), seam) - 0.12f * knot;
                            puddle = Lerp(0.60f, 0.16f, seam);
                            break;
                        }

                        case Voxels.MatTimber: // 3: Dark hewn structural beams along U with chamfered borders
                        {
                            const int beams = 2;
                            float bf = v * beams;
                            int row = (int)Math.Floor(bf);
                            float rv = bf - row;
                            float edge = SmoothStep(0.0f, 0.075f, rv) * SmoothStep(0.0f, 0.075f, 1f - rv);
                            float warp = (PFbm(u, v, 3, 6, 3, 307) - 0.5f) * 0.18f;
                            float grain = (float)Math.Sin((v * 20f + warp * 12f) * TwoPi) * 0.5f + 0.5f;
                            float adze = PNoise(u, v, 10, 6, 317);
                            float fiber = PNoise(u, v, 6, 40, 331);
                            float tone = 0.94f + Hash01(row, 3, 347) * 0.12f;

                            float shade = tone * (0.85f + 0.19f * grain + 0.10f * (adze - 0.5f) + 0.07f * (fiber - 0.5f));
                            shade *= Lerp(0.60f, 1.04f, edge);
                            dr = shade * 1.015f;
                            dg = shade * 0.995f;
                            db = shade * 0.975f;
                            smooth = Lerp(0.12f, 0.20f + 0.10f * grain, edge);
                            height = Lerp(0.16f, 0.48f + 0.24f * grain + 0.10f * (adze - 0.5f), edge);
                            puddle = Lerp(0.45f, 0.12f, edge);
                            break;
                        }

                        case Voxels.MatStone: // 4: Dressed coursed ashlar & river masonry with mortar crevices
                        {
                            const int courses = 4;
                            const int cols = 4;
                            float warpU = (PFbm(u, v, 4, 4, 2, 401) - 0.5f) * 0.025f;
                            float warpV = (PFbm(u, v, 4, 4, 2, 409) - 0.5f) * 0.022f;
                            float sv = v + warpV;
                            sv -= (float)Math.Floor(sv);
                            float cf = sv * courses;
                            int row = (int)Math.Floor(cf);
                            float rv = cf - row;
                            float shift = (row % 2) * 0.5f + (Hash01(row, 1, 419) - 0.5f) * 0.16f;
                            float su = u + warpU + shift;
                            su -= (float)Math.Floor(su);
                            float colF = su * cols;
                            int col = (int)Math.Floor(colF);
                            float ru = colF - col;

                            float mortH = SmoothStep(0.0f, 0.085f, rv) * SmoothStep(0.0f, 0.085f, 1f - rv);
                            float mortV = SmoothStep(0.0f, 0.075f, ru) * SmoothStep(0.0f, 0.075f, 1f - ru);
                            float stoneMask = mortH * mortV;

                            float blockTone = 0.88f + Hash01(col, row, 431) * 0.24f;
                            float warmth = (Hash01(col, row, 443) - 0.5f) * 0.07f;
                            float chisel = PFbm(u, v, 12, 12, 3, 457);
                            float pits = PNoise(u, v, 32, 32, 463);

                            float faceVal = blockTone * (0.90f + 0.18f * chisel + 0.07f * (pits - 0.5f));
                            float mortarVal = 0.58f + 0.10f * pits;
                            float val = Lerp(mortarVal, faceVal, stoneMask);
                            dr = val * (1f + warmth * stoneMask);
                            dg = val * (1f + warmth * 0.35f * stoneMask);
                            db = val * (1f - warmth * 0.85f * stoneMask);
                            smooth = Lerp(0.14f, 0.24f + 0.16f * chisel, stoneMask);
                            height = Lerp(0.09f, 0.55f + 0.30f * chisel, stoneMask);
                            puddle = Lerp(0.72f, 0.22f + 0.18f * (1f - chisel), stoneMask);
                            break;
                        }

                        case Voxels.MatTile: // 5: Scalloped overlapping terracotta roof tiles
                        {
                            const int rows = 6;
                            const int cols = 8;
                            float rf = v * rows;
                            int row = (int)Math.Floor(rf);
                            float rv = rf - row;
                            float su = u + (row % 2) * (0.5f / cols);
                            su -= (float)Math.Floor(su);
                            float cf = su * cols;
                            int col = (int)Math.Floor(cf);
                            float ru = cf - col;

                            float arch = (float)Math.Sin(ru * (float)Math.PI);
                            float curveEdge = 0.14f * (1f - arch);
                            float lap = SmoothStep(curveEdge, curveEdge + 0.16f, rv);
                            float sideSeam = SmoothStep(0.0f, 0.08f, ru) * SmoothStep(0.0f, 0.08f, 1f - ru);
                            float crown = 0.65f + 0.35f * arch;

                            float tileTone = 0.88f + Hash01(col, row, 503) * 0.24f;
                            float clayNoise = PFbm(u, v, 16, 16, 2, 521);
                            float shade = tileTone * (0.86f + 0.20f * crown + 0.08f * (clayNoise - 0.5f));
                            shade *= Lerp(0.56f, 1.04f, lap) * Lerp(0.74f, 1.0f, sideSeam);

                            float warmVar = (Hash01(col, row, 541) - 0.5f) * 0.09f;
                            dr = shade * (1.02f + warmVar);
                            dg = shade * (0.99f + warmVar * 0.3f);
                            db = shade * (0.96f - warmVar * 0.5f);
                            smooth = Lerp(0.14f, 0.26f + 0.18f * crown, lap * sideSeam);
                            height = Lerp(0.12f, 0.42f + 0.44f * crown * rv, lap) * Lerp(0.55f, 1f, sideSeam);
                            puddle = Lerp(0.45f, 0.16f, crown * lap);
                            break;
                        }

                        case Voxels.MatCopper: // 6: Verdigris patinated copper sheets vs bright rubbed brass/copper seams
                        {
                            const int rows = 4;
                            const int cols = 4;
                            float rf = v * rows;
                            int row = (int)Math.Floor(rf);
                            float rv = rf - row;
                            float su = u + (row % 2) * 0.125f;
                            su -= (float)Math.Floor(su);
                            float cf = su * cols;
                            int col = (int)Math.Floor(cf);
                            float ru = cf - col;

                            // Standing seam rib along column edge + horizontal lap seam + rivets
                            float distSeamV = Math.Min(ru, 1f - ru);
                            float rib = 1f - SmoothStep(0.035f, 0.095f, distSeamV);
                            float lapShadow = SmoothStep(0.0f, 0.09f, rv);
                            float bottomWear = 1f - SmoothStep(0.06f, 0.20f, rv);
                            float patinaNoise = PFbm(u, v, 8, 8, 3, 607);
                            float streaks = PFbm(u, v, 16, 4, 2, 619);

                            // Exposed rubbed bronze/brass along raised ribs, lower sheet edges & weathered patches
                            float bareMetal = Clamp01(rib * 0.94f + bottomWear * 0.62f + SmoothStep(0.62f, 0.84f, patinaNoise) * 0.58f);
                            float panelTone = 0.89f + Hash01(col, row, 631) * 0.22f;
                            float patVal = panelTone * (0.86f + 0.24f * patinaNoise + 0.08f * (streaks - 0.5f));
                            patVal *= Lerp(0.62f, 1.04f, lapShadow);

                            // Patina is cool teal-oxidized; exposed rubbed copper/brass edges warm golden-bronze & metallic!
                            float pr = patVal * 0.92f;
                            float pg = patVal * 1.05f;
                            float pb = patVal * 1.04f;
                            float mr = patVal * 1.32f;
                            float mg = patVal * 1.06f;
                            float mb = patVal * 0.74f;

                            dr = Lerp(pr, mr, bareMetal);
                            dg = Lerp(pg, mg, bareMetal);
                            db = Lerp(pb, mb, bareMetal);
                            smooth = Lerp(0.20f + 0.10f * streaks, 0.78f, bareMetal);
                            metal = Lerp(0.10f, 0.86f, bareMetal);
                            height = Lerp(0.20f, 0.54f + 0.16f * patinaNoise, lapShadow) + rib * 0.34f;
                            puddle = Lerp(0.32f, 0.12f, rib);
                            break;
                        }

                        case Voxels.MatStraw: // 7: Bundled thatch & golden wheat sheaf stalks along U
                        {
                            float bundle = (float)Math.Sin((u * 4f + PNoise(u, v, 4, 8, 701) * 0.3f) * TwoPi) * 0.5f + 0.5f;
                            float stalk = (float)Math.Sin((v * 44f + PFbm(u, v, 6, 12, 2, 709) * 3.5f) * TwoPi) * 0.5f + 0.5f;
                            float crisp = PNoise(u, v, 12, 64, 727);
                            float lap = SmoothStep(0.0f, 0.14f, (u * 4f) - (float)Math.Floor(u * 4f));
                            float val = (0.82f + 0.24f * stalk + 0.12f * (crisp - 0.5f)) * Lerp(0.76f, 1.05f, lap) * (0.94f + 0.10f * bundle);
                            dr = val * 1.03f;
                            dg = val * 1.00f;
                            db = val * 0.94f;
                            smooth = 0.08f + 0.08f * stalk;
                            height = 0.22f + 0.52f * stalk + 0.12f * (crisp - 0.5f);
                            puddle = 0.08f;
                            break;
                        }

                        case Voxels.MatFabric: // 8: Woven medieval wool/linen twill weave + gentle folds
                        {
                            float warp = (float)Math.Sin(u * 32f * TwoPi) * 0.5f + 0.5f;
                            float weft = (float)Math.Sin(v * 32f * TwoPi) * 0.5f + 0.5f;
                            float twill = (float)Math.Sin((u + v) * 16f * TwoPi) * 0.5f + 0.5f;
                            float weave = 0.45f * warp + 0.45f * weft + 0.10f * twill;
                            float fold = PFbm(u, v, 4, 2, 2, 809);
                            float slub = PNoise(u, v, 16, 16, 821);
                            float val = 0.92f + (weave - 0.5f) * 0.16f + (fold - 0.5f) * 0.14f + (slub - 0.5f) * 0.05f;
                            dr = val;
                            dg = val;
                            db = val;
                            smooth = 0.08f + 0.08f * fold;
                            height = 0.34f + 0.24f * weave + 0.14f * (fold - 0.5f);
                            puddle = 0.05f;
                            break;
                        }

                        case Voxels.MatSoil: // 9: Calm painterly meadow turf & organic loam micro-grain
                        {
                            float macro = PFbm(u, v, 4, 4, 3, 907);
                            float tuft = PFbm(u, v, 16, 16, 2, 919);
                            float blade = PNoise(u, v, 32, 32, 937);
                            float val = 0.95f + (macro - 0.5f) * 0.14f + (tuft - 0.5f) * 0.10f + (blade - 0.5f) * 0.06f;
                            dr = val * (0.995f + (macro - 0.5f) * 0.03f);
                            dg = val * (1.010f + (tuft - 0.5f) * 0.03f);
                            db = val * 0.985f;
                            smooth = 0.11f + 0.09f * (1f - blade);
                            height = 0.36f + 0.24f * tuft + 0.10f * (macro - 0.5f);
                            puddle = SmoothStep(0.32f, 0.72f, 1f - macro) * 0.85f + 0.15f * (1f - tuft);
                            break;
                        }

                        case Voxels.MatCobble: // 10: Rounded village cobblestones with deep mortar & mirror puddle basins
                        {
                            const int gx = 6, gy = 6;
                            float fx = u * gx;
                            float fy = v * gy;
                            int cx = (int)Math.Floor(fx);
                            int cy = (int)Math.Floor(fy);

                            float bestD = 10f, secondD = 10f;
                            int bestIdX = 0, bestIdY = 0;
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    int nx = WrapMod(cx + dx, gx);
                                    int ny = WrapMod(cy + dy, gy);
                                    float jx = 0.22f + Hash01(nx, ny, 1009) * 0.56f;
                                    float jy = 0.22f + Hash01(nx, ny, 1019) * 0.56f;
                                    // Running bond stagger on alternating rows
                                    float staggerX = (ny & 1) == 1 ? 0.25f : -0.15f;
                                    float px = (cx + dx) + jx + staggerX * 0.35f;
                                    float py = (cy + dy) + jy;
                                    float ddx = fx - px;
                                    float ddy = (fy - py) * 1.08f;
                                    float d = (float)Math.Sqrt(ddx * ddx + ddy * ddy);
                                    if (d < bestD)
                                    {
                                        secondD = bestD;
                                        bestD = d;
                                        bestIdX = nx;
                                        bestIdY = ny;
                                    }
                                    else if (d < secondD)
                                    {
                                        secondD = d;
                                    }
                                }
                            }

                            float edgeGap = secondD - bestD;
                            float stoneMask = SmoothStep(0.055f, 0.165f, edgeGap);
                            float bevel = SmoothStep(0.055f, 0.34f, edgeGap);
                            float stoneTone = 0.85f + Hash01(bestIdX, bestIdY, 1031) * 0.30f;
                            float stoneWarm = (Hash01(bestIdX, bestIdY, 1039) - 0.5f) * 0.08f;
                            float stoneDip = Hash01(bestIdX, bestIdY, 1049);
                            float grain = PFbm(u, v, 16, 16, 2, 1061);

                            float crownVal = stoneTone * (0.88f + 0.16f * bevel + 0.10f * (grain - 0.5f));
                            float mortarVal = 0.48f + 0.12f * grain;
                            float val = Lerp(mortarVal, crownVal, stoneMask);
                            dr = val * (1f + stoneWarm * stoneMask);
                            dg = val * (1f + stoneWarm * 0.25f * stoneMask);
                            db = val * (1f - stoneWarm * 0.80f * stoneMask);

                            // Worn cobble tops catch crisp specular; mortar channels & dipped stones pool rain puddles!
                            smooth = Lerp(0.18f, 0.42f + 0.20f * bevel, stoneMask);
                            height = Lerp(0.08f, 0.52f + 0.38f * bevel, stoneMask);
                            puddle = Lerp(0.98f, 0.26f + 0.46f * SmoothStep(0.35f, 0.85f, stoneDip), stoneMask);
                            break;
                        }

                        case Voxels.MatBark: // 11: Vertical fibrous tree bark ridges & deep fissures
                        {
                            float warp = (PFbm(u, v, 4, 4, 2, 1103) - 0.5f) * 0.14f;
                            float ridge = PFbm(u + warp, v, 16, 4, 3, 1117);
                            float furrow = SmoothStep(0.28f, 0.68f, ridge);
                            float fiber = PNoise(u, v, 32, 8, 1129);
                            float val = Lerp(0.64f, 1.14f, furrow) * (0.94f + 0.12f * (fiber - 0.5f));
                            dr = val * 1.01f;
                            dg = val * 1.00f;
                            db = val * 0.97f;
                            smooth = 0.12f + 0.10f * furrow;
                            height = 0.12f + 0.72f * furrow + 0.06f * (fiber - 0.5f);
                            puddle = 0.10f;
                            break;
                        }

                        case Voxels.MatFoliage: // 12: Layered botanical leaf clusters
                        {
                            float c1 = PFbm(u, v, 8, 8, 3, 1201);
                            float c2 = PNoise(u, v, 20, 20, 1217);
                            float dabs = SmoothStep(0.30f, 0.72f, 0.65f * c1 + 0.35f * c2);
                            float val = 0.84f + 0.30f * dabs;
                            dr = val * (0.98f + 0.04f * dabs);
                            dg = val * (1.02f + 0.03f * dabs);
                            db = val * (0.96f - 0.03f * dabs);
                            smooth = 0.22f + 0.12f * dabs;
                            height = 0.26f + 0.54f * dabs;
                            puddle = 0.15f;
                            break;
                        }

                        case Voxels.MatSkin: // 13: Clean smooth stylized voxel skin (keeps faces crisp!)
                        {
                            float soft = PFbm(u, v, 4, 4, 2, 1301);
                            float val = 0.985f + (soft - 0.5f) * 0.045f;
                            dr = val * 1.006f;
                            dg = val;
                            db = val * 0.994f;
                            smooth = 0.30f + 0.05f * soft;
                            height = 0.48f + 0.04f * soft;
                            puddle = 0.05f;
                            break;
                        }

                        case Voxels.MatMetal: // 14: Hammered blacksmith iron & brass fittings
                        {
                            const int mg = 6;
                            float fx = u * mg, fy = v * mg;
                            int cx = (int)Math.Floor(fx), cy = (int)Math.Floor(fy);
                            float best = 10f;
                            for (int dy = -1; dy <= 1; dy++)
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    int nx = WrapMod(cx + dx, mg), ny = WrapMod(cy + dy, mg);
                                    float px = (cx + dx) + 0.2f + Hash01(nx, ny, 1409) * 0.6f;
                                    float py = (cy + dy) + 0.2f + Hash01(nx, ny, 1423) * 0.6f;
                                    float d = (float)Math.Sqrt((fx - px) * (fx - px) + (fy - py) * (fy - py));
                                    if (d < best) best = d;
                                }
                            float dimple = SmoothStep(0.05f, 0.55f, best);
                            float brush = PNoise(u, v, 32, 8, 1439);
                            float val = 0.88f + 0.22f * dimple + 0.08f * (brush - 0.5f);
                            dr = val;
                            dg = val;
                            db = val * 1.01f;
                            smooth = 0.56f + 0.26f * dimple;
                            metal = 0.78f + 0.14f * dimple;
                            height = 0.34f + 0.40f * dimple;
                            puddle = 0.12f;
                            break;
                        }

                        case Voxels.MatGlass: // 15: Leaded multipane window & lantern glass
                        {
                            float mu = (u * 2f) - (float)Math.Floor(u * 2f);
                            float mv = (v * 2f) - (float)Math.Floor(v * 2f);
                            float frameU = SmoothStep(0.03f, 0.07f, mu) * SmoothStep(0.03f, 0.07f, 1f - mu);
                            float frameV = SmoothStep(0.03f, 0.07f, mv) * SmoothStep(0.03f, 0.07f, 1f - mv);
                            float pane = frameU * frameV;
                            float ripple = PFbm(u, v, 6, 6, 2, 1511);
                            float val = Lerp(0.42f, 0.96f + 0.12f * (ripple - 0.5f), pane);
                            dr = val;
                            dg = val;
                            db = val;
                            smooth = Lerp(0.28f, 0.92f, pane);
                            metal = Lerp(0.76f, 0.04f, pane);
                            height = Lerp(0.84f, 0.44f + 0.08f * ripple, pane);
                            puddle = 0.05f;
                            break;
                        }

                        default: // 0: MatDefault - clean subtle handcrafted clay grain
                        {
                            float clay = PFbm(u, v, 6, 6, 3, 41);
                            float fine = PNoise(u, v, 24, 24, 59);
                            float val = 0.96f + (clay - 0.5f) * 0.11f + (fine - 0.5f) * 0.05f;
                            dr = val;
                            dg = val;
                            db = val;
                            smooth = 0.18f + 0.06f * clay;
                            height = 0.44f + 0.14f * clay;
                            puddle = 0.22f + 0.18f * (1f - clay);
                            break;
                        }
                    }

                    albedoOut[rowOffset + x] = new Color32(
                        DetailLinearToSrgbByte(dr),
                        DetailLinearToSrgbByte(dg),
                        DetailLinearToSrgbByte(db),
                        255);
                    maskOut[rowOffset + x] = new Color32(
                        LinearByte(smooth),
                        LinearByte(metal),
                        LinearByte(height),
                        LinearByte(puddle));
                }
            }
        }
    }
}
