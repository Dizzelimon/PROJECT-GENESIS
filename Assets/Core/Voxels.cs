using System;
using System.Collections.Generic;

namespace Genesis
{
    public struct Vertex
    {
        public float x, y, z;
        public int rgb;
        public byte surface;
        public Vertex(float x, float y, float z, int color, byte surface = 0)
        {
            this.surface = surface;
            this.x = x;
            this.y = y;
            this.z = z;
            rgb = color;
        }
    }

    // Four consecutive vertices describe an outward-facing quad.
    public sealed class Voxels
    {
        // Stored in the otherwise unused vertex alpha channel.
        public const byte Soil = 1, Leaves = 2, Blade = 3, Pane = 4, Flame = 5, Evergreen = 6, Crop = 7, Dry = 8;
        public byte surface;
        public List<Vertex> points = new List<Vertex>(4096);
        public static int Dye(int rgb, float k)
        {
            return Math.Min(255, (int)((rgb >> 16) * k)) * 65536 + Math.Min(255, (int)(((rgb >> 8) & 255) * k)) * 256 + Math.Min(255, (int)((rgb & 255) * k));
        }
        public void Top(float x, float y, float z, float w, float d, int c)
        {
            points.Add(new Vertex(x, y, z, c, surface));
            points.Add(new Vertex(x, y, z + d, c, surface));
            points.Add(new Vertex(x + w, y, z + d, c, surface));
            points.Add(new Vertex(x + w, y, z, c, surface));
        }
        public void Wall(float x, float z, float X, float Z, float low, float high, int color)
        {
            if (high <= low)
                return;
            points.Add(new Vertex(x, low, z, color, surface));
            points.Add(new Vertex(x, high, z, color, surface));
            points.Add(new Vertex(X, high, Z, color, surface));
            points.Add(new Vertex(X, low, Z, color, surface));
        }
        public void Box(float x, float y, float z, float w, float h, float d, int c, bool bottom = true)
        {
            float a = x - w * .5f, b = z - d * .5f;
            Top(a, y + h, b, w, d, c);
            if (bottom)
                Top(a, y, b + d, w, -d, Dye(c, .78f));
            Wall(a, b, a + w, b, y, y + h, c);
            Wall(a + w, b, a + w, b + d, y, y + h, c);
            Wall(a + w, b + d, a, b + d, y, y + h, c);
            Wall(a, b + d, a, b, y, y + h, c);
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
        public LandMesh(Patch p, bool far)
        {
            for (int z = 0; z < Atlas.Size; z++)
                for (int x = 0; x < Atlas.Size; x++)
                {
                    var t = p[x, z];
                    float y = t.y * Atlas.Rise;
                    int col = Voxels.Dye(t.cover == Cover.Road ? 0xc39462 : Palette(t.biome), .93f + t.tint % 15 * .01f);
                    chart[z * Atlas.Size + x] = t.Tree ? 0x37603b : col;
                    ground.surface = t.biome == Habitat.Dune || t.biome == Habitat.Jungle ||
                        t.biome == Habitat.Savannah || t.biome == Habitat.Beach ? Voxels.Dry : Voxels.Soil;
                    ground.Top(x, y, z, 1, 1, col);
                    if (!far && t.cover == Cover.Road)
                    {
                        bool alongX = p[x - 1, z].cover == Cover.Road && p[x + 1, z].cover == Cover.Road;
                        for (int i = 0; i < 2; i++)
                        {
                            float lane = .21f + .5f * i;
                            ground.Top(x + (alongX ? 0 : lane), y + .009f, z + (alongX ? lane : 0),
                                alongX ? 1 : .072f, alongX ? .072f : 1, Voxels.Dye(col, .85f));
                        }
                    }
                    float wy = t.water * Atlas.Rise - .09f;
                    if (t.Wet)
                    {
                        // One level of depth per 16 units. Shore edges use the low four bits.
                        int edges = (p[x - 1, z].Wet ? 0 : 1) + (p[x + 1, z].Wet ? 0 : 2)
                            + (p[x, z - 1].Wet ? 0 : 4) + (p[x, z + 1].Wet ? 0 : 8);
                        water.surface = (byte)(Math.Min(15, t.water - t.y) * 16 + edges);
                        water.Top(x, wy, z, 1, 1, Palette(t.biome));
                    }
                    void Side(Tile n, int a, int b, int c, int d)
                    {
                        float low = n.y * Atlas.Rise;
                        if (low < y)
                        {
                            float mid = Math.Max(low, y - .16f);
                            ground.Wall(a, b, c, d, mid, y, Voxels.Dye(col, .88f));
                            ground.Wall(a, b, c, d, low, mid, t.y > 30 ? 0x8e8079 : 0x9c7658);
                        }
                        if (t.Wet && n.Wet && t.water > n.water)
                            water.Wall(a, b, c, d, n.water * Atlas.Rise - .09f, wy, 0x9cdad3);
                    }
                    Side(p[x, z - 1], x, z, x + 1, z);
                    Side(p[x + 1, z], x + 1, z, x + 1, z + 1);
                    Side(p[x, z + 1], x + 1, z + 1, x, z + 1);
                    Side(p[x - 1, z], x, z + 1, x, z);
                    if (!t.Wet && !t.Tree && t.tint % 487 == 31 && t.biome != Habitat.Beach && t.biome != Habitat.Alpine)
                    {
                        Cell spot = new Cell(p.id.x * Atlas.Size + x, p.id.z * Atlas.Size + z);
                        Species kind = t.biome == Habitat.Taiga || t.biome == Habitat.Tundra ? Species.Fox :
                            t.biome == Habitat.Grove || t.biome == Habitat.Jungle ? Species.Boar :
                            t.Fertile ? Species.Deer : Species.Hare;
                        int dir = p[x + 1, z].y == t.y && !p[x + 1, z].Wet && !p[x + 1, z].Tree ? 1 : 0;
                        wildlife.Add(new Animal { at = spot, range = spot.Offset(dir, 0), species = kind, id = (int)(t.tint % 10000) });
                    }
                    ground.surface = 0;
                    if (!t.Wet)
                        Plant(ground, t, x + .5f, y, z + .5f, far);
                }
        }

        static void Plant(Voxels m, Tile t, float x, float y, float z, bool far)
        {
            int k = (int)((t.tint >> 10) % 5);
            x += (k - 2) * .07f;
            z += ((int)(t.tint % 7) - 3) * .06f;
            if (t.Tree)
            {
                float h = 1.48f + k * .25f;
                int leaf = Voxels.Dye(t.cover == Cover.Fir ? 0x287059 : t.cover == Cover.Birch ? 0xaac849 :
                    t.cover == Cover.Palm ? 0x379455 : t.cover == Cover.Acacia ? 0x989d36 : k == 0 ? 0xd09038 : 0x53933c, .9f + k * .05f);
                m.Box(x, y, z, .31f, h + .2f, .31f, t.cover == Cover.Birch ? 0xe3d6b7 : 0x805137, false);
                m.surface = t.cover == Cover.Fir || t.cover == Cover.Palm || t.cover == Cover.Acacia
                    ? Voxels.Evergreen : Voxels.Leaves;
                if (t.cover == Cover.Fir)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float w = 2 - i * .43f;
                        m.Box(x, y + h * .54f + i * .54f, z, w, .73f, w, Voxels.Dye(leaf, .8f + i * .11f));
                    }
                }
                else if (t.cover == Cover.Palm)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(x + i * .75f, y + h, z, 1.55f, .26f, .58f, leaf);
                        m.Box(x, y + h + .12f, z + i * .75f, .63f, .28f, 1.5f, leaf);
                        m.Box(x + i * 1.35f, y + h - .24f, z, .4f, .3f, .44f, leaf);
                    }
                }
                else
                {
                    float w = t.cover == Cover.Acacia ? 2.85f : 1.75f;
                    m.Box(x, y + h - .4f, z, w, 1, w, leaf);
                    m.Box(x - .12f, y + h + .6f, z, 1.26f, t.cover == Cover.Acacia ? .26f : .77f, 1.25f, Voxels.Dye(leaf, 1.13f));
                    if (!far)
                    {
                        m.Box(x + .64f, y + h + .29f, z + .42f, .83f, .65f, .91f, Voxels.Dye(leaf, 1.06f));
                        m.Box(x - .76f, y + h - .67f, z - .36f, .81f, .81f, .89f, Voxels.Dye(leaf, .88f));
                        m.Box(x - .28f, y + h - .92f, z, .46f, .19f, .17f, 0x71472e);
                    }
                }
            }
            else if (t.cover == Cover.Rock || t.cover == Cover.Ore)
            {
                m.Box(x, y, z, .68f, .27f + k * .09f, .64f, 0x908e87, false);
                m.Box(x + .31f, y, z - .18f, .43f, .28f, .47f, t.cover == Cover.Ore ? 0xc77a48 : 0xb8ada0, false);
            }
            else if (!far)
            {
                m.surface = Voxels.Blade;
                switch (t.cover)
                {
                    case Cover.Shrub:
                        m.Box(x, y, z, .61f, .48f, .63f, 0x578039, false);
                        m.Box(x + .17f, y + .32f, z, .39f, .32f, .42f, 0x8faa3d);
                        m.Box(x - .16f, y + .39f, z - .3f, .11f, .13f, .13f, 0xcf4840);
                        break;
                    case Cover.Grass:
                    case Cover.Reed:
                    case Cover.Flower:
                        for (int i = -1; i <= 1; i++)
                            m.Box(x + i * .12f, y, z + .08f * i, .065f,
                            (i == 0 ? .31f : .13f) + k * .026f + (t.cover == Cover.Reed ? .48f : 0), .074f, i == 0 ? 0x66963f : 0xbdd35e, false);
                        if (t.cover == Cover.Flower)
                            m.Box(x, y + .28f + k * .026f, z, .18f, .15f, .18f, k == 0 ? 0xffefe0 : k < 3 ? 0xffab29 : 0xe75d48);
                        break;
                }
            }
        }
    }
}
