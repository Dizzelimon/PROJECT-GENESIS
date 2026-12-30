using System;
using System.Collections.Generic;

namespace Genesis
{
    public enum Habitat
    {
        Ocean, Lake, River, Beach, Wetland, Dune, Savannah, Jungle,
        Prairie, Meadow, Grove, Pines, Taiga, Tundra, Alpine, Snow
    }
    public enum Cover
    {
        Bare, Birch, Fir, Oak, Acacia, Palm, Reed, Shrub, Grass, Flower, Rock, Ore, Road
    }
    public struct Tile
    {
        public int y, water;
        public Habitat biome;
        public Cover cover;
        public uint tint;
        public bool Wet => water > y;
        public bool Tree => cover >= Cover.Birch && cover <= Cover.Palm;
        public bool Fertile => biome == Habitat.Meadow || biome == Habitat.Prairie || biome == Habitat.Grove;
    }

    [Serializable]
    public struct Edit
    {
        public Cell at;
        public int height;
        public Cover cover;
        public int restore;
    }
    public partial class World
    {
        public List<Edit> changes = new List<Edit>();
    }

    // Immutable world sampler. All coordinates, including the halo, are global.
    public sealed class Atlas
    {
        public const int Size = 24, Span = 1152;
        public const float Rise = .52f;
        public readonly int seed;
        public Atlas(int seed)
        {
            this.seed = seed;
        }
        public static int Floor(int x, int n) => x >= 0 ? x / n : (x + 1) / n - 1;
        public static Cell Chunk(Cell p) => new Cell(Floor(p.x, Size), Floor(p.z, Size));
        static double Smooth(double t) => t * t * (3 - 2 * t);
        double Value(int x, int z, int band) => Dice.Hash(seed ^ band, x, z) / 2147483648.0 - 1;
        double N(double x, double z, double s, int band)
        {
            x /= s;
            z /= s;
            int a = (int)Math.Floor(x), b = (int)Math.Floor(z);
            double u = Smooth(x - a), v = Smooth(z - b);
            return (1 - v) * ((1 - u) * Value(a, b, band) + u * Value(a + 1, b, band))
                + v * ((1 - u) * Value(a, b + 1, band) + u * Value(a + 1, b + 1, band));
        }
        // Each watershed is an island group. A meandering spine runs down a
        // monotone profile into a widening estuary. Oceans surround every group.
        public int Spine(int v, int group)
        {
            return (int)Math.Round(65 * N(v, group, 115, 833) + 16 * N(v, group, 39, 443) + 4 * N(v, group, 13, 572));
        }
        public Cell Bank(int v, int offset)
        {
            int g = (int)Dice.Hash(seed, 0, 0);
            return Rotate(Spine(v, g % 100000) + offset, v, (4 - (g & 3)) & 3);
        }
        static Cell Rotate(int x, int z, int r)
        {
            switch (r)
            {
                case 1:
                    return new Cell(-z, x);
                case 2:
                    return new Cell(-x, -z);
                case 3:
                    return new Cell(z, -x);
                default:
                    return new Cell(x, z);
            }
        }
        public Tile Read(Cell p, Dictionary<Cell, Edit> delta = null)
        {
            var t = Sample(p.x, p.z);
            if (delta != null && delta.TryGetValue(p, out var e))
            {
                t.y = e.height;
                t.cover = e.cover;
                t.water = 0;
            }
            return t;
        }
        public Tile Sample(int x, int z)
        {
            int a = Floor(x + Span / 2, Span), b = Floor(z + Span / 2, Span);
            int g = (int)Dice.Hash(seed, a, b);
            var uv = Rotate(x - a * Span, z - b * Span, g & 3);
            int u = uv.x, v = uv.z;
            double radius = Math.Sqrt(u * u + v * v);
            double broad = N(x, z, 159, 147), hills = N(x, z, 47, 821), fine = N(x, z, 11, 1701);
            double coast = 365 + 104 * broad + 49 * hills + 12 * fine - radius;
            double ridge = Math.Max(0, 1 - Math.Abs(N(x + 25 * hills, z, 104, 224)) * 3.5);
            double peak = Math.Max(0, N(x, z, 196, 307) + .15) * ridge * 65;
            double h = Math.Min(22 + 12 * broad + 7 * hills, coast * .28) + fine * 1.6;
            h += peak * Math.Max(0, Math.Min(1, coast / 74));
            double islet = 12 * N(x, z, 29, 469) + 9 * N(x, z, 63, 911) - 10;
            if (radius > 320)
                h = Math.Max(h, Math.Min(islet, (540 - radius) * .4));
            h = Math.Min(h, (554 - Math.Max(Math.Abs(u), Math.Abs(v))) * .5);
            int dx = Math.Abs(u - Spine(v, g % 100000));
            double lake = Math.Sqrt(dx * dx + (v - 44) * (v - 44) * .48);
            double dist = Math.Sqrt(dx * dx + Math.Pow(Math.Min(0, v + 225), 2));
            int level = Math.Max(0, (302 - Math.Max(-225, v)) / 26);
            double width = 3.0 + 1.0 * hills + Math.Max(0, v - 210) * .055;
            double shore = Math.Min(dist - width, lake - 14 - 2 * fine);
            bool basin = lake < 18 && v < 68 && v > 20;
            if (basin)
                level = 9;
            if (shore < 52 && v < 510)
            {
                double k = Smooth(Math.Max(0, shore) / 52);
                double valley = level + 1 + Math.Max(0, shore) * .115 + fine * .9;
                h = valley * (1 - k) + h * k;
                if (v > 330)
                    h = Math.Min(h, 1 - (v - 330) * .1);
                if (shore <= 0)
                    h = level - 1 - Math.Min(4, -shore * .55);
                else if (shore < 12)
                    h = Math.Max(h, level + 1);
            }
            int y = Math.Max(-10, (int)Math.Floor(h));
            var t = new Tile { y = y, tint = Dice.Hash(seed + 3, x, z) };
            if (shore <= 0 || y < 0)
            {
                t.water = shore <= 0 ? level : 0;
                t.biome = t.water == 0 ? Habitat.Ocean : basin ? Habitat.Lake : Habitat.River;
                return t;
            }
            double heat = .55 + .65 * N(x, z, 244, 785) + .15 * broad - .011 * Math.Max(0, y - 10);
            double wet = .47 + .57 * N(x, z, 135, 675) + .12 * hills + .26 * Math.Max(0, 1 - shore / 37);
            t.biome = y <= 1 || shore < 1.6 ? Habitat.Beach :
                y > 57 || heat < -.03 ? Habitat.Snow : y > 39 ? Habitat.Alpine :
                heat < .12 ? Habitat.Tundra : heat < .27 ? Habitat.Taiga :
                wet > .78 && y < 8 ? Habitat.Wetland : heat > .68 && wet < .31 ? Habitat.Dune :
                heat > .69 && wet < .54 ? Habitat.Savannah : heat > .73 && wet >= .54 ? Habitat.Jungle :
                wet > .56 ? (heat < .44 ? Habitat.Pines : Habitat.Grove) :
                wet > .35 ? Habitat.Meadow : Habitat.Prairie;
            int roll = (int)(t.tint % 1000);
            bool forest = t.biome == Habitat.Grove || t.biome == Habitat.Pines || t.biome == Habitat.Taiga || t.biome == Habitat.Jungle;
            bool bare = t.biome == Habitat.Beach || t.biome == Habitat.Snow || t.biome == Habitat.Dune || t.biome == Habitat.Alpine || t.biome == Habitat.Tundra;
            if (roll < (y > 34 ? 115 : 19))
                t.cover = t.tint % 7 == 0 ? Cover.Ore : Cover.Rock;
            else if (!bare && roll < (forest ? 157 : 39))
                t.cover = t.biome == Habitat.Savannah ? Cover.Acacia :
                t.biome == Habitat.Jungle ? Cover.Palm : heat < .45 ? Cover.Fir : t.tint % 3 == 0 ? Cover.Birch : Cover.Oak;
            else if (!bare && roll < 480)
                t.cover = t.biome == Habitat.Wetland ? Cover.Reed :
                roll < 191 ? Cover.Shrub : roll < 239 ? Cover.Flower : Cover.Grass;
            return t;
        }
    }

    public sealed class Patch
    {
        public readonly Cell id;
        const int W = Atlas.Size + 2;
        readonly Tile[] tiles = new Tile[W * W];
        public Tile this[int x, int z] => tiles[(z + 1) * W + x + 1];
        public Patch(Atlas map, Cell id, Dictionary<Cell, Edit> changes)
        {
            this.id = id;
            for (int z = -1; z <= Atlas.Size; z++)
                for (int x = -1; x <= Atlas.Size; x++)
                    tiles[(z + 1) * W + x + 1] = map.Read(new Cell(id.x * Atlas.Size + x, id.z * Atlas.Size + z), changes);
        }
    }
}
