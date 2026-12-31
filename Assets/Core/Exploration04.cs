using System;
using System.Threading;

namespace Genesis
{
    public partial class World
    {
        public Lens returnPoint04;
    }

    // Camera motion is measured in world cells per real second. No simulation tick or RNG.
    public static class Flight04
    {
        public const int Limit = 900000000;
        public static Cell Position(Lens c) => new Cell((int)Math.Floor(c.x), (int)Math.Floor(c.z));
        public static void Bound(Lens c)
        {
            c.x = Math.Max(-Limit, Math.Min(Limit, c.x));
            c.z = Math.Max(-Limit, Math.Min(Limit, c.z));
        }
        public static void Remember(World w)
        {
            var c = w.camera;
            w.returnPoint04 = new Lens { x=c.x, z=c.z, yaw=c.yaw, pitch=c.pitch, zoom=c.zoom };
        }
        public static bool Back(World w)
        {
            var old = w.returnPoint04;
            if (old == null) return false;
            Remember(w);
            var c = w.camera;
            c.follow = 0;
            c.x = old.x;
            c.z = old.z;
            c.yaw = old.yaw;
            c.pitch = old.pitch;
            c.zoom = old.zoom;
            Bound(c);
            return true;
        }
        public static void Jump(World w, Cell cell, float zoom)
        {
            Remember(w);
            var c = w.camera;
            c.follow = 0;
            c.x = cell.x + .5;
            c.z = cell.z + .5;
            c.zoom = zoom;
            c.pitch = 54;
            Bound(c);
        }
        public static bool Pan(Lens c,double right,double forward)
        {
            if (right == 0 && forward == 0) return false;
            c.follow = 0;
            double angle = c.yaw * Math.PI / 180;
            double x = Math.Cos(angle), z = Math.Sin(angle);
            c.x += right*x + forward*z;
            c.z += forward*x - right*z;
            Bound(c);
            return true;
        }
        public static bool Move(Lens c,int horizontal,int vertical,double seconds,bool boost,bool fine)
        {
            double length = Math.Sqrt(horizontal*horizontal + vertical*vertical);
            if (length == 0 || seconds <= 0) return false;
            double speed = fine ? Math.Max(2,c.zoom*.23) :
                boost ? Math.Max(96, c.zoom * 2.2) : Math.Max(18, c.zoom*.85);
            double distance = Math.Min(.1,seconds) * speed / length;
            return Pan(c,horizontal*distance,vertical*distance);
        }
    }

    // North is +Z. GPU rows start at the south edge. No access to loaded chunks or Unity objects.
    public sealed class Survey04
    {
        public const int Side = 224;
        public readonly int[] pixels = new int[Side*Side];
        public readonly Cell?[] places = new Cell?[16];
        public readonly Cell center;
        public readonly int step;
        public int Width => Side*step;
        public static int Color(Habitat biome) => biome switch
        {
            Habitat.Ocean => 0x254967, Habitat.Lake => 0x489ea7, Habitat.River => 0x6ac4cd,
            Habitat.Beach => 0xf0cd91, Habitat.Wetland => 0x697f6a, Habitat.Dune => 0xd79c58,
            Habitat.Savannah => 0xb9a351, Habitat.Jungle => 0x23604c, Habitat.Prairie => 0xa2b469,
            Habitat.Meadow => 0x7db46e, Habitat.Grove => 0x4e8d55, Habitat.Pines => 0x326954,
            Habitat.Taiga => 0x577f7b, Habitat.Tundra => 0xa7b393, Habitat.Alpine => 0x908582,
            _ => 0xe7eeed
        };
        public static Cell Clamp(Cell center,int step)
        {
            int edge = Flight04.Limit - Side*step/2;
            return new Cell(Math.Max(-edge,Math.Min(edge,center.x)),Math.Max(-edge,Math.Min(edge,center.z)));
        }
        public Cell At(int col,int row) => center.Offset((col-Side/2)*step,(row-Side/2)*step);
        public Cell FromPointer(double u,double v)
        {
            int Pixel(double t) => Math.Max(0,Math.Min(Side-1,(int)Math.Floor(t*Side)));
            return At(Pixel(u),Side-1-Pixel(v));
        }
        public Cell Recenter(double u,double v,int next)
        {
            var anchor = FromPointer(u,v);
            return Clamp(anchor.Offset((center.x-anchor.x)/step*next,(center.z-anchor.z)/step*next),next);
        }
        // Sample actual terrain. An extra bounded survey can find rare habitats beyond the map frame.
        public Survey04(Atlas atlas,Cell requested,int scale,CancellationToken cancel = default)
        {
            if (scale < 1 || scale > 64) throw new ArgumentOutOfRangeException(nameof(scale));
            step = scale;
            center = Clamp(requested,step);
            var scores = new double[places.Length];
            Array.Fill(scores,double.MaxValue);
            void Consider(Cell p,Tile t)
            {
                double x = p.x-center.x, z = p.z-center.z;
                double d = x*x+z*z;
                int index = (int)t.biome;
                if (d < 80*80 || d >= scores[index]) return;
                // Prefer the interior of a biome over isolated cells and thin boundary strips.
                if (atlas.Sample(p.x-4,p.z).biome != t.biome) d += 180*180;
                if (atlas.Sample(p.x+4,p.z).biome != t.biome) d += 180*180;
                if (atlas.Sample(p.x,p.z-4).biome != t.biome) d += 180*180;
                if (atlas.Sample(p.x,p.z+4).biome != t.biome) d += 180*180;
                if (d >= scores[index]) return;
                places[index] = p;
                scores[index] = d;
            }
            int[] heights = new int[Side];
            for (int j=0;j<Side;j++)
            {
                cancel.ThrowIfCancellationRequested();
                int left = 0;
                for (int i=0;i<Side;i++)
                {
                    var p = At(i,j);
                    var t = atlas.Sample(p.x,p.z);
                    Consider(p,t);
                    int rgb = Color(t.biome);
                    int relief = t.Wet ? Math.Max(-24,t.y*2) : 0;
                    if (!t.Wet && i>0 && j>0)
                        relief = Math.Max(-25,Math.Min(24,(heights[i]-left)*3));
                    int Shade(int channel) => Math.Max(0,Math.Min(255,(channel & 255)+relief));
                    pixels[j*Side+i] = Shade(rgb >> 16)<<16 | Shade(rgb >> 8)<<8 | Shade(rgb);
                    left = heights[i] = t.y;
                }
            }
            // Independent, repeatable samples across nearby islands. Do not touch world.rng.
            uint random = Dice.Hash(atlas.seed,center.x,center.z);
            for (int i=0;i<16000;i++)
            {
                if (i%256==0) cancel.ThrowIfCancellationRequested();
                int r = i<4000 ? 640 : 2400;
                var p = center.Offset(Dice.Below(ref random,r*2)-r,Dice.Below(ref random,r*2)-r);
                if (Math.Abs(p.x)>=Flight04.Limit || Math.Abs(p.z)>=Flight04.Limit) continue;
                Consider(p,atlas.Sample(p.x,p.z));
            }
        }
    }
}
