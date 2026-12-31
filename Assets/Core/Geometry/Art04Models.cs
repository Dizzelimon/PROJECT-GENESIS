using System;
using System.Collections.Generic;

namespace Genesis
{
    // Pure C# 9 procedural voxel models for PROJECT GENESIS 0.4.1:
    // - Auto-joined fortifications (palisades, stone walls, corner bastions, swinging open/closed gatehouses)
    // - 3 regional cultures (0=River Masters, 1=Mountain Communities, 2=Steppe Herders)
    // - Cultural shrines & sanctuaries (3 tiers + 3 distinct geometric symbols)
    // - Trade caravans, family migration wagons, army standards
    // - Disasters (multi-layer fire, ash, frost), ruins & repair scaffolding, evacuation tents, wild herds
    public static class Art04Models
    {
        // Deterministic culture assignment (0=River Masters, 1=Mountain Communities, 2=Steppe Herders).
        public static int CultureOfCity(string cityId)
        {
            if (string.IsNullOrEmpty(cityId) || cityId == "c/1")
                return 0;
            int idx = 0;
            int slash = cityId.LastIndexOf('/');
            if (slash >= 0 && slash + 1 < cityId.Length)
                int.TryParse(cityId.Substring(slash + 1), out idx);
            if (idx <= 1) return 0;
            return (idx - 1) % 3;
        }

        public static string ExtractCityId(string markId)
        {
            if (string.IsNullOrEmpty(markId) || !markId.StartsWith("c/", StringComparison.Ordinal))
                return "c/1";
            int second = markId.IndexOf('/', 2);
            return second > 0 ? markId.Substring(0, second) : markId;
        }

        // =========================================================================
        // 1. AUTO-JOINED WALLS, CORNER BASTIONS & SWINGING OPEN/CLOSED GATEHOUSES
        //    neighborMask: 1=+X(E), 2=-X(W), 4=+Z(N), 8=-Z(S)
        // =========================================================================
        public static void WallSegment(Voxels m, Barrier041 s, float x, float y, float z, int neighborMask, bool fallbackVertical)
        {
            if (s == null || s.condition <= 0) return;

            const int timber = 0x56341e, oak = 0x8a5935, palisadeTip = 0xc29864;
            const int stone = 0x89847c, stoneDark = 0x67645f, stoneLight = 0xa39d94;
            const int iron = 0x3b4146, copper = 0x4d7b70;

            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            bool hasE = (neighborMask & 1) != 0;
            bool hasW = (neighborMask & 2) != 0;
            bool hasN = (neighborMask & 4) != 0;
            bool hasS = (neighborMask & 8) != 0;
            int deg = (hasE ? 1 : 0) + (hasW ? 1 : 0) + (hasN ? 1 : 0) + (hasS ? 1 : 0);
            bool alongZ = (hasN || hasS) && !(hasE || hasW);
            bool alongX = (hasE || hasW) && !(hasN || hasS);
            bool isCorner = !s.gate && ((hasE || hasW) && (hasN || hasS));
            if (deg == 0)
            {
                alongZ = fallbackVertical;
                alongX = !fallbackVertical;
            }

            float dmg = Math.Max(0f, Math.Min(1f, s.condition / 100f));
            bool damaged = s.condition < 75;
            bool breached = s.condition < 40;
            uint hash = Dice.Hash(4101, s.at.x, s.at.z);

            m.Reset();

            // Slope-conforming foundation footing extending 0.55u downward so walls NEVER float on hillsides!
            m.mat = Voxels.MatStone;
            BAO(0, -.55f, 0, isCorner ? 1.12f : 1.02f, .58f, isCorner ? 1.12f : 1.02f, stoneDark, Voxels.FaceNoBottom, 155, 225);

            // --- GATEHOUSE WITH CLEARLY VISIBLE OPEN vs CLOSED DOUBLE DOORS ---
            if (s.gate)
            {
                float gateH = 1.62f;
                // Flanking heavy stone/timber gate piers on the sides of the opening.
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = alongZ ? 0f : side * .44f;
                    float pz = alongZ ? side * .44f : 0f;
                    m.mat = s.stone ? Voxels.MatStone : Voxels.MatTimber;
                    BAO(px, 0, pz, .34f, gateH + .58f, .34f, s.stone ? stone : timber, Voxels.FaceNoBottom, 175, 248);
                    m.mat = Voxels.MatStone;
                    BAO(px, gateH + .56f, pz, .40f, .12f, .40f, stoneLight, Voxels.FaceAll, 210, 255);
                }

                // Massive overhead timber/stone gatehouse lintel & copper roof cap (y = 1.62..2.42).
                m.mat = s.stone ? Voxels.MatStone : Voxels.MatTimber;
                float lw = alongZ ? .54f : 1.24f;
                float ld = alongZ ? 1.24f : .54f;
                BAO(0, gateH, 0, lw, .26f, ld, s.stone ? stone : timber, Voxels.FaceAll, 195, 252);
                m.mat = Voxels.MatTimber;
                BAO(0, gateH + .26f, 0, lw + .10f, .34f, ld + .10f, oak, Voxels.FaceAll, 205, 255);
                m.mat = Voxels.MatCopper;
                BAO(0, gateH + .60f, 0, lw + .24f, .18f, ld + .24f, copper, Voxels.FaceAll, 210, 255);
                BAO(0, gateH + .78f, 0, lw * .65f, .14f, ld * .65f, 0x5c8e80, Voxels.FaceNoBottom, 220, 255);

                // Twin glowing guard lanterns mounted on the outer gate piers!
                for (int side = -1; side <= 1; side += 2)
                {
                    float lx = alongZ ? -.30f : side * .44f;
                    float lz = alongZ ? side * .44f : -.30f;
                    m.mat = Voxels.MatMetal;
                    B(lx, gateH - .02f, lz, .16f, .04f, .16f, iron);
                    B(lx, gateH - .24f, lz, .15f, .035f, .15f, iron);
                    m.surface = Voxels.Lantern;
                    m.mat = Voxels.MatGlass;
                    B(lx, gateH - .205f, lz, .12f, .185f, .12f, 0xffce56);
                    m.surface = 0;
                }

                // Double Gate Leaves: BARRED CLOSED across opening vs SWUNG WIDE OPEN along piers!
                float doorH = damaged ? gateH - .22f : gateH - .06f;
                if (s.closed)
                {
                    // Closed double heavy oak doors + iron strap hinges + horizontal crossbar.
                    m.mat = Voxels.MatWood;
                    for (int leaf = -1; leaf <= 1; leaf += 2)
                    {
                        float dx = alongZ ? 0f : leaf * .18f;
                        float dz = alongZ ? leaf * .18f : 0f;
                        float dw = alongZ ? .14f : .34f;
                        float dd = alongZ ? .34f : .14f;
                        BAO(dx, 0, dz, dw, doorH, dd, leaf < 0 ? oak : Voxels.Dye(oak, .93f), Voxels.FaceNoBottom, 180, 245);
                    }
                    // Heavy horizontal iron bands & timber locking beam!
                    m.mat = Voxels.MatMetal;
                    B(0, doorH * .72f, 0, alongZ ? .18f : .72f, .08f, alongZ ? .72f : .18f, iron);
                    B(0, doorH * .28f, 0, alongZ ? .18f : .72f, .08f, alongZ ? .72f : .18f, iron);
                    m.mat = Voxels.MatTimber;
                    B(0, doorH * .50f, 0, alongZ ? .22f : .84f, .10f, alongZ ? .84f : .22f, timber);
                }
                else
                {
                    // Wide OPEN passage: both iron-strapped doors visibly swung 90 degrees open beside the piers!
                    m.mat = Voxels.MatWood;
                    for (int leaf = -1; leaf <= 1; leaf += 2)
                    {
                        float dx = alongZ ? .30f : leaf * .30f;
                        float dz = alongZ ? leaf * .30f : .30f;
                        float dw = alongZ ? .36f : .11f;
                        float dd = alongZ ? .11f : .36f;
                        BAO(dx, 0, dz, dw, doorH, dd, oak, Voxels.FaceNoBottom, 185, 246);
                        m.mat = Voxels.MatMetal;
                        B(dx, doorH * .68f, dz, alongZ ? .34f : .14f, .07f, alongZ ? .14f : .34f, iron);
                        m.mat = Voxels.MatWood;
                    }
                }
                m.Reset();
                return;
            }

