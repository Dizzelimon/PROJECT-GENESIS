using System;
using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    // Self-contained isolated preview diorama & 9-family turntable strictly outside live gameplay.
    // Driven by Art03Capture (-art03Showcase) for Morning/Evening 2-distance Vertical Slice & 10-family QA.
    public sealed class Art03ShowcasePreview : IDisposable
    {
        static readonly string[] familyNames =
        {
            "01-Mill",
            "02-Residential",
            "03-Civic",
            "04-BridgeWaterfront",
            "05-People",
            "06-Props",
            "07-Animals",
            "08-Landscape",
            "09-Materials"
        };

        public int FamilyCount => familyNames.Length;
        public static string FamilyName(int familyIndex) =>
            familyIndex >= 0 && familyIndex < familyNames.Length ? familyNames[familyIndex] : "01-Mill";

        GameObject root;
        Transform wheelTransform;
        Transform boatTransform;
        Transform turntableTransform;
        Vector3 boatBasePos;
        float wheelAngle;
        float boatPhase;
        int activeFamily = -1;
        bool isVerticalSlice;
        Bounds focusBounds = new Bounds(new Vector3(0, 1.8f, 0), new Vector3(12f, 5f, 12f));
        readonly List<Vector4> lightPools = new List<Vector4>(16);

        void Clear()
        {
            if (root)
            {
                WorldView.Release(root);
                root = null;
            }
            wheelTransform = null;
            boatTransform = null;
            turntableTransform = null;
            lightPools.Clear();
            activeFamily = -1;
            isVerticalSlice = false;
        }

        static GameObject SpawnMesh(string name, Voxels voxels, Material mat, Vector3 localPos, Transform parent)
        {
            if (voxels == null || voxels.points.Count == 0)
                return null;
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.GetComponent<MeshFilter>().sharedMesh = Geometry.Upload(voxels);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // =========================================================================
        // VERTICAL SLICE DIORAMA (Zero-overlap composition matching BOTH
        // 01-Morning.png wide view AND 02-Evening.png close wet quay view!)
        //   - Left-center (x = -1.8, z = -0.2): Watermill facing -Z, spinning wheel
        //     on -X (x = -4.18) dipping directly into the millrace stream!
        //   - Foreground center-left (x = -1.0, z = -4.4): Redhead villager w/ wheat sheaf
        //     walking on wet cobblestone quay toward mill steps & welcoming miller!
        //   - Right edge (x = +3.2): Cobblestone waterfront embankment with rope bollards
        //     overlooking the main turquoise river channel (x = +3.4..+10.8)!
        //   - Right midground (x = +7.0, z = +1.8): Iconic Arched Bridge spanning the river!
        //   - Right foreground-mid (x = +6.6, z = -3.4): Gently bobbing cargo barge!
        // =========================================================================
        public void BuildVerticalSlice(Material solid, Material water)
        {
            Clear();
            isVerticalSlice = true;
            root = new GameObject("Art03_VerticalSlice");
            var solidMesh = new Voxels();
            var waterMesh = new Voxels();
            var foamMesh = new Voxels();

            // 1. River channel (+X: x=3.2..11.2), millrace channel (-X: x=-6.8..-3.8), cobble quay & far shore!
            BuildSliceTerrainAndRiver(solidMesh, waterMesh);

            // 2. Waterfront Embankment rotated along the +X river edge (x = +3.2, z = -6.8..+4.2) with rope bollards & stairs!
            var quayVox = new Voxels();
            Models.WaterfrontEmbankment(quayVox, 0f, 0f, 0f, 11.4f, 3.6f);
            // Rotate +90 deg around Y so +Z water edge faces +X river!
            AppendRotatedY(solidMesh, quayVox, 1.50f, 0f, -1.6f, 90f);

            // 3. Watermill perched cleanly on the cobblestone bank (door faces -Z, wheel on -X right over millrace!).
            const float millX = -1.65f, millY = 0f, millZ = .10f;
            Models.Watermill(solidMesh, millX, millY, millZ);
            Models.WatermillWaterfall(waterMesh, foamMesh, millX, millY, millZ);

            // Separate rotating spoked wooden waterwheel anchored at exact axle pivot!
            var wheelVox = new Voxels();
            Models.WatermillWheel(wheelVox);
            var wheelGo = SpawnMesh("WatermillWheel", wheelVox, solid,
                new Vector3(millX + Models.WatermillWheelX, millY + Models.WatermillWheelY, millZ + Models.WatermillWheelZ),
                root.transform);
            wheelTransform = wheelGo ? wheelGo.transform : null;

            // 4. Doorway miller greeting from mill steps + loaded handcart & sacks neatly off to the right of the steps!
            Models.MillerStanding(solidMesh, millX + .08f, millY + .58f, millZ - 2.10f, yawDeg: 188f);
            Models.Cart(solidMesh, millX + 2.85f, millY, millZ - 2.25f, yawDeg: -34f);
            // Keep props neatly beside the cart on the right, leaving the foreground cobblestone plaza completely clear!
            Models.Props(solidMesh, millX + 2.65f, millY, millZ - 4.05f);

            // 5. Hero Red-Haired Villager carrying Golden Wheat Sheaf on CLEAR open wet cobblestones!
            // Angled 158 deg (classic 3/4 front-right toward camera, dot=+0.66) so face, teal headscarf,
            // copper braid, brown laced bodice, pleated skirt w/ cream hem, and wheat sheaf grip are all hero-visible!
            Models.VillagerWithSheaf(solidMesh, -1.62f, 0f, -4.45f, yawDeg: 158f, ring: true);

            // 6. Iconic Arched Bridge spanning the river across X (x = +3.1..+11.1, z = +1.8)!
            const float bridgeX = 7.1f, bridgeY = .08f, bridgeZ = 1.8f;
            Models.ArchedBridge(solidMesh, bridgeX, bridgeY, bridgeZ);

            // 7. Gently Floating Cargo Boat loaded with grain sacks on the river foreground-right!
            var boatVox = new Voxels();
            Models.QuayAndBoat(boatVox, 0f, 0f, 0f, includePier: false);
            var boatGo = SpawnMesh("CargoBoat", boatVox, solid, new Vector3(6.6f, -.34f, -3.4f), root.transform);
            if (boatGo)
            {
                boatTransform = boatGo.transform;
                boatBasePos = boatTransform.localPosition;
                boatTransform.localRotation = Quaternion.Euler(0f, 78f, 0f);
            }

            // 8. Background framing foliage, orchard apple trees, wheat field & shore reeds!
            BuildSliceFoliageAndWheat(solidMesh);

            SpawnMesh("SliceSolid", solidMesh, solid, Vector3.zero, root.transform);
            SpawnMesh("SliceFoam", foamMesh, solid, Vector3.zero, root.transform);
            SpawnMesh("SliceWater", waterMesh, water, Vector3.zero, root.transform);

            // 9. Exact warm evening light pools (mill lantern, glowing mill doorway, windows, bridge lanterns!).
            lightPools.Add(new Vector4(millX - .64f, millY + 2.15f, millZ - 2.35f, 7.2f)); // Mill porch lantern
            lightPools.Add(new Vector4(millX + .08f, millY + 1.45f, millZ - 2.20f, 6.0f)); // Warm mill doorway glow
            lightPools.Add(new Vector4(millX - 1.26f, millY + 1.55f, millZ - 2.10f, 4.5f)); // Front left mill window
            lightPools.Add(new Vector4(millX + 1.36f, millY + 1.55f, millZ - 2.10f, 4.5f)); // Front right mill window
            lightPools.Add(new Vector4(bridgeX - 2.45f, bridgeY + 2.95f, bridgeZ - 1.2f, 6.5f)); // Bridge west-front lantern
            lightPools.Add(new Vector4(bridgeX - 2.45f, bridgeY + 2.95f, bridgeZ + 1.2f, 6.5f)); // Bridge west-back lantern
            lightPools.Add(new Vector4(bridgeX + 2.45f, bridgeY + 2.95f, bridgeZ - 1.2f, 6.5f)); // Bridge east-front lantern
            lightPools.Add(new Vector4(bridgeX + 2.45f, bridgeY + 2.95f, bridgeZ + 1.2f, 6.5f)); // Bridge east-back lantern
            lightPools.Add(new Vector4(-1.62f, .35f, -4.45f, 3.0f)); // Soft golden ring bounce under villager

            focusBounds = new Bounds(new Vector3(1.8f, 1.8f, -0.8f), new Vector3(15f, 6f, 14f));
        }

        static void AppendRotatedY(Voxels dst, Voxels src, float ox, float oy, float oz, float yawDeg)
        {
            float rad = yawDeg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            foreach (var v in src.points)
            {
                float wx = v.x * cs + v.z * sn + ox;
                float wz = -v.x * sn + v.z * cs + oz;
                dst.points.Add(new Vertex(wx, v.y + oy, wz, v.rgb, v.surface, v.ao, v.mat, v.flow));
            }
        }

        static void BuildSliceTerrainAndRiver(Voxels solid, Voxels water)
        {
            // 1. Wet cobblestone plaza in front of and around the Watermill (x = -3.8..+0.0, z = -7.5..+4.0).
            solid.surface = Voxels.Road;
            solid.mat = Voxels.MatCobble;
            for (int iz = -8; iz <= 4; iz++)
                for (int ix = -4; ix <= 0; ix++)
                {
                    uint h = Dice.Hash(701, ix, iz);
                    int c = Voxels.Dye(0x8e8a83, .91f + (int)(h % 6) * .03f);
                    solid.TopAO(ix, 0f, iz, 1f, 1f, c, 238, 238, 245, 245);
                }
            // Retaining stone wall bordering the millrace channel on -X (x = -4).
            solid.surface = Voxels.WetStone;
            solid.mat = Voxels.MatStone;
            solid.BoxAO(-3.92f, -1.0f, -2.0f, .24f, 1.0f, 12.0f, 0x525d56, Voxels.FaceNoBottom, 165, 235);

            // 2. Millrace Stream Channel (-X side under the waterwheel: x = -7..-4, z = -8..+5) curving to river!
            for (int iz = -8; iz <= 5; iz++)
                for (int ix = -7; ix <= -4; ix++)
                {
                    uint h = Dice.Hash(727, ix, iz);
                    solid.TopAO(ix, -.78f, iz, 1f, 1f, Voxels.Dye(0x5a736e, .92f + (int)(h % 5) * .03f), 205, 205, 215, 215);
                }
            // Far-left grassy terrace bank (x = -11..-8).
            solid.surface = Voxels.Soil;
            solid.mat = Voxels.MatSoil;
            for (int iz = -8; iz <= 9; iz++)
                for (int ix = -11; ix <= -8; ix++)
                {
                    uint h = Dice.Hash(709, ix, iz);
                    float elev = ix <= -10 ? .52f : 0f;
                    int c = Voxels.Dye(0x6b9444, .92f + (int)(h % 5) * .03f);
                    solid.BoxAO(ix + .5f, -1.0f, iz + .5f, 1f, 1.0f + elev, 1f, c, Voxels.FaceNoBottom, 180, 246);
                }

            // 3. Main Turquoise River Channel on RIGHT (+X: x = 3..11, z = -9..+10) with stepped cobble riverbed!
            solid.surface = Voxels.WetStone;
            solid.mat = Voxels.MatStone;
            for (int iz = -9; iz <= 10; iz++)
                for (int ix = 3; ix <= 11; ix++)
                {
                    uint h = Dice.Hash(733, ix, iz);
                    int depthTiles = (ix <= 4 || ix >= 10) ? 1 : 3;
                    float bedY = -.42f - depthTiles * .38f;
                    int bedC = depthTiles == 1 ? 0x74857a : 0x456369;
                    solid.TopAO(ix, bedY, iz, 1f, 1f, Voxels.Dye(bedC, .92f + (int)(h % 5) * .03f), 205, 205, 215, 215);
                    if ((h % 9) == 0 && depthTiles == 1)
                        solid.BoxAO(ix + .5f, bedY, iz + .5f, .52f, .34f, .48f, 0x8a8b84, Voxels.FaceNoBottom, 185, 242);
                }

            // 4. Far-East & Rear Terraced Hillside Shores (framing 01-Morning & 02-Evening vista!).
            solid.surface = Voxels.Soil;
            solid.mat = Voxels.MatSoil;
            for (int iz = -9; iz <= 10; iz++)
                for (int ix = 11; ix <= 16; ix++)
                {
                    uint h = Dice.Hash(719, ix, iz);
                    float elev = ix >= 14 ? 1.04f : ix >= 12 ? .52f : 0f;
                    int c = Voxels.Dye(ix >= 14 ? 0x5c8541 : 0x739c48, .92f + (int)(h % 5) * .03f);
                    solid.BoxAO(ix + .5f, -1.1f, iz + .5f, 1f, 1.1f + elev, 1f, c, Voxels.FaceNoBottom, 175, 245);
                }
            for (int iz = 5; iz <= 10; iz++)
                for (int ix = -7; ix <= 3; ix++)
                {
                    uint h = Dice.Hash(743, ix, iz);
                    float elev = iz >= 8 ? 1.04f : .52f;
                    int c = Voxels.Dye(0x6b9444, .92f + (int)(h % 5) * .03f);
                    solid.BoxAO(ix + .5f, -1.1f, iz + .5f, 1f, 1.1f + elev, 1f, c, Voxels.FaceNoBottom, 175, 245);
                }
            solid.Reset();

            // 5. Flowing Crystal Turquoise River & Millrace Water Surfaces!
            water.Reset();
            // Millrace stream flowing -Z past the spinning waterwheel.
            water.flow = Voxels.PackFlow(0f, -1f);
            for (int iz = -8; iz <= 4; iz++)
                for (int ix = -7; ix <= -4; ix++)
                {
                    int edges = (ix == -7 ? 1 : 0) | (ix == -4 ? 2 : 0);
                    water.surface = (byte)(2 * 16 + edges);
                    water.Top(ix, -.26f, iz, 1f, 1f, 0x4aa89d);
                }
            // Main river flowing -Z under the Arched Bridge past the wet cobble embankment!
            water.flow = Voxels.PackFlow(-.08f, -1f);
            for (int iz = -9; iz <= 10; iz++)
                for (int ix = 3; ix <= 10; ix++)
                {
                    int depth = (ix == 3 || ix == 10) ? 1 : (ix == 4 || ix == 9) ? 3 : 5;
                    int edges = (ix == 3 ? 1 : 0) | (ix == 10 ? 2 : 0);
                    water.surface = (byte)(depth * 16 + edges);
                    water.Top(ix, -.34f, iz, 1f, 1f, 0x4aa89d);
                }
            water.Reset();
        }

        static void BuildSliceFoliageAndWheat(Voxels solid)
        {
            // Golden wheat patch on far-left terrace.
            var fieldHouse = new House { id = 901, kind = Structure.Field, growth = 320 };
            Models.Building(solid, fieldHouse, -9.2f, 0f, -5.2f, 7841);

            var atlas = new Atlas(7841);
            var dummyPatch = new Patch(atlas, new Cell(0, 0), null);
            void PlaceCover(Cover cover, Habitat biome, float wx, float wy, float wz, uint tint)
            {
                var tile = new Tile { y = 4, water = 0, biome = biome, cover = cover, tint = tint };
                Art03Foliage.Plant(solid, dummyPatch, 1, 1, tile, wx, wy, wz, false);
            }

            // Lush framing trees on rear & far-east banks (matches 01-Morning & 02-Evening silhouettes!).
            PlaceCover(Cover.Oak, Habitat.Meadow, -4.6f, .52f, 6.4f, 18u); // Apple orchard tree!
            PlaceCover(Cover.Birch, Habitat.Grove, -1.2f, .52f, 7.2f, 3072u);
            PlaceCover(Cover.Fir, Habitat.Pines, -8.8f, 0f, .8f, 1024u);
            PlaceCover(Cover.Fir, Habitat.Pines, 13.4f, .52f, 4.8f, 4096u);
            PlaceCover(Cover.Oak, Habitat.Meadow, 12.6f, .52f, -1.8f, 60u); // Apple tree across river!
            PlaceCover(Cover.Birch, Habitat.Grove, 13.8f, 1.04f, 8.2f, 2048u);
            // Shore reeds with cattails along riverbanks & foreground wildflowers!
            PlaceCover(Cover.Reed, Habitat.Wetland, 3.6f, -.26f, -6.2f, 512u);
            PlaceCover(Cover.Reed, Habitat.Wetland, 10.6f, -.26f, -2.4f, 777u);
            PlaceCover(Cover.Reed, Habitat.Wetland, 10.6f, -.26f, 4.6f, 999u);
            PlaceCover(Cover.Reed, Habitat.Wetland, -6.8f, -.22f, -4.2f, 612u);
            PlaceCover(Cover.Flower, Habitat.Meadow, -7.8f, 0f, -2.2f, 320u);
            PlaceCover(Cover.Flower, Habitat.Meadow, 11.8f, 0f, -4.4f, 1440u);
        }

        // =========================================================================
        // 9-FAMILY TURNTABLE SHOWCASE (Full 360° Asset Inspection!)
        // =========================================================================
        public void BuildTurntable(int familyIndex, Material solid, Material water)
        {
            Clear();
            activeFamily = Mathf.Clamp(familyIndex, 0, familyNames.Length - 1);
            root = new GameObject("Art03_Turntable_" + FamilyName(activeFamily));
            var turnGo = new GameObject("Stage");
            turnGo.transform.SetParent(root.transform, false);
            turntableTransform = turnGo.transform;

            var solidMesh = new Voxels();
            var waterMesh = new Voxels();
            var foamMesh = new Voxels();

            float plinthR = (activeFamily == 1 || activeFamily == 2 || activeFamily == 7) ? 13.5f
                          : (activeFamily == 3 || activeFamily == 8) ? 11.5f : 8.5f;
            BuildPlinth(solidMesh, plinthR);

            switch (activeFamily)
            {
                case 0: // 01-Mill + Rotating Wheel + Waterfall + Scale Villager
                {
                    Models.Watermill(solidMesh, 0f, 0f, 0f);
                    Models.WatermillWaterfall(waterMesh, foamMesh, 0f, 0f, 0f);
                    var wheelVox = new Voxels();
                    Models.WatermillWheel(wheelVox);
                    var wg = SpawnMesh("WatermillWheel", wheelVox, solid,
                        new Vector3(Models.WatermillWheelX, Models.WatermillWheelY, Models.WatermillWheelZ),
                        turntableTransform);
                    wheelTransform = wg ? wg.transform : null;
                    Models.VillagerWithSheaf(solidMesh, -1.05f, 0f, -3.15f, yawDeg: 150f, ring: false);
                    waterMesh.surface = 32;
                    waterMesh.flow = Voxels.PackFlow(0f, -1f);
                    waterMesh.Top(-3.6f, -.08f, -2.0f, 2.2f, 4.4f, 0x4aa89d);
                    waterMesh.Reset();
                    lightPools.Add(new Vector4(-.64f, 2.15f, -2.35f, 6.2f));
                    lightPools.Add(new Vector4(.08f, 1.45f, -2.25f, 5.5f));
                    focusBounds = new Bounds(new Vector3(-.4f, 2.3f, 0f), new Vector3(7.4f, 5.2f, 7.2f));
                    break;
                }
                case 1: // 02-Residential (All 3 archetypes side-by-side: Izba, Half-Timbered Plaster, Stone Cottage)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var h = new House { id = 100 + i, kind = Structure.Home, style = i };
                        for (int s = 0; s < 64; s++)
                        {
                            h.style = s;
                            if (Models.Variant(h, 7841) % 3 == i) break;
                        }
                        float hx = (i - 1) * 4.4f;
                        Models.Building(solidMesh, h, hx, 0f, 0f, 7841);
                        lightPools.Add(new Vector4(hx - .56f, 1.65f, -1.65f, 4.8f));
                    }
                    focusBounds = new Bounds(new Vector3(0f, 1.8f, 0f), new Vector3(13.0f, 4.4f, 5.2f));
                    break;
                }
                case 2: // 03-Civic (CommunityHall + Depot with Stores + Workshop + MarketStall)
                {
                    Models.CommunityHall(solidMesh, 0f, 0f, 1.8f);
                    var depot = new House { id = 201, kind = Structure.Depot, style = 5 };
                    Models.Building(solidMesh, depot, -5.0f, 0f, -1.4f, 7841);
                    var storeVox = new Voxels();
                    Models.Stores(storeVox, 190, 48, 36);
                    foreach (var v in storeVox.points)
                        solidMesh.points.Add(new Vertex(v.x - 5.0f, v.y, v.z - 1.4f, v.rgb, v.surface, v.ao, v.mat, v.flow));
                    Models.Workshop(solidMesh, 4.8f, 0f, -1.4f);
                    Models.MarketStall(solidMesh, 0f, 0f, -3.6f);
                    lightPools.Add(new Vector4(0f, 5.6f, 1.8f, 7.0f));
                    lightPools.Add(new Vector4(-4.0f, 1.7f, -3.0f, 5.5f));
                    lightPools.Add(new Vector4(3.7f, 1.4f, -.9f, 5.5f));
                    lightPools.Add(new Vector4(1.2f, 1.8f, -4.5f, 4.5f));
                    focusBounds = new Bounds(new Vector3(0f, 2.8f, -.4f), new Vector3(14.5f, 7.4f, 9.6f));
                    break;
                }
                case 3: // 04-BridgeWaterfront (ArchedBridge + WaterfrontEmbankment + QuayAndBoat + River)
                {
                    Models.ArchedBridge(solidMesh, 0f, .25f, .6f);
                    Models.WaterfrontEmbankment(solidMesh, 0f, 0f, -3.1f, 9.6f, 3.2f);
                    Models.QuayAndBoat(solidMesh, -.6f, -.25f, 3.4f, includePier: false);
                    waterMesh.flow = Voxels.PackFlow(0f, 1f);
                    for (int iz = -1; iz <= 4; iz++)
                        for (int ix = -4; ix <= 4; ix++)
                        {
                            waterMesh.surface = (byte)(3 * 16 + (iz == -1 ? 4 : 0));
                            waterMesh.Top(ix, -.28f, iz, 1f, 1f, 0x4aa89d);
                        }
                    waterMesh.Reset();
                    lightPools.Add(new Vector4(-2.8f, 3.0f, -.6f, 6.0f));
                    lightPools.Add(new Vector4(2.8f, 3.0f, -.6f, 6.0f));
                    focusBounds = new Bounds(new Vector3(0f, 1.6f, .2f), new Vector3(10.5f, 4.5f, 8.8f));
                    break;
                }
                case 4: // 05-People (Full villager lineup facing -Z toward Turntable34 & TurntableFront!)
                {
                    Models.VillagerWithSheaf(solidMesh, -2.7f, 0f, 0f, yawDeg: 152f, ring: true);
                    Models.MillerStanding(solidMesh, -1.6f, 0f, .2f, yawDeg: 180f);
                    int[] looks = { 13, 0, 4, 2, 18, 6 };
                    Job[] jobs = { Job.Farmer, Job.Shepherd, Job.Mason, Job.Woodcutter, Job.Child, Job.Farmer };
                    int[] stages = { 1, 1, 1, 1, 0, 2 };
                    for (int i = 0; i < looks.Length; i++)
                    {
                        float px = -.5f + i * 1.05f;
                        float sc = stages[i] == 0 ? .73f : stages[i] == 2 ? .95f : 1f;
                        AddFigureLineup(solidMesh, looks[i], jobs[i], stages[i], px, 0f, 0f, sc, 180f);
                    }
                    lightPools.Add(new Vector4(0f, 2.2f, -2.0f, 7.5f));
                    focusBounds = new Bounds(new Vector3(.6f, .9f, 0f), new Vector3(7.6f, 2.2f, 2.4f));
                    break;
                }
                case 5: // 06-Props (Props + Cart + Hearth + Well)
                {
                    Models.Props(solidMesh, -1.2f, 0f, -1.6f);
                    Models.Cart(solidMesh, 2.2f, 0f, -1.4f, yawDeg: -22f);
                    Models.Building(solidMesh, new House { id = 601, kind = Structure.Hearth }, -1.8f, 0f, 1.5f, 7841);
                    Models.Building(solidMesh, new House { id = 602, kind = Structure.Well }, 1.8f, 0f, 1.5f, 7841);
                    lightPools.Add(new Vector4(-1.8f, .9f, 1.5f, 6.5f));
                    focusBounds = new Bounds(new Vector3(.2f, 1.2f, 0f), new Vector3(7.4f, 3.2f, 5.8f));
                    break;
                }
                case 6: // 07-Animals (All 5 species angled 3/4 forward toward Turntable34 & TurntableFront!)
                {
                    Species[] kinds = { Species.Sheep, Species.Deer, Species.Boar, Species.Hare, Species.Fox };
                    for (int i = 0; i < kinds.Length; i++)
                    {
                        var sp = kinds[i];
                        Models.AnimalLayout(sp, out _, out _, out _, out _, out _, out float sc);
                        var animalVox = Models.Actor(i, 1, sp);
                        float ax = (i - 2) * 1.45f;
                        float rad = 158f * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                        foreach (var v in animalVox.points)
                        {
                            float vx = v.x * sc, vy = v.y * sc, vz = v.z * sc;
                            solidMesh.points.Add(new Vertex(vx * cs + vz * sn + ax, vy, -vx * sn + vz * cs, v.rgb, v.surface, v.ao, v.mat, v.flow));
                        }
                    }
                    lightPools.Add(new Vector4(0f, 1.8f, -1.8f, 7.0f));
                    focusBounds = new Bounds(new Vector3(0f, .65f, 0f), new Vector3(7.4f, 1.8f, 2.2f));
                    break;
                }
                case 7: // 08-Landscape (Fir, Oak, Apple Tree, Birch, Acacia, Palm, Boulders, Ore, Field, Reeds, Flowers)
                {
                    var atlas = new Atlas(7841);
                    var patch = new Patch(atlas, new Cell(0, 0), null);
                    void Place(Cover c, Habitat b, float px, float pz, uint tint)
                    {
                        var tile = new Tile { y = 4, water = 0, biome = b, cover = c, tint = tint };
                        Art03Foliage.Plant(solidMesh, patch, 1, 1, tile, px, 0f, pz, false);
                    }
                    Place(Cover.Fir, Habitat.Pines, -4.6f, 2.0f, 2048u);
                    Place(Cover.Oak, Habitat.Meadow, -2.0f, 2.2f, 18u);
                    Place(Cover.Birch, Habitat.Grove, .8f, 2.2f, 3072u);
                    Place(Cover.Oak, Habitat.Grove, 3.4f, 2.0f, 1024u);
                    Place(Cover.Acacia, Habitat.Savannah, -4.0f, -1.6f, 512u);
                    Place(Cover.Palm, Habitat.Jungle, 4.4f, -1.6f, 1536u);
                    Place(Cover.Rock, Habitat.Meadow, -1.5f, -2.2f, 700u);
                    Place(Cover.Ore, Habitat.Alpine, -.3f, -2.2f, 800u);
                    Place(Cover.Shrub, Habitat.Meadow, .9f, -2.2f, 900u);
                    Place(Cover.Reed, Habitat.Wetland, 1.9f, -2.2f, 1000u);
                    Place(Cover.Flower, Habitat.Meadow, 2.7f, -2.2f, 300u);
                    Models.Building(solidMesh, new House { id = 801, kind = Structure.Field, growth = 320 }, 0f, 0f, -4.2f, 7841);
                    lightPools.Add(new Vector4(0f, 2.6f, -3.5f, 9.0f));
                    focusBounds = new Bounds(new Vector3(0f, 2.0f, -.4f), new Vector3(12.2f, 5.2f, 9.8f));
                    break;
                }
                case 8: // 09-Materials (10-class 4x4 swatch plates + cubes + stepped voxel spheres!)
                {
                    Models.MaterialsBoard(solidMesh, 0f, 0f, 0f);
                    lightPools.Add(new Vector4(-2.2f, 2.2f, -2.2f, 6.5f));
                    lightPools.Add(new Vector4(2.2f, 2.2f, -2.2f, 6.5f));
                    focusBounds = new Bounds(new Vector3(0f, .7f, 0f), new Vector3(9.8f, 2.2f, 5.6f));
                    break;
                }
            }

            SpawnMesh("TurntableSolid", solidMesh, solid, Vector3.zero, turntableTransform);
            SpawnMesh("TurntableFoam", foamMesh, solid, Vector3.zero, turntableTransform);
            SpawnMesh("TurntableWater", waterMesh, water, Vector3.zero, turntableTransform);
        }

        static void BuildPlinth(Voxels m, float width)
        {
            m.surface = Voxels.Road;
            m.mat = Voxels.MatCobble;
            m.BoxAO(0, -.36f, 0, width, .36f, width * .82f, 0x7b7873, Voxels.FaceNoBottom, 165, 240);
            m.surface = 0;
            m.mat = Voxels.MatStone;
            m.BoxAO(0, -.52f, 0, width + .44f, .18f, width * .82f + .44f, 0x62605c, Voxels.FaceNoBottom, 155, 225);
            m.Reset();
        }

        static void AddFigureLineup(Voxels m, int k, Job job, int stage, float x, float y, float z, float scale, float yawDeg = 180f)
        {
            float rad = yawDeg * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            void Add(Part p, float lx, float ly, float lz)
            {
                var src = Models.Piece(p, k, job, Species.Sheep, stage);
                foreach (var v in src.points)
                {
                    float px = (v.x + lx) * scale, py = (v.y + ly) * scale, pz = (v.z + lz) * scale;
                    m.points.Add(new Vertex(px * cs + pz * sn + x, py + y, -px * sn + pz * cs + z,
                        v.rgb, v.surface, v.ao, v.mat, v.flow));
                }
            }
            Add(Part.Body, 0, 0, 0);
            Add(Part.Boot, -.10f, .42f, 0);
            Add(Part.Boot, .10f, .42f, 0);
            Add(Part.Sleeve, -.26f, .81f, 0);
            Add(Part.Sleeve, .26f, .81f, 0);
            if (stage >= 1 && job != Job.Child)
                Add(Part.Tool, .26f, .81f, 0);
        }

        // =========================================================================
        // ANIMATION, CAMERA PRESETS & LIGHT POOLS
        // =========================================================================
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            wheelAngle -= dt * 42f;
            if (wheelTransform)
                wheelTransform.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);
            if (boatTransform)
            {
                boatPhase += dt * 1.9f;
                boatTransform.localPosition = boatBasePos + new Vector3(0f, Mathf.Sin(boatPhase) * .032f, 0f);
                boatTransform.localRotation = Quaternion.Euler(Mathf.Sin(boatPhase * .8f) * 1.4f, 78f, Mathf.Cos(boatPhase * .6f) * 1.1f);
            }
        }

        public void SetTurntableYaw(float yawDegrees)
        {
            if (turntableTransform)
                turntableTransform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }

        // Presets: 0=SliceWide, 1=SliceClose, 2=Turntable34, 3=TurntableSide, 4=TurntableBack, 5=TurntableFront
        public void GetCameraPose(int preset, out Vector3 position, out Vector3 lookAt, out float fov)
        {
            if (isVerticalSlice && (preset == 0 || preset == 1))
            {
                if (preset == 0)
                {
                    // Wide elevated 3/4 morning overview (mill, wheel, waterfall, villager, wet quay, arched bridge, cargo boat!).
                    lookAt = new Vector3(1.8f, 1.3f, -.4f);
                    position = new Vector3(-6.2f, 9.0f, -13.4f);
                    fov = 38f;
                    return;
                }
                // Close low dramatic 02-Evening composition:
                // Left: spinning waterwheel & mill doorway/lantern; Foreground: villager w/ wheat sheaf angled 3/4 on clear wet cobbles; Right: rope bollards, river & arched bridge!
                lookAt = new Vector3(.55f, 1.38f, -1.15f);
                position = new Vector3(-3.35f, 1.92f, -7.75f);
                fov = 44f;
                return;
            }

            lookAt = focusBounds.center;
            float radius = Mathf.Max(focusBounds.extents.x, focusBounds.extents.z, focusBounds.extents.y * 1.25f);
            float dist = Mathf.Max(4.5f, radius * 2.38f);
            fov = 36f;

            switch (preset)
            {
                case 3: // TurntableSide
                    position = lookAt + new Vector3(-dist, radius * .42f, 0f);
                    break;
                case 4: // TurntableBack
                    position = lookAt + new Vector3(dist * .35f, radius * .62f, dist * .95f);
                    break;
                case 5: // TurntableFront
                    position = lookAt + new Vector3(0f, radius * .45f, -dist);
                    break;
                default: // 2 = Turntable34
                    position = lookAt + new Vector3(-dist * .68f, radius * .68f, -dist * .78f);
                    break;
            }
        }

        public Vector4[] GetLightPools() => lightPools.ToArray();

        public void Dispose() => Clear();
    }
}
