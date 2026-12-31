using System;

namespace Genesis
{
    // Pure C# 9 procedural voxel foliage, trees, fruit orchards, reeds, flowers, and mossy rocks.
    public static class Art03Foliage
    {
        public static void Plant(Voxels m, Patch p, int gx, int gz, Tile t, float x, float y, float z, bool far)
        {
            uint hash = t.tint;
            int k = (int)((hash >> 10) % 5);
            int sub = (int)((hash >> 15) % 7);
            x += (k - 2) * .065f;
            z += ((int)(hash % 7) - 3) * .058f;

            if (t.Tree)
            {
                BuildTree(m, t, x, y, z, k, sub, hash, far);
                m.Reset();
                return;
            }

            if (t.cover == Cover.Rock || t.cover == Cover.Ore)
            {
                BuildBoulder(m, t, x, y, z, k, sub, far);
                m.Reset();
                return;
            }

            if (far)
                return;

            switch (t.cover)
            {
                case Cover.Shrub:
                    BuildShrub(m, t, x, y, z, k, sub);
                    break;
                case Cover.Grass:
                    BuildGrass(m, t, x, y, z, k, sub);
                    break;
                case Cover.Reed:
                    BuildReed(m, x, y, z, k, sub);
                    break;
                case Cover.Flower:
                    BuildFlower(m, x, y, z, k, sub);
                    break;
                case Cover.Bare:
                    // Subtle deterministic riverbank reeds or pebbles right along river/lake edges.
                    if (IsShoreEdge(p, gx, gz))
                    {
                        if ((t.Fertile || t.biome == Habitat.Wetland || t.biome == Habitat.Beach) && (hash % 5 == 0))
                            BuildReed(m, x, y, z, k, sub);
                        else if (hash % 7 == 1)
                            BuildShorePebbles(m, x, y, z, k);
                    }
                    break;
            }
            m.Reset();
        }

        static bool IsShoreEdge(Patch p, int x, int z)
        {
            return p[x - 1, z].Wet || p[x + 1, z].Wet || p[x, z - 1].Wet || p[x, z + 1].Wet;
        }

        static void BuildTree(Voxels m, Tile t, float x, float y, float z, int k, int sub, uint hash, bool far)
        {
            float h = 1.56f + k * .26f;
            switch (t.cover)
            {
                case Cover.Fir:
                    BuildFir(m, x, y, z, h, k, sub, far);
                    break;
                case Cover.Birch:
                    BuildBirch(m, x, y, z, h, k, sub, far);
                    break;
                case Cover.Palm:
                    BuildPalm(m, x, y, z, h, k, sub, far);
                    break;
                case Cover.Acacia:
                    BuildAcacia(m, x, y, z, h, k, sub, far);
                    break;
                default:
                    // Deciduous Oak or Meadow/Grove Apple Fruit Tree (deterministic cluster).
                    bool fruitTree = (t.biome == Habitat.Meadow || t.biome == Habitat.Grove) && (hash % 6 == 0);
                    BuildOak(m, x, y, z, h, k, sub, fruitTree, far);
                    break;
            }
        }

        static void BuildFir(Voxels m, float x, float y, float z, float h, int k, int sub, bool far)
        {
            int bark = Voxels.Dye(0x5b3b28, .92f + (sub % 3) * .06f);
            int leaf = Voxels.Dye(k % 2 == 0 ? 0x265b45 : 0x2f684e, .90f + k * .045f);

            m.surface = 0;
            m.mat = Voxels.MatBark;
            m.BoxAO(x, y, z, .30f, h + .55f, .30f, bark, Voxels.FaceNoBottom, 165, 240);
            if (!far)
                m.BoxAO(x, y, z, .46f, .24f, .46f, Voxels.Dye(bark, .86f), Voxels.FaceNoBottom, 155, 225);

            m.surface = Voxels.Evergreen;
            m.mat = Voxels.MatFoliage;
            int tiers = far ? 3 : 5;
            float baseY = y + h * .44f;
            float stepY = far ? .78f : .50f;
            for (int i = 0; i < tiers; i++)
            {
                float frac = i / (float)(tiers - 1);
                float w = 2.08f - frac * 1.46f;
                float th = far ? .82f : .58f - frac * .08f;
                int c = Voxels.Dye(leaf, .78f + frac * .34f);
                byte aoB = (byte)(172 + (int)(frac * 40));
                m.BoxAO(x, baseY + i * stepY, z, w, th, w, c, Voxels.FaceAll, aoB, 255);
                if (!far && i < 3)
                {
                    // Stepped projecting pine bough tips for handcrafted voxel silhouette.
                    float bx = ((i + sub) % 2 == 0 ? 1 : -1) * (w * .36f);
                    float bz = ((i + k) % 2 == 0 ? 1 : -1) * (w * .24f);
                    m.BoxAO(x + bx, baseY + i * stepY - .06f, z + bz, w * .44f, .34f, w * .44f, Voxels.Dye(c, .92f), Voxels.FaceAll, aoB, 248);
                }
            }
            // Crisp spire tip.
            float spireY = baseY + tiers * stepY - .06f;
            m.BoxAO(x, spireY, z, .38f, .48f, .38f, Voxels.Dye(leaf, 1.16f), Voxels.FaceNoBottom, 210, 255);
        }

