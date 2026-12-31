using System;

namespace Genesis
{
    public static partial class Models
    {
        // Style-Guide.md palettes: cream lime plaster, warm ochre, soft limestone, warm sand.
        static readonly int[] plasterTones = { 0xe6d5ba, 0xdfc193, 0xd4cebe, 0xe8cc9e };
        // Style-Guide.md roof palettes: terracotta, verdigris copper, golden thatch, weathered slate.
        static readonly int[] roofTones = { 0xb45633, 0x4d7b70, 0xd89f3c, 0x5c6978 };

        public static int Variant(House h, int seed) => (int)(Dice.Hash(seed, h.style, h.id) % 12);
        public static float Eaves(House h, int seed) =>
            h.kind == Structure.Depot || h.kind == Structure.Hall || h.kind == Structure.Granary ? 2.71f
            : h.kind == Structure.MillHouse ? 2.86f
            : 2.08f + Variant(h, seed) % 3 * .19f;
        public static int Stock(int n, int unit) => n <= 0 ? 0 : Math.Min(6, 1 + (n - 1) / unit);

        public static void Stores(Voxels m, int food, int wood, int stone)
        {
            const int oak = 0x9e683b, sack = 0xd6ba8a, sackTie = 0x6b4328;
            int foodCount = Stock(food, 32);
            for (int i = 0; i < foodCount; i++)
            {
                float z = -.88f + (i % 3) * .56f;
                float y = (i / 3) * .45f;
                if (i % 2 == 0)
                {
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(-1.86f, y, z, .46f, .38f, .44f, i % 3 == 0 ? sack : Voxels.Dye(sack, .93f), Voxels.FaceNoBottom, 185, 252);
                    m.mat = Voxels.MatWood;
                    m.Box(-1.86f, y + .32f, z, .30f, .05f, .28f, sackTie);
                    m.mat = Voxels.MatFabric;
                    m.Box(-1.86f, y + .37f, z, .24f, .08f, .22f, Voxels.Dye(sack, 1.06f));
                }
                else
                {
                    m.mat = Voxels.MatWood;
                    m.BoxAO(-1.86f, y, z, .46f, .43f, .46f, oak, Voxels.FaceNoBottom, 185, 248);
                    m.mat = Voxels.MatMetal;
                    m.Box(-1.86f, y + .11f, z, .48f, .045f, .48f, 0x4c5257);
                    m.Box(-1.86f, y + .31f, z, .48f, .045f, .48f, 0x4c5257);
                    m.mat = Voxels.MatStraw;
                    m.Box(-1.86f, y + .42f, z, .34f, .05f, .34f, 0xf2c95a);
                }
            }

            int woodCount = Stock(wood, 8);
            for (int i = 0; i < woodCount; i++)
            {
                float lx = 1.76f + (i % 2) * .33f;
                float ly = (i / 2) * .28f;
                m.mat = i % 2 == 0 ? Voxels.MatBark : Voxels.MatWood;
                m.flow = Voxels.PackFlow(0, 1);
                m.BoxAO(lx, ly, -.34f, .29f, .26f, 1.44f, i % 2 == 0 ? 0x7d502e : 0xa87141, Voxels.FaceNoBottom, 185, 248);
                m.flow = 0;
                m.mat = Voxels.MatWood;
                m.Box(lx, ly + .03f, -1.07f, .23f, .20f, .02f, 0xdfb982);
                m.Box(lx, ly + .03f, .39f, .23f, .20f, .02f, 0xdfb982);
            }

            int stoneCount = Stock(stone, 6);
            for (int i = 0; i < stoneCount; i++)
            {
                float sy = (i / 2) * .32f;
                float sz = .78f + (i % 2) * .48f;
                m.mat = Voxels.MatStone;
                m.BoxAO(1.86f, sy, sz, .52f, .30f, .42f, i % 2 == 0 ? 0x8f8a83 : 0xa29c93, Voxels.FaceNoBottom, 180, 250);
                m.Box(1.86f, sy + .29f, sz, .46f, .03f, .36f, 0xb2aca3, Voxels.FaceTop);
            }
            m.Reset();
        }

        // Helper for open wrought-iron hanging lantern with exposed glowing amber glass!
        static void HangLantern(Voxels m, float x, float y, float z, float armZ, float scale = 1f)
        {
            const int iron = 0x3b4146;
            m.surface = 0;
            m.mat = Voxels.MatMetal;
            if (Math.Abs(armZ) > .001f)
                m.Box(x, y + .24f * scale, z + armZ * .5f, .055f * scale, .055f * scale, Math.Abs(armZ), iron);
            m.Box(x, y + .19f * scale, z, .19f * scale, .045f * scale, .19f * scale, iron);
            m.Box(x, y - .03f * scale, z, .17f * scale, .04f * scale, .17f * scale, iron);
            for (int ci = -1; ci <= 1; ci += 2)
                for (int cj = -1; cj <= 1; cj += 2)
                    m.Box(x + ci * .072f * scale, y + .01f * scale, z + cj * .072f * scale, .026f * scale, .18f * scale, .026f * scale, iron);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            m.Box(x, y + .01f * scale, z, .145f * scale, .18f * scale, .145f * scale, 0xffcc54);
            m.surface = 0;
        }

