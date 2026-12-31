using Genesis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

static class Program
{
    static readonly int[] Seeds = { 7841, 3559, -721 };
    static readonly string[] BaselineObserverKeys =
    {
        "brand", "edition", "folio", "random", "warning", "replace", "accept", "cancel",
        "fromSlot", "manual", "automatic", "profile", "Q0", "Q1", "Q2", "scale",
        "observer", "shortcuts", "back", "photo", "S0", "S1", "S2", "S3",
        "Clear", "Rain", "Snow", "Fog", "Storm", "preview", "search", "all",
        "alive", "departed", "person", "unknown", "familyTab", "trade", "choice",
        "villageTab", "stores", "parents", "children", "partner", "household",
        "friends", "completed", "crops", "helped", "flock", "destination", "moving",
        "remaining", "unload", "social", "location", "nearby", "rangeAt", "at",
        "goHome", "emptyList", "framing", "pause", "play", "caregiver", "masterLink",
        "grainCargo"
    };

    static readonly FieldInfo AoField = typeof(Vertex).GetField("ao");
    static readonly FieldInfo MatField = typeof(Vertex).GetField("mat");
    static readonly FieldInfo FlowField = typeof(Vertex).GetField("flow");

    static int failures;
    static int pending;
    static bool strictArt03;
    static bool strictArt041;

    static void Check(bool ok, string detail)
    {
        if (!ok)
        {
            failures++;
            Console.Error.WriteLine("FAIL: " + detail);
        }
    }

    static void Pending(string detail)
    {
        if (strictArt03)
            Check(false, "[strict-art03] " + detail);
        else
        {
            pending++;
            Console.WriteLine("PENDING: " + detail);
        }
    }

    static void Pending041(string detail)
    {
        if (strictArt041)
            Check(false, "[strict-art041] " + detail);
        else
        {
            pending++;
            Console.WriteLine("PENDING-041: " + detail);
        }
    }

    static byte GetAo(in Vertex v) => AoField != null ? (byte)AoField.GetValue(v) : (byte)255;
    static byte GetMat(in Vertex v) => MatField != null ? (byte)MatField.GetValue(v) : (byte)0;
    static byte GetFlow(in Vertex v) => FlowField != null ? (byte)FlowField.GetValue(v) : (byte)0;

    static ulong HashVoxels(Voxels m)
    {
        ulong h = 14695981039346656037UL;
        void Mix(ulong x)
        {
            h ^= x;
            h *= 1099511628211UL;
        }
        Mix((ulong)m.points.Count);
        for (int i = 0; i < m.points.Count; i++)
        {
            var v = m.points[i];
            Mix((uint)BitConverter.SingleToInt32Bits(v.x));
            Mix((uint)BitConverter.SingleToInt32Bits(v.y));
            Mix((uint)BitConverter.SingleToInt32Bits(v.z));
            Mix((uint)v.rgb);
            Mix(v.surface);
            if (AoField != null) Mix(GetAo(v));
            if (MatField != null) Mix(GetMat(v));
            if (FlowField != null) Mix(GetFlow(v));
        }
        return h;
    }