        static void BuildBirch(Voxels m, float x, float y, float z, float h, int k, int sub, bool far)
        {
            float trunkH = h + .42f;
            m.surface = 0;
            m.mat = Voxels.MatBark;
            m.BoxAO(x, y, z, .24f, trunkH, .24f, 0xe8dec8, Voxels.FaceNoBottom, 175, 248);
            if (!far)
            {
                // Characteristic horizontal dark charcoal bark dashes on white birch trunk.
                m.Box(x, y + .34f, z, .255f, .075f, .255f, 0x3b3430, Voxels.FaceAll & ~Voxels.FaceTop & ~Voxels.FaceBottom);
                m.Box(x, y + .86f, z, .255f, .065f, .255f, 0x453d38, Voxels.FaceAll & ~Voxels.FaceTop & ~Voxels.FaceBottom);
                m.Box(x, y + 1.38f, z, .255f, .07f, .255f, 0x3b3430, Voxels.FaceAll & ~Voxels.FaceTop & ~Voxels.FaceBottom);
            }

            // Airy sunlit lime-gold birch crown (iconic bright yellow-green accent in 01-Morning).
            int leaf = Voxels.Dye(sub % 3 == 0 ? 0xc7be42 : 0x99bd47, .92f + k * .04f);
            m.surface = Voxels.Leaves;
            m.mat = Voxels.MatFoliage;
            m.BoxAO(x, y + trunkH - .52f, z, 1.48f, .88f, 1.46f, leaf, Voxels.FaceAll, 185, 255);
            m.BoxAO(x + .08f, y + trunkH + .34f, z - .06f, 1.04f, .72f, 1.02f, Voxels.Dye(leaf, 1.12f), Voxels.FaceAll, 205, 255);
            if (!far)
            {
                m.BoxAO(x - .58f, y + trunkH - .18f, z + .34f, .76f, .64f, .78f, Voxels.Dye(leaf, 1.05f), Voxels.FaceAll, 190, 255);
                m.BoxAO(x + .54f, y + trunkH - .36f, z - .36f, .72f, .62f, .74f, Voxels.Dye(leaf, .90f), Voxels.FaceAll, 180, 248);
                m.BoxAO(x, y + trunkH + 1.02f, z, .58f, .38f, .58f, Voxels.Dye(leaf, 1.18f), Voxels.FaceNoBottom, 215, 255);
            }
        }

