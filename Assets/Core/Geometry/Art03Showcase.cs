using System;

namespace Genesis
{
    // Pure C# 9 reusable A/B showcase & Vertical Slice procedural voxel architecture and props.
    // Strictly outside live world economy/simulation; rendered in Art03ShowcasePreview and verified by ArtChecks.
    public static partial class Models
    {
        // Local offset of the rotating waterwheel axle relative to Watermill(m, x, y, z).
        public const float WatermillWheelX = -2.38f;
        public const float WatermillWheelY = 1.42f;
        public const float WatermillWheelZ = 0.12f;

        // =========================================================================
        // 01. WATERMILL + SEPARATE ROTATING WATERWHEEL + WATERFALL CASCADE & FOAM
        // =========================================================================
        public static void Watermill(Voxels m, float x, float y, float z)
        {
            const int beam = 0x56341e, board = 0x9e683b, plaster = 0xe6d5ba;
            const int stone = 0x8b847c, stoneLight = 0xa39c92, stoneWet = 0x505d54;
            const int copper = 0x4d7b70, iron = 0x3b4146, gold = 0xdfb14b;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // 1. Massive Ashlar Stone Foundation (y = 0..1.12) with wet mossy river base & arched spillway!
            m.mat = Voxels.MatStone;
            // Lower wet mossy masonry courses facing the millrace (-X) and waterline.
            m.surface = Voxels.WetStone;
            BAO(0, 0, 0, 4.18f, .52f, 4.28f, stoneWet, Voxels.FaceNoBottom, 155, 228);
            m.surface = 0;
            BAO(0, .52f, 0, 4.14f, .60f, 4.24f, stone, Voxels.FaceNoBottom, 200, 244);

            // Stepped ashlar corner quoins on all 4 stone foundation corners.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    BAO(i * 2.02f, .04f, j * 2.06f, .34f, .34f, .28f, stoneWet, Voxels.FaceNoBottom, 165, 235);
                    BAO(i * 2.00f, .40f, j * 2.04f, .28f, .34f, .36f, stoneLight, Voxels.FaceNoBottom, 190, 248);
                    BAO(i * 2.02f, .76f, j * 2.06f, .34f, .34f, .28f, stoneLight, Voxels.FaceNoBottom, 205, 252);
                }

            // Recessed Arched Stone Spillway / Millrace Culvert on wheel side (-X face at z = 0.12).
            m.surface = Voxels.WetStone;
            B(-2.11f, .04f, .12f, .16f, .72f, 1.36f, 0x2a3435); // Deep shadowed culvert recess
            // Stepped stone arch voussoirs framing the culvert opening.
            B(-2.14f, .04f, -.64f, .24f, .74f, .24f, stoneWet);
            B(-2.14f, .04f, .88f, .24f, .74f, .24f, stoneWet);
            m.surface = 0;
            B(-2.15f, .72f, -.52f, .26f, .22f, .28f, stoneLight);
            B(-2.15f, .72f, .76f, .26f, .22f, .28f, stoneLight);
            B(-2.16f, .88f, -.26f, .28f, .22f, .32f, stone);
            B(-2.16f, .88f, .50f, .28f, .22f, .32f, stone);
            B(-2.17f, .96f, .12f, .30f, .24f, .34f, stoneLight); // Keystone

            // Heavy stone wheel-axle bearing corbel protruding on -X wall.
            BAO(-2.16f, 1.18f, .12f, .34f, .44f, .52f, stoneLight, Voxels.FaceAll, 195, 248);
            // Low stone retaining splash basin wall wrapping around the waterwheel + outlet arch (01-Mill-Proposal-A!).
            m.surface = Voxels.WetStone;
            BAO(-3.16f, -.08f, .12f, .30f, .70f, 3.36f, stoneWet, Voxels.FaceNoBottom, 165, 238);
            BAO(-2.58f, -.08f, -1.46f, 1.18f, .64f, .28f, stone, Voxels.FaceNoBottom, 170, 240);
            BAO(-2.58f, -.08f, 1.70f, 1.18f, .68f, .28f, stone, Voxels.FaceNoBottom, 170, 240);
            // Small dark arched outflow culvert in the outer splash basin wall.
            B(-3.26f, -.06f, .92f, .16f, .42f, .64f, 0x263133);
            m.surface = 0;
            BAO(-3.16f, .62f, .12f, .36f, .12f, 3.44f, stoneLight, Voxels.FaceAll, 210, 255);

            // 3-step stone porch staircase leading up to the front mill doorway (z = -2.14..-2.98).
            BAO(.08f, 0, -2.84f, 1.88f, .18f, .42f, stoneLight, Voxels.FaceNoBottom, 168, 245);
            BAO(.08f, .18f, -2.56f, 1.72f, .20f, .42f, stone, Voxels.FaceNoBottom, 185, 248);
            BAO(.08f, .38f, -2.28f, 1.60f, .20f, .46f, stoneLight, Voxels.FaceNoBottom, 200, 252);
            // Low stone cheek walls flanking the steps.
            for (int s = -1; s <= 1; s += 2)
                BAO(.08f + s * .88f, 0, -2.56f, .24f, .56f, .94f, stone, Voxels.FaceNoBottom, 170, 245);

            // 2. Half-Timbered Cream Plaster Upper Hall (y = 1.12..2.88).
            m.mat = Voxels.MatPlaster;
            BAO(0, 1.12f, 0, 3.88f, 1.76f, 3.96f, plaster, Voxels.FaceNoBottom, 224, 198);

            // Bold dark walnut half-timber structural frame: corners, girts, vertical studs, diagonal braces!
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                    BAO(i * 1.94f, 1.10f, j * 1.98f, .24f, 1.80f, .24f, beam, Voxels.FaceNoBottom, 205, 245);
                // Bottom sill plate & top eaves beam.
                B(0, 1.10f, i * 2.00f, 4.10f, .16f, .16f, beam);
                B(i * 1.96f, 1.10f, 0, .16f, .16f, 4.18f, beam);
                B(0, 2.74f, i * 2.02f, 4.16f, .18f, .18f, beam);
                B(i * 1.98f, 2.74f, 0, .18f, .18f, 4.22f, beam);
                // Mid horizontal girt beam.
                B(0, 2.02f, i * 2.00f, 3.96f, .13f, .12f, beam);
                B(i * 1.96f, 2.02f, 0, .12f, .13f, 4.04f, beam);
                // Intermediate studs & stepped diagonal braces.
                B(i * 1.96f, 1.12f, -1.00f, .12f, 1.66f, .13f, beam);
                B(i * 1.96f, 1.12f, 1.00f, .12f, 1.66f, .13f, beam);
                B(i * 1.02f, 1.12f, 2.00f, .13f, 1.66f, .12f, beam);
                // Stepped diagonal half-timber corner struts on side & rear walls.
                B(i * 1.97f, 2.16f, -1.62f, .10f, .22f, .16f, beam);
                B(i * 1.97f, 2.38f, -1.78f, .10f, .24f, .16f, beam);
                B(i * 1.97f, 2.16f, 1.62f, .10f, .22f, .16f, beam);
                B(i * 1.97f, 2.38f, 1.78f, .10f, .24f, .16f, beam);
            }

            // 3. Mill Front Doorway (y = 0.58..2.14, height = 1.56u scaled to adult villager!).
            // Warm glowing interior mill alcove behind an ajar plank door (02-Evening.png!).
            m.mat = Voxels.MatTimber;
            B(.08f, .56f, -2.02f, 1.18f, 1.66f, .18f, beam);
            m.surface = Voxels.Pane;
            m.mat = Voxels.MatGlass;
            B(.08f, .60f, -1.96f, .94f, 1.52f, .08f, 0xffaa3e); // Warm glowing mill interior!
            m.surface = 0;
            // Open swung timber door leaf on right hinge (open outward along -Z so doorway feels alive!).
            m.mat = Voxels.MatWood;
            m.flow = Voxels.PackFlow(0, 1);
            BAO(.68f, .60f, -2.38f, .11f, 1.50f, .76f, board, Voxels.FaceAll, 200, 250);
            m.flow = 0;
            m.mat = Voxels.MatTimber;
            B(.68f, 1.88f, -2.38f, .13f, .10f, .74f, beam);
            B(.68f, .86f, -2.38f, .13f, .10f, .74f, beam);
            m.mat = Voxels.MatMetal;
            B(.74f, 1.68f, -2.18f, .03f, .07f, .34f, iron);
            B(.74f, .96f, -2.18f, .03f, .07f, .34f, iron);
            B(.62f, 1.28f, -2.66f, .06f, .08f, .08f, gold);

