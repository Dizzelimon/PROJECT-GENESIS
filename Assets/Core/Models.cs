using System;

namespace Genesis
{
    public static partial class Models
    {
        public delegate void Facade(Voxels mesh, House house, float x, float y, float z);
        static readonly System.Collections.Generic.Dictionary<Structure, Facade> variants =
            new System.Collections.Generic.Dictionary<Structure, Facade>();
        public static void Register(Structure kind, Facade variant) => variants[kind] = variant;

        public static void Building(Voxels m, House h, float x, float y, float z, int seed = 0)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            const int timber = 0x56341e, oak = 0x9e683b, stone = 0x8b847c, stoneDark = 0x6f6c67;
            m.Reset();
            if (variants.TryGetValue(h.kind, out var custom))
            {
                custom(m, h, x, y, z);
                m.Reset();
                return;
            }
            switch (h.kind)
            {
                case Structure.Hearth:
                    // Ringed stone firepit with ash bed, glowing embers, crisscrossed logs, flames, and plank benches.
                    m.mat = Voxels.MatStone;
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            if (i == 0 && j == 0) continue;
                            bool corner = i != 0 && j != 0;
                            float off = corner ? .44f : .54f;
                            float bh = corner ? .26f : .22f;
                            int sc = (i + j) % 2 == 0 ? stone : 0x9e978e;
                            BAO(i * off, 0, j * off, corner ? .38f : .46f, bh, corner ? .38f : .46f, sc, Voxels.FaceNoBottom, 165, 245);
                        }
                    // Warm hearth cobble apron ring.
                    m.mat = Voxels.MatCobble;
                    BAO(0, 0, 0, 1.56f, .06f, 1.56f, 0x76726d, Voxels.FaceNoBottom, 185, 235);
                    // Ash & glowing coal bed.
                    m.mat = Voxels.MatSoil;
                    B(0, .06f, 0, .74f, .06f, .74f, 0x3b3532, Voxels.FaceNoBottom);
                    m.surface = Voxels.Flame;
                    m.mat = Voxels.MatDefault;
                    B(0, .11f, 0, .54f, .06f, .54f, 0xe84a16, Voxels.FaceNoBottom);
                    // Crisscrossed split logs.
                    m.surface = 0;
                    m.mat = Voxels.MatBark;
                    B(0, .12f, -.05f, .24f, .18f, .96f, timber);
                    B(.05f, .18f, 0, .94f, .17f, .23f, oak);
                    B(-.14f, .22f, .12f, .20f, .26f, .54f, 0x6b4128);
                    // Layered dancing flame tongues.
                    m.surface = Voxels.Flame;
                    m.mat = Voxels.MatDefault;
                    B(0, .30f, 0, .48f, .56f, .44f, 0xff6b1c);
                    B(.09f, .48f, -.10f, .26f, .64f, .26f, 0xffcf54);
                    B(-.11f, .42f, .08f, .20f, .46f, .20f, 0xff922b);
                    m.Reset();
                    // Four rustic timber benches around the central square (within |x|,|z| <= 1.58).
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.mat = Voxels.MatTimber;
                        BAO(i * 1.32f, 0, -.58f, .28f, .32f, .18f, timber, Voxels.FaceNoBottom, 165, 235);
                        BAO(i * 1.32f, 0, .58f, .28f, .32f, .18f, timber, Voxels.FaceNoBottom, 165, 235);
                        m.mat = Voxels.MatWood;
                        m.flow = Voxels.PackFlow(0, 1);
                        BAO(i * 1.32f, .30f, 0, .36f, .09f, 1.54f, oak, Voxels.FaceAll, 210, 255);
                        m.flow = 0;

                        m.mat = Voxels.MatTimber;
                        BAO(-.42f, 0, i * 1.32f, .18f, .32f, .28f, timber, Voxels.FaceNoBottom, 165, 235);
                        BAO(.42f, 0, i * 1.32f, .18f, .32f, .28f, timber, Voxels.FaceNoBottom, 165, 235);
                        m.mat = Voxels.MatWood;
                        m.flow = Voxels.PackFlow(1, 0);
                        BAO(0, .30f, i * 1.32f, 1.18f, .09f, .34f, Voxels.Dye(oak, .95f), Voxels.FaceAll, 210, 255);
                        m.flow = 0;
                    }
                    m.Reset();
                    return;