        static void BuildOak(Voxels m, float x, float y, float z, float h, int k, int sub, bool fruitTree, bool far)
        {
            int bark = 0x6b452e;
            // Warm verdant oak palette + occasional sunlit golden-amber accent tree matching 01-Morning.png.
            int baseLeaf = fruitTree ? 0x4b8738 : (k == 0 && sub % 2 == 0) ? 0xd29c34 : k == 4 ? 0x5d9540 : 0x4a8238;
            int leaf = Voxels.Dye(baseLeaf, .92f + (sub % 4) * .04f);

            m.surface = 0;
            m.mat = Voxels.MatBark;
            m.BoxAO(x, y, z, .34f, h + .22f, .34f, bark, Voxels.FaceNoBottom, 165, 240);
            if (!far)
            {
                // Flared roots & exposed upper fork branches.
                m.BoxAO(x + .14f, y, z, .28f, .24f, .22f, Voxels.Dye(bark, .88f), Voxels.FaceNoBottom, 155, 220);
                m.BoxAO(x - .12f, y, z + .14f, .22f, .20f, .28f, Voxels.Dye(bark, .88f), Voxels.FaceNoBottom, 155, 220);
                m.Box(x - .34f, y + h - .42f, z, .52f, .18f, .18f, Voxels.Dye(bark, .94f), Voxels.FaceAll);
                m.Box(x + .28f, y + h - .28f, z + .24f, .20f, .18f, .44f, Voxels.Dye(bark, .94f), Voxels.FaceAll);
            }

            m.surface = Voxels.Leaves;
            m.mat = Voxels.MatFoliage;
            float cy = y + h - .35f;
            m.BoxAO(x, cy, z, 1.84f, .96f, 1.82f, leaf, Voxels.FaceAll, 175, 252);
            m.BoxAO(x - .10f, cy + .92f, z + .06f, 1.28f, .76f, 1.26f, Voxels.Dye(leaf, 1.13f), Voxels.FaceAll, 200, 255);
            if (!far)
            {
                m.BoxAO(x + .72f, cy + .24f, z + .44f, .92f, .74f, .94f, Voxels.Dye(leaf, 1.07f), Voxels.FaceAll, 185, 255);
                m.BoxAO(x - .74f, cy - .12f, z - .42f, .88f, .78f, .90f, Voxels.Dye(leaf, .87f), Voxels.FaceAll, 168, 245);
                m.BoxAO(x + .22f, cy - .20f, z - .72f, .84f, .68f, .78f, Voxels.Dye(leaf, .93f), Voxels.FaceAll, 172, 248);
                m.BoxAO(x - .14f, cy + 1.62f, z + .04f, .72f, .34f, .70f, Voxels.Dye(leaf, 1.18f), Voxels.FaceNoBottom, 215, 255);

                if (fruitTree)
                {
                    // Distinct bright red orchard apples embedded along outer sunlit crown faces (01-Morning.png).
                    m.surface = 0;
                    m.mat = Voxels.MatDefault;
                    int apple = 0xd63c30, appleHi = 0xe8523d;
                    m.Box(x + .92f, cy + .26f, z + .18f, .16f, .16f, .16f, apple);
                    m.Box(x - .90f, cy + .48f, z + .32f, .16f, .16f, .16f, appleHi);
                    m.Box(x + .24f, cy + .36f, z - .92f, .16f, .16f, .16f, apple);
                    m.Box(x - .28f, cy + .62f, z + .92f, .16f, .16f, .16f, appleHi);
                    m.Box(x + .54f, cy + 1.16f, z + .42f, .15f, .15f, .15f, apple);
                    m.Box(x - .48f, cy + 1.12f, z - .44f, .15f, .15f, .15f, appleHi);
                }
            }
        }

        static void BuildAcacia(Voxels m, float x, float y, float z, float h, int k, int sub, bool far)
        {
            int bark = 0x76553b;
            int leaf = Voxels.Dye(0x8f9937, .92f + k * .04f);
            m.surface = 0;
            m.mat = Voxels.MatBark;
            m.BoxAO(x, y, z, .28f, h * .65f, .28f, bark, Voxels.FaceNoBottom, 168, 240);
            m.BoxAO(x + .26f, y + h * .58f, z + .10f, .22f, h * .55f, .22f, bark, Voxels.FaceAll, 195, 245);
            if (!far)
                m.BoxAO(x - .34f, y + h * .54f, z - .14f, .20f, h * .44f, .20f, bark, Voxels.FaceAll, 195, 245);

            m.surface = Voxels.Evergreen;
            m.mat = Voxels.MatFoliage;
            float cy = y + h * 1.04f;
            m.BoxAO(x + .22f, cy, z + .08f, 2.75f, .42f, 2.55f, leaf, Voxels.FaceAll, 185, 255);
            m.BoxAO(x + .12f, cy + .40f, z + .06f, 1.72f, .28f, 1.62f, Voxels.Dye(leaf, 1.14f), Voxels.FaceNoBottom, 210, 255);
            if (!far)
                m.BoxAO(x - .86f, cy - .18f, z - .42f, 1.38f, .34f, 1.28f, Voxels.Dye(leaf, .92f), Voxels.FaceAll, 185, 250);
        }

