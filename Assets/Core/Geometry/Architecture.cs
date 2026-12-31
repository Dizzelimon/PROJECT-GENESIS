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
        public static float Eaves(House h, int seed) => h.kind == Structure.Depot ? 2.71f : 2.08f + Variant(h, seed) % 3 * .19f;
        public static int Stock(int n, int unit) => n <= 0 ? 0 : Math.Min(6, 1 + (n - 1) / unit);

        public static void Stores(Voxels m, int food, int wood, int stone)
        {
            const int oak = 0x9e683b, sack = 0xd6ba8a, sackTie = 0x6b4328;
            // Food stocks (west side): tied grain sacks & grain-filled oak barrels.
            int foodCount = Stock(food, 32);
            for (int i = 0; i < foodCount; i++)
            {
                float z = -.88f + (i % 3) * .56f;
                float y = (i / 3) * .45f;
                if (i % 2 == 0)
                {
                    // Plump tied burlap grain sack.
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(-1.86f, y, z, .46f, .38f, .44f, i % 3 == 0 ? sack : Voxels.Dye(sack, .93f), Voxels.FaceNoBottom, 185, 252);
                    m.mat = Voxels.MatWood;
                    m.Box(-1.86f, y + .32f, z, .30f, .05f, .28f, sackTie);
                    m.mat = Voxels.MatFabric;
                    m.Box(-1.86f, y + .37f, z, .24f, .08f, .22f, Voxels.Dye(sack, 1.06f));
                }
                else
                {
                    // Iron-hooped oak flour/grain barrel topped with golden grain.
                    m.mat = Voxels.MatWood;
                    m.BoxAO(-1.86f, y, z, .46f, .43f, .46f, oak, Voxels.FaceNoBottom, 185, 248);
                    m.mat = Voxels.MatMetal;
                    m.Box(-1.86f, y + .11f, z, .48f, .045f, .48f, 0x4c5257);
                    m.Box(-1.86f, y + .31f, z, .48f, .045f, .48f, 0x4c5257);
                    m.mat = Voxels.MatStraw;
                    m.Box(-1.86f, y + .42f, z, .34f, .05f, .34f, 0xf2c95a);
                }
            }

            // Wood stocks (east front): cross-stacked sawn timber & bark logs with pale end-grain.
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

            // Stone stocks (east rear): dressed ashlar cut stone blocks.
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

        static void Cottage(Voxels m, House h, float x, float y, float z, int seed)
        {
            const int beam = 0x56341e, board = 0x9e683b, slate = 0x8b847c, stoneDark = 0x6f6b66;
            const int copper = 0x4d7b70, gold = 0xdfb14b, bannerBlue = 0x1e4f62;

            int k = Variant(h, seed);
            bool depot = h.kind == Structure.Depot;
            float top = Eaves(h, seed);

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // --- 4-STAGE CONSTRUCTION SITE ---
            if (h.kind == Structure.Site)
            {
                BuildSite(m, h.progress, x, y, z, beam, board, slate);
                return;
            }

            // --- UPGRADED GRANARY / DEPOT HALL ---
            if (depot)
            {
                BuildDepot(m, x, y, z, top, beam, board, slate, copper, gold, bannerBlue);
                return;
            }

            // --- 3 DISTINCT RESIDENTIAL ARCHETYPES (matches approved 02-Residential-Proposal-A!) ---
            // arch 0 = Timber Log/Plank Izba (golden thatch primary + wooden ridge saddle poles)
            // arch 1 = Half-Timbered Cream/Ochre Plaster (terracotta tile primary + flower boxes + muted teal shutters)
            // arch 2 = Stone-Walled Cottage (verdigris patinated copper primary + quoins + stone door arch)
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

            // Stone foundation plinth with corner quoins.
            float plinthH = arch == 2 ? .40f : .28f;
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 2.98f, plinthH, 2.94f, stoneDark, Voxels.FaceNoBottom, 162, 240);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.41f, 0, j * 1.39f, .24f, plinthH + .05f, .24f, 0x9f9990, Voxels.FaceNoBottom, 168, 248);

            // Main wall body (with grounded eaves contact AO!).
            m.mat = wallMat;
            if (arch == 0) m.flow = Voxels.PackFlow(1, 0);
            BAO(0, plinthH, 0, 2.72f, top - plinthH, 2.68f, wallCol, Voxels.FaceNoBottom, 224, 198);
            m.flow = 0;

            // Structural framing per archetype.
            if (arch == 0)
            {
                // Timber Izba: projecting notched horizontal log ends at all 4 corners + plank courses.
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
                // Half-Timbered House: crisp dark oak corner posts, mid-girt beam, studs, diagonal braces!
                m.mat = Voxels.MatTimber;
                for (int i = -1; i <= 1; i += 2)
                {
                    for (int j = -1; j <= 1; j += 2)
                        BAO(i * 1.35f, plinthH, j * 1.33f, .20f, top - plinthH, .20f, beam, Voxels.FaceNoBottom, 200, 238);
                    // Top & mid horizontal girt timbers.
                    B(0, top - .16f, i * 1.37f, 2.90f, .16f, .12f, beam);
                    B(i * 1.37f, top - .16f, 0, .12f, .16f, 2.82f, beam);
                    B(0, 1.36f, i * 1.365f, 2.74f, .11f, .09f, beam);
                    B(i * 1.365f, 1.36f, 0, .09f, .11f, 2.70f, beam);
                    // Side vertical center stud + stepped diagonal half-timber corner braces.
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
                // Stone-Walled Cottage: alternating dressed limestone corner quoins + dark timber eaves plate.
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

            // Windows with glowing multipane amber glass, wood mullions, painted shutters, and blooming flower boxes!
            int shutterCol = roofIdx == 1 ? 0x3b635a : roofIdx == 0 ? 0x497979 : 0x6e4730;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    float wx = i * .86f;
                    float wz = j * 1.36f;
                    float dir = j;
                    m.mat = arch == 2 ? Voxels.MatStone : Voxels.MatTimber;
                    B(wx, .74f, wz, .54f, .76f, .09f, arch == 2 ? 0xa49d94 : beam);
                    // Glowing amber glass pane.
                    m.surface = Voxels.Pane;
                    m.mat = Voxels.MatGlass;
                    B(wx, .82f, wz + dir * .045f, .40f, .58f, .035f, 0xffbe59);
                    m.surface = 0;
                    // Mullion crossbars.
                    m.mat = Voxels.MatTimber;
                    B(wx, .81f, wz + dir * .072f, .048f, .60f, .038f, beam);
                    B(wx, 1.09f, wz + dir * .072f, .42f, .048f, .038f, beam);
                    // Timber sill & open shutters.
                    m.mat = Voxels.MatWood;
                    B(wx, .70f, wz + dir * .075f, .68f, .08f, .16f, board);
                    B(wx + i * .32f, .80f, wz + dir * .058f, .17f, .62f, .06f, shutterCol);
                    // Flower box with lush green leaves & bright red/gold flowers on front windows!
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

            // Side windows on +/- X walls for full 360-degree visual richness.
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

            // Front doorway (strictly keeps corridor z < -1.7, |x| < 0.31, y in (0.18, 1.56) 100% CLEAR!).
            const float doorW = .78f;
            m.mat = Voxels.MatTimber;
            B(0, .16f, -1.36f, doorW + .18f, 1.62f, .11f, beam);
            m.mat = Voxels.MatWood;
            m.flow = Voxels.PackFlow(0, 1);
            for (int i = 0; i < 4; i++)
                B(doorW * (i - 1.5f) / 4f, .18f, -1.425f, doorW * .235f, 1.48f, .06f, Voxels.Dye(board, .90f + i * .04f));
            m.flow = 0;
            // Iron hinge straps & brass door ring.
            m.mat = Voxels.MatMetal;
            B(-.24f, 1.32f, -1.46f, .24f, .05f, .025f, 0x3b4045);
            B(-.24f, .52f, -1.46f, .24f, .05f, .025f, 0x3b4045);
            B(.22f, .90f, -1.47f, .072f, .078f, .05f, gold);
            // Stone threshold step (y = 0..0.15 <= 0.18 -> clear!).
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.62f, doorW + .42f, .15f, .44f, 0x999288, Voxels.FaceNoBottom, 175, 248);
            // Small gabled porch awning (y = 1.78 >= 1.56 -> clear!).
            m.mat = roofMat;
            BAO(0, 1.78f, -1.58f, doorW + .58f, .14f, .56f, roofCol, Voxels.FaceAll, 195, 255);
            m.mat = Voxels.MatTimber;
            B(0, 1.91f, -1.56f, doorW + .52f, .08f, .24f, beam);
            // Wrought-iron hanging porch lantern with exposed glowing amber glass (x = -0.56 -> |x| > 0.31, z = -1.60 > -1.7!).
            m.mat = Voxels.MatMetal;
            B(-.56f, 1.72f, -1.50f, .055f, .055f, .24f, 0x3d4348); // wall bracket
            B(-.56f, 1.66f, -1.59f, .19f, .045f, .19f, 0x3d4348);  // top cap
            B(-.56f, 1.44f, -1.59f, .17f, .04f, .17f, 0x3d4348);   // bottom base
            for (int ci = -1; ci <= 1; ci += 2)
                for (int cj = -1; cj <= 1; cj += 2)
                    B(-.56f + ci * .072f, 1.48f, -1.59f + cj * .072f, .026f, .18f, .026f, 0x3d4348);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            B(-.56f, 1.48f, -1.59f, .145f, .18f, .145f, 0xffcc54);
            m.surface = 0;

            // Stepped pitched roof (transverse or longitudinal gable, or hipped variant on plaster/stone cottages!).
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
            // Timber ridge beam matched cleanly to actual top-tier length (hipped = 1.32u, gabled = 3.62u!).
            m.mat = Voxels.MatTimber;
            float ridgeLen = hipped ? 1.32f : 3.62f;
            if (transverse)
                B(0, top + 1.32f, 0, .24f, .14f, ridgeLen, beam);
            else
                B(0, top + 1.32f, 0, ridgeLen, .14f, .24f, beam);
            if (roofIdx == 2 && !hipped)
            {
                // Characteristic crossed wooden wind-poles clamping golden thatch ridge (02-Residential-Proposal-A!).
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

            // Optional charming roof dormer window on half-timbered / stone cottages!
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

            // Brick / stone chimney with weathered stone cap.
            m.mat = Voxels.MatStone;
            float cx = k % 2 == 0 ? .84f : -.84f;
            BAO(cx, top, .54f, .42f, 1.66f, .44f, arch == 2 ? slate : 0x915b4b, Voxels.FaceNoBottom, 195, 250);
            BAO(cx, top + 1.60f, .54f, .54f, .15f, .56f, 0xa29b91, Voxels.FaceAll, 215, 255);
            B(cx, top + 1.74f, .54f, .28f, .08f, .30f, 0x3b3836);

            // Side household props: stacked firewood, rain barrel, backyard wooden fence/bench (all within |x|,|z| <= 2.35!).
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
            // Rear garden fence stub.
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                BAO(i * 1.94f, 0, 1.74f, .13f, .70f, .13f, beam, Voxels.FaceNoBottom, 175, 245);
                m.mat = Voxels.MatWood;
                B(i * 1.38f, .42f, 1.74f, 1.12f, .12f, .10f, board);
                B(i * 1.38f, .20f, 1.74f, 1.12f, .10f, .10f, Voxels.Dye(board, .92f));
                m.mat = Voxels.MatTimber;
            }
            m.Reset();
        }

        static void BuildSite(Voxels m, int progress, float x, float y, float z, int beam, int board, int slate)
        {
            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            // Stage 0+: Stone foundation footings + corner builder stakes + waiting lumber stack.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 2.96f, progress == 0 ? .16f : .24f, 2.92f, slate, Voxels.FaceNoBottom, 165, 240);
            m.mat = Voxels.MatTimber;
            float postH = .48f + progress * .54f;
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.34f, .22f, j * 1.32f, .20f, postH, .20f, beam, Voxels.FaceNoBottom, 195, 248);

            // Stacked lumber ready on the side (clear of front doorway).
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 3; i++)
                B(-1.84f, i * .16f, .35f, .36f, .15f, 1.35f, Voxels.Dye(board, .90f + i * .05f), Voxels.FaceNoBottom);

            if (progress == 0)
            {
                // Survey stakes & guide string around foundation.
                m.mat = Voxels.MatStraw;
                B(0, .44f, 1.32f, 2.68f, .035f, .035f, 0xd8bd82);
                B(-1.34f, .44f, 0, .035f, .035f, 2.64f, 0xd8bd82);
                B(1.34f, .44f, 0, .035f, .035f, 2.64f, 0xd8bd82);
                m.Reset();
                return;
            }

            // Stage 1+: Lower plank sill courses & timber sawhorse.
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
                // Scaffolding planks & wooden ladder on east wall.
                m.mat = Voxels.MatTimber;
                B(1.74f, 0, -.30f, .12f, 1.55f, .12f, beam, Voxels.FaceNoBottom);
                B(1.74f, 0, .90f, .12f, 1.55f, .12f, beam, Voxels.FaceNoBottom);
                m.mat = Voxels.MatWood;
                B(1.70f, 1.10f, .30f, .34f, .09f, 1.48f, board);
                // Rungs of builder's ladder on north side.
                for (int r = 0; r < 5; r++)
                    B(.60f, .24f + r * .34f, 1.50f, .44f, .05f, .06f, board);
                B(.38f, 0, 1.50f, .07f, 1.90f, .07f, beam, Voxels.FaceNoBottom);
                B(.82f, 0, 1.50f, .07f, 1.90f, .07f, beam, Voxels.FaceNoBottom);
            }

            if (progress >= 3)
            {
                // Exposed roof frame, rafters & ridge beam ready for tiling.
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

            // Grand stone foundation plinth.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.24f, .34f, 3.06f, 0x7b7670, Voxels.FaceNoBottom, 160, 240);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.54f, 0, j * 1.45f, .28f, .40f, .28f, 0x9c968d, Voxels.FaceNoBottom, 168, 248);

            // Warm cream plaster + half-timber upper granary hall.
            m.mat = Voxels.MatPlaster;
            BAO(0, .34f, 0, 2.94f, top - .34f, 2.78f, 0xe2d0b2, Voxels.FaceNoBottom, 224, 198);

            // Heavy dark timber framing posts, beams, and cross-bracing.
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.47f, .34f, j * 1.39f, .22f, top - .34f, .22f, beam, Voxels.FaceNoBottom, 200, 242);
                B(0, top - .18f, i * 1.43f, 3.16f, .18f, .14f, beam);
                B(i * 1.51f, top - .18f, 0, .14f, .18f, 2.96f, beam);
                B(0, 1.82f, i * 1.42f, 3.02f, .14f, .10f, beam);
                B(i * 1.50f, 1.82f, 0, .10f, .14f, 2.86f, beam);
                // Side planking wainscot.
                m.mat = Voxels.MatWood;
                for (int n = 0; n < 4; n++)
                    B(i * 1.49f, .38f + n * .17f, 0, .07f, .15f, 2.58f, Voxels.Dye(board, .90f + n * .05f));
                m.mat = Voxels.MatTimber;
                // Side glowing loft windows.
                B(i * 1.50f, 1.15f, 0, .10f, .64f, .62f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(i * 1.54f, 1.23f, 0, .035f, .48f, .48f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
                B(i * 1.56f, 1.23f, 0, .035f, .48f, .05f, beam);
            }

            // Back windows.
            for (int i = -1; i <= 1; i += 2)
            {
                B(i * .86f, .96f, 1.42f, .54f, .76f, .09f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(i * .86f, 1.04f, 1.46f, .40f, .58f, .035f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
            }

            // Wide double barn doors (doorway corridor z < -1.7, |x| < 0.31, y in (0.18, 1.56) strictly CLEAR!).
            const float doorW = 1.54f;
            m.mat = Voxels.MatTimber;
            B(0, .18f, -1.42f, doorW + .20f, 1.66f, .12f, beam);
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 6; i++)
                B(doorW * (i - 2.5f) / 6f, .20f, -1.48f, doorW * .152f, 1.52f, .06f, Voxels.Dye(board, .88f + (i % 3) * .05f));
            // Brass door strap hinges & handles.
            m.mat = Voxels.MatMetal;
            for (int s = -1; s <= 1; s += 2)
            {
                B(s * .52f, 1.38f, -1.52f, .40f, .065f, .03f, 0x3b4045);
                B(s * .52f, .52f, -1.52f, .40f, .065f, .03f, 0x3b4045);
                B(s * .14f, .94f, -1.53f, .075f, .095f, .05f, gold);
            }
            // Broad stone threshold step (y = 0..0.16 <= 0.18!).
            m.mat = Voxels.MatStone;
            BAO(0, 0, -1.66f, doorW + .44f, .16f, .46f, 0x999288, Voxels.FaceNoBottom, 175, 248);

            // Twin warm entrance lanterns on brackets with exposed glowing amber glass (x = ±1.02 -> safely clear!).
            for (int s = -1; s <= 1; s += 2)
            {
                m.mat = Voxels.MatMetal;
                B(s * 1.02f, 1.78f, -1.54f, .06f, .06f, .26f, 0x3b4146);
                B(s * 1.02f, 1.71f, -1.64f, .21f, .05f, .21f, 0x3b4146);
                B(s * 1.02f, 1.47f, -1.64f, .19f, .045f, .19f, 0x3b4146);
                for (int ci = -1; ci <= 1; ci += 2)
                    for (int cj = -1; cj <= 1; cj += 2)
                        B(s * 1.02f + ci * .082f, 1.515f, -1.64f + cj * .082f, .028f, .195f, .028f, 0x3b4146);
                m.surface = Voxels.Lantern;
                m.mat = Voxels.MatGlass;
                B(s * 1.02f, 1.515f, -1.64f, .165f, .195f, .165f, 0xffce56);
                m.surface = 0;
            }

            // Sweeping stepped verdigris patinated copper tiled roof (01-Morning.png civic roof!).
            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 6; i++)
            {
                float d = 3.56f - .56f * i;
                float ry = top + i * .23f;
                int tc = Voxels.Dye(copper, .86f + i * .055f);
                BAO(0, ry, 0, 3.74f, .24f, d, tc, Voxels.FaceAll, (byte)(188 + i * 11), 255);
            }
            // Gable infill & golden sunrise crest banner hanging from front gable!
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 4; i++)
                B(0, top + i * .23f, 0, 3.00f, .23f, 2.50f - i * .56f, Voxels.Dye(board, .90f));
            m.mat = Voxels.MatTimber;
            B(0, top + 1.38f, 0, 3.84f, .16f, .26f, beam);

            // Royal blue-teal banner with stepped golden sunrise motif above doorway (y = 1.94..2.74, z = -1.52 -> clear!).
            m.mat = Voxels.MatTimber;
            B(0, 2.74f, -1.52f, 1.12f, .08f, .09f, beam);
            m.surface = Voxels.Banner;
            m.mat = Voxels.MatFabric;
            B(0, 1.94f, -1.54f, .86f, .80f, .06f, bannerBlue);
            // Stepped golden sunrise emblem on banner!
            m.mat = Voxels.MatMetal;
            B(0, 2.20f, -1.58f, .52f, .06f, .03f, gold);
            B(0, 2.27f, -1.58f, .34f, .14f, .03f, gold);
            B(0, 2.42f, -1.58f, .18f, .08f, .03f, 0xf2c963);
            B(0, 2.54f, -1.58f, .06f, .10f, .03f, 0xf2c963);
            B(-.20f, 2.44f, -1.58f, .07f, .07f, .03f, gold);
            B(.20f, 2.44f, -1.58f, .07f, .07f, .03f, gold);
            m.surface = 0;

            // Golden sunrise ridge finial crowning the granary peak!
            m.mat = Voxels.MatMetal;
            B(0, top + 1.52f, 0, .12f, .30f, .12f, gold);
            B(0, top + 1.78f, 0, .36f, .20f, .09f, 0xf2c963);
            B(0, top + 1.98f, 0, .10f, .16f, .08f, 0xf2c963);
            m.Reset();
        }
    }
}
