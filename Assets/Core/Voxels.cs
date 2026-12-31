using System;
using System.Collections.Generic;

namespace Genesis
{
    public struct Vertex
    {
        public float x, y, z;
        public int rgb;
        public byte surface;
        public byte ao;
        public byte mat;
        public byte flow;
        public Vertex(float x, float y, float z, int color, byte surface = 0, byte ao = 255, byte mat = 0, byte flow = 0)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            rgb = color;
            this.surface = surface;
            this.ao = ao;
            this.mat = mat;
            this.flow = flow;
        }
    }

    // Four consecutive vertices describe an outward-facing quad.
    public sealed class Voxels
    {
        // Stored in vertex alpha channel (surface tag) and UV0 (ao, mat, flow).
        public const byte Soil = 1, Leaves = 2, Blade = 3, Pane = 4, Flame = 5, Evergreen = 6, Crop = 7, Dry = 8;
        public const byte Road = 9, Banner = 10, WetStone = 11, Lantern = 12;

        public const byte MatDefault = 0, MatPlaster = 1, MatWood = 2, MatTimber = 3,
            MatStone = 4, MatTile = 5, MatCopper = 6, MatStraw = 7, MatFabric = 8,
            MatSoil = 9, MatCobble = 10, MatBark = 11, MatFoliage = 12,
            MatSkin = 13, MatMetal = 14, MatGlass = 15;

        public const int FaceTop = 1, FaceBottom = 2, FaceSouth = 4, FaceEast = 8, FaceNorth = 16, FaceWest = 32;
        public const int FaceAll = 63, FaceNoBottom = 61;

        public byte surface;
        public byte mat;
        public byte flow;
        public List<Vertex> points = new List<Vertex>(4096);

        public static int Dye(int rgb, float k)
        {
            int r = Math.Max(0, Math.Min(255, (int)((rgb >> 16) * k)));
            int g = Math.Max(0, Math.Min(255, (int)(((rgb >> 8) & 255) * k)));
            int b = Math.Max(0, Math.Min(255, (int)((rgb & 255) * k)));
            return (r << 16) | (g << 8) | b;
        }

        public static int Mix(int a, int b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            int r = (int)(((a >> 16) & 255) * (1f - t) + ((b >> 16) & 255) * t);
            int g = (int)(((a >> 8) & 255) * (1f - t) + ((b >> 8) & 255) * t);
            int bl = (int)((a & 255) * (1f - t) + (b & 255) * t);
            return (Math.Max(0, Math.Min(255, r)) << 16) | (Math.Max(0, Math.Min(255, g)) << 8) | Math.Max(0, Math.Min(255, bl));
        }

        public static byte PackFlow(float dx, float dz)
        {
            if (Math.Abs(dx) < 1e-4f && Math.Abs(dz) < 1e-4f)
                return 0;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 1f)
            {
                dx /= len;
                dz /= len;
            }
            int ix = Math.Max(1, Math.Min(15, (int)Math.Round(dx * 7f) + 8));
            int iz = Math.Max(1, Math.Min(15, (int)Math.Round(dz * 7f) + 8));
            return (byte)((iz << 4) | ix);
        }

        public void Reset()
        {
            surface = 0;
            mat = 0;
            flow = 0;
        }

        public void Top(float x, float y, float z, float w, float d, int c)
        {
            TopAO(x, y, z, w, d, c, 255, 255, 255, 255);
        }

        public void TopAO(float x, float y, float z, float w, float d, int c, byte ao00, byte ao01, byte ao11, byte ao10)
        {
            points.Add(new Vertex(x, y, z, c, surface, ao00, mat, flow));
            points.Add(new Vertex(x, y, z + d, c, surface, ao01, mat, flow));
            points.Add(new Vertex(x + w, y, z + d, c, surface, ao11, mat, flow));
            points.Add(new Vertex(x + w, y, z, c, surface, ao10, mat, flow));
        }

        public void Wall(float x, float z, float X, float Z, float low, float high, int color)
        {
            WallAO(x, z, X, Z, low, high, color, 255, 255, 255, 255);
        }

        public void WallAO(float x, float z, float X, float Z, float low, float high, int color, byte aoBL, byte aoTL, byte aoTR, byte aoBR)
        {
            if (high <= low)
                return;
            points.Add(new Vertex(x, low, z, color, surface, aoBL, mat, flow));
            points.Add(new Vertex(x, high, z, color, surface, aoTL, mat, flow));
            points.Add(new Vertex(X, high, Z, color, surface, aoTR, mat, flow));
            points.Add(new Vertex(X, low, Z, color, surface, aoBR, mat, flow));
        }

        public void Quad(float x0, float y0, float z0, float x1, float y1, float z1,
            float x2, float y2, float z2, float x3, float y3, float z3, int c,
            byte ao0 = 255, byte ao1 = 255, byte ao2 = 255, byte ao3 = 255)
        {
            points.Add(new Vertex(x0, y0, z0, c, surface, ao0, mat, flow));
            points.Add(new Vertex(x1, y1, z1, c, surface, ao1, mat, flow));
            points.Add(new Vertex(x2, y2, z2, c, surface, ao2, mat, flow));
            points.Add(new Vertex(x3, y3, z3, c, surface, ao3, mat, flow));
        }

        public void Box(float x, float y, float z, float w, float h, float d, int c, bool bottom = true)
        {
            Box(x, y, z, w, h, d, c, bottom ? FaceAll : FaceNoBottom);
        }

        public void Box(float x, float y, float z, float w, float h, float d, int c, int faces)
        {
            if (faces == 0 || w <= 0f || h <= 0f || d <= 0f)
                return;
            float a = x - w * .5f, b = z - d * .5f;
            if ((faces & FaceTop) != 0)
                Top(a, y + h, b, w, d, c);
            if ((faces & FaceBottom) != 0)
                Top(a, y, b + d, w, -d, Dye(c, .78f));
            if ((faces & FaceSouth) != 0)
                Wall(a, b, a + w, b, y, y + h, c);
            if ((faces & FaceEast) != 0)
                Wall(a + w, b, a + w, b + d, y, y + h, c);
            if ((faces & FaceNorth) != 0)
                Wall(a + w, b + d, a, b + d, y, y + h, c);
            if ((faces & FaceWest) != 0)
                Wall(a, b + d, a, b, y, y + h, c);
        }

        public void BoxAO(float x, float y, float z, float w, float h, float d, int c, int faces, byte aoBottom, byte aoTop = 255)
        {
            if (faces == 0 || w <= 0f || h <= 0f || d <= 0f)
                return;
            float a = x - w * .5f, b = z - d * .5f;
            if ((faces & FaceTop) != 0)
                TopAO(a, y + h, b, w, d, c, aoTop, aoTop, aoTop, aoTop);
            if ((faces & FaceBottom) != 0)
                TopAO(a, y, b + d, w, -d, Dye(c, .78f), aoBottom, aoBottom, aoBottom, aoBottom);
            if ((faces & FaceSouth) != 0)
                WallAO(a, b, a + w, b, y, y + h, c, aoBottom, aoTop, aoTop, aoBottom);
            if ((faces & FaceEast) != 0)
                WallAO(a + w, b, a + w, b + d, y, y + h, c, aoBottom, aoTop, aoTop, aoBottom);
            if ((faces & FaceNorth) != 0)
                WallAO(a + w, b + d, a, b + d, y, y + h, c, aoBottom, aoTop, aoTop, aoBottom);
            if ((faces & FaceWest) != 0)
                WallAO(a, b + d, a, b, y, y + h, c, aoBottom, aoTop, aoTop, aoBottom);
        }
    }

    public sealed class LandMesh
    {
        public readonly int[] chart = new int[Atlas.Size * Atlas.Size];
        public readonly List<Animal> wildlife = new List<Animal>();
        public Voxels ground = new Voxels(), water = new Voxels();
        static readonly int[] colors ={0x658893,0x68a699,0x629f97,0xe9ce95,0x778944,0xe7b776,0xcbac53,0x448453,
            0xb9b95c,0x96b958,0x76a64c,0x689456,0x78966c,0xa8a982,0x998e82,0xe5f2f5};
        public static int Palette(Habitat biome) => (uint)biome < colors.Length ? colors[(int)biome] : 0x85995e;

        static byte CornerAO(Patch p, int x, int z, int sx, int sz, int h)
        {
            var t0 = p[x, z];
            var t1 = p[x + sx, z];
            var t2 = p[x, z + sz];
            var tc = p[x + sx, z + sz];
            int d1 = t1.y - h;
            int d2 = t2.y - h;
            int dc = tc.y - h;
            bool o1 = d1 > 0, o2 = d2 > 0, oc = dc > 0;
            int occ = (o1 && o2) ? 3 : (o1 ? 1 : 0) + (o2 ? 1 : 0) + (oc ? 1 : 0);
            int ao = occ == 0 ? 255 : occ == 1 ? 210 : occ == 2 ? 166 : 122;
            if (d1 > 1 || d2 > 1 || dc > 1)
                ao -= 14;
            int trees = (t0.Tree ? 1 : 0) + (t1.Tree ? 1 : 0) + (t2.Tree ? 1 : 0) + (tc.Tree ? 1 : 0);
            if (trees > 0)
                ao -= Math.Min(34, trees * 17);
            return (byte)Math.Max(92, Math.Min(255, ao));
        }

        static byte WallBottomAO(Patch p, int x, int z, int nx, int nz, int tx, int tz, int lowY)
        {
            int ao = 166;
            if (p[x + nx + tx, z + nz + tz].y > lowY)
                ao -= 32;
            return (byte)ao;
        }

        static byte WaterFlow(Patch p, int x, int z, Tile t)
        {
            var w = p[x - 1, z];
            var e = p[x + 1, z];
            var s = p[x, z - 1];
            var n = p[x, z + 1];
            float fx = 0f, fz = 0f;
            if (w.Wet) fx += w.water - t.water;
            if (e.Wet) fx += t.water - e.water;
            if (s.Wet) fz += s.water - t.water;
            if (n.Wet) fz += t.water - n.water;

            var sw = p[x - 1, z - 1];
            var se = p[x + 1, z - 1];
            var nw = p[x - 1, z + 1];
            var ne = p[x + 1, z + 1];
            if (sw.Wet) { float d = (sw.water - t.water) * .45f; fx += d; fz += d; }
            if (se.Wet) { float d = (se.water - t.water) * .45f; fx -= d; fz += d; }
            if (nw.Wet) { float d = (nw.water - t.water) * .45f; fx += d; fz -= d; }
            if (ne.Wet) { float d = (ne.water - t.water) * .45f; fx -= d; fz -= d; }

            if (Math.Abs(fx) > 0.01f || Math.Abs(fz) > 0.01f)
            {
                float len = (float)Math.Sqrt(fx * fx + fz * fz);
                return Voxels.PackFlow(fx / len, fz / len);
            }

            if (t.biome == Habitat.River)
            {
                bool nsOpen = n.Wet && s.Wet;
                bool ewOpen = e.Wet && w.Wet;
                if (nsOpen && !ewOpen) return Voxels.PackFlow(0f, .45f);
                if (ewOpen && !nsOpen) return Voxels.PackFlow(.45f, 0f);
                return Voxels.PackFlow(.32f, .32f);
            }
            return Voxels.PackFlow(.18f, .14f);
        }

        public LandMesh(Patch p, bool far)
        {
            for (int z = 0; z < Atlas.Size; z++)
                for (int x = 0; x < Atlas.Size; x++)
                {
                    var t = p[x, z];
                    float y = t.y * Atlas.Rise;
                    bool road = t.cover == Cover.Road;
                    int baseCol = road ? 0x9f9689 : Palette(t.biome);
                    int col = Voxels.Dye(baseCol, .93f + t.tint % 15 * .01f);
                    chart[z * Atlas.Size + x] = t.Tree ? 0x37603b : col;

                    bool dryBiome = t.biome == Habitat.Dune || t.biome == Habitat.Jungle ||
                        t.biome == Habitat.Savannah || t.biome == Habitat.Beach;
                    ground.surface = road ? Voxels.Road : dryBiome ? Voxels.Dry : Voxels.Soil;
                    ground.mat = road ? Voxels.MatCobble : t.biome == Habitat.Alpine ? Voxels.MatStone : Voxels.MatSoil;
                    ground.flow = 0;

                    byte ao00 = CornerAO(p, x, z, -1, -1, t.y);
                    byte ao01 = CornerAO(p, x, z, -1, 1, t.y);
                    byte ao11 = CornerAO(p, x, z, 1, 1, t.y);
                    byte ao10 = CornerAO(p, x, z, 1, -1, t.y);
                    ground.TopAO(x, y, z, 1, 1, col, ao00, ao01, ao11, ao10);

                    if (!far && road)
                    {
                        bool alongX = p[x - 1, z].cover == Cover.Road || p[x + 1, z].cover == Cover.Road;
                        ground.flow = Voxels.PackFlow(alongX ? 1f : 0f, alongX ? 0f : 1f);
                        // Subtle recessed wheel/stone bands and edge curbs matching cobblestone promenade.
                        int curbCol = Voxels.Dye(0x888178, .95f + (t.tint % 7) * .015f);
                        ground.mat = Voxels.MatStone;
                        if (p[x, z - 1].cover != Cover.Road && p[x, z - 1].y <= t.y)
                            ground.BoxAO(x + .5f, y, z + .055f, 1f, .048f, .11f, curbCol, Voxels.FaceNoBottom, 210, 248);
                        if (p[x, z + 1].cover != Cover.Road && p[x, z + 1].y <= t.y)
                            ground.BoxAO(x + .5f, y, z + .945f, 1f, .048f, .11f, curbCol, Voxels.FaceNoBottom, 210, 248);
                        if (p[x - 1, z].cover != Cover.Road && p[x - 1, z].y <= t.y)
                            ground.BoxAO(x + .055f, y, z + .5f, .11f, .048f, 1f, curbCol, Voxels.FaceNoBottom, 210, 248);
                        if (p[x + 1, z].cover != Cover.Road && p[x + 1, z].y <= t.y)
                            ground.BoxAO(x + .945f, y, z + .5f, .11f, .048f, 1f, curbCol, Voxels.FaceNoBottom, 210, 248);

                        ground.mat = Voxels.MatCobble;
                        float s1 = .16f + (t.tint % 5) * .06f;
                        float s2 = .56f + ((t.tint >> 4) % 4) * .05f;
                        ground.TopAO(x + s1, y + .011f, z + .16f, .28f, .24f, Voxels.Dye(col, 1.05f), 235, 235, 242, 242);
                        ground.TopAO(x + s2, y + .011f, z + .56f, .26f, .25f, Voxels.Dye(col, .91f), 230, 230, 238, 238);
                        ground.flow = 0;
                    }

                    float wy = t.water * Atlas.Rise - .09f;
                    if (t.Wet)
                    {
                        // One level of depth per 16 units. Shore edges use the low four bits.
                        int edges = (p[x - 1, z].Wet ? 0 : 1) + (p[x + 1, z].Wet ? 0 : 2)
                            + (p[x, z - 1].Wet ? 0 : 4) + (p[x, z + 1].Wet ? 0 : 8);
                        water.surface = (byte)(Math.Min(15, t.water - t.y) * 16 + edges);
                        water.mat = Voxels.MatDefault;
                        water.flow = WaterFlow(p, x, z, t);
                        water.Top(x, wy, z, 1, 1, Palette(t.biome));
                    }

                    void Side(Tile n, int nx, int nz, int a, int b, int c, int d, int tx, int tz)
                    {
                        float low = n.y * Atlas.Rise;
                        if (low < y)
                        {
                            float mid = Math.Max(low, y - .16f);
                            bool wetBank = n.Wet || t.Wet;
                            byte bL = WallBottomAO(p, x, z, nx, nz, -tx, -tz, n.y);
                            byte bR = WallBottomAO(p, x, z, nx, nz, tx, tz, n.y);
                            byte midL = (byte)((245 + bL) >> 1);
                            byte midR = (byte)((245 + bR) >> 1);
                            ground.surface = wetBank ? Voxels.WetStone : road ? Voxels.Road : dryBiome ? Voxels.Dry : Voxels.Soil;
                            ground.mat = wetBank ? Voxels.MatStone : road ? Voxels.MatCobble : Voxels.MatSoil;
                            ground.WallAO(a, b, c, d, mid, y, Voxels.Dye(col, .88f), midL, 248, 248, midR);

                            if (mid > low)
                            {
                                bool rocky = wetBank || t.y > 30 || t.y - n.y >= 2;
                                ground.surface = wetBank ? Voxels.WetStone : (byte)0;
                                ground.mat = rocky ? Voxels.MatStone : Voxels.MatSoil;
                                int cliffCol = wetBank ? 0x737773 : t.y > 30 ? 0x8e8079 : rocky ? 0x8a8278 : 0x9c7658;
                                ground.WallAO(a, b, c, d, low, mid, cliffCol, bL, midL, midR, bR);
                            }
                        }
                        if (t.Wet && n.Wet && t.water > n.water)
                        {
                            water.flow = Voxels.PackFlow(nx, nz);
                            water.Wall(a, b, c, d, n.water * Atlas.Rise - .09f, wy, 0x9cdad3);
                        }
                    }

                    Side(p[x, z - 1], 0, -1, x, z, x + 1, z, 1, 0);
                    Side(p[x + 1, z], 1, 0, x + 1, z, x + 1, z + 1, 0, 1);
                    Side(p[x, z + 1], 0, 1, x + 1, z + 1, x, z + 1, -1, 0);
                    Side(p[x - 1, z], -1, 0, x, z + 1, x, z, 0, -1);

                    if (!t.Wet && !t.Tree && t.tint % 487 == 31 && t.biome != Habitat.Beach && t.biome != Habitat.Alpine)
                    {
                        Cell spot = new Cell(p.id.x * Atlas.Size + x, p.id.z * Atlas.Size + z);
                        Species kind = t.biome == Habitat.Taiga || t.biome == Habitat.Tundra ? Species.Fox :
                            t.biome == Habitat.Grove || t.biome == Habitat.Jungle ? Species.Boar :
                            t.Fertile ? Species.Deer : Species.Hare;
                        int dir = p[x + 1, z].y == t.y && !p[x + 1, z].Wet && !p[x + 1, z].Tree ? 1 : 0;
                        wildlife.Add(new Animal { at = spot, range = spot.Offset(dir, 0), species = kind, id = (int)(t.tint % 10000) });
                    }
                    ground.Reset();
                    if (!t.Wet)
                        Art03Foliage.Plant(ground, p, x, z, t, x + .5f, y, z + .5f, far);
                }
            ground.Reset();
            water.Reset();
        }
    }
}