            // Wrought-iron hanging lantern right beside/above doorway with EXPOSED glowing amber glass & thin cage ribs!
            m.mat = Voxels.MatMetal;
            B(-.64f, 2.34f, -2.18f, .075f, .075f, .40f, iron);     // wall arm
            B(-.64f, 2.25f, -2.34f, .25f, .055f, .25f, iron);      // lantern roof cap
            B(-.64f, 2.30f, -2.34f, .13f, .05f, .13f, iron);       // finial loop
            B(-.64f, 1.97f, -2.34f, .22f, .05f, .22f, iron);       // bottom base
            for (int ci = -1; ci <= 1; ci += 2)
                for (int cj = -1; cj <= 1; cj += 2)
                    B(-.64f + ci * .096f, 2.02f, -2.34f + cj * .096f, .032f, .23f, .032f, iron);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            B(-.64f, 2.02f, -2.34f, .19f, .23f, .19f, 0xffcc54);   // glowing amber glass clearly visible!
            m.surface = 0;

            // 4. Glowing Multipane Windows (front left, front right, east side, rear).
            void MillWindow(float wx, float wy, float wz, bool alongX)
            {
                m.mat = Voxels.MatTimber;
                if (alongX)
                {
                    B(wx, wy, wz, .68f, .76f, .12f, beam);
                    m.surface = Voxels.Pane;
                    m.mat = Voxels.MatGlass;
                    B(wx, wy + .08f, wz + (wz < 0 ? -.05f : .05f), .52f, .58f, .04f, 0xffbe59);
                    m.surface = 0;
                    m.mat = Voxels.MatTimber;
                    float oz = wz + (wz < 0 ? -.075f : .075f);
                    B(wx, wy + .07f, oz, .05f, .60f, .04f, beam);
                    B(wx, wy + .35f, oz, .54f, .05f, .04f, beam);
                    m.mat = Voxels.MatWood;
                    B(wx, wy - .04f, oz, .80f, .09f, .16f, board);
                }
                else
                {
                    B(wx, wy, wz, .12f, .76f, .68f, beam);
                    m.surface = Voxels.Pane;
                    m.mat = Voxels.MatGlass;
                    B(wx + (wx < 0 ? -.05f : .05f), wy + .08f, wz, .04f, .58f, .52f, 0xffbe59);
                    m.surface = 0;
                    m.mat = Voxels.MatTimber;
                    float ox = wx + (wx < 0 ? -.075f : .075f);
                    B(ox, wy + .07f, wz, .04f, .60f, .05f, beam);
                    B(ox, wy + .35f, wz, .04f, .05f, .54f, beam);
                    m.mat = Voxels.MatWood;
                    B(ox, wy - .04f, wz, .16f, .09f, .80f, board);
                }
            }
            MillWindow(-1.26f, 1.24f, -2.02f, true);
            MillWindow(1.36f, 1.24f, -2.02f, true);
            MillWindow(1.98f, 1.26f, -.45f, false);
            MillWindow(1.98f, 1.26f, .75f, false);
            MillWindow(-1.05f, 1.26f, 2.02f, true);
            MillWindow(1.05f, 1.26f, 2.02f, true);

            // 5. Timber Gable Walls & Loft Attic Window (ridge runs along Z so front -Z shows iconic timber gable!).
            for (int i = 0; i < 6; i++)
            {
                float gw = 3.70f - i * .58f;
                float gy = 2.86f + i * .26f;
                m.mat = Voxels.MatPlaster;
                B(0, gy, 0, gw, .26f, 3.94f, plaster);
                m.mat = Voxels.MatTimber;
                B(0, gy, -1.98f, gw + .06f, .08f, .08f, beam);
            }
            // Loft gable vertical beam, diagonal half-timber gable braces (01-Mill-Proposal-A!), & glowing attic window.
            m.mat = Voxels.MatTimber;
            B(0, 2.86f, -2.00f, .14f, 1.56f, .10f, beam);
            for (int s = -1; s <= 1; s += 2)
            {
                B(s * .68f, 2.94f, -2.00f, .14f, .26f, .10f, beam);
                B(s * .52f, 3.18f, -2.00f, .14f, .26f, .10f, beam);
                B(s * .36f, 3.42f, -2.00f, .14f, .24f, .10f, beam);
            }
            MillWindow(0, 3.06f, -2.02f, true);