            // --- CORNER / JUNCTION BASTION WATCH-TURRET ---
            if (isCorner)
            {
                float h = (.95f + .92f * dmg);
                m.mat = s.stone ? Voxels.MatStone : Voxels.MatTimber;
                BAO(0, 0, 0, 1.04f, h, 1.04f, s.stone ? stone : timber, Voxels.FaceNoBottom, 168, 246);
                if (s.stone)
                {
                    // Battlement merlons on all 4 bastion corners.
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                            BAO(i * .38f, h, j * .38f, .32f, .28f, .32f, stoneLight, Voxels.FaceAll, 210, 255);
                }
                else
                {
                    // Sharpened log bastion parapet + top cap.
                    m.mat = Voxels.MatWood;
                    BAO(0, h, 0, 1.12f, .14f, 1.12f, oak, Voxels.FaceAll, 205, 255);
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                            B(i * .40f, h + .14f, j * .40f, .18f, .22f, .18f, palisadeTip);
                }
                // Warm corner watch-lantern when undamaged!
                if (!damaged)
                {
                    m.mat = Voxels.MatTimber;
                    B(0, h + .14f, 0, .12f, .62f, .12f, timber);
                    m.mat = Voxels.MatMetal;
                    B(0, h + .74f, 0, .22f, .05f, .22f, iron);
                    B(0, h + .52f, 0, .20f, .04f, .20f, iron);
                    m.surface = Voxels.Lantern;
                    m.mat = Voxels.MatGlass;
                    B(0, h + .56f, 0, .15f, .18f, .15f, 0xffcc52);
                    m.surface = 0;
                }
                m.Reset();
                return;
            }

