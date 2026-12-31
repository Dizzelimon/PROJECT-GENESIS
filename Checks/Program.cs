using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static readonly Words text = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static readonly Names names = new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), text);
    static Life Start(int seed, int n = 0) => new Life(Village.Found(seed, n), text, names);
    static void Check(bool ok, string msg)
    {
        if (!ok)
            throw new Exception(msg);
    }
    static void Run(Life s, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            s.Tick();
    }
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "explore") { Explore(); return; }
        if (args.Length == 1 && args[0] == "long")
        {
            LongRun(7841, 28, 40);
            LongRun(3559, 20, 10);
            LongRun(-313, 40, 10);
            LongRun(2027, 28, 10);
            return;
        }
        if (args.Length == 2)
        {
            var sim = Start(int.Parse(args[0]));
            Run(sim, 287);
            Export.Scene(sim, args[1]);
            return;
        }
        CalendarTest();
        if (args.Length == 1 && args[0] == "calendar")
            return;
        FamilyTest();
        if (args.Length == 1 && args[0] == "family")
            return;
        ClaimTests();
        WeatherTest();
        if (args.Length == 1 && args[0] == "climate")
            return;
        Terrain();
        var primary = Start(7841);
        Travel(primary);
        foreach (int n in new[] { 20, 28, 40, 100 })
            Economy(n);
        Replay();
        Speeds();
        int unique = 0;
        for (int i = 0; i < 30; i++)
        {
            int seed = unchecked(i * 80394973 - 5177163);
            var life = Start(seed);
            var w = life.w;
            Check(w.people.Count >= 20 && w.people.Count <= 40, "population");
            int kinds = w.people.Select(p => p.Name).Distinct().Count();
            Check(kinds == w.people.Count && w.people.All(p => p.nick == ""), "names");
            unique += kinds;
            Check(life.edits.Count == w.changes.Count, "duplicate changes");
            Run(life, 4320);
            Check(w.people.All(p => !p.dead) && w.food > 0, "survival " + seed);
            Check(w.people.Sum(p => p.work) > 30, "work " + seed);
        }
        Console.WriteLine($"PASS 30 additional founding seeds × 3 days, {unique} names unique within villages");
    }

    static void Terrain()
    {
        var a = new Atlas(-313);
        var b = new Atlas(-313);
        var c = new Atlas(21);
        var biomes = new HashSet<Habitat>();
        int different = 0;
        for (int x = -1400; x < 1400; x += 8)
            for (int z = -1400; z < 1400; z += 9)
            {
                var t = a.Sample(x, z);
                Check(t.Equals(b.Sample(x, z)), "same seed");
                if (t.y != c.Sample(x, z).y)
                    different++;
                biomes.Add(t.biome);
            }
        Check(different > 30000 && biomes.Count == 16, "climate");
        for (int i = -10; i <= 10; i++)
        {
            var key = new Cell(i, i - 1);
            var patch = new Patch(a, key, null);
            var east = new Patch(a, key.Offset(1, 0), null);
            var north = new Patch(a, key.Offset(0, 1), null);
            for (int j = 0; j < Atlas.Size; j++)
            {
                Check(patch[Atlas.Size, j].Equals(east[0, j]), "east edge");
                Check(patch[j, Atlas.Size].Equals(north[j, 0]), "north edge");
                Check(patch[Atlas.Size - 1, j].Equals(east[-1, j]), "west halo");
                Check(patch[j, Atlas.Size - 1].Equals(north[j, -1]), "south halo");
            }
        }
        for (int i = 0; i < 80; i++)
        {
            var map = new Atlas(i);
            int level = 90;
            for (int v = -225; v <= 337; v++)
            {
                var t = map.Read(map.Bank(v, 0));
                Check(t.Wet && t.water <= level, "water uphill " + i + " at " + v);
                level = t.water;
            }
        }
        Console.WriteLine($"PASS 16 biomes, {different} different heights, 2016 halo comparisons, 80 descending rivers");
    }

    static void Travel(Life life)
    {
        var grid = new StreamGrid<LandMesh>();
        var map = life.atlas;
        var active = new Dictionary<Cell, LandMesh>();
        var sw = Stopwatch.StartNew();
        var town = Atlas.Chunk(life.w.center);
        byte[] before = Save.Encode(life.w);
        long first = 0, last = 0;
        int made = 0;
        for (int k = 0; k <= 60; k++)
        {
            var key = k == 60 ? town : town.Offset(k * 52000, -k * 73000);
            do
            {
                grid.Pump(key, 2, (id, lod) => () => new LandMesh(new Patch(map, id, life.edits), lod),
                    (id, m) => { active[id] = m; made++; }, id => active.Remove(id));
                Check(grid.Count <= 25 && active.Count <= 25 && grid.Running <= 4, "unbounded");
                Check(sw.Elapsed.TotalSeconds < 150, "stalled");
                Thread.Yield();
            } while (grid.Count < 25 || grid.Running > 0);
            Check(grid.Contains(key), "movement");
            if (k == 5)
                first = GC.GetTotalMemory(true);
            if (k == 55)
                last = GC.GetTotalMemory(true);
        }
        Check(active.ContainsKey(town) && before.SequenceEqual(Save.Encode(life.w)), "return changed village");
        Check(last - first < 32000000, "retention");
        Console.WriteLine($"PASS {made} real chunk meshes, cap 25 + 4 jobs, GC samples {first / 1048576.0:F1}/{last / 1048576.0:F1} MiB, return state identical");
    }
    static void Economy(int n)
    {
        var sim = Start(7841, n);
        var w = sim.w;
        var seen = new HashSet<ActionKind>();
        var taken = new HashSet<Cell>();
        var time = new Stopwatch();
        for (int i = 0; i < 14400; i++)
        {
            time.Start();
            sim.Tick();
            time.Stop();
            taken.Clear();
            foreach (var p in w.people)
            {
                seen.Add(p.goal);
                Check(!Life.Exclusive(p.goal) || taken.Add(p.target), "double reservation");
                Check(p.memories.Count <= 32, "memories");
            }
            Check(sim.ReservationsValid && w.ledger.Balanced(w), "materials and claims " + i);
            Check(w.events.Count <= 360 && Math.Min(w.food, Math.Min(w.wood, w.stone)) >= 0, "stocks");
        }
        int built = w.houses.Count(p => p.progress == 4);
        Check(built > 0 && w.people.All(p => !p.dead) && Enumerable.Range(0, 14).All(i => seen.Contains((ActionKind)i)) && w.people.Any(p => p.bonds.Count > 0), "economy " + n);
        Console.WriteLine($"PASS 10 days, residents={n}, dead=0, actions={seen.Count}, built={built}, food={w.food}, wood={w.wood}, stone={w.stone}, work={w.people.Sum(p => p.work)}, nicknames={w.people.Count(p => p.nick.Length > 0)}, tick wall time={time.ElapsedMilliseconds}ms");
    }
    static void Replay()
    {
        var s = Start(7841, 40);
        Run(s, 1337);
        s.w.camera.x = -2600478.325;
        s.w.camera.follow = s.w.people[0].id;
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".genesis");
        try
        {
            Save.Write(path, s.w);
            var restored = new Life(Save.Load(path), text, names);
            Check(Save.Encode(s.w).SequenceEqual(Save.Encode(restored.w)), "snapshot");
            Run(s, 5200);
            Run(restored, 5200);
            Check(Save.Encode(s.w).SequenceEqual(Save.Encode(restored.w)), "replay");
            Save.Write(path, s.w);
            File.WriteAllText(path, "bad");
            Check(Save.Load(path).minute == 1727, "backup");
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
        Console.WriteLine("PASS file roundtrip, 5200 further ticks byte-identical, damaged primary recovered from backup");
    }
    static void Speeds()
    {
        byte[] expected = null;
        foreach (int speed in new[] { 1, 2, 5, 10, 20 })
        {
            var s = Start(3559);
            var clock = new Clock();
            Check(clock.Advance(10, 0, s.Tick) == 0, "pause");
            for (int i = 0; i < 5760 / speed; i++)
                clock.Advance(.125, speed, s.Tick);
            var bytes = Save.Encode(s.w);
            if (expected == null)
                expected = bytes;
            Check(expected.SequenceEqual(bytes), "speed " + speed);
        }
        Console.WriteLine("PASS pause + x1 x2 x5 x10 x20 identical after 5760 ticks");
    }
}