            // 6. Stepped Verdigris Patinated Copper Tiled Roof with generous overhanging eaves & rafter tails!
            // Exposed dark timber rafter tails under eaves.
            m.mat = Voxels.MatTimber;
            for (int r = -3; r <= 3; r++)
                B(0, 2.74f, r * .62f, 4.78f, .12f, .12f, beam);

            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 8; i++)
            {
                float rw = 4.98f - i * .60f;
                float ry = 2.84f + i * .25f;
                float rd = 4.86f;
                int baseC = i % 2 == 0 ? copper : 0x588a7d;
                int tc = Voxels.Dye(baseC, .86f + i * .038f);
                BAO(0, ry, 0, rw, .26f, rd, tc, Voxels.FaceAll, (byte)(186 + i * 9), 255);
                // Subtle stepped shingle accents along outer eave slope faces for micro-voxel craft!
                for (int s = -2; s <= 2; s++)
                {
                    int tileVar = (i + s) % 2 == 0 ? Voxels.Dye(tc, 1.09f) : Voxels.Dye(tc, .91f);
                    B(-rw * .5f + .12f, ry + .02f, s * .90f, .24f, .25f, .64f, tileVar, Voxels.FaceTop | Voxels.FaceWest);
                    B(rw * .5f - .12f, ry + .02f, s * .90f, .24f, .25f, .64f, tileVar, Voxels.FaceTop | Voxels.FaceEast);
                }
            }
            // Heavy timber ridge cap & gable bargeboard trim.
            m.mat = Voxels.MatTimber;
            BAO(0, 4.82f, 0, .32f, .18f, 5.02f, beam, Voxels.FaceAll, 210, 255);
            m.mat = Voxels.MatMetal;
            B(0, 4.98f, -2.38f, .12f, .24f, .12f, gold);
            B(0, 4.98f, 2.38f, .12f, .24f, .12f, gold);

            // Stone chimney rising through east roof slope.
            m.mat = Voxels.MatStone;
            BAO(1.25f, 3.20f, .95f, .54f, 1.96f, .56f, 0x877f78, Voxels.FaceNoBottom, 195, 250);
            BAO(1.25f, 5.10f, .95f, .68f, .18f, .70f, stoneLight, Voxels.FaceAll, 215, 255);

            // 7. Elevated Wooden Millrace Flume / Sluice Chute feeding the top-rear of the wheel!
            m.mat = Voxels.MatTimber;
            BAO(-2.40f, 2.52f, 1.72f, .76f, .14f, 2.38f, beam, Voxels.FaceAll, 195, 248);
            BAO(-2.74f, 2.66f, 1.72f, .12f, .34f, 2.38f, board, Voxels.FaceAll, 200, 252);
            BAO(-2.06f, 2.66f, 1.72f, .12f, .34f, 2.38f, board, Voxels.FaceAll, 200, 252);
            // Flume timber support trestle legs descending into stone base.
            BAO(-2.68f, 0, 2.56f, .18f, 2.56f, .18f, beam, Voxels.FaceNoBottom, 170, 238);
            BAO(-2.12f, 0, 2.56f, .18f, 2.56f, .18f, beam, Voxels.FaceNoBottom, 170, 238);
            m.Reset();
        }

        // Centered at (0, 0, 0) in local space! Rotate around local X-axis for authentic spinning waterwheel.
        public static void WatermillWheel(Voxels m)
        {
            const int timber = 0x54321e, oak = 0x875631, wetOak = 0x6b4326, iron = 0x3b4146;
            m.Reset();

            // 1. Central Heavy Axle Shaft & Iron-Banded Hub (extends +X into mill corbel).
            m.mat = Voxels.MatTimber;
            m.BoxAO(.16f, -.16f, 0, .96f, .32f, .32f, timber, Voxels.FaceAll, 190, 245);
            m.BoxAO(0, -.26f, 0, .64f, .52f, .52f, oak, Voxels.FaceAll, 195, 250);
            m.mat = Voxels.MatMetal;
            m.Box(-.28f, -.29f, 0, .09f, .58f, .58f, iron);
            m.Box(.28f, -.29f, 0, .09f, .58f, .58f, iron);

            // 2. 8 Heavy Radial Timber Spokes (4 cardinal + 4 diagonal, built cleanly as stepped voxel beams!).
            m.mat = Voxels.MatTimber;
            const float rimR = 1.24f;
            for (int s = 0; s < 8; s++)
            {
                float ang = s * (float)(Math.PI * 0.25);
                float cy = (float)Math.Sin(ang);
                float cz = (float)Math.Cos(ang);
                int steps = 7;
                for (int k = 1; k <= steps; k++)
                {
                    float r = .22f + k * (rimR - .22f) / steps;
                    float py = cy * r;
                    float pz = cz * r;
                    // Twin parallel spoke frames on left & right sides of wheel!
                    m.BoxAO(-.20f, py - .085f, pz, .11f, .17f, .17f, timber, Voxels.FaceAll, 195, 248);
                    m.BoxAO(.20f, py - .085f, pz, .11f, .17f, .17f, timber, Voxels.FaceAll, 195, 248);
                }
            }

            // 3. Double-Ringed Stepped Wooden Outer Rim & Inner Shroud + 16 Curved Bucket Paddles!
            const int segs = 16;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * (float)(Math.PI * 2.0 / segs);
                float a1 = (i + 1) * (float)(Math.PI * 2.0 / segs);
                float am = (a0 + a1) * .5f;
                float sm = (float)Math.Sin(am);
                float cm = (float)Math.Cos(am);

                // Inner rim & outer rim shroud blocks on both wheel faces.
                m.mat = Voxels.MatWood;
                float ryIn = sm * 1.12f, rzIn = cm * 1.12f;
                float ryOut = sm * 1.30f, rzOut = cm * 1.30f;
                for (int side = -1; side <= 1; side += 2)
                {
                    m.BoxAO(side * .24f, ryIn - .12f, rzIn, .12f, .24f, .24f, wetOak, Voxels.FaceAll, 195, 250);
                    m.BoxAO(side * .24f, ryOut - .13f, rzOut, .13f, .26f, .26f, i % 2 == 0 ? oak : wetOak, Voxels.FaceAll, 200, 252);
                }

                // Iron rim tie strap every 2 segments.
                if (i % 2 == 0)
                {
                    m.mat = Voxels.MatMetal;
                    m.Box(-.26f, ryOut - .06f, rzOut, .15f, .12f, .12f, iron);
                    m.Box(.26f, ryOut - .06f, rzOut, .15f, .12f, .12f, iron);
                }

                // Thick transverse wooden water bucket paddle spanning between left & right shrouds!
                float py = (float)Math.Sin(a0) * 1.36f;
                float pz = (float)Math.Cos(a0) * 1.36f;
                float py2 = (float)Math.Sin(a0) * 1.48f;
                float pz2 = (float)Math.Cos(a0) * 1.48f;
                m.mat = Voxels.MatWood;
                m.BoxAO(0, py - .08f, pz, .58f, .16f, .16f, i % 2 == 0 ? oak : timber, Voxels.FaceAll, 190, 252);
                m.BoxAO(0, py2 - .06f, pz2, .56f, .12f, .12f, wetOak, Voxels.FaceAll, 205, 255);
            }
            m.Reset();
        }

            // Animated waterfall cascade: single-mesh convenience overload for ArtChecks & combined inspection.
        public static void WatermillWaterfall(Voxels m, float x, float y, float z)
        {
            WatermillWaterfall(m, m, x, y, z);
        }

        // Animated waterfall cascade (water mesh for Stream.shader) + sculpted splash foam (foam mesh for Clay.shader).
        public static void WatermillWaterfall(Voxels water, Voxels foam, float x, float y, float z)
        {
            float wx = x + WatermillWheelX;
            bool combined = ReferenceEquals(water, foam);
            // Water inside elevated wooden flume rushing toward the wheel (-Z direction).
            water.Reset();
            water.surface = combined ? (byte)0 : (byte)32; // Shallow rushing stream (packed depth for Stream.shader)
            water.mat = combined ? Voxels.MatGlass : Voxels.MatDefault;
            water.flow = Voxels.PackFlow(0f, -1f);
            water.Top(wx - .28f, y + 2.74f, z + .54f, .56f, 2.30f, 0x4db5ad);

            // Multi-tiered vertical waterfall cascade pouring down over the spinning wheel paddles!
            water.surface = combined ? (byte)0 : (byte)16;
            water.flow = Voxels.PackFlow(0f, -1f);
            // Main waterfall curtains (vertical quads trigger Stream.shader cascade foam!).
            water.Wall(wx - .26f, z + .54f, wx + .26f, z + .54f, y + 1.95f, y + 2.76f, 0x9cdde0);
            water.Wall(wx - .28f, z + .20f, wx + .28f, z + .20f, y + 1.15f, y + 2.18f, 0xa8e4e8);
            water.Wall(wx - .30f, z - .16f, wx + .30f, z - .16f, y + .12f, y + 1.48f, 0xb8ecee);
            water.Wall(wx - .24f, z - .42f, wx + .24f, z - .42f, y + .05f, y + 1.10f, 0xc8f2f5);
            // Side vertical water sheets for clean 360° silhouette.
            water.Wall(wx - .28f, z + .52f, wx - .28f, z - .32f, y + .12f, y + 2.25f, 0x8cd2d8);
            water.Wall(wx + .28f, z - .32f, wx + .28f, z + .52f, y + .12f, y + 2.25f, 0x8cd2d8);
            water.Reset();

            // Sculpted white & ice-cyan voxel splash foam billowing where waterfall meets millpond (01-Morning & 02-Evening!).
            foam.Reset();
            foam.mat = Voxels.MatPlaster;
            const int white = 0xf2fafc, mist = 0xcfeef2, cyan = 0x9fdde3;
            foam.BoxAO(wx, y - .04f, z - .12f, 1.16f, .30f, 1.48f, mist, Voxels.FaceNoBottom, 215, 255);
            foam.BoxAO(wx - .24f, y + .12f, z - .36f, .64f, .32f, .72f, white, Voxels.FaceAll, 225, 255);
            foam.BoxAO(wx + .22f, y + .08f, z + .22f, .58f, .28f, .66f, white, Voxels.FaceAll, 225, 255);
            foam.BoxAO(wx - .38f, y + .22f, z + .04f, .38f, .24f, .44f, white, Voxels.FaceAll, 230, 255);
            foam.BoxAO(wx + .04f, y + .18f, z - .68f, .54f, .20f, .42f, cyan, Voxels.FaceAll, 220, 255);
            // Cascading foam crests clinging to upper falls.
            foam.BoxAO(wx - .08f, y + 1.24f, z - .18f, .34f, .22f, .24f, white, Voxels.FaceAll, 230, 255);
            foam.BoxAO(wx + .12f, y + 1.92f, z + .26f, .30f, .22f, .22f, white, Voxels.FaceAll, 230, 255);
            foam.BoxAO(wx - .04f, y + 2.66f, z + .52f, .48f, .14f, .20f, white, Voxels.FaceAll, 235, 255);
            foam.Reset();
        }

        // =========================================================================
        // 05. HERO VILLAGER WITH WHEAT SHEAF & DOORWAY MILLER (VERTICAL SLICE)
        // =========================================================================
        public static void VillagerWithSheaf(Voxels m, float x, float y, float z, float yawDeg = 0f, bool ring = true)
        {
            // Uses EXACT Models.Piece female redhead headscarf look k = 12 (IsFemale=true, auburn braid, teal headscarf & skirt!).
            const int heroLook = 12;
            float rad = yawDeg * (float)(Math.PI / 180.0);
            float cs = (float)Math.Cos(rad), sn = (float)Math.Sin(rad);

            void AddPart(Part part, float lx, float ly, float lz, float pitchDeg = 0f, float rollDeg = 0f, float localYawDeg = 0f)
            {
                float pr = pitchDeg * (float)(Math.PI / 180.0), cp = (float)Math.Cos(pr), sp = (float)Math.Sin(pr);
                float rr = rollDeg * (float)(Math.PI / 180.0), cr = (float)Math.Cos(rr), sr = (float)Math.Sin(rr);
                float yr = localYawDeg * (float)(Math.PI / 180.0), cy = (float)Math.Cos(yr), sy = (float)Math.Sin(yr);
                var src = Piece(part, heroLook, Job.Farmer, Species.Sheep, 1);
                foreach (var v in src.points)
                {
                    // Local pitch (X) -> roll (Z) -> local yaw (Y)
                    float vx = v.x, vy = v.y * cp - v.z * sp, vz = v.y * sp + v.z * cp;
                    float rx = vx * cr - vy * sr, ry = vx * sr + vy * cr, rz = vz;
                    float yx = rx * cy + rz * sy, yy = ry, yz = -rx * sy + rz * cy;
                    float px = yx + lx, py = yy + ly, pz = yz + lz;
                    // World yaw around Y
                    float wx = px * cs + pz * sn + x;
                    float wz = -px * sn + pz * cs + z;
                    m.points.Add(new Vertex(wx, py + y, wz, v.rgb, v.surface, v.ao, v.mat, v.flow));
                }
            }

            // Natural mid-stride walk carrying golden wheat sheaf diagonally across forearms (zero clipping!).
            AddPart(Part.Body, 0, .02f, 0, pitchDeg: 4f);
            AddPart(Part.Boot, -.105f, .42f, .02f, pitchDeg: -26f);
            AddPart(Part.Boot, .105f, .42f, -.02f, pitchDeg: 24f);
            // Both arms positioned outside torso (x = ±0.255f), cradling the tied waist of the sheaf!
            AddPart(Part.Sleeve, -.255f, .81f, .02f, pitchDeg: -62f, rollDeg: 14f);
            AddPart(Part.Sleeve, .255f, .81f, .02f, pitchDeg: -56f, rollDeg: -14f);
            AddPart(Part.Bundle, .02f, .68f, .37f, pitchDeg: 10f, rollDeg: -22f);

            if (ring)
            {
                // Subtle glowing golden selection ring on the wet cobbles beneath her feet (02-Evening.png!).
                m.surface = Voxels.Lantern;
                m.mat = Voxels.MatMetal;
                const int segs = 16;
                float rIn = .48f, rOut = .53f;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * (float)(Math.PI * 2.0 / segs);
                    float a1 = (i + 1) * (float)(Math.PI * 2.0 / segs);
                    float c0 = (float)Math.Cos(a0), s0 = (float)Math.Sin(a0);
                    float c1 = (float)Math.Cos(a1), s1 = (float)Math.Sin(a1);
                    m.Quad(
                        x + c0 * rIn, y + .018f, z + s0 * rIn,
                        x + c0 * rOut, y + .018f, z + s0 * rOut,
                        x + c1 * rOut, y + .018f, z + s1 * rOut,
                        x + c1 * rIn, y + .018f, z + s1 * rIn,
                        0xf5ca5c);
                }
                m.Reset();
            }
        }

        public static void MillerStanding(Voxels m, float x, float y, float z, float yawDeg = 180f)
        {
            // Male miller/craftsman with cap, beard, leather apron, warm welcoming gesture in mill doorway (02-Evening.png!).
            const int millerLook = 3; // male, bearded elder/adult look
            float rad = yawDeg * (float)(Math.PI / 180.0);
            float cs = (float)Math.Cos(rad), sn = (float)Math.Sin(rad);

            void AddPart(Part part, float lx, float ly, float lz, float pitchDeg = 0f, float rollDeg = 0f)
            {
                float pr = pitchDeg * (float)(Math.PI / 180.0), cp = (float)Math.Cos(pr), sp = (float)Math.Sin(pr);
                float rr = rollDeg * (float)(Math.PI / 180.0), cr = (float)Math.Cos(rr), sr = (float)Math.Sin(rr);
                var src = Piece(part, millerLook, Job.Builder, Species.Sheep, 1);
                foreach (var v in src.points)
                {
                    float vx = v.x, vy = v.y * cp - v.z * sp, vz = v.y * sp + v.z * cp;
                    float rx = vx * cr - vy * sr + lx, ry = vx * sr + vy * cr + ly, rz = vz + lz;
                    float wx = rx * cs + rz * sn + x;
                    float wz = -rx * sn + rz * cs + z;
                    m.points.Add(new Vertex(wx, ry + y, wz, v.rgb, v.surface, v.ao, v.mat, v.flow));
                }
            }

            AddPart(Part.Body, 0, 0, 0);
            AddPart(Part.Boot, -.105f, .42f, 0);
            AddPart(Part.Boot, .105f, .42f, 0);
            AddPart(Part.Sleeve, -.26f, .81f, 0, pitchDeg: -10f);
            AddPart(Part.Sleeve, .26f, .81f, 0, pitchDeg: -52f, rollDeg: -22f);
        }

        // =========================================================================
        // 04. WATERFRONT EMBANKMENT, ARCHED BRIDGE, QUAY & CARGO BOAT
        // =========================================================================
        public static void WaterfrontEmbankment(Voxels m, float x, float y, float z, float length = 11f, float width = 4.6f)
        {
            const int cobble = 0x8f8b84, stone = 0x858078, stoneWet = 0x525d55;
            const int timber = 0x56341e, oak = 0x8e5d35, rope = 0xd6b779;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // 1. Stone Retaining Embankment Wall (submerged wet mossy course + upper weathered masonry).
            m.surface = Voxels.WetStone;
            m.mat = Voxels.MatStone;
            BAO(0, -1.10f, 0, length, .85f, width, stoneWet, Voxels.FaceNoBottom, 150, 218);
            m.surface = 0;
            BAO(0, -.25f, 0, length, .25f, width, stone, Voxels.FaceNoBottom, 200, 246);

            // 2. Wet Cobblestone Promenade Surface (Voxels.Road + MatCobble for specular rain reflections!).
            m.surface = Voxels.Road;
            m.mat = Voxels.MatCobble;
            int cols = Math.Max(4, (int)Math.Round(length));
            int rows = Math.Max(2, (int)Math.Round(width));
            float cw = length / cols, cd = width / rows;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    uint h = Dice.Hash(303, c, r);
                    float px = -length * .5f + (c + .5f) * cw;
                    float pz = -width * .5f + (r + .5f) * cd;
                    int sc = Voxels.Dye(cobble, .90f + (int)(h % 7) * .03f);
                    m.TopAO(x + px - cw * .5f, y, z + pz - cd * .5f, cw, cd, sc, 236, 236, 244, 244);
                    // Subtle raised cobblestone relief blocks (cast uint->int before subtraction!).
                    if ((h % 3) == 0)
                        B(px + ((int)(h % 5) - 2) * .05f, .006f, pz, cw * .46f, .016f, cd * .42f, Voxels.Dye(sc, 1.07f), Voxels.FaceNoBottom);
                }

            // 3. Dressed Stone Quay Edge Curb along water front (+Z edge).
            m.surface = Voxels.WetStone;
            m.mat = Voxels.MatStone;
            float edgeZ = width * .5f - .16f;
            for (int c = 0; c < cols; c++)
            {
                float px = -length * .5f + (c + .5f) * cw;
                int curb = (c % 2 == 0) ? 0x99938a : 0x878179;
                BAO(px, -.04f, edgeZ, cw - .03f, .13f, .32f, curb, Voxels.FaceAll, 200, 250);
            }

            // 4. Stepped Stone Water Stairs descending down into river on right end of quay.
            float stairX = length * .5f - 1.40f;
            for (int s = 0; s < 4; s++)
            {
                m.surface = s >= 2 ? Voxels.WetStone : (byte)0;
                BAO(stairX, -.18f - s * .22f, width * .5f + .24f + s * .30f, 1.35f, .22f, .34f,
                    s >= 2 ? stoneWet : stone, Voxels.FaceAll, 180, 245);
            }

            // 5. Heavy Timber Bollard Posts wrapped with Coiled Hemp Rope + Timber Waterfront Guardrail (02-Evening.png!).
            m.surface = 0;
            int posts = Math.Max(3, (int)(length / 2.2f));
            float startX = -length * .5f + .65f;
            float endX = stairX - 1.05f;
            float span = Math.Max(.8f, endX - startX);
            for (int i = 0; i < posts; i++)
            {
                float bx = startX + (posts == 1 ? 0 : span * i / (posts - 1));
                m.mat = Voxels.MatTimber;
                BAO(bx, 0, edgeZ, .28f, .92f, .28f, timber, Voxels.FaceNoBottom, 175, 248);
                BAO(bx, .90f, edgeZ, .32f, .09f, .32f, oak, Voxels.FaceAll, 215, 255);
                // Coiled hemp rope wrapped around bollard waist!
                m.mat = Voxels.MatStraw;
                B(bx, .56f, edgeZ, .34f, .075f, .34f, rope);
                B(bx, .64f, edgeZ, .35f, .075f, .35f, Voxels.Dye(rope, .93f));
                B(bx, .72f, edgeZ, .34f, .075f, .34f, rope);
            }
            // Horizontal slack hemp rope swags draped between mooring bollards (04-Bridge-Waterfront-Sheet!).
            m.mat = Voxels.MatStraw;
            for (int i = 0; i < posts - 1; i++)
            {
                float x0 = startX + span * i / (posts - 1);
                float x1 = startX + span * (i + 1) / (posts - 1);
                const int links = 7;
                for (int l = 0; l < links; l++)
                {
                    float u = (l + .5f) / links;
                    float sag = (1f - (2f * u - 1f) * (2f * u - 1f)) * .22f;
                    float lx = x0 + (x1 - x0) * u;
                    B(lx, .64f - sag, edgeZ, (x1 - x0) / links + .04f, .075f, .075f, l % 2 == 0 ? rope : Voxels.Dye(rope, .93f));
                }
            }
            m.Reset();
        }

        public static void ArchedBridge(Voxels m, float x, float y, float z)
        {
            const int stone = 0x8b847c, stoneLight = 0xa39c92, stoneWet = 0x525d56;
            const int timber = 0x56341e, oak = 0x9e683b, iron = 0x3b4146;
            const int bannerBlue = 0x1e4f62, gold = 0xdfb14b;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // Span = 8.4u along X ([-4.2..+4.2]), Width = 2.4u along Z.
            const float bridgeW = 2.36f;

            // 1. Heavy Stepped Stone River Abutments & Cutwater Piers dipping into water!
            for (int side = -1; side <= 1; side += 2)
            {
                m.surface = Voxels.WetStone;
                m.mat = Voxels.MatStone;
                BAO(side * 3.72f, -1.20f, 0, 1.36f, 1.10f, bridgeW + .44f, stoneWet, Voxels.FaceNoBottom, 155, 222);
                m.surface = 0;
                BAO(side * 3.72f, -.10f, 0, 1.30f, .86f, bridgeW + .32f, stone, Voxels.FaceNoBottom, 195, 248);
                // Triangular stepped stone cutwater nose on upstream/downstream faces.
                BAO(side * 3.72f, -1.10f, (bridgeW * .5f + .36f), .68f, 1.56f, .38f, stoneLight, Voxels.FaceNoBottom, 175, 248);
                BAO(side * 3.72f, -1.10f, -(bridgeW * .5f + .36f), .68f, 1.56f, .38f, stoneLight, Voxels.FaceNoBottom, 175, 248);
                // Diagonal oak timber knee struts bracing deck to stone abutment (04-Bridge-Waterfront-Sheet!).
                m.mat = Voxels.MatTimber;
                for (int s = -1; s <= 1; s += 2)
                {
                    float sz = s * (bridgeW * .5f - .16f);
                    B(side * 2.95f, .28f, sz, .22f, .46f, .18f, timber);
                    B(side * 2.68f, .58f, sz, .24f, .44f, .18f, timber);
                    B(side * 2.38f, .86f, sz, .24f, .38f, .18f, timber);
                }
            }

            // 2. Graceful Segmental Stone Arch Voussoirs + Timber Plank Deck + Stepped Side Railings!
            const int segs = 15;
            float span = 7.40f;
            float segW = span / segs;
            for (int i = 0; i < segs; i++)
            {
                float t = (i + .5f) / segs * 2f - 1f; // -1..+1
                float px = t * (span * .5f);
                float archUnder = .22f + (1f - t * t) * 1.48f; // Graceful parabolic segmental arch!
                float deckY = .68f + (1f - t * t) * 1.24f;

                // Stone arch rib & voussoir ring (contrasting lighter stones along outer arch faces).
                m.mat = Voxels.MatStone;
                float archThick = Math.Max(.26f, deckY - archUnder);
                BAO(px, archUnder, 0, segW + .03f, archThick, bridgeW, (i % 2 == 0) ? stone : 0x7e7871, Voxels.FaceAll, 178, 245);
                // Prominent projecting stone arch voussoir blocks on front & back faces!
                int vc = (i == segs / 2) ? 0xb5aea3 : (i % 2 == 0 ? stoneLight : stone);
                for (int s = -1; s <= 1; s += 2)
                    BAO(px, archUnder - .04f, s * (bridgeW * .5f + .05f), segW - .02f, .28f, .14f, vc, Voxels.FaceAll, 195, 252);

                // Warm wooden plank bridge deck (lengthwise grain).
                m.mat = Voxels.MatWood;
                m.flow = Voxels.PackFlow(0, 1);
                BAO(px, deckY, 0, segW + .01f, .12f, bridgeW + .16f, (i % 2 == 0) ? oak : Voxels.Dye(oak, .93f), Voxels.FaceAll, 215, 255);
                m.flow = 0;

                // Stepped wooden side railings & continuous vertical balusters along both bridge edges!
                m.mat = Voxels.MatTimber;
                for (int s = -1; s <= 1; s += 2)
                {
                    float rz = s * (bridgeW * .5f + .02f);
                    // Top curved handrail & mid rail (generous overlap so steps join smoothly!).
                    BAO(px, deckY + .76f, rz, segW + .10f, .12f, .13f, timber, Voxels.FaceAll, 210, 255);
                    B(px, deckY + .42f, rz, segW + .10f, .085f, .095f, oak);
                    // Vertical baluster posts on every segment for crisp solid railing silhouette.
                    if (i % 2 == 0 || i == segs - 1)
                        BAO(px, deckY + .08f, rz, .11f, .76f, .11f, timber, Voxels.FaceNoBottom, 195, 248);
                }
            }

            // 3. Four Iconic Bridge Lantern Posts with EXPOSED Glowing Amber Lanterns & Blue-Gold Sunrise Banners!
            float[] postXs = { -2.45f, 2.45f };
            foreach (float px in postXs)
            {
                float t = px / (span * .5f);
                float deckY = .68f + (1f - t * t) * 1.24f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float rz = s * (bridgeW * .5f + .02f);
                    m.mat = Voxels.MatTimber;
                    BAO(px, deckY + .10f, rz, .16f, 2.18f, .16f, timber, Voxels.FaceNoBottom, 195, 248);
                    // Decorative timber cross-arm & finial cap.
                    B(px, deckY + 2.04f, rz, .82f, .10f, .12f, timber);
                    B(px, deckY + 2.26f, rz, .22f, .10f, .22f, oak);
                    // Wrought-iron hanging lantern with EXPOSED glowing amber glass core & thin corner ribs!
                    float lx = px + (px < 0 ? -.34f : .34f);
                    m.mat = Voxels.MatMetal;
                    B(lx, deckY + 1.92f, rz, .048f, .14f, .048f, iron);
                    B(lx, deckY + 1.87f, rz, .24f, .055f, .24f, iron);  // lantern cap
                    B(lx, deckY + 1.59f, rz, .21f, .05f, .21f, iron);   // lantern base
                    for (int ci = -1; ci <= 1; ci += 2)
                        for (int cj = -1; cj <= 1; cj += 2)
                            B(lx + ci * .092f, deckY + 1.64f, rz + cj * .092f, .030f, .23f, .030f, iron);
                    m.surface = Voxels.Lantern;
                    m.mat = Voxels.MatGlass;
                    B(lx, deckY + 1.64f, rz, .185f, .23f, .185f, 0xffd056);
                    m.surface = 0;

                    // Fluttering Royal Teal & Golden Sunrise Swallowtail Banner on inner arm!
                    float bx = px + (px < 0 ? .24f : -.24f);
                    m.surface = Voxels.Banner;
                    m.mat = Voxels.MatFabric;
                    B(bx, deckY + 1.28f, rz, .38f, .72f, .05f, bannerBlue);
                    // Swallowtail notch tabs at bottom.
                    B(bx - .11f, deckY + 1.18f, rz, .14f, .12f, .05f, bannerBlue);
                    B(bx + .11f, deckY + 1.18f, rz, .14f, .12f, .05f, bannerBlue);
                    // Stepped golden sunrise disc & horizon on both sides of banner!
                    m.mat = Voxels.MatMetal;
                    B(bx, deckY + 1.50f, rz, .28f, .045f, .075f, gold);
                    B(bx, deckY + 1.56f, rz, .18f, .095f, .075f, 0xf2c963);
                    B(bx, deckY + 1.67f, rz, .055f, .07f, .075f, 0xf2c963);
                    m.surface = 0;
                }
            }
            m.Reset();
        }

        public static void QuayAndBoat(Voxels m, float x, float y, float z, bool includePier = true)
        {
            const int timber = 0x56341e, oak = 0x9e683b, darkWood = 0x6e4326;
            const int sack = 0xd6ba8a, tie = 0x6b4328, rope = 0xd6b779;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            if (includePier)
            {
                // Timber dock pier on wet mossy pilings extending along -Z behind the boat.
                for (int px = -1; px <= 1; px++)
                    for (int pz = -1; pz <= 0; pz++)
                    {
                        m.surface = Voxels.WetStone;
                        m.mat = Voxels.MatTimber;
                        BAO(px * 1.15f, -1.05f, -1.85f + pz * 1.25f, .22f, 1.38f, .22f, timber, Voxels.FaceNoBottom, 160, 238);
                    }
                m.surface = 0;
                m.mat = Voxels.MatWood;
                m.flow = Voxels.PackFlow(1, 0);
                for (int p = 0; p < 7; p++)
                    BAO(0, .28f, -3.15f + p * .28f, 2.86f, .10f, .24f, p % 2 == 0 ? oak : Voxels.Dye(oak, .92f), Voxels.FaceAll, 210, 255);
                m.flow = 0;
                // Mooring bollard + coiled rope on pier corner.
                m.mat = Voxels.MatTimber;
                BAO(-1.15f, .38f, -1.65f, .24f, .46f, .24f, timber, Voxels.FaceNoBottom, 195, 248);
                m.mat = Voxels.MatStraw;
                B(-1.15f, .54f, -1.65f, .30f, .14f, .30f, rope);
            }

            // Handcrafted Voxel River Cargo Barge / Boat (3.4u long along X, 1.24u beam along Z, 01-Morning.png!).
            // Stepped tapered wooden hull (bottom keel + rising flared gunwales).
            m.mat = Voxels.MatTimber;
            m.flow = Voxels.PackFlow(1, 0);
            BAO(0, -.12f, 0, 2.30f, .14f, .92f, darkWood, Voxels.FaceAll, 175, 235);
            m.mat = Voxels.MatWood;
            BAO(0, .02f, 0, 2.82f, .16f, 1.12f, oak, Voxels.FaceAll, 190, 248);
            // Tapered prow (+X) and stern (-X).
            BAO(1.56f, .10f, 0, .44f, .28f, .76f, darkWood, Voxels.FaceAll, 195, 248);
            BAO(1.84f, .22f, 0, .26f, .24f, .42f, timber, Voxels.FaceAll, 205, 252);
            BAO(-1.54f, .10f, 0, .42f, .26f, .82f, darkWood, Voxels.FaceAll, 195, 248);
            // Raised side gunwale walls & inner thwarts.
            for (int s = -1; s <= 1; s += 2)
                BAO(0, .18f, s * .54f, 2.86f, .26f, .12f, timber, Voxels.FaceAll, 205, 255);
            B(-1.32f, .18f, 0, .12f, .26f, 1.06f, timber);
            B(1.36f, .18f, 0, .12f, .26f, 1.02f, timber);
            m.flow = 0;

            // Stacked golden-tan grain sacks & timber crates loaded neatly inside the boat!
            for (int i = 0; i < 4; i++)
            {
                float sx = -.35f + (i % 2) * .54f;
                float sz = -.22f + (i / 2) * .44f;
                m.mat = Voxels.MatFabric;
                BAO(sx, .18f, sz, .48f, .30f, .38f, i % 2 == 0 ? sack : Voxels.Dye(sack, .93f), Voxels.FaceNoBottom, 200, 252);
                m.mat = Voxels.MatWood;
                B(sx, .40f, sz, .34f, .05f, .28f, tie);
            }
            // Top layer of grain sacks.
            m.mat = Voxels.MatFabric;
            BAO(-.08f, .46f, 0, .62f, .28f, .46f, Voxels.Dye(sack, 1.05f), Voxels.FaceAll, 215, 255);
            // Wooden cargo crate at stern.
            m.mat = Voxels.MatWood;
            BAO(-.98f, .18f, 0, .48f, .40f, .62f, oak, Voxels.FaceNoBottom, 195, 248);
            m.mat = Voxels.MatTimber;
            B(-.98f, .36f, 0, .51f, .06f, .65f, timber);
            // Steering oar resting across stern gunwale.
            m.mat = Voxels.MatWood;
            B(-1.62f, .46f, .24f, 1.15f, .065f, .075f, 0xb8814a);
            B(-2.14f, .38f, .24f, .32f, .14f, .05f, oak);
            m.Reset();
        }

        // =========================================================================
        // 03. CIVIC SHOWCASE: COMMUNITY HALL, MARKET STALL, WORKSHOP
        // =========================================================================
        public static void CommunityHall(Voxels m, float x, float y, float z)
        {
            const int beam = 0x56341e, board = 0x9e683b, plaster = 0xe6d5ba;
            const int stone = 0x8b847c, stoneLight = 0xa39c92, copper = 0x4d7b70;
            const int gold = 0xdfb14b, goldHi = 0xf5cd63, bannerBlue = 0x1e4f62;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // Grand stone podium & broad front staircase (01-Morning.png centerpiece!).
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 5.40f, .56f, 4.40f, stone, Voxels.FaceNoBottom, 160, 244);
            BAO(0, 0, -2.54f, 2.50f, .20f, .68f, stoneLight, Voxels.FaceNoBottom, 175, 248);
            BAO(0, .20f, -2.30f, 2.24f, .20f, .44f, stone, Voxels.FaceNoBottom, 190, 250);
            BAO(0, .40f, -2.14f, 2.02f, .16f, .30f, stoneLight, Voxels.FaceNoBottom, 205, 252);

            // Two-story half-timbered civic hall body.
            m.mat = Voxels.MatPlaster;
            BAO(0, .56f, 0, 5.04f, 2.48f, 4.02f, plaster, Voxels.FaceNoBottom, 222, 198);

            // Heavy dark timber columns, girts, and timber gallery trim.
            m.mat = Voxels.MatTimber;
            for (int i = -2; i <= 2; i++)
            {
                float cx = i * 1.24f;
                BAO(cx, .56f, -2.02f, .22f, 2.48f, .22f, beam, Voxels.FaceNoBottom, 195, 245);
                BAO(cx, .56f, 2.02f, .22f, 2.48f, .22f, beam, Voxels.FaceNoBottom, 195, 245);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                B(0, 1.84f, s * 2.03f, 5.20f, .16f, .14f, beam);
                B(0, 2.92f, s * 2.06f, 5.34f, .18f, .18f, beam);
                B(s * 2.54f, 1.84f, 0, .14f, .16f, 4.20f, beam);
                B(s * 2.54f, 2.92f, 0, .18f, .18f, 4.28f, beam);
            }

            // Grand recessed double timber entrance doors + glowing hall windows.
            m.mat = Voxels.MatWood;
            B(0, .56f, -2.04f, 1.62f, 1.66f, .10f, board);
            m.mat = Voxels.MatTimber;
            B(0, .56f, -2.08f, .10f, 1.66f, .10f, beam);
            m.mat = Voxels.MatMetal;
            B(-.18f, 1.26f, -2.11f, .09f, .11f, .05f, gold);
            B(.18f, 1.26f, -2.11f, .09f, .11f, .05f, gold);

            for (int s = -1; s <= 1; s += 2)
            {
                // Front arched tall glowing windows.
                m.mat = Voxels.MatTimber;
                B(s * 1.84f, 1.06f, -2.04f, .72f, 1.12f, .12f, beam);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(s * 1.84f, 1.16f, -2.08f, .54f, .92f, .04f, 0xffbe59);
                m.surface = 0;
                m.mat = Voxels.MatTimber;
                B(s * 1.84f, 1.16f, -2.10f, .06f, .92f, .04f, beam);
                B(s * 1.84f, 1.60f, -2.10f, .56f, .06f, .04f, beam);
            }

            // Sweeping stepped verdigris copper roof!
            m.mat = Voxels.MatCopper;
            for (int i = 0; i < 8; i++)
            {
                float rw = 6.08f;
                float rd = 4.96f - i * .58f;
                float ry = 3.04f + i * .26f;
                int tc = Voxels.Dye(i % 2 == 0 ? copper : 0x57897c, .86f + i * .038f);
                BAO(0, ry, 0, rw, .27f, rd, tc, Voxels.FaceAll, (byte)(186 + i * 9), 255);
            }
            // Gable end triangles + ridge beam.
            m.mat = Voxels.MatWood;
            for (int i = 0; i < 6; i++)
                B(0, 3.04f + i * .26f, 0, 5.10f, .26f, 3.92f - i * .58f, Voxels.Dye(board, .92f));
            m.mat = Voxels.MatTimber;
            B(0, 5.10f, 0, 6.20f, .18f, .28f, beam);

            // Rooftop Wooden Lantern Cupola / Belfry + Iconic Stepped Golden Sunrise Finial!
            m.mat = Voxels.MatTimber;
            BAO(0, 5.06f, 0, 1.24f, .28f, 1.24f, beam, Voxels.FaceNoBottom, 200, 248);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    B(i * .46f, 5.34f, j * .46f, .14f, .76f, .14f, beam);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            B(0, 5.42f, 0, .74f, .58f, .74f, 0xffd054);
            m.surface = 0;
            m.mat = Voxels.MatCopper;
            BAO(0, 6.08f, 0, 1.54f, .22f, 1.54f, copper, Voxels.FaceAll, 205, 255);
            BAO(0, 6.28f, 0, 1.04f, .22f, 1.04f, 0x5c8e80, Voxels.FaceAll, 215, 255);
            BAO(0, 6.48f, 0, .54f, .20f, .54f, 0x6a9d8e, Voxels.FaceAll, 225, 255);
            // Stepped Golden Sunrise Finial crowning the cupola!
            m.mat = Voxels.MatMetal;
            B(0, 6.66f, 0, .12f, .34f, .12f, gold);
            B(0, 6.96f, 0, .78f, .09f, .10f, gold);
            B(0, 7.05f, 0, .50f, .24f, .10f, goldHi);
            B(0, 7.29f, 0, .28f, .12f, .10f, goldHi);
            B(0, 7.42f, 0, .09f, .24f, .09f, goldHi);
            B(-.32f, 7.26f, 0, .11f, .14f, .09f, gold);
            B(.32f, 7.26f, 0, .11f, .14f, .09f, gold);

            // Tall Royal Teal & Gold Sunrise Banner hanging proudly down the front facade!
            m.mat = Voxels.MatTimber;
            B(0, 3.68f, -2.38f, 1.46f, .10f, .12f, beam);
            m.surface = Voxels.Banner;
            m.mat = Voxels.MatFabric;
            BAO(0, 2.12f, -2.42f, 1.18f, 1.54f, .07f, bannerBlue, Voxels.FaceAll, 205, 255);
            B(-.36f, 1.92f, -2.42f, .42f, .22f, .07f, bannerBlue);
            B(.36f, 1.92f, -2.42f, .42f, .22f, .07f, bannerBlue);
            m.mat = Voxels.MatMetal;
            B(0, 2.66f, -2.46f, .82f, .07f, .04f, gold);
            B(0, 2.74f, -2.46f, .54f, .24f, .04f, goldHi);
            B(0, 2.98f, -2.46f, .30f, .12f, .04f, goldHi);
            B(0, 3.12f, -2.46f, .08f, .16f, .04f, goldHi);
            B(-.34f, 2.96f, -2.46f, .10f, .10f, .04f, gold);
            B(.34f, 2.96f, -2.46f, .10f, .10f, .04f, gold);
            m.Reset();
        }

        public static void MarketStall(Voxels m, float x, float y, float z)
        {
            const int beam = 0x56341e, oak = 0x9e683b, iron = 0x3b4146;
            const int red = 0xb84634, cream = 0xf2e4cc;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // Corner timber stall posts.
            m.mat = Voxels.MatTimber;
            for (int i = -1; i <= 1; i += 2)
            {
                BAO(i * 1.18f, 0, -.68f, .14f, 2.02f, .14f, beam, Voxels.FaceNoBottom, 175, 248);
                BAO(i * 1.18f, 0, .68f, .14f, 2.34f, .14f, beam, Voxels.FaceNoBottom, 175, 248);
            }

            // Wooden vendor counter & paneled skirt.
            m.mat = Voxels.MatWood;
            BAO(0, 0, -.32f, 2.38f, .86f, .84f, Voxels.Dye(oak, .90f), Voxels.FaceNoBottom, 175, 245);
            BAO(0, .86f, -.32f, 2.52f, .10f, .96f, oak, Voxels.FaceAll, 210, 255);

            // Colorful voxel produce crates on counter (apples, bread/grain, leafy greens, ceramic jars).
            m.mat = Voxels.MatWood;
            B(-.72f, .96f, -.32f, .64f, .14f, .58f, 0x7e502e);
            B(0, .96f, -.32f, .64f, .14f, .58f, 0x7e502e);
            B(.72f, .96f, -.32f, .64f, .14f, .58f, 0x7e502e);
            // Red apples crate.
            m.mat = Voxels.MatDefault;
            B(-.82f, 1.08f, -.40f, .16f, .16f, .16f, 0xd43b2f);
            B(-.62f, 1.08f, -.36f, .16f, .16f, .16f, 0xe64e3b);
            B(-.72f, 1.16f, -.22f, .16f, .16f, .16f, 0xc73428);
            // Golden bread loaves / grain crate.
            m.mat = Voxels.MatStraw;
            B(-.12f, 1.08f, -.32f, .24f, .15f, .36f, 0xe3a844);
            B(.14f, 1.08f, -.32f, .22f, .16f, .34f, 0xf2c25b);
            // Fresh cabbages / greens crate.
            m.mat = Voxels.MatFoliage;
            B(.62f, 1.08f, -.38f, .19f, .17f, .19f, 0x5c963d);
            B(.82f, 1.08f, -.26f, .18f, .17f, .18f, 0x76b049);

            // Sloped red-and-cream striped woven fabric awning (01-Morning.png!).
            m.mat = Voxels.MatFabric;
            for (int stripe = 0; stripe < 7; stripe++)
            {
                float sx = -1.20f + stripe * .40f;
                int sc = (stripe % 2 == 0) ? red : cream;
                BAO(sx, 2.26f, .44f, .39f, .12f, .64f, sc, Voxels.FaceAll, 210, 255);
                BAO(sx, 2.12f, -.10f, .39f, .12f, .64f, sc, Voxels.FaceAll, 205, 252);
                BAO(sx, 1.98f, -.64f, .39f, .12f, .62f, sc, Voxels.FaceAll, 200, 248);
                // Scalloped hanging valance flap at front.
                B(sx, 1.80f, -.92f, .38f, .20f, .06f, Voxels.Dye(sc, .94f));
            }

            // Corner hanging lantern with exposed glowing amber glass.
            m.mat = Voxels.MatMetal;
            B(1.18f, 1.88f, -.84f, .06f, .06f, .24f, iron);
            B(1.18f, 1.82f, -.92f, .19f, .045f, .19f, iron);
            B(1.18f, 1.60f, -.92f, .17f, .04f, .17f, iron);
            for (int ci = -1; ci <= 1; ci += 2)
                for (int cj = -1; cj <= 1; cj += 2)
                    B(1.18f + ci * .072f, 1.64f, -.92f + cj * .072f, .026f, .18f, .026f, iron);
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            B(1.18f, 1.64f, -.92f, .145f, .18f, .145f, 0xffcd52);
            m.Reset();
        }

        public static void Workshop(Voxels m, float x, float y, float z)
        {
            const int beam = 0x56341e, oak = 0x9e683b, stone = 0x8b847c, brick = 0x8e5645, iron = 0x454c52;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // Stone forge floor slab.
            m.mat = Voxels.MatStone;
            BAO(0, 0, 0, 3.80f, .18f, 3.10f, 0x76726c, Voxels.FaceNoBottom, 165, 242);

            // Stone & brick forge hearth + tall forge chimney on back-left.
            BAO(-1.12f, .18f, .72f, 1.38f, 1.06f, 1.24f, stone, Voxels.FaceNoBottom, 180, 246);
            BAO(-1.12f, 1.24f, .92f, 1.12f, 2.38f, .90f, brick, Voxels.FaceNoBottom, 195, 250);
            BAO(-1.12f, 3.58f, .92f, 1.28f, .18f, 1.06f, 0xa29c92, Voxels.FaceAll, 215, 255);
            // Glowing forge coals & roaring flame inside stone hood.
            m.surface = Voxels.Flame;
            m.mat = Voxels.MatDefault;
            B(-1.12f, 1.22f, .44f, .72f, .14f, .52f, 0xe84814);
            B(-1.12f, 1.36f, .44f, .42f, .38f, .36f, 0xffa62e);
            m.surface = 0;

            // Open timber lean-to shelter posts & terracotta pitched roof.
            m.mat = Voxels.MatTimber;
            BAO(1.68f, .18f, -1.28f, .18f, 2.04f, .18f, beam, Voxels.FaceNoBottom, 185, 245);
            BAO(-1.68f, .18f, -1.28f, .18f, 2.04f, .18f, beam, Voxels.FaceNoBottom, 185, 245);
            BAO(1.68f, .18f, 1.28f, .18f, 2.58f, .18f, beam, Voxels.FaceNoBottom, 185, 245);
            m.mat = Voxels.MatTile;
            for (int i = 0; i < 4; i++)
                BAO(0, 2.18f + i * .16f, -1.16f + i * .82f, 4.10f, .18f, .90f,
                    Voxels.Dye(0xb45633, .90f + i * .05f), Voxels.FaceAll, (byte)(195 + i * 12), 255);

            // Heavy Hammered Iron Anvil on Oak Stump (foreground center!).
            m.mat = Voxels.MatBark;
            BAO(.06f, .18f, -.42f, .52f, .54f, .52f, 0x6b452c, Voxels.FaceNoBottom, 180, 244);
            m.mat = Voxels.MatMetal;
            BAO(.06f, .72f, -.42f, .44f, .14f, .30f, iron, Voxels.FaceAll, 200, 250);
            BAO(.06f, .86f, -.42f, .24f, .16f, .22f, 0x3b4147, Voxels.FaceAll, 205, 252);
            BAO(.12f, 1.00f, -.42f, .64f, .16f, .28f, 0x566068, Voxels.FaceAll, 215, 255);
            B(.54f, 1.04f, -.42f, .24f, .11f, .16f, 0x68737c); // Tapered anvil horn

            // Craftsman timber workbench & stone water quenching trough on right.
            m.mat = Voxels.MatWood;
            BAO(1.12f, .18f, .46f, .88f, .76f, 1.38f, oak, Voxels.FaceNoBottom, 185, 248);
            m.mat = Voxels.MatStone;
            BAO(-.98f, .18f, -.64f, .68f, .44f, .52f, stone, Voxels.FaceNoBottom, 180, 246);
            m.mat = Voxels.MatGlass;
            B(-.98f, .58f, -.64f, .50f, .05f, .36f, 0x3d8da1, Voxels.FaceTop);
            m.Reset();
        }

        // =========================================================================
        // 06. PROPS & LABOR: HANDCART + CURATED PROP PLINTH
        // =========================================================================
        public static void Cart(Voxels m, float x, float y, float z, float yawDeg = 0f)
        {
            var local = new Voxels();
            const int timber = 0x56341e, oak = 0x9e683b, iron = 0x42484e, sack = 0xd6ba8a, tie = 0x6b4328;

            // Two 8-spoke wooden wheels (radius 0.44u at x = ±0.58f).
            for (int side = -1; side <= 1; side += 2)
            {
                float wx = side * .58f;
                local.mat = Voxels.MatTimber;
                local.BoxAO(wx, .36f, 0, .14f, .16f, .16f, timber, Voxels.FaceAll, 195, 248);
                for (int s = 0; s < 8; s++)
                {
                    float a = s * (float)(Math.PI * 0.25);
                    float sy = (float)Math.Sin(a), cz = (float)Math.Cos(a);
                    local.mat = Voxels.MatWood;
                    local.Box(wx, .44f + sy * .22f - .04f, cz * .22f, .07f, .08f, .08f, oak);
                    local.Box(wx, .44f + sy * .38f - .06f, cz * .38f, .09f, .12f, .12f, s % 2 == 0 ? timber : oak);
                    local.mat = Voxels.MatMetal;
                    local.Box(wx, .44f + sy * .43f - .03f, cz * .43f, .10f, .06f, .06f, iron);
                }
            }
            // Axle & slatted wooden cart bed.
            local.mat = Voxels.MatTimber;
            local.Box(0, .40f, 0, 1.24f, .10f, .10f, timber);
            local.mat = Voxels.MatWood;
            local.BoxAO(0, .48f, 0, 1.02f, .10f, 1.48f, oak, Voxels.FaceAll, 200, 252);
            // Slatted wooden side rails & front/back boards.
            for (int s = -1; s <= 1; s += 2)
            {
                local.Box(s * .50f, .58f, 0, .07f, .40f, 1.48f, Voxels.Dye(oak, .92f));
                local.mat = Voxels.MatTimber;
                local.Box(s * .50f, .58f, -.66f, .09f, .44f, .09f, timber);
                local.Box(s * .50f, .58f, .66f, .09f, .44f, .09f, timber);
                // Twin front pull shafts extending along -Z.
                local.Box(s * .38f, .48f, -1.18f, .08f, .08f, .96f, timber);
                local.mat = Voxels.MatWood;
            }
            local.Box(0, .58f, .71f, 1.04f, .38f, .07f, oak);
            local.Box(0, .58f, -.71f, 1.04f, .30f, .07f, oak);

            // Plump tied grain sacks piled cleanly inside the cart (01-Morning & 02-Evening!).
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -.22f : .22f);
                float sz = (i / 2 == 0 ? -.30f : .28f);
                local.mat = Voxels.MatFabric;
                local.BoxAO(sx, .58f, sz, .44f, .30f, .52f, i % 2 == 0 ? sack : Voxels.Dye(sack, .93f), Voxels.FaceNoBottom, 205, 255);
                local.mat = Voxels.MatWood;
                local.Box(sx, .80f, sz, .32f, .05f, .32f, tie);
            }
            local.mat = Voxels.MatFabric;
            local.BoxAO(0, .86f, -.02f, .62f, .30f, .72f, Voxels.Dye(sack, 1.05f), Voxels.FaceAll, 215, 255);
            local.mat = Voxels.MatWood;
            local.Box(0, 1.04f, -.02f, .42f, .05f, .44f, tie);

            // Apply yaw & translation into destination Voxels mesh.
            float rad = yawDeg * (float)(Math.PI / 180.0);
            float cs = (float)Math.Cos(rad), sn = (float)Math.Sin(rad);
            foreach (var v in local.points)
            {
                float wx = v.x * cs + v.z * sn + x;
                float wz = -v.x * sn + v.z * cs + z;
                m.points.Add(new Vertex(wx, v.y + y, wz, v.rgb, v.surface, v.ao, v.mat, v.flow));
            }
        }

        public static void Props(Voxels m, float x, float y, float z)
        {
            const int oak = 0x9e683b, timber = 0x56341e, iron = 0x454c52, sack = 0xd6ba8a, tie = 0x6b4328;

            void B(float a, float b, float c, float w, float t, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, t, d, col, faces);
            void BAO(float a, float b, float c, float w, float t, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, t, d, col, faces, aoB, aoT);

            m.Reset();

            // 1. Standing & leaning tied flour/grain sacks (02-Evening.png beside cart!).
            m.mat = Voxels.MatFabric;
            BAO(-1.60f, 0, .20f, .48f, .52f, .44f, sack, Voxels.FaceNoBottom, 185, 252);
            m.mat = Voxels.MatWood;
            B(-1.60f, .44f, .20f, .32f, .06f, .30f, tie);
            m.mat = Voxels.MatFabric;
            B(-1.60f, .50f, .20f, .28f, .10f, .26f, Voxels.Dye(sack, 1.07f));
            BAO(-1.12f, 0, .38f, .46f, .42f, .42f, Voxels.Dye(sack, .92f), Voxels.FaceNoBottom, 185, 250);
            B(-1.12f, .36f, .38f, .28f, .08f, .26f, Voxels.Dye(sack, 1.02f));

            // 2. Woven wicker basket filled with red orchard apples!
            m.mat = Voxels.MatStraw;
            BAO(-.42f, 0, .32f, .52f, .34f, .52f, 0xc7954d, Voxels.FaceNoBottom, 185, 250);
            B(-.42f, .32f, .32f, .58f, .07f, .58f, 0xb0803c);
            m.mat = Voxels.MatDefault;
            B(-.52f, .36f, .24f, .15f, .15f, .15f, 0xd43b2f);
            B(-.32f, .36f, .38f, .15f, .15f, .15f, 0xe64e3b);
            B(-.40f, .42f, .26f, .15f, .15f, .15f, 0xc43226);

            // 3. Pair of iron-hooped oak barrels.
            m.mat = Voxels.MatWood;
            BAO(.42f, 0, .28f, .52f, .64f, .52f, oak, Voxels.FaceNoBottom, 180, 248);
            BAO(.98f, 0, .42f, .46f, .54f, .46f, Voxels.Dye(oak, .90f), Voxels.FaceNoBottom, 180, 248);
            m.mat = Voxels.MatMetal;
            B(.42f, .14f, .28f, .55f, .055f, .55f, iron);
            B(.42f, .46f, .28f, .55f, .055f, .55f, iron);
            B(.98f, .14f, .42f, .49f, .05f, .49f, iron);
            B(.98f, .38f, .42f, .49f, .05f, .49f, iron);

            // 4. Standing golden wheat sheaf (from exact Figures.Piece Bundle!).
            var sheaf = Piece(Part.Bundle, 0, Job.Farmer, Species.Sheep, 1);
            foreach (var v in sheaf.points)
                m.points.Add(new Vertex(v.x + 1.56f + x, v.y + .22f + y, v.z + .24f + z, v.rgb, v.surface, v.ao, v.mat, v.flow));

            // 5. Neat stacked firewood pile.
            for (int i = 0; i < 6; i++)
            {
                m.mat = i % 2 == 0 ? Voxels.MatBark : Voxels.MatWood;
                BAO(-1.45f + (i % 3) * .26f, (i / 3) * .22f, -.72f, .24f, .21f, .92f, i % 2 == 0 ? 0x7c4e2c : timber, Voxels.FaceNoBottom, 185, 248);
            }
            m.Reset();
        }

        // =========================================================================
        // 09. MATERIALS 4x4 TILING, DIRECTIONAL GRAIN & VOXEL SPHERE/CUBE BOARD
        // =========================================================================
        public static void MaterialsBoard(Voxels m, float x, float y, float z)
        {
            // Displays 10 primary Art 0.3 materials on crisp 1.4x1.4 tiled tiles + voxel cube + stepped voxel sphere!
            byte[] mats = {
                Voxels.MatTimber, Voxels.MatWood, Voxels.MatPlaster, Voxels.MatStone, Voxels.MatCopper,
                Voxels.MatTile, Voxels.MatStraw, Voxels.MatCobble, Voxels.MatFabric, Voxels.MatMetal
            };
            int[] cols = {
                0x56341e, 0x9e683b, 0xe6d5ba, 0x8b847c, 0x4d7b70,
                0xb45633, 0xd89f3c, 0x8f8b84, 0x2d5863, 0xdfb14b
            };
            byte[] surfs = {
                0, 0, 0, Voxels.WetStone, 0,
                0, 0, Voxels.Road, 0, 0
            };

            m.Reset();
            for (int idx = 0; idx < mats.Length; idx++)
            {
                int col = idx % 5;
                int row = idx / 5;
                float cx = x + (col - 2) * 1.85f;
                float cz = z + (row - .5f) * 2.35f;

                m.surface = surfs[idx];
                m.mat = mats[idx];
                // Show along-grain vs across-grain on wood/timber!
                m.flow = (mats[idx] == Voxels.MatWood) ? Voxels.PackFlow(1f, 0f)
                       : (mats[idx] == Voxels.MatTimber) ? Voxels.PackFlow(0f, 1f) : (byte)0;

                // Flat tiling base swatch plate (1.56 x 1.56u).
                m.BoxAO(cx, y, cz, 1.56f, .14f, 1.56f, cols[idx], Voxels.FaceNoBottom, 195, 255);
                // Crisp test cube on back-left.
                m.BoxAO(cx - .34f, y + .14f, cz + .24f, .64f, .64f, .64f, cols[idx], Voxels.FaceNoBottom, 190, 255);
                // Stepped voxel sphere on front-right for specular/roughness/AO read!
                float sx = cx + .34f, sy = y + .14f, sz = cz - .24f;
                m.BoxAO(sx, sy, sz, .40f, .14f, .40f, cols[idx], Voxels.FaceNoBottom, 185, 240);
                m.BoxAO(sx, sy + .14f, sz, .62f, .28f, .62f, cols[idx], Voxels.FaceAll, 200, 252);
                m.BoxAO(sx, sy + .42f, sz, .40f, .14f, .40f, Voxels.Dye(cols[idx], 1.04f), Voxels.FaceNoBottom, 220, 255);
            }
            m.Reset();
        }
    }
}