    static void ValidateMesh(Voxels m, string label, bool isWater = false, float maxExtent = 50f)
    {
        Check(m != null && m.points.Count > 0, label + ": empty mesh");
        if (m == null || m.points.Count == 0) return;
        Check(m.points.Count % 4 == 0, $"{label}: vertex count {m.points.Count} not divisible by 4");
        int degenerate = 0, badBounds = 0, badMat = 0, badSurf = 0;
        for (int i = 0; i < m.points.Count; i++)
        {
            var v = m.points[i];
            if (!float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z) ||
                Math.Abs(v.x) > maxExtent || Math.Abs(v.y) > maxExtent || Math.Abs(v.z) > maxExtent)
                badBounds++;
            if (!isWater)
            {
                if (v.surface > 15) badSurf++;
                if (MatField != null && GetMat(v) > 15) badMat++;
            }
        }
        for (int i = 0; i + 3 < m.points.Count; i += 4)
        {
            var a = m.points[i];
            var b = m.points[i + 1];
            var c = m.points[i + 2];
            var d = m.points[i + 3];
            float area1 = TriArea(a, b, c);
            float area2 = TriArea(a, c, d);
            if (!float.IsFinite(area1) || !float.IsFinite(area2) || (area1 + area2) < 1e-7f)
                degenerate++;
        }
        Check(badBounds == 0, $"{label}: {badBounds} non-finite or out-of-range vertices");
        Check(degenerate == 0, $"{label}: {degenerate} zero-area/degenerate quads");
        Check(badSurf == 0, $"{label}: {badSurf} invalid surface tags (>15)");
        Check(badMat == 0, $"{label}: {badMat} invalid material IDs (>15)");
    }

    static float TriArea(in Vertex a, in Vertex b, in Vertex c)
    {
        float ux = b.x - a.x, uy = b.y - a.y, uz = b.z - a.z;
        float vx = c.x - a.x, vy = c.y - a.y, vz = c.z - a.z;
        float cx = uy * vz - uz * vy;
        float cy = uz * vx - ux * vz;
        float cz = ux * vy - uy * vx;
        return 0.5f * MathF.Sqrt(cx * cx + cy * cy + cz * cz);
    }

    static string FindRepoRoot()
    {
        string dir = Directory.GetCurrentDirectory();
        for (int i = 0; i < 6 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir, "Assets")) && File.Exists(Path.Combine(dir, "Build-Windows.ps1")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName;
        }
        dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir, "Assets")) && File.Exists(Path.Combine(dir, "Build-Windows.ps1")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName;
        }
        return Directory.GetCurrentDirectory();
    }

    static void CheckVertexContract()
    {
        if (AoField == null || MatField == null || FlowField == null)
        {
            Pending("Vertex Art 0.3 fields (ao, mat, flow) not yet present on Genesis.Vertex");
            return;
        }
        Check(AoField.FieldType == typeof(byte), "Vertex.ao must be byte");
        Check(MatField.FieldType == typeof(byte), "Vertex.mat must be byte");
        Check(FlowField.FieldType == typeof(byte), "Vertex.flow must be byte");
        int size = System.Runtime.InteropServices.Marshal.SizeOf<Vertex>();
        Check(size <= 24, $"Vertex struct size {size} exceeds 24 bytes (expected 20)");
        Console.WriteLine($"PASS Vertex contract: ao/mat/flow present, Marshal.SizeOf={size} bytes");
    }

    static void CheckBuildingsAndDeterminism()
    {
        int totalHouses = 0;
        int matUsedMask = 0;
        var hashes = new HashSet<ulong>();
        foreach (int seed in Seeds)
        {
            var w = Village.Found(seed);
            byte[] before = Save.Encode(w);
            foreach (var h in w.houses)
            {
                var m1 = new Voxels();
                var m2 = new Voxels();
                Models.Building(m1, h, 0, 0, 0, seed);
                Models.Building(m2, h, 0, 0, 0, seed);
                ValidateMesh(m1, $"seed {seed} house #{h.id} ({h.kind})");
                Check(HashVoxels(m1) == HashVoxels(m2), $"seed {seed} house #{h.id}: non-deterministic geometry");
                hashes.Add(HashVoxels(m1));
                foreach (var v in m1.points)
                {
                    Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f && v.y >= -0.5f && v.y <= 14f,
                        $"seed {seed} house #{h.id} ({h.kind}): vertex ({v.x:F2},{v.y:F2},{v.z:F2}) out of lot bounds");
                    bool inDoor = v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f;
                    Check(!inDoor, $"seed {seed} house #{h.id} ({h.kind}): doorway blocked at ({v.x:F2},{v.y:F2},{v.z:F2})");
                    if (MatField != null) matUsedMask |= 1 << GetMat(v);
                }
                totalHouses++;
            }
            byte[] after = Save.Encode(w);
            Check(before.SequenceEqual(after), $"seed {seed}: building mesh generation mutated world/RNG state");
        }

        // Sweep all residential styles, construction stages, field growth stages, depot stores, fallback
        var styleHashes = new HashSet<ulong>();
        for (int s = 0; s < 12; s++)
        {
            var m = new Voxels();
            Models.Building(m, new House { id = 100 + s, kind = Structure.Home, style = s }, 0, 0, 0, 7841);
            ValidateMesh(m, $"Home style {s}");
            foreach (var v in m.points)
            {
                Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f, $"Home style {s}: lot bounds");
                Check(!(v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f), $"Home style {s}: doorway");
            }
            styleHashes.Add(HashVoxels(m));
        }
        Check(styleHashes.Count >= 4, $"Home variants too uniform ({styleHashes.Count} distinct meshes across 12 styles)");

        var siteHashes = new HashSet<ulong>();
        for (int prog = 0; prog <= 4; prog++)
        {
            var m = new Voxels();
            Models.Building(m, new House { id = 200 + prog, kind = Structure.Site, progress = prog }, 0, 0, 0, 7841);
            ValidateMesh(m, $"Site progress {prog}");
            foreach (var v in m.points)
            {
                Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f, $"Site prog {prog}: lot bounds");
                Check(!(v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f), $"Site prog {prog}: doorway");
            }
            siteHashes.Add(HashVoxels(m));
        }
        Check(siteHashes.Count >= 4, $"Construction site stages should differ ({siteHashes.Count} distinct)");

        var fieldHashes = new HashSet<ulong>();
        foreach (int g in new[] { 0, 60, 150, 225, 300 })
        {
            var m = new Voxels();
            Models.Building(m, new House { id = 300, kind = Structure.Field, growth = g }, 0, 0, 0, 7841);
            ValidateMesh(m, $"Field growth {g}");
            fieldHashes.Add(HashVoxels(m));
        }
        Check(fieldHashes.Count == 5, $"Field growth stages should all differ ({fieldHashes.Count}/5)");

        var emptyStore = new Voxels();
        Models.Stores(emptyStore, 0, 0, 0);
        Check(emptyStore.points.Count == 0, "Empty depot stores must produce 0 vertices");
        var fullStore = new Voxels();
        Models.Stores(fullStore, 200, 60, 48);
        ValidateMesh(fullStore, "Full depot stores");
        foreach (var v in fullStore.points)
            Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f, $"Depot stores out of bounds ({v.x:F2},{v.z:F2})");

        var fallback = new Voxels();
        Models.Building(fallback, new House { id = 999, kind = (Structure)999 }, 0, 0, 0, 7841);
        ValidateMesh(fallback, "Fallback structure");

        if (MatField != null)
        {
            int distinctMats = PopCount(matUsedMask);
            if (distinctMats < 4)
                Pending($"Buildings use only {distinctMats} distinct material IDs (expected >=4 in Art 0.3)");
            else
                Console.WriteLine($"PASS Building materials: {distinctMats} distinct material IDs used across lots");
        }
        Console.WriteLine($"PASS Buildings: {totalHouses} seed lots, {styleHashes.Count} home styles, {siteHashes.Count} site stages, {fieldHashes.Count} field stages, stores & fallback");
    }

    static void CheckArt041Core()
    {
        // 1. All 7 new 0.4.1 structures must be valid, within |x|,|z|<=2.5, doorway clear, and distinct!
        var struct041 = new[]
        {
            Structure.MillHouse, Structure.Bakery, Structure.Workshop,
            Structure.Market, Structure.Hall, Structure.Granary, Structure.Watchtower
        };
        var sHashes = new Dictionary<Structure, ulong>();
        foreach (var kind in struct041)
        {
            var m = new Voxels();
            Models.Building(m, new House { id = 500 + (int)kind, kind = kind, style = 2, integrity041 = 100 }, 0, 0, 0, 7841);
            ValidateMesh(m, $"Structure041.{kind}");
            foreach (var v in m.points)
            {
                Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f && v.y >= -0.5f && v.y <= 14f,
                    $"Structure041.{kind}: out of lot bounds ({v.x:F2},{v.y:F2},{v.z:F2})");
                Check(!(v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f),
                    $"Structure041.{kind}: doorway blocked at ({v.x:F2},{v.y:F2},{v.z:F2})");
            }
            sHashes[kind] = HashVoxels(m);
        }
        int distinctStruct = sHashes.Values.Distinct().Count();
        if (distinctStruct < 7)
            Pending041($"0.4.1 structures should all have distinct geometry (got {distinctStruct}/7 distinct)");
        else
            Console.WriteLine($"PASS 0.4.1 Structures: 7/7 distinct (MillHouse..Watchtower), all within bounds & doorway clear");

        // 2. Integrity damage / ruin visual variation
        var dmgHashes = new HashSet<ulong>();
        foreach (int integ in new[] { 100, 55, 15 })
        {
            var m = new Voxels();
            Models.Building(m, new House { id = 601, kind = Structure.Home, style = 1, integrity041 = integ }, 0, 0, 0, 7841);
            ValidateMesh(m, $"Home integrity={integ}");
            foreach (var v in m.points)
            {
                Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f, $"Home integrity={integ}: lot bounds");
                Check(!(v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f), $"Home integrity={integ}: doorway");
            }
            dmgHashes.Add(HashVoxels(m));
        }
        if (dmgHashes.Count < 2)
            Pending041($"Building integrity041 damage overlay not yet visually distinct ({dmgHashes.Count}/3 states)");
        else
            Console.WriteLine($"PASS 0.4.1 Damage states: {dmgHashes.Count}/3 distinct visual integrity states");

        // 3. Multi-stage 0.4.1 Field (tilled, seeded, partial cut, fallow)
        var fieldStates = new[]
        {
            new House { id = 701, kind = Structure.Field, parcel041 = 1, cells041 = 20, tilled041 = 0, seeded041 = 0, cut041 = 0, growth = 0, soil041 = 90 },
            new House { id = 701, kind = Structure.Field, parcel041 = 1, cells041 = 20, tilled041 = 20, seeded041 = 0, cut041 = 0, growth = 0, soil041 = 90 },
            new House { id = 701, kind = Structure.Field, parcel041 = 1, cells041 = 20, tilled041 = 20, seeded041 = 20, cut041 = 0, growth = 150, soil041 = 90 },
            new House { id = 701, kind = Structure.Field, parcel041 = 1, cells041 = 20, tilled041 = 20, seeded041 = 20, cut041 = 10, growth = 300, soil041 = 90 },
            new House { id = 701, kind = Structure.Field, parcel041 = 1, cells041 = 20, tilled041 = 0, seeded041 = 0, cut041 = 0, growth = 0, soil041 = 45, fallow041 = 9999 },
        };
        var fHashes = new HashSet<ulong>();
        foreach (var fh in fieldStates)
        {
            var m = new Voxels();
            Models.Building(m, fh, 0, 0, 0, 7841);
            ValidateMesh(m, $"Field041 tilled={fh.tilled041} seeded={fh.seeded041} cut={fh.cut041} fallow={fh.fallow041}");
            foreach (var v in m.points)
            {
                Check(Math.Abs(v.x) <= 2.5f && Math.Abs(v.z) <= 2.5f, "Field041: lot bounds");
                Check(!(v.z < -1.7f && Math.Abs(v.x) < 0.31f && v.y > 0.18f && v.y < 1.56f), "Field041: doorway");
            }
            fHashes.Add(HashVoxels(m));
        }
        if (fHashes.Count < 4)
            Pending041($"Field041 multi-stage geometry needs >=4 distinct stages (got {fHashes.Count}/5)");
        else
            Console.WriteLine($"PASS 0.4.1 Field stages: {fHashes.Count}/5 distinct stages (unplowed/tilled/growing/partial-cut/fallow)");

        // 4. Elder regalia & Art04Models (pure Core)
        var regalia = typeof(Models).GetMethod("ElderRegalia", BindingFlags.Public | BindingFlags.Static);
        if (regalia == null)
            Pending041("Models.ElderRegalia() not yet landed");
        else
        {
            var rm = InvokeShowcase(regalia);
            ValidateMesh(rm, "Models.ElderRegalia");
            Console.WriteLine($"PASS 0.4.1 ElderRegalia: verts={rm.points.Count}");
        }

        var art04Type = typeof(Models).Assembly.GetTypes().FirstOrDefault(t => t.Name == "Art04Models");
        if (art04Type == null)
            Pending041("Assets/Core/Geometry/Art04Models.cs (Art04Models) not yet landed");
        else
            Console.WriteLine($"PASS 0.4.1 Art04Models type present ({art04Type.GetMethods(BindingFlags.Public | BindingFlags.Static).Length} public static methods)");
    }

    static int PopCount(int x)
    {
        int n = 0;
        while (x != 0) { n += x & 1; x >>= 1; }
        return n;
    }

    static void CheckActorsAndAnimals()
    {
        // All 5 animal species
        var speciesHashes = new Dictionary<Species, ulong>();
        foreach (Species sp in Enum.GetValues(typeof(Species)))
        {
            var fur = Models.Piece(Part.Fur, 0, Job.Farmer, sp, 1);
            var muzzle = Models.Piece(Part.Muzzle, 0, Job.Farmer, sp, 1);
            var hoof = Models.Piece(Part.Hoof, 0, Job.Farmer, sp, 1);
            ValidateMesh(fur, $"Animal {sp} Fur");
            ValidateMesh(muzzle, $"Animal {sp} Muzzle");
            ValidateMesh(hoof, $"Animal {sp} Hoof");
            var actor = Models.Actor(0, 0, sp);
            ValidateMesh(actor, $"Animal {sp} Actor");
            speciesHashes[sp] = HashVoxels(actor);
        }
        Check(speciesHashes.Values.Distinct().Count() == 5,
            $"All 5 animal species must have distinct geometry (got {speciesHashes.Values.Distinct().Count()}/5)");

        // All human stages, jobs, looks, cargo
        var stageHashes = new HashSet<ulong>();
        for (int stage = 0; stage <= 2; stage++)
        {
            var body = Models.Piece(Part.Body, 2, Job.Farmer, Species.Sheep, stage);
            ValidateMesh(body, $"Human stage {stage} Body");
            stageHashes.Add(HashVoxels(body));
        }
        Check(stageHashes.Count == 3, $"Human life stages 0/1/2 must be distinct (got {stageHashes.Count}/3)");

        var lookHashes = new HashSet<ulong>();
        for (int k = 0; k < 12; k++)
        {
            var body = Models.Piece(Part.Body, k, Job.Farmer, Species.Sheep, 1);
            var sleeve = Models.Piece(Part.Sleeve, k, Job.Farmer, Species.Sheep, 1);
            ValidateMesh(body, $"Human look {k} Body");
            ValidateMesh(sleeve, $"Human look {k} Sleeve");
            lookHashes.Add(HashVoxels(body));
        }
        Check(lookHashes.Count >= 8, $"Human looks 0..11 should have high variety (got {lookHashes.Count}/12)");

        var jobBodyHashes = new HashSet<ulong>();
        var toolHashes = new HashSet<ulong>();
        foreach (Job job in Enum.GetValues(typeof(Job)))
        {
            var body = Models.Piece(Part.Body, 1, job, Species.Sheep, job == Job.Child ? 0 : 1);
            var tool = Models.Piece(Part.Tool, 1, job, Species.Sheep, 1);
            ValidateMesh(body, $"Job {job} Body");
            ValidateMesh(tool, $"Job {job} Tool");
            jobBodyHashes.Add(HashVoxels(body));
            toolHashes.Add(HashVoxels(tool));
        }
        Check(jobBodyHashes.Count >= 4, $"Jobs should produce distinct body/hat visuals (got {jobBodyHashes.Count})");
        Check(toolHashes.Count >= 4, $"Jobs should produce distinct tools (got {toolHashes.Count})");

        var boot = Models.Piece(Part.Boot, 0, Job.Farmer, Species.Sheep, 1);
        ValidateMesh(boot, "Human Boot");

        var cargoHashes = new HashSet<ulong>();
        foreach (var cargo in new[] { Part.Bundle, Part.Logs, Part.Ore })
        {
            var c = Models.Piece(cargo, 0, Job.Farmer, Species.Sheep, 1);
            ValidateMesh(c, $"Cargo {cargo}");
            cargoHashes.Add(HashVoxels(c));
        }
        Check(cargoHashes.Count == 3, "Bundle, Logs, and Ore cargo meshes must all be distinct");
        Console.WriteLine($"PASS Actors & Animals: 5/5 distinct species, 3/3 stages, {lookHashes.Count}/12 looks, {toolHashes.Count} tools, 3/3 cargo");
    }

    static void CheckLandMeshContinuity()
    {
        int seamPairsChecked = 0, aoMismatches = 0, waterSeamPairs = 0, waterEdgeErrors = 0;
        int nearTotalVerts = 0, farTotalVerts = 0;
        bool hasAo = AoField != null;
        bool hasFlow = FlowField != null;
        int nonZeroFlowCount = 0;
        int aoDistinctValues = 0;
        var aoSeen = new HashSet<byte>();

        foreach (int seed in Seeds)
        {
            var atlas = new Atlas(seed);
            var w = Village.Found(seed);
            var edits = new Dictionary<Cell, Edit>();
            foreach (var e in w.changes) edits[e.at] = e;
            Cell baseChunk = Atlas.Chunk(w.center);

            // Also include a river chunk to ensure water seam coverage
            Cell riverCell = atlas.Bank(0, 0);
            Cell riverChunk = Atlas.Chunk(riverCell);
            var origins = new[] { baseChunk, riverChunk };

            foreach (var root in origins)
            {
                var grid = new Dictionary<Cell, LandMesh>();
                for (int dz = 0; dz <= 1; dz++)
                    for (int dx = 0; dx <= 1; dx++)
                    {
                        var cid = new Cell(root.x + dx, root.z + dz);
                        var near = new LandMesh(new Patch(atlas, cid, edits), false);
                        var far = new LandMesh(new Patch(atlas, cid, edits), true);
                        ValidateMesh(near.ground, $"LandMesh seed {seed} chunk {cid} near", false, 128f);
                        ValidateMesh(far.ground, $"LandMesh seed {seed} chunk {cid} far", false, 128f);
                        if (near.water.points.Count > 0)
                        {
                            ValidateMesh(near.water, $"Water seed {seed} chunk {cid} near", true, 128f);
                            if (hasFlow)
                                foreach (var v in near.water.points)
                                    if (GetFlow(v) != 0) nonZeroFlowCount++;
                        }
                        if (hasAo)
                            foreach (var v in near.ground.points) aoSeen.Add(GetAo(v));
                        nearTotalVerts += near.ground.points.Count;
                        farTotalVerts += far.ground.points.Count;
                        grid[cid] = near;
                    }

                // Check east-west seams (dx=0 -> dx=1) and north-south seams (dz=0 -> dz=1)
                for (int dz = 0; dz <= 1; dz++)
                {
                    var leftId = new Cell(root.x, root.z + dz);
                    var rightId = new Cell(root.x + 1, root.z + dz);
                    CompareSeam(grid[leftId], grid[rightId], true, ref seamPairsChecked, ref aoMismatches,
                        ref waterSeamPairs, ref waterEdgeErrors, hasAo);
                }
                for (int dx = 0; dx <= 1; dx++)
                {
                    var southId = new Cell(root.x + dx, root.z);
                    var northId = new Cell(root.x + dx, root.z + 1);
                    CompareSeam(grid[southId], grid[northId], false, ref seamPairsChecked, ref aoMismatches,
                        ref waterSeamPairs, ref waterEdgeErrors, hasAo);
                }
            }
        }

        aoDistinctValues = aoSeen.Count;
        Check(farTotalVerts < nearTotalVerts, $"Far LOD must reduce terrain/foliage verts (far={farTotalVerts}, near={nearTotalVerts})");
        Check(aoMismatches == 0, $"Chunk border corner AO mismatches: {aoMismatches} across {seamPairsChecked} shared seam vertices");
        Check(waterEdgeErrors == 0, $"Water shore-edge seams across chunk borders: {waterEdgeErrors} across {waterSeamPairs} wet pairs");
        if (hasAo && aoDistinctValues < 2)
            Pending($"LandMesh AO has only {aoDistinctValues} distinct value(s) — expected baked corner AO shading");
        if (hasFlow && waterSeamPairs > 0 && nonZeroFlowCount == 0)
            Pending("LandMesh water vertices have zero packed flow vectors");

        Console.WriteLine($"PASS LandMesh: seams={seamPairsChecked} (AO mismatches={aoMismatches}, distinctAO={aoDistinctValues}), " +
                          $"waterSeams={waterSeamPairs} (errors={waterEdgeErrors}, flowVerts={nonZeroFlowCount}), LOD verts near={nearTotalVerts} -> far={farTotalVerts}");
    }

    static void CompareSeam(LandMesh a, LandMesh b, bool eastWest,
        ref int seamPairs, ref int aoMismatches, ref int waterPairs, ref int waterErrors, bool hasAo)
    {
        int localSeamPairs = 0, localAoMismatches = 0;
        if (hasAo)
        {
            var borderA = new Dictionary<(int, int, int), byte>();
            void Collect(Voxels vox, float targetCoord, bool isX, bool store)
            {
                for (int i = 0; i + 3 < vox.points.Count; i += 4)
                {
                    var p0 = vox.points[i];
                    var p1 = vox.points[i + 1];
                    var p2 = vox.points[i + 2];
                    var p3 = vox.points[i + 3];
                    // Only horizontal terrain top quads (constant y, surface is Soil/Dry/Road)
                    if (Math.Abs(p0.y - p1.y) > 1e-4f || Math.Abs(p0.y - p2.y) > 1e-4f) continue;
                    if (p0.surface != Voxels.Soil && p0.surface != Voxels.Dry && p0.surface != 9) continue;
                    // Only unit terrain tiles (exclude narrow road lane overlays)
                    float minX = Math.Min(Math.Min(p0.x, p1.x), Math.Min(p2.x, p3.x));
                    float maxX = Math.Max(Math.Max(p0.x, p1.x), Math.Max(p2.x, p3.x));
                    float minZ = Math.Min(Math.Min(p0.z, p1.z), Math.Min(p2.z, p3.z));
                    float maxZ = Math.Max(Math.Max(p0.z, p1.z), Math.Max(p2.z, p3.z));
                    if (Math.Abs((maxX - minX) - 1f) > 0.01f || Math.Abs((maxZ - minZ) - 1f) > 0.01f) continue;

                    for (int k = 0; k < 4; k++)
                    {
                        var v = vox.points[i + k];
                        float coord = isX ? v.x : v.z;
                        if (Math.Abs(coord - targetCoord) > 0.001f) continue;
                        int along = (int)Math.Round((isX ? v.z : v.x) * 100f);
                        int yy = (int)Math.Round(v.y * 100f);
                        // Also distinguish integer cell side along seam by quad center
                        int cellAlong = (int)Math.Floor(isX ? (minZ + 0.5f) : (minX + 0.5f));
                        var key = (cellAlong, along, yy);
                        byte ao = GetAo(v);
                        if (store)
                        {
                            borderA[key] = ao;
                        }
                        else if (borderA.TryGetValue(key, out byte aoA))
                        {
                            localSeamPairs++;
                            if (aoA != ao) localAoMismatches++;
                        }
                    }
                }
            }
            Collect(a.ground, Atlas.Size, eastWest, true);
            Collect(b.ground, 0f, eastWest, false);
        }
        seamPairs += localSeamPairs;
        aoMismatches += localAoMismatches;

        // Check water continuity across boundary cells
        var waterA = new Dictionary<int, (float y, int edges)>();
        for (int i = 0; i + 3 < a.water.points.Count; i += 4)
        {
            var p0 = a.water.points[i];
            var p2 = a.water.points[i + 2];
            if (Math.Abs(p0.y - p2.y) > 1e-4f) continue; // skip waterfall walls
            int cx = (int)Math.Floor((p0.x + p2.x) * 0.5f);
            int cz = (int)Math.Floor((p0.z + p2.z) * 0.5f);
            if (eastWest && cx == Atlas.Size - 1) waterA[cz] = (p0.y, p0.surface & 15);
            else if (!eastWest && cz == Atlas.Size - 1) waterA[cx] = (p0.y, p0.surface & 15);
        }
        for (int i = 0; i + 3 < b.water.points.Count; i += 4)
        {
            var p0 = b.water.points[i];
            var p2 = b.water.points[i + 2];
            if (Math.Abs(p0.y - p2.y) > 1e-4f) continue;
            int cx = (int)Math.Floor((p0.x + p2.x) * 0.5f);
            int cz = (int)Math.Floor((p0.z + p2.z) * 0.5f);
            int idx = eastWest ? cz : cx;
            bool onEdge = eastWest ? cx == 0 : cz == 0;
            if (!onEdge || !waterA.TryGetValue(idx, out var wa)) continue;
            waterPairs++;
            int edgesA = wa.edges;
            int edgesB = p0.surface & 15;
            // East bit on A is 2, West bit on B is 1; North bit on A is 8, South bit on B is 4
            bool badBitA = eastWest ? (edgesA & 2) != 0 : (edgesA & 8) != 0;
            bool badBitB = eastWest ? (edgesB & 1) != 0 : (edgesB & 4) != 0;
            if (badBitA || badBitB) waterErrors++;
        }
    }

    static void CheckShowcaseModels()
    {
        var expected = new[]
        {
            "Watermill", "WatermillWheel", "WatermillWaterfall", "VillagerWithSheaf",
            "WaterfrontEmbankment", "ArchedBridge", "QuayAndBoat",
            "CommunityHall", "MarketStall", "Workshop", "Cart", "Props"
        };
        var candidateTypes = typeof(Models).Assembly.GetTypes()
            .Where(t => t == typeof(Models) || t.Name.Contains("Showcase", StringComparison.OrdinalIgnoreCase))
            .ToList();

        int found = 0;
        var hashes = new Dictionary<string, ulong>();
        foreach (string name in expected)
        {
            MethodInfo mi = null;
            foreach (var t in candidateTypes)
            {
                mi = t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (mi != null) break;
            }
            if (mi == null)
            {
                Pending($"Showcase model method '{name}' not found yet on Models/Art03Showcase");
                continue;
            }
            Voxels mesh = InvokeShowcase(mi);
            if (mesh == null)
            {
                Check(false, $"Showcase model '{mi.DeclaringType.Name}.{mi.Name}' returned null or unsupported signature");
                continue;
            }
            ValidateMesh(mesh, $"Showcase.{name}", false, 60f);
            // Check 3D non-degenerate volume
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var v in mesh.points)
            {
                if (v.x < minX) minX = v.x; if (v.x > maxX) maxX = v.x;
                if (v.y < minY) minY = v.y; if (v.y > maxY) maxY = v.y;
                if (v.z < minZ) minZ = v.z; if (v.z > maxZ) maxZ = v.z;
            }
            float w = maxX - minX, h = maxY - minY, d = maxZ - minZ;
            Check(w > 0.1f && h > 0.1f && d > 0.1f, $"Showcase.{name}: flat/degenerate bounds ({w:F2}x{h:F2}x{d:F2})");
            if (name == "WatermillWheel")
            {
                // Wheel should be centered around its rotation axis (either Y/Z or X/Y symmetric near 0)
                float cy = (minY + maxY) * 0.5f;
                Check(Math.Abs(cy) < 0.35f, $"WatermillWheel vertical pivot should be near 0 (center y={cy:F2})");
            }
            // Determinism check
            Voxels mesh2 = InvokeShowcase(mi);
            ulong h1 = HashVoxels(mesh), h2 = HashVoxels(mesh2);
            Check(h1 == h2, $"Showcase.{name}: non-deterministic output");
            hashes[name] = h1;
            found++;
            Console.WriteLine($"  Showcase.{name}: verts={mesh.points.Count} quads={mesh.points.Count / 4} bounds=({w:F2}x{h:F2}x{d:F2}) hash={h1:X16}");
        }
        if (found > 0)
            Console.WriteLine($"PASS Showcase models checked: {found}/{expected.Length}");
    }

    static Voxels InvokeShowcase(MethodInfo mi)
    {
        var ps = mi.GetParameters();
        if (mi.ReturnType == typeof(Voxels))
        {
            var args = BuildDefaultArgs(ps, null);
            return args != null ? (Voxels)mi.Invoke(null, args) : null;
        }
        if (mi.ReturnType == typeof(void) && ps.Length >= 1 && ps[0].ParameterType == typeof(Voxels))
        {
            var m = new Voxels();
            var args = BuildDefaultArgs(ps, m);
            if (args == null) return null;
            mi.Invoke(null, args);
            return m;
        }
        return null;
    }

    static object[] BuildDefaultArgs(ParameterInfo[] ps, Voxels target)
    {
        var args = new object[ps.Length];
        for (int i = 0; i < ps.Length; i++)
        {
            var p = ps[i];
            if (i == 0 && target != null && p.ParameterType == typeof(Voxels)) args[i] = target;
            else if (p.HasDefaultValue) args[i] = p.DefaultValue;
            else if (p.ParameterType == typeof(float)) args[i] = 0f;
            else if (p.ParameterType == typeof(int)) args[i] = p.Name.Contains("seed", StringComparison.OrdinalIgnoreCase) ? 7841 : 0;
            else if (p.ParameterType == typeof(bool)) args[i] = false;
            else return null;
        }
        return args;
    }

    static void CheckContractsAndAssets(string root)
    {
        // 1. Observer.txt baseline keys preserved
        string obsPath = Path.Combine(root, "Assets", "Resources", "Presentation", "Observer.txt");
        Check(File.Exists(obsPath), "Missing Observer.txt");
        if (File.Exists(obsPath))
        {
            var keys = new HashSet<string>();
            foreach (var raw in File.ReadAllLines(obsPath))
            {
                int eq = raw.IndexOf('=');
                if (eq > 0) keys.Add(raw.Substring(0, eq).Trim());
            }
            var missing = BaselineObserverKeys.Where(k => !keys.Contains(k)).ToList();
            Check(missing.Count == 0, "Observer.txt missing baseline keys: " + string.Join(", ", missing));
            Console.WriteLine($"PASS Observer.txt: {keys.Count} keys (all {BaselineObserverKeys.Length} baseline keys preserved)");
        }

        // 2. Shader names & required passes
        CheckShader(Path.Combine(root, "Assets", "Resources", "Clay.shader"), "\"Genesis/Clay\"",
            new[] { "ShadowCaster", "DepthOnly", "multi_compile_instancing" });
        CheckShader(Path.Combine(root, "Assets", "Resources", "Stream.shader"), "\"Genesis/Water\"", Array.Empty<string>());
        CheckShader(Path.Combine(root, "Assets", "Resources", "Presentation", "Inscription.shader"), "\"Genesis/Inscription\"", Array.Empty<string>());

        // 3. Branding glyph & emblem assets
        string brandDir = Path.Combine(root, "Assets", "Resources", "Art03", "Branding");
        if (!Directory.Exists(brandDir))
        {
            Pending("Assets/Resources/Art03/Branding/ directory not yet created by @ui-brand");
        }
        else
        {
            CheckBrandingGlyphs(brandDir);
        }

        // 4. Unity .meta file integrity for Art03 folders/files
        CheckMetaFiles(root);
    }

    static void CheckShader(string path, string shaderName, string[] requiredTokens)
    {
        Check(File.Exists(path), "Missing shader: " + path);
        if (!File.Exists(path)) return;
        string text = File.ReadAllText(path);
        Check(text.Contains("Shader " + shaderName), $"{Path.GetFileName(path)}: missing Shader {shaderName}");
        foreach (var tok in requiredTokens)
            Check(text.Contains(tok), $"{Path.GetFileName(path)}: missing required token '{tok}'");
    }

    static void CheckBrandingGlyphs(string brandDir)
    {
        var files = Directory.GetFiles(brandDir).Where(f => !f.EndsWith(".meta")).Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Check(files.Any(f => f.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) || f.Contains("Emblem", StringComparison.OrdinalIgnoreCase)),
            "Branding missing sunrise emblem source file");

        string glyphTxt = Path.Combine(brandDir, "GlyphTable.txt");
        string kernTxt = Path.Combine(brandDir, "Kerning.txt");
        string glyphFile = File.Exists(glyphTxt) ? glyphTxt : Directory.GetFiles(brandDir)
            .FirstOrDefault(f => !f.EndsWith(".meta") &&
                (Path.GetFileName(f).Contains("Glyph", StringComparison.OrdinalIgnoreCase) ||
                 Path.GetFileName(f).Contains("FontSpec", StringComparison.OrdinalIgnoreCase)));
        if (glyphFile == null)
        {
            Pending("Branding glyph table / AccentFontSpec not found yet in Assets/Resources/Art03/Branding");
            return;
        }

        string content = File.ReadAllText(glyphFile, Encoding.UTF8);
        var requiredChars = new StringBuilder();
        for (char c = 'А'; c <= 'Я'; c++) requiredChars.Append(c);
        requiredChars.Append('Ё');
        for (char c = 'а'; c <= 'я'; c++) requiredChars.Append(c);
        requiredChars.Append('ё');
        for (char c = 'A'; c <= 'Z'; c++) requiredChars.Append(c);
        for (char c = 'a'; c <= 'z'; c++) requiredChars.Append(c);
        for (char c = '0'; c <= '9'; c++) requiredChars.Append(c);
        requiredChars.Append("«»—•.,:;/!?()+-");

        var defined = ExtractDefinedGlyphChars(glyphFile, content);
        var bitmaps = ParseGlyphTableBitmaps(glyphFile, content);

        var missing = new List<char>();
        foreach (char ch in requiredChars.ToString())
            if (!defined.Contains(ch)) missing.Add(ch);

        // Explicitly check key Cyrillic diagnostic letters
        foreach (char special in "ЁЙДЖЛЦЩёйджлцщ")
            Check(defined.Contains(special), $"Branding glyph table missing critical Cyrillic letter '{special}' (U+{(int)special:X4})");

        if (bitmaps.Count > 0)
        {
            int emptyInk = 0;
            foreach (char ch in requiredChars.ToString())
            {
                if (bitmaps.TryGetValue(ch, out var bmp) && !bmp.Any(c => c != '0' && c != '\n'))
                    emptyInk++;
            }
            Check(emptyInk == 0, $"GlyphTable.txt has {emptyInk} required glyphs with empty/blank bitmaps");
            void CheckDistinctPair(char a, char b)
            {
                if (bitmaps.TryGetValue(a, out var ba) && bitmaps.TryGetValue(b, out var bb))
                    Check(ba != bb, $"GlyphTable.txt glyphs '{a}' and '{b}' have identical bitmaps!");
            }
            CheckDistinctPair('Ё', 'Е');
            CheckDistinctPair('ё', 'е');
            CheckDistinctPair('Й', 'И');
            CheckDistinctPair('й', 'и');
            CheckDistinctPair('Ц', 'Щ');
            CheckDistinctPair('ц', 'щ');
            CheckDistinctPair('Д', 'Л');
            CheckDistinctPair('Ж', 'Х');
        }

        if (File.Exists(kernTxt))
        {
            int kernPairs = File.ReadAllLines(kernTxt).Count(l => l.StartsWith("KERN ", StringComparison.Ordinal));
            Check(kernPairs >= 10, $"Kerning.txt has too few kerning pairs ({kernPairs})");
        }

        Check(missing.Count == 0,
            $"Branding glyph table ({Path.GetFileName(glyphFile)}) missing {missing.Count} glyphs: " +
            string.Join(" ", missing.Take(20).Select(c => $"'{c}'(U+{(int)c:X4})")));
        Console.WriteLine($"PASS Branding glyphs ({Path.GetFileName(glyphFile)}): {defined.Count} glyphs defined ({bitmaps.Count} bitmaps verified), full Russian/Latin/digits/punctuation covered");
    }

    static Dictionary<char, string> ParseGlyphTableBitmaps(string path, string content)
    {
        var map = new Dictionary<char, string>();
        if (!path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) return map;
        char? cur = null;
        var sb = new StringBuilder();
        foreach (var raw in content.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith("GLYPH ", StringComparison.Ordinal))
            {
                if (cur.HasValue) map[cur.Value] = sb.ToString();
                sb.Clear();
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], System.Globalization.NumberStyles.HexNumber, null, out int cp) && cp <= 0xFFFF)
                    cur = (char)cp;
                else
                    cur = null;
            }
            else if (cur.HasValue && !line.StartsWith("#") && line.Length > 0)
            {
                sb.Append(line).Append('\n');
            }
        }
        if (cur.HasValue) map[cur.Value] = sb.ToString();
        return map;
    }

    static HashSet<char> ExtractDefinedGlyphChars(string path, string content)
    {
        var result = new HashSet<char>();
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using var doc = JsonDocument.Parse(content);
                CollectJsonGlyphs(doc.RootElement, result);
                if (result.Count > 20) return result;
            }
            catch { }
        }
        // Parse line-oriented glyph definitions: e.g. "U+0410", "GLYPH 0410 ...", "GLYPH А ...", "А\t...", "'А'..."
        var unicodeHex = new Regex(@"U\+([0-9A-Fa-f]{4})");
        foreach (Match m in unicodeHex.Matches(content))
            result.Add((char)Convert.ToInt32(m.Groups[1].Value, 16));

        foreach (var raw in content.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#") || line.StartsWith("//")) continue;
            if (line.StartsWith("CHAR ", StringComparison.OrdinalIgnoreCase) && line.Length >= 6)
                result.Add(line[5]);
            else if (line.StartsWith("GLYPH ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[1].Length >= 4 &&
                    int.TryParse(parts[1], System.Globalization.NumberStyles.HexNumber, null, out int cp) && cp <= 0xFFFF)
                    result.Add((char)cp);
                else if (line.Length >= 7)
                    result.Add(line[6]);
            }
            else if (line.Length >= 2 && (line[1] == '\t' || line[1] == '|' || line[1] == '=' || line[1] == ':'))
                result.Add(line[0]);
            else if (line.Length >= 3 && line[0] == '[' && line[2] == ']')
                result.Add(line[1]);
        }
        return result;
    }

    static void CollectJsonGlyphs(JsonElement el, HashSet<char> result)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Name.Length == 1) result.Add(prop.Name[0]);
                if ((prop.Name.Equals("char", StringComparison.OrdinalIgnoreCase) ||
                     prop.Name.Equals("glyph", StringComparison.OrdinalIgnoreCase) ||
                     prop.Name.Equals("ch", StringComparison.OrdinalIgnoreCase)) &&
                    prop.Value.ValueKind == JsonValueKind.String)
                {
                    string s = prop.Value.GetString();
                    if (!string.IsNullOrEmpty(s)) result.Add(s[0]);
                }
                if ((prop.Name.Equals("codepoint", StringComparison.OrdinalIgnoreCase) ||
                     prop.Name.Equals("code", StringComparison.OrdinalIgnoreCase)) &&
                    prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetInt32(out int cp) && cp > 0 && cp <= 0xFFFF)
                {
                    result.Add((char)cp);
                }
                CollectJsonGlyphs(prop.Value, result);
            }
        }
        else if (el.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in el.EnumerateArray())
                CollectJsonGlyphs(item, result);
        }
    }

    static void CheckMetaFiles(string root)
    {
        var roots = new[]
        {
            Path.Combine(root, "Assets", "View", "Art03"),
            Path.Combine(root, "Assets", "Editor", "Art03"),
            Path.Combine(root, "Assets", "Resources", "Art03"),
            Path.Combine(root, "Assets", "Core", "Geometry")
        };
        var guids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var guidRx = new Regex(@"^guid:\s*([0-9a-f]{32})\s*$", RegexOptions.Multiline);
        int checkedCount = 0;

        // Collect all existing GUIDs in Assets/ to ensure zero collisions
        foreach (var meta in Directory.GetFiles(Path.Combine(root, "Assets"), "*.meta", SearchOption.AllDirectories))
        {
            string txt = File.ReadAllText(meta);
            var m = guidRx.Match(txt);
            if (!m.Success) { Check(false, "Malformed .meta (missing 32-hex lowercase guid): " + meta); continue; }
            string g = m.Groups[1].Value;
            if (guids.TryGetValue(g, out string prev))
                Check(false, $"Duplicate Unity GUID {g} in {meta} and {prev}");
            else
                guids[g] = meta;
        }

        foreach (var dir in roots)
        {
            if (!Directory.Exists(dir)) continue;
            string dirMeta = dir + ".meta";
            Check(File.Exists(dirMeta), "Missing folder .meta: " + dirMeta);
            if (File.Exists(dirMeta))
                Check(File.ReadAllText(dirMeta).Contains("folderAsset: yes"), "Folder .meta missing 'folderAsset: yes': " + dirMeta);
            checkedCount++;

            foreach (var sub in Directory.GetDirectories(dir, "*", SearchOption.AllDirectories))
            {
                string sm = sub + ".meta";
                Check(File.Exists(sm), "Missing subfolder .meta: " + sm);
                if (File.Exists(sm))
                    Check(File.ReadAllText(sm).Contains("folderAsset: yes"), "Subfolder .meta missing 'folderAsset: yes': " + sm);
                checkedCount++;
            }
            foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string fm = file + ".meta";
                Check(File.Exists(fm), "Missing asset .meta: " + fm);
                checkedCount++;
            }
        }
        Console.WriteLine($"PASS Meta integrity: {checkedCount} Art03 paths verified, {guids.Count} unique GUIDs across Assets/");
    }

    static int Main(string[] args)
    {
        strictArt03 = args.Any(a => a.Equals("--strict-art03", StringComparison.OrdinalIgnoreCase));
        strictArt041 = args.Any(a => a.Equals("--strict-art041", StringComparison.OrdinalIgnoreCase));
        if (strictArt041) strictArt03 = true;
        string root = FindRepoRoot();
        Console.WriteLine($"ArtChecks root={root} strictArt03={strictArt03} strictArt041={strictArt041}");

        CheckVertexContract();
        CheckBuildingsAndDeterminism();
        CheckArt041Core();
        CheckActorsAndAnimals();
        CheckLandMeshContinuity();
        CheckShowcaseModels();
        CheckContractsAndAssets(root);

        Console.WriteLine($"ArtChecks summary: failures={failures}, pending={pending}");
        return failures == 0 ? 0 : 1;
    }
}