        static void BuildPalm(Voxels m, float x, float y, float z, float h, int k, int sub, bool far)
        {
            int bark = 0x8e6945;
            int leaf = Voxels.Dye(0x3a9152, .92f + k * .04f);
            float bend = ((sub % 2) * 2 - 1) * .18f;
            m.surface = 0;
            m.mat = Voxels.MatBark;
            m.BoxAO(x, y, z, .28f, h * .5f, .28f, bark, Voxels.FaceNoBottom, 165, 240);
            m.BoxAO(x + bend, y + h * .46f, z + bend * .5f, .24f, h * .64f, .24f, Voxels.Dye(bark, 1.05f), Voxels.FaceAll, 195, 248);

            float tx = x + bend, ty = y + h * 1.06f, tz = z + bend * .5f;
            if (!far)
            {
                m.Box(tx + .16f, ty - .16f, tz + .12f, .16f, .16f, .16f, 0x5c3e26);
                m.Box(tx - .14f, ty - .18f, tz - .10f, .16f, .16f, .16f, 0x5c3e26);
            }

            m.surface = Voxels.Evergreen;
            m.mat = Voxels.MatFoliage;
            for (int i = -1; i <= 1; i += 2)
            {
                m.BoxAO(tx + i * .72f, ty, tz, 1.48f, .24f, .54f, leaf, Voxels.FaceAll, 195, 255);
                m.BoxAO(tx, ty + .10f, tz + i * .72f, .56f, .24f, 1.48f, Voxels.Dye(leaf, 1.06f), Voxels.FaceAll, 195, 255);
                if (!far)
                {
                    m.BoxAO(tx + i * 1.38f, ty - .24f, tz, .44f, .28f, .40f, Voxels.Dye(leaf, .90f), Voxels.FaceAll, 190, 248);
                    m.BoxAO(tx, ty - .18f, tz + i * 1.38f, .42f, .28f, .44f, Voxels.Dye(leaf, .90f), Voxels.FaceAll, 190, 248);
                }
            }
        }

        static void BuildBoulder(Voxels m, Tile t, float x, float y, float z, int k, int sub, bool far)
        {
            bool ore = t.cover == Cover.Ore;
            bool mossy = !ore && (t.Fertile || t.biome == Habitat.Wetland || t.biome == Habitat.Grove || t.biome == Habitat.Pines);
            int stone = Voxels.Dye(0x8a8780, .92f + (sub % 4) * .04f);
            float h = .30f + k * .09f;

            m.surface = 0;
            m.mat = Voxels.MatStone;
            m.BoxAO(x, y, z, .72f, h, .68f, stone, Voxels.FaceNoBottom, 162, 246);
            if (!far)
            {
                m.BoxAO(x + .30f, y, z - .18f, .44f, h * .76f, .46f, Voxels.Dye(stone, 1.12f), Voxels.FaceNoBottom, 165, 248);
                m.BoxAO(x - .22f, y + h * .58f, z + .14f, .38f, .20f, .36f, Voxels.Dye(stone, .94f), Voxels.FaceNoBottom, 195, 252);
                if (mossy)
                {
                    m.surface = Voxels.Soil;
                    m.mat = Voxels.MatFoliage;
                    m.BoxAO(x - .05f, y + h, z - .02f, .52f, .075f, .48f, 0x5c8742, Voxels.FaceNoBottom, 210, 255);
                }
                else if (ore)
                {
                    // Gleaming copper or iron mineral veins.
                    bool copper = (sub % 2 == 0);
                    int vein = copper ? 0xc97b42 : 0x8da0ab;
                    m.mat = Voxels.MatMetal;
                    m.Box(x + .18f, y + h * .38f, z - .32f, .22f, .16f, .12f, vein);
                    m.Box(x - .24f, y + h * .52f, z + .26f, .18f, .14f, .14f, Voxels.Dye(vein, 1.12f));
                    m.Box(x + .32f, y + h * .55f, z - .16f, .16f, .14f, .16f, copper ? 0x4b8a7d : 0xaabcc6);
                }
            }
            else if (ore)
            {
                m.mat = Voxels.MatMetal;
                m.BoxAO(x + .26f, y, z - .14f, .38f, .28f, .40f, 0xc97b42, Voxels.FaceNoBottom, 175, 248);
            }
        }