            // --- STRAIGHT STONE RAMPART OR TIMBER PALISADE ---
            float wallH = .48f + .94f * dmg;
            if (s.stone)
            {
                m.mat = Voxels.MatStone;
                float ww = alongZ ? .54f : 1.02f;
                float wd = alongZ ? 1.02f : .54f;
                if (breached)
                {
                    // Jagged breached masonry ends + fallen rubble stones.
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float ox = alongZ ? 0f : end * .34f;
                        float oz = alongZ ? end * .34f : 0f;
                        BAO(ox, 0, oz, alongZ ? .52f : .34f, wallH * (.75f + (end > 0 ? .2f : 0f)), alongZ ? .34f : .52f, stone, Voxels.FaceNoBottom, 165, 240);
                    }
                    BAO(.12f, 0, -.16f, .34f, .22f, .32f, stoneDark, Voxels.FaceNoBottom, 160, 225);
                }
                else
                {
                    BAO(0, 0, 0, ww, wallH, wd, stone, Voxels.FaceNoBottom, 170, 246);
                    // Stone battlements & coping cap.
                    if (!damaged)
                    {
                        BAO(0, wallH, 0, ww + .06f, .09f, wd + .06f, stoneLight, Voxels.FaceAll, 210, 255);
                        for (int mIdx = -1; mIdx <= 1; mIdx += 2)
                        {
                            float mx = alongZ ? 0f : mIdx * .28f;
                            float mz = alongZ ? mIdx * .28f : 0f;
                            BAO(mx, wallH + .09f, mz, alongZ ? .46f : .30f, .22f, alongZ ? .30f : .46f, stoneLight, Voxels.FaceAll, 215, 255);
                        }
                    }
                }
            }
            else
            {
                // Sharpened log palisade with horizontal tie beams!
                for (int i = -1; i <= 1; i++)
                {
                    if (breached && i == 0) continue;
                    float dx = alongZ ? 0f : i * .33f;
                    float dz = alongZ ? i * .33f : 0f;
                    float jitter = ((int)((hash >> (i + 2)) % 5) - 2) * .04f;
                    float postH = Math.Max(.35f, wallH + jitter - (damaged && i == 0 ? .28f : 0f));
                    m.mat = Voxels.MatBark;
                    BAO(dx, 0, dz, .30f, postH, .30f, i == 0 ? oak : Voxels.Dye(oak, .90f), Voxels.FaceNoBottom, 172, 246);
                    if (!damaged || i != 0)
                    {
                        m.mat = Voxels.MatWood;
                        B(dx, postH, dz, .18f, .16f, .18f, palisadeTip);
                    }
                }
                if (!breached)
                {
                    m.mat = Voxels.MatTimber;
                    float rw = alongZ ? .38f : 1.02f;
                    float rd = alongZ ? 1.02f : .38f;
                    B(0, wallH * .72f, 0, rw, .11f, rd, timber);
                    B(0, wallH * .30f, 0, rw, .11f, rd, timber);
                }
            }
            m.Reset();
        }

        // =========================================================================
        // 2. THREE REGIONAL CULTURES (0=River Masters, 1=Mountain, 2=Steppe)
        // =========================================================================
        public static void CulturalBuilding(Voxels m, int culture, string kind, float x, float y, float z, int seedHash)
        {
            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            m.Reset();

            // Evacuation / temporary camp canvas tent (universal across cultures).
            if (kind == "camp")
            {
                EvacuationTent(m, x, y, z, seedHash);
                return;
            }

            bool isHall = kind == "hall";
            bool isWork = kind == "forge" || kind == "kiln" || kind == "mill" || kind == "saw" || kind == "oven" || kind == "store";
            bool isWell = kind == "well";

            if (isWell)
            {
                m.mat = Voxels.MatStone;
                BAO(0, 0, 0, 1.32f, .62f, 1.32f, culture == 1 ? 0x767c82 : 0x8d867e, Voxels.FaceNoBottom, 175, 248);
                m.mat = Voxels.MatGlass;
                B(0, .48f, 0, .78f, .05f, .78f, 0x3b8ea3, Voxels.FaceTop);
                m.mat = Voxels.MatTimber;
                B(-.52f, .62f, 0, .14f, .96f, .14f, 0x56341e);
                B(.52f, .62f, 0, .14f, .96f, .14f, 0x56341e);
                m.mat = culture == 0 ? Voxels.MatCopper : culture == 1 ? Voxels.MatStone : Voxels.MatFabric;
                int rc = culture == 0 ? 0x4d7b70 : culture == 1 ? 0x4d5966 : 0xc97b32;
                BAO(0, 1.56f, 0, 1.62f, .22f, 1.24f, rc, Voxels.FaceAll, 205, 255);
                m.Reset();
                return;
            }

            if (culture == 2)
            {
                // --- CULTURE 2: STEPPE HERDERS (Octagonal Felt Yurts, Crimson/Ochre Bands & Timber Lodges!) ---
                float w = isHall ? 2.65f : 2.05f;
                float h = isHall ? 1.52f : 1.22f;
                const int felt = 0xebdec2, band = 0xb5442e, ochre = 0xd69634, timber = 0x623b24;
                // Raised timber deck platform.
                m.mat = Voxels.MatWood;
                BAO(0, 0, 0, w + .28f, .18f, w + .28f, 0x8a5b34, Voxels.FaceNoBottom, 170, 245);
                // Octagonal stepped felt yurt body (crossed wide + deep boxes for unmistakable rounded silhouette!).
                m.mat = Voxels.MatFabric;
                BAO(0, .18f, 0, w, h, w * .72f, felt, Voxels.FaceNoBottom, 200, 250);
                BAO(0, .18f, 0, w * .72f, h, w, felt, Voxels.FaceNoBottom, 200, 250);
                // Geometric Steppe ornamental crimson & ochre woven belt bands!
                B(0, .18f + h * .58f, 0, w + .05f, .16f, w * .72f + .05f, band);
                B(0, .18f + h * .58f, 0, w * .72f + .05f, .16f, w + .05f, band);
                B(0, .18f + h * .76f, 0, w + .04f, .09f, w * .72f + .04f, ochre);
                // Carved wooden yurt doorway facing -Z.
                m.mat = Voxels.MatTimber;
                B(0, .18f, -w * .5f - .03f, .64f, 1.04f, .10f, timber);
                m.mat = Voxels.MatFabric;
                B(0, .22f, -w * .5f - .07f, .48f, .92f, .05f, 0x9c3d2c);
                // Conical stepped domed felt roof + central wooden smoke-hole crown (toono)!
                for (int i = 0; i < 4; i++)
                {
                    float rw = (w + .26f) - i * (w * .23f);
                    float ry = .18f + h + i * .22f;
                    int rc = i % 2 == 0 ? ochre : (isHall ? 0xc25432 : 0xe4c788);
                    BAO(0, ry, 0, rw, .23f, rw * .84f, rc, Voxels.FaceAll, (byte)(200 + i * 12), 255);
                    BAO(0, ry, 0, rw * .84f, .23f, rw, rc, Voxels.FaceAll, (byte)(200 + i * 12), 255);
                }
                m.mat = Voxels.MatTimber;
                B(0, .18f + h + .88f, 0, .52f, .18f, .52f, timber);
                if (isHall)
                {
                    // Tall steppe horsehair/ochre banner pole!
                    B(w * .5f + .26f, 0, -w * .3f, .10f, 2.75f, .10f, timber, Voxels.FaceNoBottom);
                    m.surface = Voxels.Banner;
                    m.mat = Voxels.MatFabric;
                    B(w * .5f + .56f, 2.05f, -w * .3f, .56f, .64f, .06f, ochre);
                    B(w * .5f + .56f, 2.28f, -w * .3f, .24f, .20f, .08f, band);
                    m.surface = 0;
                }
                m.Reset();
                return;
            }

            if (culture == 1)
            {
                // --- CULTURE 1: MOUNTAIN COMMUNITIES (Chiseled Granite Stone, Quoins, Steep Dark Slate Roofs!) ---
                float w = isHall ? 2.55f : 2.05f;
                float d = isHall ? 2.25f : 1.85f;
                float h = isHall ? 1.88f : 1.48f;
                const int granite = 0x7d8287, quoin = 0xa2a7ac, slate = 0x455260, iron = 0x3b4146, crimson = 0x8f3a32;
                m.mat = Voxels.MatStone;
                BAO(0, 0, 0, w + .28f, .34f, d + .28f, 0x5c6166, Voxels.FaceNoBottom, 160, 238);
                BAO(0, .34f, 0, w, h, d, granite, Voxels.FaceNoBottom, 200, 245);
                // Prominent pale granite corner quoins.
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                    {
                        B(i * (w * .5f), .45f, j * (d * .5f), .24f, .32f, .24f, quoin);
                        B(i * (w * .5f), 1.05f, j * (d * .5f), .24f, .32f, .24f, quoin);
                    }
                // Arched stone doorway & glowing warm windows.
                B(0, .34f, -d * .5f - .04f, .72f, 1.12f, .10f, quoin);
                m.mat = Voxels.MatTimber;
                B(0, .34f, -d * .5f - .08f, .52f, 1.00f, .06f, 0x4d3426);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(-.58f, .92f, -d * .5f - .05f, .32f, .42f, .04f, 0xffbe59);
                B(.58f, .92f, -d * .5f - .05f, .32f, .42f, .04f, 0xffbe59);
                m.surface = 0;
                // Steep dark slate stepped alpine roof!
                m.mat = Voxels.MatStone;
                for (int i = 0; i < 5; i++)
                    BAO(0, .34f + h + i * .24f, 0, w + .38f, .25f, (d + .44f) - i * .44f,
                        Voxels.Dye(slate, .88f + i * .05f), Voxels.FaceAll, (byte)(190 + i * 12), 255);
                if (isWork)
                {
                    // Heavy stone forge/smelter chimney!
                    BAO(.72f, .34f + h, .32f, .44f, 1.48f, .44f, 0x6b7075, Voxels.FaceNoBottom, 195, 250);
                }
                if (isHall)
                {
                    // Mountain Hall crimson-and-silver iron banner + stone bell gable!
                    m.surface = Voxels.Banner;
                    m.mat = Voxels.MatFabric;
                    B(0, 1.54f, -d * .5f - .12f, .64f, .86f, .06f, crimson);
                    m.mat = Voxels.MatMetal;
                    B(0, 1.88f, -d * .5f - .15f, .28f, .28f, .04f, 0xd8dfe6);
                    m.surface = 0;
                    B(0, .34f + h + 1.24f, 0, .14f, .45f, .14f, iron);
                }
                m.Reset();
                return;
            }

            // --- CULTURE 0: RIVER MASTERS (Half-Timbered Cream Plaster, Terracotta / Verdigris Copper Roofs!) ---
            {
                float w = isHall ? 2.50f : 2.02f;
                float d = isHall ? 2.22f : 1.82f;
                float h = isHall ? 1.82f : 1.42f;
                const int plaster = 0xe6d5ba, timber = 0x56341e, copper = 0x4d7b70, tile = 0xb45633;
                m.mat = Voxels.MatStone;
                BAO(0, 0, 0, w + .22f, .26f, d + .22f, 0x8b847c, Voxels.FaceNoBottom, 165, 240);
                m.mat = Voxels.MatPlaster;
                BAO(0, .26f, 0, w, h, d, plaster, Voxels.FaceNoBottom, 210, 200);
                m.mat = Voxels.MatTimber;
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        B(i * (w * .5f), .26f, j * (d * .5f), .16f, h, .16f, timber);
                B(0, .26f + h - .14f, -d * .5f - .02f, w + .18f, .14f, .10f, timber);
                B(0, .26f, -d * .5f - .04f, .58f, 1.02f, .09f, 0x8c5b34);
                m.surface = Voxels.Pane;
                m.mat = Voxels.MatGlass;
                B(-.56f, .86f, -d * .5f - .04f, .30f, .40f, .04f, 0xffbe59);
                B(.56f, .86f, -d * .5f - .04f, .30f, .40f, .04f, 0xffbe59);
                m.surface = 0;
                bool useCopper = isHall || isWork || (seedHash & 1) == 0;
                m.mat = useCopper ? Voxels.MatCopper : Voxels.MatTile;
                int rc = useCopper ? copper : tile;
                for (int i = 0; i < 4; i++)
                    BAO(0, .26f + h + i * .22f, 0, w + .36f, .23f, (d + .42f) - i * .48f,
                        Voxels.Dye(rc, .88f + i * .05f), Voxels.FaceAll, (byte)(192 + i * 12), 255);
                if (isHall)
                {
                    m.surface = Voxels.Banner;
                    m.mat = Voxels.MatFabric;
                    B(0, 1.48f, -d * .5f - .10f, .58f, .76f, .05f, 0x1e4f62);
                    m.mat = Voxels.MatMetal;
                    B(0, 1.78f, -d * .5f - .13f, .34f, .16f, .04f, 0xdfb14b);
                    m.surface = 0;
                }
                m.Reset();
            }
        }

        // =========================================================================
        // 3. CULTURAL SHRINES & SANCTUARIES (3 Tiers + 3 Distinct Geometric Symbols)
        //    stage: 0=Wayside Altar, 1=Wooden Sanctuary, 2=Stone Temple
        //    symbolKind: 0=Sunrise Disc, 1=Silver Drop, 2=Twin Rings
        // =========================================================================
        public static void Shrine(Voxels m, int culture, int stage, int symbolKind, float x, float y, float z)
        {
            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            const int stone = 0x8f8a82, stoneLight = 0xaba59b, timber = 0x56341e;
            const int gold = 0xe3b54d, silver = 0xd6e4ec, iron = 0x3b4146;
            int bannerCol = culture == 0 ? 0x1e4f62 : culture == 1 ? 0x8a3832 : 0xc97b32;
            int roofCol = culture == 0 ? 0x4d7b70 : culture == 1 ? 0x495664 : 0xd69634;

            m.Reset();

            // Stepped stone sanctuary podium.
            m.mat = Voxels.MatStone;
            float baseW = stage == 0 ? 1.52f : stage == 1 ? 2.18f : 2.72f;
            BAO(0, 0, 0, baseW, .22f, baseW, stone, Voxels.FaceNoBottom, 165, 244);
            if (stage >= 1)
                BAO(0, .22f, 0, baseW - .36f, .18f, baseW - .36f, stoneLight, Voxels.FaceNoBottom, 185, 250);

            float topY = stage == 0 ? .22f : .40f;

            // Central altar & relic plinth.
            BAO(0, topY, 0, .74f, .52f, .62f, stoneLight, Voxels.FaceNoBottom, 195, 252);

            if (stage == 0)
            {
                // Stage 0: Wayside Stone Altar + carved stele + warm offering lantern!
                BAO(0, topY + .52f, .12f, .52f, 1.04f, .24f, stone, Voxels.FaceNoBottom, 200, 252);
                DrawShrineSymbol(m, symbolKind, x, y + topY + 1.12f, z - .04f, gold, silver);
                m.surface = Voxels.Lantern;
                m.mat = Voxels.MatGlass;
                B(0, topY + .54f, -.20f, .16f, .18f, .16f, 0xffd254);
                m.Reset();
                return;
            }

            if (stage == 1)
            {
                // Stage 1: Open-pillared Wooden Sanctuary with pitched roof, banners & hanging lanterns!
                m.mat = Voxels.MatTimber;
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        BAO(i * .74f, topY, j * .74f, .18f, 1.72f, .18f, timber, Voxels.FaceNoBottom, 195, 248);
                m.mat = culture == 0 ? Voxels.MatCopper : Voxels.MatWood;
                for (int i = 0; i < 4; i++)
                    BAO(0, topY + 1.70f + i * .20f, 0, 2.28f - i * .42f, .21f, 2.28f - i * .42f,
                        Voxels.Dye(roofCol, .88f + i * .06f), Voxels.FaceAll, (byte)(195 + i * 12), 255);
                DrawShrineSymbol(m, symbolKind, x, y + topY + 2.66f, z, gold, silver);
            }
            else
            {
                // Stage 2: Grand Stone Sanctuary Temple with arched stone colonnade, cupola & twin banners!
                m.mat = Voxels.MatStone;
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        BAO(i * .96f, topY, j * .96f, .28f, 2.08f, .28f, stoneLight, Voxels.FaceNoBottom, 190, 250);
                // Rear sanctuary apse wall.
                BAO(0, topY, .96f, 1.80f, 2.04f, .26f, stone, Voxels.FaceNoBottom, 190, 248);
                // Stepped temple roof + glowing lantern cupola!
                m.mat = culture == 0 ? Voxels.MatCopper : Voxels.MatStone;
                for (int i = 0; i < 4; i++)
                    BAO(0, topY + 2.06f + i * .22f, 0, 2.86f - i * .48f, .23f, 2.86f - i * .48f,
                        Voxels.Dye(roofCol, .88f + i * .055f), Voxels.FaceAll, (byte)(195 + i * 12), 255);
                m.surface = Voxels.Lantern;
                m.mat = Voxels.MatGlass;
                B(0, topY + 2.94f, 0, .54f, .44f, .54f, 0xffd254);
                m.surface = 0;
                m.mat = Voxels.MatCopper;
                BAO(0, topY + 3.38f, 0, .92f, .18f, .92f, roofCol, Voxels.FaceAll, 215, 255);
                DrawShrineSymbol(m, symbolKind, x, y + topY + 3.74f, z, gold, silver);
            }

            // Twin flanking sanctuary hanging lanterns & cultural faith banners!
            float bx = stage == 1 ? .92f : 1.18f;
            for (int s = -1; s <= 1; s += 2)
            {
                m.mat = Voxels.MatMetal;
                B(s * bx, topY + 1.56f, -bx * .75f, .18f, .04f, .18f, iron);
                B(s * bx, topY + 1.34f, -bx * .75f, .16f, .04f, .16f, iron);
                m.surface = Voxels.Lantern;
                m.mat = Voxels.MatGlass;
                B(s * bx, topY + 1.38f, -bx * .75f, .13f, .18f, .13f, 0xffd254);
                m.surface = 0;

                m.surface = Voxels.Banner;
                m.mat = Voxels.MatFabric;
                B(s * (bx + .14f), topY + .68f, -bx * .62f, .36f, .86f, .05f, bannerCol);
                m.mat = Voxels.MatMetal;
                B(s * (bx + .14f), topY + 1.04f, -bx * .62f, .18f, .18f, .07f, symbolKind == 1 ? silver : gold);
                m.surface = 0;
            }
            m.Reset();
        }

        static void DrawShrineSymbol(Voxels m, int symbolKind, float x, float y, float z, int gold, int silver)
        {
            m.surface = 0;
            m.mat = Voxels.MatMetal;
            if (symbolKind == 1)
            {
                // Silver Water Drop ("Серебряная капля")
                m.Box(x, y - .12f, z, .34f, .24f, .12f, silver);
                m.Box(x, y + .12f, z, .22f, .20f, .11f, 0xe8f4fa);
                m.Box(x, y + .32f, z, .10f, .16f, .10f, 0xffffff);
            }
            else if (symbolKind == 2)
            {
                // Twin Interlocking Rings ("Два кольца")
                m.Box(x - .14f, y, z, .32f, .08f, .10f, gold);
                m.Box(x - .14f, y + .28f, z, .32f, .08f, .10f, gold);
                m.Box(x - .26f, y + .06f, z, .08f, .24f, .10f, gold);
                m.Box(x - .02f, y + .06f, z, .08f, .24f, .10f, gold);
                m.Box(x + .14f, y + .08f, z, .32f, .08f, .10f, silver);
                m.Box(x + .14f, y + .36f, z, .32f, .08f, .10f, silver);
                m.Box(x + .02f, y + .14f, z, .08f, .24f, .10f, silver);
                m.Box(x + .26f, y + .14f, z, .08f, .24f, .10f, silver);
            }
            else
            {
                // Stepped Golden Sunrise Emblem
                m.Box(x, y - .06f, z, .58f, .08f, .10f, gold);
                m.Box(x, y + .02f, z, .38f, .18f, .10f, 0xf4cc62);
                m.Box(x, y + .20f, z, .20f, .10f, .10f, 0xf4cc62);
                m.Box(x, y + .32f, z, .08f, .16f, .09f, 0xffe084);
                m.Box(x - .24f, y + .18f, z, .09f, .10f, .09f, gold);
                m.Box(x + .24f, y + .18f, z, .09f, .10f, .09f, gold);
            }
        }

        // =========================================================================
        // 4. CARAVANS, FAMILY MIGRATION WAGONS & ARMY STANDARDS
        // =========================================================================
        public static void Traveler(Voxels m, string kind, string cargoKey, int amount, float x, float y, float z)
        {
            const int timber = 0x56341e, oak = 0x9e683b, iron = 0x3b4146, canvas = 0xf2e4c9, sack = 0xd6ba8a;

            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            m.Reset();

            // Four spoked wooden wagon wheels!
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float wx = sx * .50f, wz = sz * .44f;
                    m.mat = Voxels.MatTimber;
                    BAO(wx, .04f, wz, .12f, .44f, .44f, timber, Voxels.FaceAll, 175, 244);
                    m.mat = Voxels.MatMetal;
                    B(wx, .20f, wz, .15f, .12f, .12f, iron);
                }

            // Wooden wagon bed & side slats.
            m.mat = Voxels.MatWood;
            BAO(0, .24f, 0, .94f, .14f, 1.38f, oak, Voxels.FaceAll, 195, 250);
            for (int sx = -1; sx <= 1; sx += 2)
                B(sx * .45f, .38f, 0, .08f, .32f, 1.34f, Voxels.Dye(oak, .90f));
            // Pull shafts + pack animal silhouette in front (+Z)!
            m.mat = Voxels.MatTimber;
            B(-.26f, .30f, 1.02f, .07f, .07f, .78f, timber);
            B(.26f, .30f, 1.02f, .07f, .07f, .78f, timber);
            // Sturdy draft pony/ox pulling the wagon.
            m.mat = Voxels.MatFabric;
            BAO(0, .34f, 1.38f, .44f, .42f, .74f, 0x7c5439, Voxels.FaceAll, 185, 248);
            BAO(0, .58f, 1.78f, .28f, .30f, .34f, 0x6b472f, Voxels.FaceAll, 195, 250);
            for (int lx = -1; lx <= 1; lx += 2)
                for (int lz = -1; lz <= 1; lz += 2)
                    B(lx * .14f, 0, 1.38f + lz * .24f, .10f, .36f, .10f, 0x453024, Voxels.FaceNoBottom);

            if (kind == "move")
            {
                // Family Migration Covered Wagon: curved stepped cream canvas hoop canopy + wooden ribs!
                m.mat = Voxels.MatFabric;
                BAO(0, .66f, -.04f, .92f, .44f, 1.24f, canvas, Voxels.FaceAll, 205, 255);
                BAO(0, 1.08f, -.04f, .72f, .22f, 1.20f, Voxels.Dye(canvas, 1.04f), Voxels.FaceAll, 220, 255);
                // Wooden canopy ribs.
                m.mat = Voxels.MatTimber;
                for (int r = -1; r <= 1; r++)
                    B(0, .68f, r * .46f, .96f, .46f, .06f, timber);
                // Warm blue-teal migration pennon.
                B(.46f, .66f, -.62f, .07f, 1.08f, .07f, timber);
                m.surface = Voxels.Banner;
                m.mat = Voxels.MatFabric;
                B(.70f, 1.36f, -.62f, .44f, .30f, .05f, 0x267580);
                m.surface = 0;
            }
            else if (kind == "army")
            {
                // Armed Expedition / Guard Banner: supply chest + spears + tall crimson-and-gold war standard!
                m.mat = Voxels.MatTimber;
                BAO(0, .38f, 0, .74f, .40f, .96f, 0x5c3c28, Voxels.FaceAll, 200, 248);
                m.mat = Voxels.MatMetal;
                B(0, .54f, 0, .78f, .07f, .98f, iron);
                // Tall crimson war banner + gold spear tip!
                m.mat = Voxels.MatTimber;
                B(.44f, .40f, -.45f, .08f, 1.72f, .08f, timber);
                m.mat = Voxels.MatMetal;
                B(.44f, 2.12f, -.45f, .12f, .24f, .10f, 0xe3b54d);
                m.surface = Voxels.Banner;
                m.mat = Voxels.MatFabric;
                B(.78f, 1.54f, -.45f, .62f, .46f, .06f, 0xb8352a);
                m.mat = Voxels.MatMetal;
                B(.78f, 1.70f, -.45f, .24f, .16f, .08f, 0xf2c95a);
                m.surface = 0;
            }
            else
            {
                // Trade Caravan: visible piled cargo matching cargoKey (wood, stone, food/grain)!
                int piles = Math.Max(1, Math.Min(4, 1 + amount / 10));
                if (cargoKey == "wood")
                {
                    m.mat = Voxels.MatBark;
                    for (int i = 0; i < piles; i++)
                        BAO((i % 2 == 0 ? -.18f : .18f), .38f + (i / 2) * .24f, 0, .34f, .22f, 1.18f, i % 2 == 0 ? 0x7c4e2c : oak, Voxels.FaceAll, 200, 250);
                }
                else if (cargoKey == "stone")
                {
                    m.mat = Voxels.MatStone;
                    for (int i = 0; i < piles; i++)
                        BAO((i % 2 == 0 ? -.18f : .18f), .38f + (i / 2) * .24f, -.18f + (i % 2) * .36f, .36f, .24f, .42f, 0x928d85, Voxels.FaceAll, 195, 250);
                }
                else
                {
                    m.mat = Voxels.MatFabric;
                    for (int i = 0; i < piles; i++)
                        BAO((i % 2 == 0 ? -.18f : .18f), .38f + (i / 2) * .26f, -.22f + (i % 2) * .42f, .38f, .28f, .48f, sack, Voxels.FaceAll, 205, 255);
                }
                // Merchant trade lantern & teal pennon.
                m.mat = Voxels.MatTimber;
                B(.45f, .40f, -.52f, .07f, 1.24f, .07f, timber);
                m.surface = Voxels.Banner;
                m.mat = Voxels.MatFabric;
                B(.68f, 1.32f, -.52f, .42f, .28f, .05f, 0x1e6b6b);
                m.surface = 0;
            }
            m.Reset();
        }

        // =========================================================================
        // 5. EVACUATION CAMP TENT, RUINS & REPAIR SCAFFOLDING, HAZARDS & WILD HERDS
        // =========================================================================
        public static void EvacuationTent(Voxels m, float x, float y, float z, int hash)
        {
            const int canvas = 0xefe1c4, trim = 0x2d6672, timber = 0x56341e;
            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            m.Reset();
            m.mat = Voxels.MatFabric;
            int tint = (hash & 1) == 0 ? canvas : 0xe5d1ab;
            BAO(0, 0, 0, 1.56f, .34f, 1.82f, tint, Voxels.FaceNoBottom, 180, 248);
            BAO(0, .34f, 0, 1.18f, .34f, 1.78f, Voxels.Dye(tint, 1.03f), Voxels.FaceAll, 200, 252);
            BAO(0, .68f, 0, .74f, .32f, 1.74f, tint, Voxels.FaceAll, 215, 255);
            BAO(0, 1.00f, 0, .30f, .24f, 1.70f, trim, Voxels.FaceAll, 220, 255);
            // Dark shadowed tent doorway & wooden ridge poles.
            B(0, 0, -.92f, .54f, .76f, .06f, 0x2f2824, Voxels.FaceNoBottom);
            m.mat = Voxels.MatTimber;
            B(0, 0, -.94f, .09f, 1.32f, .09f, timber, Voxels.FaceNoBottom);
            B(0, 0, .94f, .09f, 1.32f, .09f, timber, Voxels.FaceNoBottom);
            // Small camp supply crate & glowing ember campfire beside tent.
            m.mat = Voxels.MatWood;
            BAO(.96f, 0, -.52f, .38f, .32f, .38f, 0x9e683b, Voxels.FaceNoBottom, 185, 248);
            m.surface = Voxels.Flame;
            m.mat = Voxels.MatDefault;
            B(-.98f, .04f, -.62f, .26f, .28f, .26f, 0xff8224);
            m.Reset();
        }

        public static void RuinOrRepair(Voxels m, string type, string phase, int work, float x, float y, float z, int hash)
        {
            const int stone = 0x7a756f, charred = 0x3b332e, oak = 0x9e683b, timber = 0x56341e;
            void B(float a, float b, float c, float w, float h, float d, int col, int faces = Voxels.FaceAll) =>
                m.Box(x + a, y + b, z + c, w, h, d, col, faces);
            void BAO(float a, float b, float c, float w, float h, float d, int col, int faces, byte aoB, byte aoT = 255) =>
                m.BoxAO(x + a, y + b, z + c, w, h, d, col, faces, aoB, aoT);

            m.Reset();
            bool repair = phase == "repair" || work > 0;
            bool bridge = type == "bridge" || type == "road";

            // Charred ash & masonry rubble base.
            m.mat = Voxels.MatSoil;
            BAO(0, 0, 0, 1.88f, .06f, 1.68f, charred, Voxels.FaceNoBottom, 165, 220);

            m.mat = Voxels.MatStone;
            if (bridge)
            {
                // Broken stone bridge abutments & collapsed arch rubble.
                BAO(-.72f, .04f, 0, .54f, repair ? .88f : .62f, 1.32f, stone, Voxels.FaceNoBottom, 175, 245);
                BAO(.72f, .04f, 0, .54f, repair ? .82f : .52f, 1.32f, stone, Voxels.FaceNoBottom, 175, 245);
                BAO(0, .04f, .18f, .58f, .24f, .44f, 0x67625d, Voxels.FaceNoBottom, 165, 230);
                if (repair)
                {
                    // Timber repair span planking + scaffolding beams being laid!
                    m.mat = Voxels.MatWood;
                    BAO(0, .86f, 0, 1.84f, .12f, 1.12f, oak, Voxels.FaceAll, 205, 255);
                }
            }
            else
            {
                // Jagged broken masonry walls & charred fallen rafters.
                BAO(-.58f, .04f, .42f, .58f, repair ? .92f : .68f, .42f, stone, Voxels.FaceNoBottom, 175, 245);
                BAO(.52f, .04f, .38f, .64f, repair ? .78f : .44f, .48f, 0x89847c, Voxels.FaceNoBottom, 175, 245);
                BAO(-.34f, .04f, -.36f, .48f, .34f, .44f, 0x6b6661, Voxels.FaceNoBottom, 170, 238);
                m.mat = Voxels.MatTimber;
                B(.14f, .14f, -.12f, 1.15f, .14f, .16f, charred);
            }

            if (repair)
            {
                // Unmistakable Repair Scaffolding: upright timber poles, plank catwalk, stacked fresh lumber!
                m.mat = Voxels.MatTimber;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    BAO(sx * .92f, 0, -.68f, .11f, 1.38f + work * .24f, .11f, timber, Voxels.FaceNoBottom, 185, 248);
                    BAO(sx * .92f, 0, .68f, .11f, 1.38f + work * .24f, .11f, timber, Voxels.FaceNoBottom, 185, 248);
                }
                m.mat = Voxels.MatWood;
                BAO(0, 1.04f, -.68f, 2.02f, .09f, .32f, oak, Voxels.FaceAll, 210, 255);
                // Fresh lumber pile beside repair site.
                BAO(1.18f, 0, 0, .32f, .24f, 1.04f, 0xb88049, Voxels.FaceNoBottom, 190, 248);
            }
            m.Reset();
        }

        public static void HazardLand(Voxels solid, Voxels floodWater, Cell at, int water, int ash, int snow, int burn, float x, float y, float z)
        {
            uint hash = Dice.Hash(4199, at.x, at.z);

            // Translucent shimmering flood water into separate Stream.shader mesh!
            if (water > 0)
            {
                floodWater.Reset();
                int depth = Math.Max(1, Math.Min(8, water));
                floodWater.surface = (byte)(depth * 16 + 15);
                floodWater.flow = Voxels.PackFlow(.4f, -.3f);
                floodWater.Top(x - .5f, y + .05f + water * .045f, z - .5f, 1f, 1f, 0x459da2);
                floodWater.Reset();
            }
            else if (ash > 0)
            {
                // Dark volcanic/fire ash blanket + occasional charred stump.
                solid.surface = 0;
                solid.mat = Voxels.MatSoil;
                solid.BoxAO(x, y, z, .98f, .04f + Math.Min(3, ash) * .012f, .98f, 0x3f3b39, Voxels.FaceNoBottom, 175, 225);
                if ((hash % 7) == 0)
                {
                    solid.mat = Voxels.MatBark;
                    solid.BoxAO(x + .12f, y + .04f, z - .08f, .22f, .44f, .22f, 0x2c2623, Voxels.FaceNoBottom, 170, 220);
                }
            }
            else if (snow > 0)
            {
                // Crisp frost / snow drift mound.
                solid.surface = 0;
                solid.mat = Voxels.MatSoil;
                solid.BoxAO(x, y, z, .98f, .04f + Math.Min(4, snow) * .022f, .98f, 0xe4eff5, Voxels.FaceNoBottom, 215, 255);
            }

            // Multi-layered active voxel fire flames!
            if (burn > 0)
            {
                float flameH = .34f + Math.Min(12, burn) * .045f;
                solid.surface = Voxels.Flame;
                solid.mat = Voxels.MatDefault;
                solid.Box(x, y + .04f, z, .58f, flameH, .54f, 0xe84b14, Voxels.FaceNoBottom);
                solid.Box(x + .09f, y + .14f, z - .06f, .34f, flameH * 1.18f, .34f, 0xffb838, Voxels.FaceAll);
                solid.Box(x - .11f, y + .10f, z + .08f, .26f, flameH * .82f, .26f, 0xff7a1e, Voxels.FaceAll);
                solid.Reset();
            }
        }

        public static void WildHerd(Voxels m, int animals, float x, float y, float z, int hash)
        {
            uint uh = (uint)hash;
            int count = Math.Max(1, Math.Min(4, 1 + animals / 4));
            Species sp = (uh % 3 == 0) ? Species.Sheep : Species.Deer;
            for (int i = 0; i < count; i++)
            {
                float ang = (uh % 6) + i * 1.7f;
                float r = count == 1 ? 0f : .42f + (i % 2) * .22f;
                float ox = x + (float)Math.Cos(ang) * r;
                float oz = z + (float)Math.Sin(ang) * r;
                var actor = Models.Actor(i, i % 2, sp);
                float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                const float sc = .72f;
                foreach (var v in actor.points)
                {
                    float vx = v.x * sc, vy = v.y * sc, vz = v.z * sc;
                    m.points.Add(new Vertex(vx * cs + vz * sn + ox, vy + y, -vx * sn + vz * cs + oz,
                        v.rgb, v.surface, v.ao, v.mat, v.flow));
                }
            }
        }
    }
}