                case Structure.Well:
                    // Stepped mossy stone plinth & circular-stepped masonry parapet.
                    m.mat = Voxels.MatStone;
                    BAO(0, 0, 0, 1.98f, .12f, 1.98f, stoneDark, Voxels.FaceNoBottom, 160, 240);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        BAO(i * .68f, .12f, 0, .34f, .68f, 1.56f, stone, Voxels.FaceNoBottom, 175, 248);
                        BAO(0, .12f, i * .68f, 1.06f, .68f, .34f, 0xa89f92, Voxels.FaceNoBottom, 175, 248);
                        // Stone coping rim & mossy accents.
                        BAO(i * .69f, .78f, 0, .39f, .10f, 1.64f, 0xa49d92, Voxels.FaceAll, 215, 255);
                        BAO(0, .78f, i * .69f, 1.08f, .10f, .39f, 0x999286, Voxels.FaceAll, 215, 255);
                    }
                    // Mossy base corners (WetStone).
                    m.surface = Voxels.WetStone;
                    BAO(-.76f, .12f, -.72f, .24f, .26f, .24f, 0x566b56, Voxels.FaceNoBottom, 165, 235);
                    BAO(.74f, .12f, .70f, .24f, .22f, .24f, 0x5c7159, Voxels.FaceNoBottom, 165, 235);
                    // Water surface inside well.
                    m.surface = 0;
                    m.mat = Voxels.MatGlass;
                    B(0, .54f, 0, 1.04f, .05f, 1.04f, 0x35879c, Voxels.FaceTop);
                    // Timber roof support posts & knee braces.
                    m.mat = Voxels.MatTimber;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        BAO(i * .70f, .86f, 0, .16f, 1.24f, .18f, timber, Voxels.FaceNoBottom, 195, 245);
                        B(i * .56f, 1.78f, 0, .16f, .22f, .12f, timber);
                    }
                    // Windlass axle, iron crank, rope, and iron-hooped bucket.
                    m.mat = Voxels.MatWood;
                    m.flow = Voxels.PackFlow(1, 0);
                    B(0, 1.66f, 0, 1.54f, .12f, .12f, oak);
                    m.flow = 0;
                    m.mat = Voxels.MatMetal;
                    B(.86f, 1.66f, 0, .18f, .07f, .07f, 0x454a4f);
                    B(.92f, 1.54f, 0, .06f, .26f, .06f, 0x454a4f);
                    B(.98f, 1.44f, 0, .14f, .06f, .06f, timber);
                    m.mat = Voxels.MatStraw;
                    B(0, 1.06f, 0, .045f, .64f, .045f, 0xc9a362);
                    m.mat = Voxels.MatWood;
                    B(0, .86f, 0, .28f, .28f, .28f, 0x8f5d34);
                    m.mat = Voxels.MatMetal;
                    B(0, .92f, 0, .30f, .045f, .30f, 0x4d5459);
                    B(0, 1.06f, 0, .30f, .045f, .30f, 0x4d5459);
                    // Stepped verdigris copper shingled gable roof.
                    m.mat = Voxels.MatCopper;
                    BAO(0, 2.02f, 0, 2.18f, .18f, 1.74f, 0x457369, Voxels.FaceAll, 195, 255);
                    BAO(0, 2.19f, 0, 2.18f, .18f, 1.24f, 0x528277, Voxels.FaceAll, 210, 255);
                    BAO(0, 2.36f, 0, 2.18f, .18f, .70f, 0x619285, Voxels.FaceAll, 220, 255);
                    m.mat = Voxels.MatTimber;
                    B(0, 2.52f, 0, 2.26f, .11f, .22f, timber);
                    m.Reset();
                    return;

                case Structure.Field:
                    // Terraced dark fertile soil bed (z in [-1.42..2.22], |x| <= 2.32 — strictly clear of doorway!).
                    m.surface = Voxels.Soil;
                    m.mat = Voxels.MatSoil;
                    BAO(0, 0, .40f, 4.44f, .08f, 3.60f, 0x6b432b, Voxels.FaceNoBottom, 185, 240);
                    int stage = Growth(h);
                    if(h.parcel041!=0 && h.cut041>=h.cells041)
                        for(int sheaf=-1;sheaf<=1;sheaf++) B(sheaf,0.12f,1.3f,.45f,.68f,.42f,0xe9b43b);
                    for (int r = -3; r <= 3; r++)
                    {
                        float rx = r * .59f;
                        m.surface = Voxels.Soil;
                        m.mat = Voxels.MatSoil;
                        BAO(rx, .08f, .40f, .42f, .09f, 3.48f, r % 2 == 0 ? 0x875333 : 0x7c4b2d, Voxels.FaceNoBottom, 190, 245);
                        if (h.parcel041!=0 && h.growth==0 && (r+3)*h.cells041<7*h.tilled041)
                            B(rx,.175f,.4f,.37f,.04f,3.3f,(r+3)*h.cells041<7*h.seeded041?0xbbaa64:0x493523);
                        if (h.growth <= 0 || (r+3)*h.cells041 < 7*h.cut041) continue;

                        m.surface = Voxels.Crop;
                        m.mat = h.growth < 225 ? Voxels.MatFoliage : Voxels.MatStraw;
                        for (int j = -3; j <= 3; j++)
                        {
                            uint hash = Dice.Hash(seed + h.id, r, j);
                            float s = .10f + stage * .066f + (hash % 9) * .012f;
                            float dx = rx + ((int)(hash % 7) - 3) * .025f;
                            float dz = .40f + j * .48f + ((int)((hash >> 4) % 5) - 2) * .018f;
                            int stalkCol = h.growth < 110 ? 0x699b3c : h.growth < 225 ? 0x8db242 : h.growth < 290 ? 0xdba034 : 0xe9b43b;
                            BAO(dx, .17f, dz, .115f, s, .115f, stalkCol, Voxels.FaceNoBottom, 185, 255);
                            BAO(dx + .10f, .17f, dz + .08f, .082f, s * .78f, .088f, Voxels.Dye(stalkCol, .92f), Voxels.FaceNoBottom, 185, 250);
                            if (h.growth >= 225)
                            {
                                // Plump golden wheat ear heads matching 01-Morning.png foreground fields.
                                int ear = h.growth >= 300 ? ((hash & 1) == 0 ? 0xffdf76 : 0xf4c84e) : 0xe4b848;
                                BAO(dx, .16f + s, dz, .165f, .21f, .155f, ear, Voxels.FaceAll, 225, 255);
                                BAO(dx + .10f, .16f + s * .78f, dz + .08f, .12f, .15f, .12f, Voxels.Dye(ear, .94f), Voxels.FaceAll, 220, 255);
                            }
                        }
                    }
                    if(h.parcel041!=0){m.Reset();return;}
                    // Rustic post-and-double-rail fence along back & partial sides (leaving -Z entry open).
                    m.Reset();
                    m.mat = Voxels.MatTimber;
                    for (int i = -2; i <= 2; i++)
                        BAO(i * 1.08f, 0, 2.26f, .14f, .78f, .14f, timber, Voxels.FaceNoBottom, 175, 248);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        BAO(s * 2.22f, 0, 1.15f, .14f, .76f, .14f, timber, Voxels.FaceNoBottom, 175, 248);
                        BAO(s * 2.22f, 0, -.05f, .14f, .74f, .14f, timber, Voxels.FaceNoBottom, 175, 248);
                    }
                    m.mat = Voxels.MatWood;
                    m.flow = Voxels.PackFlow(1, 0);
                    B(0, .54f, 2.26f, 4.44f, .10f, .09f, oak);
                    B(0, .28f, 2.26f, 4.44f, .10f, .09f, Voxels.Dye(oak, .92f));
                    m.flow = Voxels.PackFlow(0, 1);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        B(s * 2.22f, .52f, 1.10f, .09f, .10f, 2.34f, oak);
                        B(s * 2.22f, .26f, 1.10f, .09f, .10f, 2.34f, Voxels.Dye(oak, .92f));
                    }
                    m.Reset();
                    return;

                case Structure.Site:
                case Structure.MillHouse:
                case Structure.Bakery:
                case Structure.Workshop:
                case Structure.Hall:
                case Structure.Market:
                case Structure.Granary:
                case Structure.Watchtower:
                case Structure.Depot:
                case Structure.Home:
                    Cottage(m, h, x, y, z, seed);
                    if(h.kind==Structure.MillHouse)
                    {
                        B(0,0,-1.34f,.18f,4.6f,.2f,oak);
                        B(0,3,-1.34f,3.8f,.17f,.18f,oak);
                        for(int d=-1;d<=1;d+=2){B(d*1.22f,3,-1.37f,1.05f,.44f,.13f,0xeccf91); B(0,3+d*1.1f,-1.37f,.44f,1.02f,.13f,0xeccf91);}
                    }
                    if(h.kind==Structure.Market)for(int a=-3;a<=3;a++)B(a*.5f,2,-1.46f,.5f,.14f,1,a%2==0?0xc85539:0xffdd9c);
                    if(h.kind==Structure.Watchtower){B(0,1,0,1.8f,4,1.8f,oak);B(0,5,0,2.8f,.3f,2.8f,0xa54a32);}
                    m.Reset();
                    break;

                default:
                    m.mat = Voxels.MatStone;
                    BAO(0, 0, 0, 2.7f, .35f, 2.7f, stone, Voxels.FaceNoBottom, 170, 245);
                    m.mat = Voxels.MatWood;
                    BAO(0, .35f, 0, 2.45f, 1.64f, 2.45f, oak, Voxels.FaceNoBottom, 195, 245);
                    m.mat = Voxels.MatTimber;
                    BAO(0, 1.99f, 0, 2.88f, .32f, 2.88f, timber, Voxels.FaceAll, 200, 255);
                    m.Reset();
                    break;
            }
        }

        public static int Growth(House h) => h.growth <= 0 ? 0 : 1 + Math.Min(12, h.growth / 25);

        // Unified Art 0.3 villager appearance palettes (synced 1-to-1 with Art03Portraits.cs).
        static readonly int[] coats = { 0x2d5863, 0xb44d38, 0x4b638f, 0xc78d38, 0x6c4c6e, 0x546e42 };
        static readonly int[] skins = { 0xf2c59b, 0xe8b489, 0xd49a6e, 0xb87852 };
        static readonly int[] hairs = { 0xb9532b, 0x5e3a28, 0x362824, 0xcf9b4d, 0x7b4c30, 0xc76734 };
        static readonly int[] shirts = { 0xefe1ca, 0xe6d5ba, 0xdac8ad };

        static int Idx(int k, int len)
        {
            int r = k % len;
            return r < 0 ? r + len : r;
        }

        public static int Coat(int k) => coats[Idx(k, coats.Length)];
        public static int Skin(int k) => skins[Idx(k, skins.Length)];
        public static int Hair(int k) => hairs[Idx(k, hairs.Length)];
        public static int Shirt(int k) => shirts[Idx(k, shirts.Length)];
        public static int EyeColor(int k) => 0x261e26;

        public static int Apron(int k, Job job)
        {
            switch (job)
            {
                case Job.Mason:
                case Job.Builder:
                case Job.Woodcutter:
                    return 0x5d3d2c;
                case Job.Shepherd:
                    return 0x4e5f4b;
                case Job.Farmer:
                    return IsFemale(k) ? 0xe7d6b9 : 0x6e4a35;
                default:
                    return 0;
            }
        }

        public static int ScarfColor(int k)
        {
            int m = Idx(k, 4);
            return m == 0 || m == 2 ? 0x2d6672 : m == 1 ? 0xead9bb : 0x9c4637;
        }

        public static Voxels Actor(int k, int step, Species? animal = null)
        {
            var m = new Voxels();
            void Add(Part part, float x, float y, float z)
            {
                foreach (var v in Piece(part, k, Job.Farmer, animal ?? Species.Sheep, 1).points)
                    m.points.Add(new Vertex(v.x + x, v.y + y, v.z + z, v.rgb, v.surface, v.ao, v.mat, v.flow));
            }
            if (animal.HasValue)
            {
                AnimalLayout(animal.Value, out float hy, out float hz, out float lx, out float ly, out float lz, out _);
                Add(Part.Fur, 0, 0, 0);
                Add(Part.Muzzle, 0, hy, hz);
                for (int j = -1; j <= 1; j += 2)
                    for (int i = -1; i <= 1; i += 2)
                        Add(Part.Hoof, i * lx, ly, j * lz);
                return m;
            }
            Add(Part.Body, 0, 0, 0);
            for (int i = -1; i <= 1; i += 2)
            {
                Add(Part.Boot, i * .10f, .42f, i * step * .09f);
                Add(Part.Sleeve, i * .265f, .82f, -i * step * .07f);
            }
            return m;
        }
    }
}