        static void BuildShrub(Voxels m, Tile t, float x, float y, float z, int k, int sub)
        {
            int baseCol = Voxels.Dye(0x4b7837, .90f + k * .05f);
            m.surface = Voxels.Leaves;
            m.mat = Voxels.MatFoliage;
            m.BoxAO(x, y, z, .64f, .46f, .64f, baseCol, Voxels.FaceNoBottom, 170, 248);
            m.BoxAO(x + .18f, y + .28f, z - .08f, .44f, .34f, .44f, Voxels.Dye(baseCol, 1.18f), Voxels.FaceAll, 198, 255);
            m.BoxAO(x - .18f, y + .18f, z + .16f, .36f, .28f, .38f, Voxels.Dye(baseCol, .92f), Voxels.FaceNoBottom, 180, 245);
            if (sub % 2 == 0)
            {
                int berry = sub % 4 == 0 ? 0xd4463c : 0xeeb849;
                m.surface = 0;
                m.mat = Voxels.MatDefault;
                m.Box(x - .16f, y + .36f, z - .26f, .10f, .10f, .10f, berry);
                m.Box(x + .22f, y + .48f, z + .12f, .09f, .09f, .09f, berry);
            }
        }

        static void BuildGrass(Voxels m, Tile t, float x, float y, float z, int k, int sub)
        {
            m.surface = Voxels.Blade;
            m.mat = Voxels.MatFoliage;
            int dark = 0x568938, light = 0xa7c552;
            float baseH = .16f + k * .028f;
            m.BoxAO(x - .12f, y, z - .06f, .062f, baseH, .068f, dark, Voxels.FaceNoBottom, 180, 255);
            m.BoxAO(x, y, z + .05f, .070f, baseH + .14f, .072f, light, Voxels.FaceNoBottom, 185, 255);
            m.BoxAO(x + .13f, y, z - .04f, .062f, baseH + .05f, .068f, dark, Voxels.FaceNoBottom, 180, 255);
            if (sub % 2 == 0)
                m.BoxAO(x + .05f, y, z + .14f, .058f, baseH * .85f, .062f, light, Voxels.FaceNoBottom, 185, 255);
        }

        static void BuildReed(Voxels m, float x, float y, float z, int k, int sub)
        {
            m.surface = Voxels.Blade;
            m.mat = Voxels.MatFoliage;
            for (int i = -1; i <= 1; i++)
            {
                float h = (i == 0 ? .76f : .56f) + k * .045f;
                float rx = x + i * .12f + (i == 0 ? 0 : .02f);
                float rz = z + i * .09f - (sub % 3 - 1) * .04f;
                m.BoxAO(rx, y, rz, .062f, h, .064f, i == 0 ? 0x58863c : 0x7ea547, Voxels.FaceNoBottom, 175, 252);
                if (i == 0 || (i == 1 && sub % 2 == 0))
                {
                    // Iconic dark brown cattail seed head on riverbank reeds (01-Morning.png).
                    m.mat = Voxels.MatStraw;
                    m.BoxAO(rx, y + h - .12f, rz, .095f, .20f, .095f, 0x623d28, Voxels.FaceAll, 200, 250);
                    m.mat = Voxels.MatFoliage;
                }
            }
        }

        static void BuildFlower(Voxels m, float x, float y, float z, int k, int sub)
        {
            // Lavender-purple, warm daisy cream, golden buttercup, and coral wildflower clusters (01-Morning.png).
            int bloom = sub == 0 ? 0x9b74cf : sub < 3 ? 0xfff0d8 : sub < 5 ? 0xffb835 : 0xe45e49;
            m.surface = Voxels.Blade;
            m.mat = Voxels.MatFoliage;
            float h1 = .24f + k * .025f;
            float h2 = .18f + (sub % 3) * .025f;
            m.BoxAO(x - .08f, y, z, .055f, h1, .058f, 0x5b8e3b, Voxels.FaceNoBottom, 185, 252);
            m.BoxAO(x + .11f, y, z + .09f, .052f, h2, .055f, 0x7aa846, Voxels.FaceNoBottom, 185, 252);
            m.Box(x - .08f, y + h1, z, .15f, .12f, .15f, bloom, Voxels.FaceAll);
            m.Box(x + .11f, y + h2, z + .09f, .12f, .10f, .12f, Voxels.Dye(bloom, 1.08f), Voxels.FaceAll);
        }

        static void BuildShorePebbles(Voxels m, float x, float y, float z, int k)
        {
            m.surface = Voxels.WetStone;
            m.mat = Voxels.MatStone;
            m.BoxAO(x - .12f, y, z + .08f, .24f, .12f + (k % 2) * .05f, .22f, 0x82847e, Voxels.FaceNoBottom, 175, 246);
            m.BoxAO(x + .16f, y, z - .10f, .18f, .09f, .20f, 0x97968f, Voxels.FaceNoBottom, 180, 248);
        }
    }
}