        static void Cottage(Voxels m, House h, float x, float y, float z, int seed)
        {
            const int beam = 0x56341e, board = 0x9e683b, slate = 0x8b847c, stoneDark = 0x6f6b66;
            const int copper = 0x4d7b70, gold = 0xdfb14b, bannerBlue = 0x1e4f62;

            // --- COLLAPSED RUIN STATE (integrity041 == 0) ---
            if (h.kind != Structure.Site && h.integrity041 <= 0)
            {
                BuildRuinedBuilding(m, x, y, z, beam, slate, stoneDark);
                return;
            }

            int k = Variant(h, seed);
            float top = Eaves(h, seed);

            // --- 4-STAGE CONSTRUCTION SITE ---
            if (h.kind == Structure.Site)
            {
                BuildSite(m, h.progress, x, y, z, beam, board, slate);
                return;
            }

            // --- DISTINCT 0.4.1 VILLAGE STRUCTURES (all strictly |x|,|z| <= 2.45 & doorway clear!) ---
            switch (h.kind)
            {
                case Structure.Depot:
                    BuildDepot(m, x, y, z, top, beam, board, slate, copper, gold, bannerBlue);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, top, beam, board, slate);
                    return;
                case Structure.MillHouse:
                    BuildMillHouse(m, x, y, z, beam, board, slate, copper, gold);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.86f, beam, board, slate);
                    return;
                case Structure.Bakery:
                    BuildBakery(m, x, y, z, beam, board, slate, gold);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.24f, beam, board, slate);
                    return;
                case Structure.Workshop:
                    BuildWorkshopLot(m, x, y, z, beam, board, slate, gold);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.24f, beam, board, slate);
                    return;
                case Structure.Hall:
                    BuildHallLot(m, x, y, z, beam, board, slate, copper, gold, bannerBlue);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.71f, beam, board, slate);
                    return;
                case Structure.Market:
                    BuildMarketLot(m, x, y, z, beam, board);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.10f, beam, board, slate);
                    return;
                case Structure.Granary:
                    BuildGranaryLot(m, x, y, z, beam, board, slate, copper, gold);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 2.71f, beam, board, slate);
                    return;
                case Structure.Watchtower:
                    BuildWatchtowerLot(m, x, y, z, beam, board, slate, copper, gold, bannerBlue);
                    if (h.integrity041 < 100) BuildDamageOverlay(m, h.integrity041, x, y, z, 3.80f, beam, board, slate);
                    return;
            }

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // --- 3 DISTINCT RESIDENTIAL ARCHETYPES (matches approved 02-Residential-Proposal-A!) ---
            int arch = k % 3;
            int roofIdx = arch == 0 ? (k % 4 == 3 ? 0 : 2)
                        : arch == 1 ? (k % 4 == 3 ? 1 : 0)
                        : (k % 4 == 3 ? 3 : 1);
            int roofCol = roofTones[roofIdx];
            byte roofMat = roofIdx == 0 ? Voxels.MatTile : roofIdx == 1 ? Voxels.MatCopper : roofIdx == 2 ? Voxels.MatStraw : Voxels.MatStone;
            int wallCol = arch == 0 ? Voxels.Dye(board, .94f + (k % 4) * .04f)
                        : arch == 1 ? plasterTones[k % plasterTones.Length]
                        : Voxels.Dye(slate, .96f + (k % 3) * .05f);
            byte wallMat = arch == 0 ? Voxels.MatWood : arch == 1 ? Voxels.MatPlaster : Voxels.MatStone;

            float plinthH = arch == 2 ? .40f : .28f;
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 2.98f, plinthH, 2.94f, stoneDark, Voxels.FaceNoBottom, 162, 240);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.41f, 0, j * 1.39f, .24f, plinthH + .05f, .24f, 0x9f9990, Voxels.FaceNoBottom, 168, 248);

            m.mat = wallMat;
            if (arch == 0) m.flow = Voxels.PackFlow(1, 0);
            BAO(0, plinthH, 0, 2.72f, top - plinthH, 2.68f, wallCol, Voxels.FaceNoBottom, 224, 198);
            m.flow = 0;

            if (arch == 0)
            {
                m.mat = Voxels.MatTimber;
                for (int c = 0; c < 6; c++)
                {
                    float ly = plinthH + .06f + c * .27f;
                    if (ly + .18f > top) break;
                    int logC = Voxels.Dye(c % 2 == 0 ? board : 0x8a5832, .94f);
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                        {
                            B(i * 1.44f, ly, j * 1.30f, .24f, .19f, .19f, logC);
                            B(i * 1.30f, ly + .08f, j * 1.42f, .19f, .19f, .24f, Voxels.Dye(logC, .92f));
                        }
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    B(0, top - .16f, i * 1.38f, 2.94f, .16f, .14f, beam);
                    B(i * 1.38f, top - .16f, 0, .14f, .16f, 2.86f, beam);
                }
            }
            else if (arch == 1)
            {
                m.mat = Voxels.MatTimber;
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int j = -1; j <= 1; j += 2)
                        BAO(i * 1.35f, plinthH, j * 1.33f, .20f, top - plinthH, .20f, beam, Voxels.FaceNoBottom, 200, 238);
                    B(0, top - .16f, i * 1.37f, 2.90f, .16f, .12f, beam);
                    B(i * 1.37f, top - .16f, 0, .12f, .16f, 2.82f, beam);
                    B(0, 1.36f, i * 1.365f, 2.74f, .11f, .09f, beam);
                    B(i * 1.365f, 1.36f, 0, .09f, .11f, 2.70f, beam);
                    B(i * 1.37f, plinthH, 0, .11f, top - plinthH, .12f, beam);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        B(i * 1.37f, 1.48f, j * .96f, .09f, .22f, .14f, beam);
                        B(i * 1.37f, 1.66f, j * 1.12f, .09f, .22f, .14f, beam);
                    }
                }
            }
            else
            {
                m.mat = Voxels.MatStone;
                for (int c = 0; c < 5; c++)
                {
                    float qy = plinthH + c * .32f;
                    if (qy + .26f > top) break;
                    bool wide = (c % 2 == 0);
                    int qc = wide ? 0xa59f96 : 0x938d84;
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                            B(i * 1.35f, qy, j * 1.33f, wide ? .26f : .18f, .24f, wide ? .18f : .26f, qc);
                }
                m.mat = Voxels.MatTimber;
                for (int i = -1; i <= 1; i += 2)
                {
                    B(0, top - .16f, i * 1.38f, 2.88f, .15f, .14f, beam);
                    B(i * 1.38f, top - .16f, 0, .14f, .15f, 2.84f, beam);
                }
            }

            int shutterCol = roofIdx == 1 ? 0x3b635a : roofIdx == 0 ? 0x497979 : 0x6e4730;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    float wx = i * .86f;
                    float wz = j * 1.36f;
                    float dir = j;
                    m.mat = arch == 2 ? Voxels.MatStone : Voxels.MatTimber;
                    B(wx, .74f, wz, .54f, .76f, .09f, arch == 2 ? 0xa49d94 : beam);
                    m.surface = Voxels.Pane;
                    m.mat = Voxels.MatGlass;
                    B(wx, .82f, wz + dir * .045f, .40f, .58f, .035f, 0xffbe59);
                    m.surface = 0;
                    m.mat = Voxels.MatTimber;
                    B(wx, .81f, wz + dir * .072f, .048f, .60f, .038f, beam);
                    B(wx, 1.09f, wz + dir * .072f, .42f, .048f, .038f, beam);
                    m.mat = Voxels.MatWood;
                    B(wx, .70f, wz + dir * .075f, .68f, .08f, .16f, board);
                    B(wx + i * .32f, .80f, wz + dir * .058f, .17f, .62f, .06f, shutterCol);
                    if (j < 0 && (arch == 1 || k % 2 == 0))
                    {
                        B(wx, .58f, wz - .12f, .56f, .14f, .16f, 0x6f472d);
                        m.mat = Voxels.MatFoliage;
                        B(wx, .71f, wz - .12f, .50f, .10f, .13f, 0x4b7e38);
                        m.mat = Voxels.MatDefault;
                        int fl = (k + i) % 2 == 0 ? 0xd94436 : 0xf2be42;
                        B(wx - .14f, .79f, wz - .13f, .09f, .08f, .09f, fl);
                        B(wx + .02f, .80f, wz - .12f, .10f, .09f, .09f, 0xfff0d4);
                        B(wx + .15f, .78f, wz - .13f, .09f, .08f, .09f, fl);
                    }
                }

            for (int i = -1; i <= 1; i += 2)
            {
                float sx = i * 1.37f;
                m.mat = Voxels.MatTimber;
                B(sx, .80f, -.45f, .09f, .64f, .46f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(sx + i * .04f, .87f, -.45f, .035f, .48f, .34f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
                B(sx + i * .065f, .87f, -.45f, .035f, .50f, .045f, beam);
                B(sx + i * .065f, 1.09f, -.45f, .035f, .045f, .36f, beam);
            }

            const float doorW = .78f;
            m.mat = Voxels.MatTimber;
            B(0, .16f, -1.36f, doorW + .18f, 1.62f, .11f, beam);
            m.mat = Voxels.MatWood;
            m.flow = Voxels.PackFlow(0, 1);
            for (int i = 0; i < 4; i++)
                B(doorW * (i - 1.5f) / 4f, .18f, -1.425f, doorW * .235f, 1.48f, .06f, Voxels.Dye(board, .90f + i * .04f));
            m.flow = 0;
            m.mat = Voxels.MatMetal;
            B(-.24f, 1.32f, -1.46f, .24f, .05f, .025f, 0x3b4045);
            B(-.24f, .52f, -1.46f, .24f, .05f, .025f, 0x3b4045);
            B(.22f, .90f, -1.47f, .072f, .078f, .05f, gold);
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.62f, doorW + .42f, .15f, .44f, 0x999288, Voxels.FaceNoBottom, 175, 248);
            m.mat = roofMat;
            BAO(0, 1.78f, -1.58f, doorW + .58f, .14f, .56f, roofCol, Voxels.FaceAll, 195, 255);
            m.mat = Voxels.MatTimber;
            B(0, 1.91f, -1.56f, doorW + .52f, .08f, .24f, beam);
            HangLantern(m, x - .56f, y + 1.47f, z - 1.59f, .20f, 1f);

            bool hipped = (k % 4 == 1 && arch != 0);
            bool transverse = (k % 3 == 2 && !hipped);
            m.mat = roofMat;
            for (int i = 0; i < 6; i++)
            {
                float d = 3.44f - .56f * i;
                float ry = top + i * .22f;
                float w = hipped ? (3.44f - .44f * i) : 3.56f;
                int tc = Voxels.Dye(roofCol, .88f + i * .044f);
                byte aoB = (byte)(190 + i * 10);
                if (transverse)
                    BAO(0, ry, 0, d, .23f, w, tc, Voxels.FaceAll, aoB, 255);
                else
                    BAO(0, ry, 0, w, .23f, d, tc, Voxels.FaceAll, aoB, 255);
            }
            m.mat = Voxels.MatTimber;
            float ridgeLen = hipped ? 1.32f : 3.62f;
            if (transverse)
                B(0, top + 1.32f, 0, .24f, .14f, ridgeLen, beam);
            else
                B(0, top + 1.32f, 0, ridgeLen, .14f, .24f, beam);
            if (roofIdx == 2 && !hipped)
            {
                for (int p = -2; p <= 2; p++)
                {
                    if (transverse)
                        B(0, top + 1.40f, p * .68f, .44f, .12f, .10f, board);
                    else
                        B(p * .68f, top + 1.40f, 0, .10f, .12f, .44f, board);
                }
            }

            if (!hipped)
            {
                m.mat = arch == 1 ? Voxels.MatPlaster : Voxels.MatWood;
                for (int i = 0; i < 4; i++)
                {
                    float gw = 2.40f - i * .56f;
                    float gy = top + i * .22f;
                    if (transverse)
                        B(0, gy, 0, gw, .22f, 2.74f, arch == 1 ? wallCol : Voxels.Dye(board, .92f));
                    else
                        B(0, gy, 0, 2.74f, .22f, gw, arch == 1 ? wallCol : Voxels.Dye(board, .92f));
                }
            }

            if (!transverse && (k % 2 == 0))
            {
                m.mat = Voxels.MatPlaster;
                B(0, top + .38f, -1.16f, .64f, .52f, .52f, plasterTones[0]);
                m.mat = Voxels.MatTimber;
                B(0, top + .46f, -1.43f, .42f, .38f, .06f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(0, top + .50f, -1.46f, .30f, .28f, .03f, 0xffbe59);
                m.surface = 0;
                m.mat = roofMat;
                B(0, top + .88f, -1.20f, .82f, .16f, .68f, Voxels.Dye(roofCol, 1.06f));
                B(0, top + 1.02f, -1.16f, .48f, .12f, .56f, Voxels.Dye(roofCol, 1.12f));
            }

            m.mat = Voxels.MatStone;
            float cx = k % 2 == 0 ? .84f : -.84f;
            BAO(cx, top, .54f, .42f, 1.66f, .44f, arch == 2 ? slate : 0x915b4b, Voxels.FaceNoBottom, 195, 250);
            BAO(cx, top + 1.60f, .54f, .54f, .15f, .56f, 0xa29b91, Voxels.FaceAll, 215, 255);
            B(cx, top + 1.74f, .54f, .28f, .08f, .30f, 0x3b3836);

            for (int i = 0; i < 5; i++)
            {
                m.mat = i % 2 == 0 ? Voxels.MatBark : Voxels.MatWood;
                B(-1.68f - (i % 2) * .25f, (i / 2) * .20f, .42f, .24f, .20f, 1.06f, i % 2 == 0 ? 0x865633 : beam, Voxels.FaceNoBottom);
            }
            m.mat = Voxels.MatWood;
            BAO(1.78f, 0, -.76f, .44f, .42f, .44f, board, Voxels.FaceNoBottom, 180, 248);
            m.mat = Voxels.MatMetal;
            B(1.78f, .12f, -.76f, .46f, .045f, .46f, 0x4b5156);
            B(1.78f, .32f, -.76f, .46f, .045f, .46f, 0x4b5156);
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                BAO(i * 1.94f, 0, 1.74f, .13f, .70f, .13f, beam, Voxels.FaceNoBottom, 175, 245);
                m.mat = Voxels.MatWood;
                B(i * 1.38f, .42f, 1.74f, 1.12f, .12f, .10f, board);
                B(i * 1.38f, .20f, 1.74f, 1.12f, .10f, .10f, Voxels.Dye(board, .92f));
                m.mat = Voxels.MatTimber;
            }

            if (h.integrity041 < 100)
                BuildDamageOverlay(m, h.integrity041, x, y, z, top, beam, board, slate);
            m.Reset();
        }

        // =========================================================================
        // DISTINCT 0.4.1 VILLAGE LANDMARK BUILDINGS (all strictly |x|,|z| <= 2.45!)
        // =========================================================================
        static void BuildMillHouse(Voxels m, float x, float y, float z, int beam, int board, int slate, int copper, int gold)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Massive stone foundation + tapered half-timbered mill tower.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.06f, .96f, 2.98f, slate, Voxels.FaceNoBottom, 162, 244);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.44f, 0, j * 1.40f, .28f, 1.00f, .28f, 0xa39c92, Voxels.FaceNoBottom, 168, 250);

            // Half-timbered plaster mill body (y = 0.96..2.86).
            m.mat = Voxels.MatPlaster;
            BAO(0, .96f, 0, 2.74f, 1.90f, 2.66f, plasterTones[0], Voxels.FaceNoBottom, 218, 200);
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.37f, .96f, j * 1.33f, .20f, 1.92f, .20f, beam, Voxels.FaceNoBottom, 200, 244);
                B(0, 1.88f, i * 1.35f, 2.86f, .13f, .11f, beam);
                B(i * 1.37f, 1.88f, 0, .11f, .13f, 2.78f, beam);
                B(0, 2.74f, i * 1.37f, 2.94f, .16f, .14f, beam);
            }
            // Doorway, stone step & glowing hanging lantern (doorway corridor strictly clear!).
            B(0, .14f, -1.46f, 1.02f, 1.62f, .12f, beam);
            m.mat = Voxels.MatWood;
            B(0, .16f, -1.52f, .82f, 1.48f, .06f, board);
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.66f, 1.24f, .15f, .40f, 0x9b948a, Voxels.FaceNoBottom, 175, 248);
            HangLantern(m, x - .66f, y + 1.52f, z - 1.60f, .18f, 1.05f);
            // Warm glowing loft & side windows.
            m.surface = Voxels.Pane;
            m.mat = Voxels.MatGlass;
            B(.88f, 1.18f, -1.38f, .42f, .52f, .04f, 0xffbe59);
            B(-1.40f, 1.22f, 0, .04f, .56f, .46f, 0xffbe59);
            m.surface = 0;

            // Stepped verdigris patinated copper gable roof (ridge along Z).
            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 6; i++)
                BAO(0, 2.86f + i * .22f, 0, 3.46f - i * .54f, .23f, 3.38f,
                    Voxels.Dye(copper, .86f + i * .05f), Voxels.FaceAll, (byte)(190 + i * 10), 255);
            m.mat = Voxels.MatTimber;
            B(0, 4.18f, 0, .24f, .16f, 3.48f, beam);

            // Signature Mill Sails perched high on the front gable (y = 1.88..4.68 > 1.56, z = -1.56 > -1.7, |x| <= 1.82)!
            m.mat = Voxels.MatMetal;
            B(0, 3.22f, -1.52f, .30f, .30f, .34f, gold);
            m.mat = Voxels.MatTimber;
            B(0, 3.28f, -1.60f, 3.44f, .14f, .12f, beam);
            B(0, 1.92f, -1.60f, .14f, 2.82f, .12f, beam);
            // Stepped cream canvas windmill sail panels!
            m.mat = Voxels.MatFabric;
            B(1.06f, 3.38f, -1.62f, 1.16f, .44f, .07f, 0xf2e3c4);
            B(-1.06f, 2.86f, -1.62f, 1.16f, .44f, .07f, 0xf2e3c4);
            B(.24f, 3.54f, -1.62f, .44f, 1.12f, .07f, 0xead8b5);
            B(-.24f, 2.04f, -1.62f, .44f, 1.12f, .07f, 0xead8b5);

            // Side spoked timber mill wheel mounted cleanly on east stone corbel (x = 1.66..2.06 <= 2.45!).
            m.mat = Voxels.MatTimber;
            B(1.66f, 1.02f, 0, .38f, .22f, .22f, beam);
            for (int s = 0; s < 8; s++)
            {
                float a = s * (float)(Math.PI * 0.25);
                float sy = (float)Math.Sin(a), cz = (float)Math.Cos(a);
                B(1.86f, 1.12f + sy * .84f - .09f, cz * .84f, .32f, .18f, .18f, s % 2 == 0 ? board : beam);
            }
            // Stacked flour sacks on west side!
            m.mat = Voxels.MatFabric;
            BAO(-1.82f, 0, -.36f, .46f, .44f, .44f, 0xd8be90, Voxels.FaceNoBottom, 185, 252);
            BAO(-1.82f, 0, .20f, .44f, .38f, .42f, 0xccb082, Voxels.FaceNoBottom, 185, 250);
        }

        static void BuildBakery(Voxels m, float x, float y, float z, int beam, int board, int slate, int gold)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Warm ochre plaster + dark half-timber bakery cottage.
            m.mat = Voxels.MatStone;
            BAO(-.15f, 0, 0, 2.86f, .30f, 2.82f, slate, Voxels.FaceNoBottom, 165, 244);
            m.mat = Voxels.MatPlaster;
            BAO(-.15f, .30f, 0, 2.60f, 1.94f, 2.56f, 0xe8cc9e, Voxels.FaceNoBottom, 218, 200);
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(-.15f + i * 1.30f, .30f, j * 1.28f, .18f, 1.94f, .18f, beam, Voxels.FaceNoBottom, 200, 244);

            // Doorway, stone step & glowing porch lantern.
            B(-.15f, .16f, -1.32f, .96f, 1.60f, .12f, beam);
            m.mat = Voxels.MatWood;
            B(-.15f, .18f, -1.38f, .78f, 1.48f, .06f, board);
            m.mat = Voxels.MatStone;
            BAO(-.15f, 0, -1.58f, 1.18f, .15f, .40f, 0x9b948a, Voxels.FaceNoBottom, 175, 248);
            HangLantern(m, x + .46f, y + 1.50f, z - 1.52f, .18f, 1f);

            // Front Bread Display Rack & Golden Loaves on west of doorway (x = -1.04 -> safely outside |x| < 0.31!).
            m.mat = Voxels.MatWood;
            BAO(-1.04f, .52f, -1.46f, .72f, .10f, .34f, board, Voxels.FaceAll, 200, 252);
            B(-1.04f, 1.38f, -1.48f, .80f, .12f, .42f, 0xb45633);
            m.mat = Voxels.MatStraw;
            B(-1.20f, .62f, -1.46f, .22f, .13f, .22f, 0xe4a23c);
            B(-.94f, .62f, -1.46f, .22f, .14f, .22f, 0xd68e2e);
            B(-.72f, .62f, -1.46f, .18f, .12f, .20f, 0xeea944);

            // Prominent Domed Stone & Brick Bread Oven projecting on east side (x = 1.62, max X = 2.26 <= 2.45!).
            m.mat = Voxels.MatStone;
            BAO(1.62f, 0, .12f, 1.24f, .92f, 1.38f, 0x877e75, Voxels.FaceNoBottom, 165, 246);
            m.mat = Voxels.MatTile;
            BAO(1.62f, .92f, .12f, 1.12f, .46f, 1.22f, 0xa8553b, Voxels.FaceAll, 200, 252);
            BAO(1.62f, 1.38f, .12f, .82f, .28f, .92f, 0xb86245, Voxels.FaceAll, 210, 255);
            // Glowing orange oven mouth facing -Z!
            m.surface = Voxels.Flame;
            m.mat = Voxels.MatDefault;
            B(1.62f, .52f, -.59f, .54f, .46f, .08f, 0xff7b1c);
            m.surface = 0;
            // Tall smoky brick bakery chimney rising cleanly above oven.
            m.mat = Voxels.MatStone;
            BAO(1.52f, 1.62f, .28f, .54f, 2.22f, .54f, 0x915b4b, Voxels.FaceNoBottom, 195, 252);
            BAO(1.52f, 3.80f, .28f, .68f, .16f, .68f, 0xa39c92, Voxels.FaceAll, 215, 255);

            // Warm Terracotta Clay Tile Pitched Roof.
            m.mat = Voxels.MatTile;
            for (int i = 0; i < 6; i++)
                BAO(-.15f, 2.24f + i * .22f, 0, 3.24f, .23f, 3.26f - i * .52f,
                    Voxels.Dye(0xb45633, .88f + i * .045f), Voxels.FaceAll, (byte)(190 + i * 10), 255);
            m.mat = Voxels.MatTimber;
            B(-.15f, 3.56f, 0, 3.34f, .14f, .24f, beam);

            // Baker's stacked firewood & flour sack on west side (x = -1.84).
            m.mat = Voxels.MatFabric;
            BAO(-1.82f, 0, -.52f, .44f, .44f, .44f, 0xd8be90, Voxels.FaceNoBottom, 185, 252);
            for (int i = 0; i < 4; i++)
            {
                m.mat = Voxels.MatBark;
                B(-1.82f, (i / 2) * .20f, .38f + (i % 2) * .26f, .42f, .19f, .24f, 0x7c4e2c, Voxels.FaceNoBottom);
            }
        }

        static void BuildWorkshopLot(Voxels m, float x, float y, float z, int beam, int board, int slate, int gold)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Heavy cobble/stone smithy floor slab (within |x|,|z| <= 2.30).
            m.mat = Voxels.MatStone;
            BAO(0, 0, .10f, 4.30f, .18f, 3.24f, 0x75716c, Voxels.FaceNoBottom, 165, 242);

            // Left closed timber-and-stone craft shed + right open forge & anvil bay!
            BAO(-1.05f, .18f, .40f, 2.04f, 2.06f, 2.36f, slate, Voxels.FaceNoBottom, 185, 244);
            m.mat = Voxels.MatTimber;
            B(-1.05f, .18f, -.82f, .86f, 1.50f, .10f, beam);
            m.mat = Voxels.MatWood;
            B(-1.05f, .20f, -.87f, .70f, 1.40f, .06f, board);

            // Brick forge hearth & tall forge chimney on back-right.
            m.mat = Voxels.MatStone;
            BAO(1.22f, .18f, .78f, 1.42f, 1.04f, 1.24f, slate, Voxels.FaceNoBottom, 180, 246);
            BAO(1.22f, 1.22f, .96f, 1.08f, 2.74f, .86f, 0x8e5645, Voxels.FaceNoBottom, 195, 250);
            BAO(1.22f, 3.92f, .96f, 1.24f, .18f, 1.02f, 0xa29c92, Voxels.FaceAll, 215, 255);
            // Roaring glowing forge coals & flames!
            m.surface = Voxels.Flame;
            m.mat = Voxels.MatDefault;
            B(1.22f, 1.20f, .48f, .74f, .16f, .52f, 0xe84814);
            B(1.22f, 1.36f, .48f, .44f, .40f, .36f, 0xffae34);
            m.surface = 0;

            // Open timber forge shelter columns & pitched terracotta roof!
            m.mat = Voxels.MatTimber;
            BAO(1.98f, .18f, -1.24f, .18f, 2.06f, .18f, beam, Voxels.FaceNoBottom, 185, 246);
            BAO(1.98f, .18f, 1.48f, .18f, 2.52f, .18f, beam, Voxels.FaceNoBottom, 185, 246);
            HangLantern(m, x + 1.98f, y + 1.66f, z - 1.44f, .20f, 1f);
            m.mat = Voxels.MatTile;
            for (int i = 0; i < 4; i++)
                BAO(0, 2.22f + i * .18f, -1.10f + i * .78f, 4.46f, .19f, .86f,
                    Voxels.Dye(0xb45633, .90f + i * .05f), Voxels.FaceAll, (byte)(195 + i * 12), 255);

            // Hammered Iron Anvil on Oak Stump + Quenching Trough + Workbench (strictly clear of doorway!).
            m.mat = Voxels.MatBark;
            BAO(.92f, .18f, -.52f, .48f, .52f, .48f, 0x6b452c, Voxels.FaceNoBottom, 180, 244);
            m.mat = Voxels.MatMetal;
            BAO(.92f, .70f, -.52f, .42f, .14f, .28f, 0x454c52, Voxels.FaceAll, 200, 250);
            BAO(.96f, .84f, -.52f, .62f, .16f, .28f, 0x5c6670, Voxels.FaceAll, 215, 255);
            B(1.36f, .88f, -.52f, .22f, .11f, .16f, 0x707b84);
            // Stone water quenching trough.
            m.mat = Voxels.MatStone;
            BAO(1.76f, .18f, -.42f, .54f, .44f, .52f, slate, Voxels.FaceNoBottom, 180, 246);
            m.mat = Voxels.MatGlass;
            B(1.76f, .58f, -.42f, .38f, .05f, .36f, 0x3b8ea3, Voxels.FaceTop);
            // Hanging tool rack on shed wall.
            m.mat = Voxels.MatWood;
            B(.02f, .96f, -.40f, .08f, .54f, .96f, board);
            m.mat = Voxels.MatMetal;
            B(.07f, 1.12f, -.60f, .05f, .26f, .14f, 0x8ea0aa);
            B(.07f, 1.12f, -.22f, .05f, .30f, .12f, 0x8ea0aa);
        }

        static void BuildHallLot(Voxels m, float x, float y, float z, int beam, int board, int slate, int copper, int gold, int bannerBlue)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Grand stone podium & wide entrance steps (y <= 0.16, |x|,|z| <= 2.42!).
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.68f, .36f, 3.12f, slate, Voxels.FaceNoBottom, 160, 244);
            BAO(0, 0, -1.72f, 2.04f, .16f, .44f, 0xa39c92, Voxels.FaceNoBottom, 175, 248);

            // Cream plaster + carved dark timber grand hall facade.
            m.mat = Voxels.MatPlaster;
            BAO(0, .36f, 0, 3.42f, 2.36f, 2.86f, plasterTones[0], Voxels.FaceNoBottom, 222, 198);
            m.mat = Voxels.MatTimber;
            for (int i = -2; i <= 2; i++)
            {
                float cx = i * .84f;
                BAO(cx, .36f, -1.44f, .18f, 2.36f, .18f, beam, Voxels.FaceNoBottom, 195, 245);
                BAO(cx, .36f, 1.44f, .18f, 2.36f, .18f, beam, Voxels.FaceNoBottom, 195, 245);
            }
            B(0, 1.72f, -1.46f, 3.56f, .14f, .12f, beam);
            B(0, 2.60f, -1.48f, 3.66f, .16f, .16f, beam);

            // Grand double oak doors + twin glowing hall windows + twin hanging lanterns!
            m.mat = Voxels.MatWood;
            B(0, .20f, -1.48f, 1.44f, 1.50f, .08f, board);
            m.mat = Voxels.MatMetal;
            B(-.16f, .92f, -1.53f, .08f, .10f, .05f, gold);
            B(.16f, .92f, -1.53f, .08f, .10f, .05f, gold);
            for (int s = -1; s <= 1; s += 2)
            {
                m.mat = Voxels.MatTimber;
                B(s * 1.24f, .86f, -1.47f, .52f, .82f, .10f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(s * 1.24f, .94f, -1.51f, .38f, .64f, .04f, 0xffbe59);
                m.surface = 0;
                HangLantern(m, x + s * .86f, y + 1.50f, z - 1.62f, .18f, 1.05f);
            }

            // Sweeping stepped verdigris copper roof!
            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 6; i++)
                BAO(0, 2.72f + i * .23f, 0, 4.18f, .24f, 3.68f - i * .58f,
                    Voxels.Dye(i % 2 == 0 ? copper : 0x57897c, .86f + i * .045f), Voxels.FaceAll, (byte)(188 + i * 10), 255);
            m.mat = Voxels.MatTimber;
            B(0, 4.10f, 0, 4.28f, .16f, .24f, beam);

            // Rooftop Lantern Cupola + Stepped Golden Sunrise Finial (01-Morning centerpiece!).
            m.mat = Voxels.MatTimber;
            BAO(0, 4.08f, 0, .96f, .22f, .96f, beam, Voxels.FaceNoBottom, 200, 248);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    B(i * .36f, 4.30f, j * .36f, .11f, .60f, .11f, beam);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            B(0, 4.36f, 0, .58f, .46f, .58f, 0xffd254);
            m.surface = 0;
            m.mat = Voxels.MatCopper;
            BAO(0, 4.88f, 0, 1.24f, .20f, 1.24f, copper, Voxels.FaceAll, 205, 255);
            BAO(0, 5.06f, 0, .74f, .18f, .74f, 0x5c8e80, Voxels.FaceAll, 215, 255);
            m.mat = Voxels.MatMetal;
            B(0, 5.24f, 0, .10f, .26f, .10f, gold);
            B(0, 5.48f, 0, .64f, .08f, .09f, gold);
            B(0, 5.56f, 0, .40f, .20f, .09f, 0xf5cd63);
            B(0, 5.76f, 0, .08f, .20f, .08f, 0xf5cd63);

            // Tall Royal Teal & Gold Sunrise Banner hanging under front gable (y = 1.94..2.94, clear of doorway!).
            m.surface = Voxels.Banner;
            m.mat = Voxels.MatFabric;
            B(0, 1.96f, -1.56f, .92f, .96f, .06f, bannerBlue);
            m.mat = Voxels.MatMetal;
            B(0, 2.34f, -1.60f, .58f, .06f, .04f, gold);
            B(0, 2.41f, -1.60f, .38f, .16f, .04f, 0xf5cd63);
            B(0, 2.58f, -1.60f, .12f, .12f, .04f, 0xf5cd63);
            m.surface = 0;
        }

        static void BuildMarketLot(Voxels m, float x, float y, float z, int beam, int board)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Cobblestone market square base (leaves center walkway |x| < 0.45 wide open!).
            m.surface = Voxels.Road;
            m.mat = Voxels.MatCobble;
            BAO(0, 0, .20f, 4.44f, .09f, 3.60f, 0x8f8b84, Voxels.FaceNoBottom, 180, 245);
            m.surface = 0;

            // Twin colorful market stalls on west (-1.22) and east (+1.22), each strictly within |x| <= 2.32!
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 1.24f;
                int stripeA = side < 0 ? 0xb84634 : 0x266570;
                const int cream = 0xf2e4cc;

                m.mat = Voxels.MatTimber;
                for (int px = -1; px <= 1; px += 2)
                {
                    BAO(sx + px * .82f, .09f, -1.04f, .13f, 1.94f, .13f, beam, Voxels.FaceNoBottom, 180, 248);
                    BAO(sx + px * .82f, .09f, 1.10f, .13f, 2.24f, .13f, beam, Voxels.FaceNoBottom, 180, 248);
                }
                // Vendor counter & display crates.
                m.mat = Voxels.MatWood;
                BAO(sx, .09f, .18f, 1.72f, .80f, 1.56f, Voxels.Dye(board, .92f), Voxels.FaceNoBottom, 180, 246);
                BAO(sx, .89f, .18f, 1.82f, .09f, 1.66f, board, Voxels.FaceAll, 210, 255);

                // Colorful produce displays: red apples, golden bread/grain, fresh greens, grain sacks!
                m.mat = Voxels.MatDefault;
                B(sx - .42f, .98f, -.18f, .44f, .18f, .44f, side < 0 ? 0xd43b2f : 0x5c963d);
                m.mat = Voxels.MatStraw;
                B(sx + .28f, .98f, -.14f, .48f, .18f, .46f, 0xe8b23a);
                m.mat = Voxels.MatFabric;
                BAO(sx, .98f, .52f, .62f, .32f, .46f, 0xd8be90, Voxels.FaceNoBottom, 200, 252);

                // Striped woven fabric awning!
                m.mat = Voxels.MatFabric;
                for (int st = 0; st < 5; st++)
                {
                    float ax = sx - .76f + st * .38f;
                    int sc = (st % 2 == 0) ? stripeA : cream;
                    BAO(ax, 2.18f, .64f, .37f, .11f, .98f, sc, Voxels.FaceAll, 210, 255);
                    BAO(ax, 2.02f, -.32f, .37f, .11f, 1.04f, sc, Voxels.FaceAll, 205, 252);
                    B(ax, 1.84f, -.84f, .36f, .18f, .06f, Voxels.Dye(sc, .92f));
                }
                HangLantern(m, x + sx - side * .74f, y + 1.66f, z - 1.10f, .12f, .90f);
            }
        }

        static void BuildGranaryLot(Voxels m, float x, float y, float z, int beam, int board, int slate, int copper, int gold)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Elevated stone foundation piers (protecting grain from damp) + timber granary hall.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.24f, .44f, 3.04f, slate, Voxels.FaceNoBottom, 160, 242);
            m.mat = Voxels.MatWood;
            m.flow = Voxels.PackFlow(1, 0);
            BAO(0, .44f, 0, 2.94f, 2.26f, 2.76f, 0x946137, Voxels.FaceNoBottom, 210, 198);
            m.flow = 0;
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.47f, .44f, j * 1.38f, .22f, 2.28f, .22f, beam, Voxels.FaceNoBottom, 200, 245);
            B(0, 1.84f, -1.40f, 3.08f, .14f, .12f, beam);

            // Wide iron-strapped double grain doors + stone step.
            B(0, .18f, -1.42f, 1.56f, 1.62f, .12f, beam);
            m.mat = Voxels.MatWood;
            B(0, .20f, -1.48f, 1.38f, 1.48f, .06f, board);
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.66f, 1.78f, .16f, .42f, 0x9c958b, Voxels.FaceNoBottom, 175, 248);

            // Twin glowing entrance lanterns!
            HangLantern(m, x - 1.02f, y + 1.52f, z - 1.62f, .20f, 1.05f);
            HangLantern(m, x + 1.02f, y + 1.52f, z - 1.62f, .20f, 1.05f);

            // Verdigris copper roof + protruding grain-hoist dormer beam!
            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 6; i++)
                BAO(0, 2.70f + i * .23f, 0, 3.68f, .24f, 3.52f - i * .56f,
                    Voxels.Dye(copper, .86f + i * .055f), Voxels.FaceAll, (byte)(188 + i * 11), 255);
            m.mat = Voxels.MatTimber;
            B(0, 4.08f, 0, 3.78f, .16f, .24f, beam);
            // Grain hoist beam & hanging sack hook above front gable!
            B(0, 3.30f, -1.66f, .16f, .16f, .82f, beam);
            m.mat = Voxels.MatStraw;
            B(0, 2.76f, -1.96f, .05f, .54f, .05f, 0xd4b270);
            m.mat = Voxels.MatMetal;
            B(0, 2.68f, -1.96f, .12f, .12f, .12f, gold);

            // Plump stacked grain sacks & flour barrels flanking both sides (|x| <= 2.15).
            for (int s = -1; s <= 1; s += 2)
            {
                m.mat = Voxels.MatFabric;
                BAO(s * 1.84f, 0, -.52f, .46f, .44f, .46f, 0xd8be90, Voxels.FaceNoBottom, 185, 252);
                BAO(s * 1.84f, 0, .06f, .46f, .40f, .44f, 0xcab082, Voxels.FaceNoBottom, 185, 250);
                m.mat = Voxels.MatWood;
                BAO(s * 1.84f, 0, .64f, .46f, .48f, .46f, board, Voxels.FaceNoBottom, 185, 248);
            }
        }

        static void BuildWatchtowerLot(Voxels m, float x, float y, float z, int beam, int board, int slate, int copper, int gold, int bannerBlue)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Battered ashlar stone base tower (y = 0..2.52) with corner quoins & doorway.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 2.52f, .52f, 2.52f, 0x736f69, Voxels.FaceNoBottom, 160, 240);
            BAO(0, .52f, 0, 2.26f, 2.02f, 2.26f, slate, Voxels.FaceNoBottom, 185, 245);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    B(i * 1.12f, .64f, j * 1.12f, .24f, .36f, .24f, 0xa39d94);
                    B(i * 1.12f, 1.48f, j * 1.12f, .24f, .36f, .24f, 0xa39d94);
                }
            // Door & stone step (doorway corridor strictly clear!).
            m.mat = Voxels.MatTimber;
            B(0, .16f, -1.16f, .92f, 1.54f, .12f, beam);
            m.mat = Voxels.MatWood;
            B(0, .18f, -1.22f, .74f, 1.44f, .06f, board);
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.46f, 1.14f, .15f, .44f, 0x9c958b, Voxels.FaceNoBottom, 175, 248);

            // Overhanging timber guard gallery & crenellated parapet (y = 2.52..3.94)!
            m.mat = Voxels.MatTimber;
            BAO(0, 2.52f, 0, 2.86f, .24f, 2.86f, beam, Voxels.FaceAll, 190, 248);
            m.mat = Voxels.MatWood;
            BAO(0, 2.76f, 0, 2.74f, .72f, 2.74f, board, Voxels.FaceAll, 200, 252);
            // Four sturdy corner gallery posts + glowing watch lanterns!
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    BAO(i * 1.24f, 3.48f, j * 1.24f, .20f, .86f, .20f, beam, Voxels.FaceNoBottom, 205, 252);
                    if (j < 0)
                        HangLantern(m, x + i * 1.44f, y + 3.42f, z - 1.28f, 0f, .95f);
                }
            // Warm glowing central watch brazier visible inside open gallery!
            m.surface = Voxels.Flame;
            m.mat = Voxels.MatDefault;
            B(0, 3.48f, 0, .46f, .44f, .46f, 0xff9224);
            m.surface = 0;

            // Steep stepped pyramid spire roof + golden sunrise pennon banner!
            m.mat = Voxels.MatTile;
            for (int i = 0; i < 6; i++)
                BAO(0, 4.30f + i * .22f, 0, 3.22f - i * .52f, .23f, 3.22f - i * .52f,
                    Voxels.Dye(0xb45633, .88f + i * .05f), Voxels.FaceAll, (byte)(195 + i * 10), 255);
            m.mat = Voxels.MatTimber;
            B(0, 5.60f, 0, .12f, 1.12f, .12f, beam);
            m.surface = Voxels.Banner;
            m.mat = Voxels.MatFabric;
            B(.42f, 6.18f, 0, .74f, .42f, .06f, bannerBlue);
            m.mat = Voxels.MatMetal;
            B(.42f, 6.32f, 0, .28f, .18f, .08f, gold);
            m.surface = 0;
        }

        // =========================================================================
        // DAMAGE / REPAIR OVERLAY (integrity 1..99) & COLLAPSED RUIN (integrity == 0)
        // =========================================================================
        static void BuildDamageOverlay(Voxels m, int integrity, float x, float y, float z, float top, int beam, int board, int slate)
        {
            const int charred = 0x352e2a;
            // Scorch patches & loose rubble at building corners (never touching doorway corridor!).
            m.surface = 0;
            m.mat = Voxels.MatSoil;
            m.BoxAO(x - 1.56f, y, z - 1.18f, .48f, .24f, .44f, charred, Voxels.FaceNoBottom, 165, 225);
            m.mat = Voxels.MatStone;
            m.BoxAO(x + 1.58f, y, z + 1.12f, .52f, .28f, .46f, slate, Voxels.FaceNoBottom, 170, 232);
            m.mat = Voxels.MatTimber;
            m.Box(x - .92f, y + top - .10f, z - 1.44f, .76f, .14f, .16f, charred);

            if (integrity < 55)
            {
                // Heavier damage + active wooden repair scaffolding on east flank (x = 1.72..2.06)!
                m.mat = Voxels.MatTimber;
                m.BoxAO(x + 1.84f, y, z - .56f, .11f, Math.Min(2.4f, top), .11f, beam, Voxels.FaceNoBottom, 180, 246);
                m.BoxAO(x + 1.84f, y, z + .78f, .11f, Math.Min(2.4f, top), .11f, beam, Voxels.FaceNoBottom, 180, 246);
                m.mat = Voxels.MatWood;
                m.BoxAO(x + 1.80f, y + 1.12f, z + .11f, .34f, .09f, 1.54f, board, Voxels.FaceAll, 205, 255);
                m.mat = Voxels.MatSoil;
                m.BoxAO(x + .94f, y + top + .10f, z - 1.24f, .64f, .26f, .54f, charred, Voxels.FaceAll, 170, 220);
            }
            m.Reset();
        }

        static void BuildRuinedBuilding(Voxels m, float x, float y, float z, int beam, int slate, int stoneDark)
        {
            const int charred = 0x352e2a;
            m.Reset();
            // Charred ash floor slab + jagged collapsed masonry walls (doorway corridor 100% clear!).
            m.mat = Voxels.MatSoil;
            m.BoxAO(x, y, z, 2.94f, .10f, 2.86f, charred, Voxels.FaceNoBottom, 160, 220);
            m.mat = Voxels.MatStone;
            m.BoxAO(x - 1.18f, y + .10f, z + .42f, .46f, 1.12f, 1.82f, slate, Voxels.FaceNoBottom, 170, 242);
            m.BoxAO(x + 1.18f, y + .10f, z + .68f, .46f, .78f, 1.26f, stoneDark, Voxels.FaceNoBottom, 170, 238);
            m.BoxAO(x, y + .10f, z + 1.22f, 2.68f, .92f, .42f, slate, Voxels.FaceNoBottom, 170, 242);
            m.BoxAO(x - .92f, y + .10f, z - 1.16f, .72f, .54f, .38f, stoneDark, Voxels.FaceNoBottom, 170, 238);
            m.BoxAO(x + .96f, y + .10f, z - 1.08f, .64f, .42f, .42f, slate, Voxels.FaceNoBottom, 170, 238);
            // Fallen charred roof beams & scattered rubble piles.
            m.mat = Voxels.MatTimber;
            m.Box(x - .12f, y + .18f, z + .14f, 1.92f, .18f, .20f, charred);
            m.Box(x + .24f, y + .28f, z - .24f, .20f, .18f, 1.54f, beam);
            m.Reset();
        }

        static void BuildSite(Voxels m, int progress, float x, float y, float z, int beam, int board, int slate)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 2.96f, progress == 0 ? .16f : .24f, 2.92f, slate, Voxels.FaceNoBottom, 165, 240);
            m.mat = Voxels.MatTimber;
            float postH = .48f + progress * .54f;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.34f, .22f, j * 1.32f, .20f, postH, .20f, beam, Voxels.FaceNoBottom, 195, 248);

            m.mat = Voxels.MatWood;
            for (int i = 0; i < 3; i++)
                B(-1.84f, i * .16f, .35f, .36f, .15f, 1.35f, Voxels.Dye(board, .90f + i * .05f), Voxels.FaceNoBottom);

            if (progress == 0)
            {
                m.mat = Voxels.MatStraw;
                B(0, .44f, 1.32f, 2.68f, .035f, .035f, 0xd8bd82);
                B(-1.34f, .44f, 0, .035f, .035f, 2.64f, 0xd8bd82);
                B(1.34f, .44f, 0, .035f, .035f, 2.64f, 0xd8bd82);
                m.Reset();
                return;
            }

            int courses = Math.Min(7, 2 + progress * 2);
            m.mat = Voxels.MatWood;
            for (int i = 0; i < courses; i++)
            {
                float cy = .24f + i * .24f;
                int bc = Voxels.Dye(board, .92f + (i % 3) * .04f);
                B(0, cy, 1.31f, 2.50f, .22f, .16f, bc);
                B(-1.31f, cy, 0, .16f, .22f, 2.50f, bc);
                if (progress >= 2)
                    B(1.31f, cy, 0, .16f, .22f, 2.50f, bc);
            }

            if (progress >= 2)
            {
                m.mat = Voxels.MatTimber;
                B(1.74f, 0, -.30f, .12f, 1.55f, .12f, beam, Voxels.FaceNoBottom);
                B(1.74f, 0, .90f, .12f, 1.55f, .12f, beam, Voxels.FaceNoBottom);
                m.mat = Voxels.MatWood;
                B(1.70f, 1.10f, .30f, .34f, .09f, 1.48f, board);
                for (int r = 0; r < 5; r++)
                    B(.60f, .24f + r * .34f, 1.50f, .44f, .05f, .06f, board);
                B(.38f, 0, 1.50f, .07f, 1.90f, .07f, beam, Voxels.FaceNoBottom);
                B(.82f, 0, 1.50f, .07f, 1.90f, .07f, beam, Voxels.FaceNoBottom);
            }

            if (progress >= 3)
            {
                m.mat = Voxels.MatTimber;
                B(0, 2.10f, 0, 3.16f, .16f, 3.04f, beam);
                for (int r = -1; r <= 1; r++)
                {
                    B(r * 1.10f, 2.26f, 0, .14f, .64f, 2.20f, beam);
                    B(r * 1.10f, 2.74f, 0, .14f, .44f, 1.12f, beam);
                }
                B(0, 3.16f, 0, 3.24f, .14f, .18f, beam);
            }
            m.Reset();
        }

        static void BuildDepot(Voxels m, float x, float y, float z, float top,
            int beam, int board, int slate, int copper, int gold, int bannerBlue)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.24f, .34f, 3.06f, 0x7b7670, Voxels.FaceNoBottom, 160, 240);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.54f, 0, j * 1.45f, .28f, .40f, .28f, 0x9c968d, Voxels.FaceNoBottom, 168, 248);

            m.mat = Voxels.MatPlaster;
            BAO(0, .34f, 0, 2.94f, top - .34f, 2.78f, 0xe2d0b2, Voxels.FaceNoBottom, 224, 198);

            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.47f, .34f, j * 1.39f, .22f, top - .34f, .22f, beam, Voxels.FaceNoBottom, 200, 242);
                B(0, top - .18f, i * 1.43f, 3.16f, .18f, .14f, beam);
                B(i * 1.51f, top - .18f, 0, .14f, .18f, 2.96f, beam);
                B(0, 1.82f, i * 1.42f, 3.02f, .14f, .10f, beam);
                B(i * 1.50f, 1.82f, 0, .10f, .14f, 2.86f, beam);
                m.mat = Voxels.MatWood;
                for (int n = 0; n < 4; n++)
                    B(i * 1.49f, .38f + n * .17f, 0, .07f, .15f, 2.58f, Voxels.Dye(board, .90f + n * .05f));
                m.mat = Voxels.MatTimber;
                B(i * 1.50f, 1.15f, 0, .10f, .64f, .62f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(i * 1.54f, 1.23f, 0, .035f, .48f, .48f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
                B(i * 1.56f, 1.23f, 0, .035f, .48f, .05f, beam);
            }

            for (int i = -1; i <= 1; i += 2)
            {
                B(i * .86f, .96f, 1.42f, .54f, .76f, .09f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(i * .86f, 1.04f, 1.46f, .40f, .58f, .035f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
            }

            const float doorW = 1.54f;
            m.mat = Voxels.MatTimber;
            B(0, .18f, -1.42f, doorW + .20f, 1.66f, .12f, beam);
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 6; i++)
                B(doorW * (i - 2.5f) / 6f, .20f, -1.48f, doorW * .152f, 1.52f, .06f, Voxels.Dye(board, .88f + (i % 3) * .05f));
            m.mat = Voxels.MatMetal;
            for (int s = -1; s <= 1; s += 2)
            {
                B(s * .52f, 1.38f, -1.52f, .40f, .065f, .03f, 0x3b4045);
                B(s * .52f, .52f, -1.52f, .40f, .065f, .03f, 0x3b4045);
                B(s * .14f, .94f, -1.53f, .075f, .095f, .05f, gold);
            }
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.66f, doorW + .44f, .16f, .46f, 0x999288, Voxels.FaceNoBottom, 175, 248);

            HangLantern(m, x - 1.02f, y + 1.52f, z - 1.64f, .20f, 1.08f);
            HangLantern(m, x + 1.02f, y + 1.52f, z - 1.64f, .20f, 1.08f);

            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 6; i++)
            {
                float d = 3.56f - .56f * i;
                float ry = top + i * .23f;
                int tc = Voxels.Dye(copper, .86f + i * .055f);
                BAO(0, ry, 0, 3.74f, .24f, d, tc, Voxels.FaceAll, (byte)(188 + i * 11), 255);
            }
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 4; i++)
                B(0, top + i * .23f, 0, 3.00f, .23f, 2.50f - i * .56f, Voxels.Dye(board, .90f));
            m.mat = Voxels.MatTimber;
            B(0, top + 1.38f, 0, 3.84f, .16f, .26f, beam);

            m.mat = Voxels.MatTimber;
            B(0, 2.74f, -1.52f, 1.12f, .08f, .09f, beam);
            m.surface = Voxels.Banner;
            m.mat = Voxels.MatFabric;
            B(0, 1.94f, -1.54f, .86f, .80f, .06f, bannerBlue);
            m.mat = Voxels.MatMetal;
            B(0, 2.20f, -1.58f, .52f, .06f, .03f, gold);
            B(0, 2.27f, -1.58f, .34f, .14f, .03f, gold);
            B(0, 2.42f, -1.58f, .18f, .08f, .03f, 0xf2c963);
            B(0, 2.54f, -1.58f, .06f, .10f, .03f, 0xf2c963);
            B(-.20f, 2.44f, -1.58f, .07f, .07f, .03f, gold);
            B(.20f, 2.44f, -1.58f, .07f, .07f, .03f, gold);
            m.surface = 0;

            m.mat = Voxels.MatMetal;
            B(0, top + 1.52f, 0, .12f, .30f, .12f, gold);
            B(0, top + 1.78f, 0, .36f, .20f, .09f, 0xf2c963);
            B(0, top + 1.98f, 0, .10f, .16f, .08f, 0xf2c963);
            m.Reset();
        }
    }
}
