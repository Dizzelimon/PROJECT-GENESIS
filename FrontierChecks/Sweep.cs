using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void CheckWorld(Life s)
    {
        string err = s.Audit03();
        Check(err == "", err);
        var w = s.w;
        var f = w.frontier03;
        var ids = new HashSet<int>();
        foreach (var p in w.people.Concat(f.cities.SelectMany(c => c.locals)).Concat(f.trips.SelectMany(t => t.party)))
            Check(p.id > 0 && p.id < w.nextId && ids.Add(p.id), "duplicate p/" + p.id + " @" + w.minute);
        foreach (var t in f.trips)
        {
            Check(t.party.All(p => !p.dead), "dead traveller");
            Check(s.Free03(t.Account, "food") == t.rations + (t.item == "food" ? t.amount : 0), "pack " + t.id);
        }
        foreach (var b in f.accounts.Where(x => x.item == "money"))
            Check(b.held == f.trips.Where(q => q.recipient == b.owner).Sum(q => q.escrow), "escrow " + b.owner);
    }

    static void RunRegion(int seed, int people, int days, bool report = true)
    {
        var s = Load(Village.Found(seed, people));
        var w = s.w;
        var ticks = new List<long>();
        int high = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < days * 1440; i++)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            s.AdvanceAge03();
            ticks.Add(System.Diagnostics.Stopwatch.GetTimestamp() - start);
            if (w.minute % 60 != 0)
                continue;
            CheckWorld(s);
            high = Math.Max(high, w.Alive);
        }
        if (!report)
            return;
        watch.Stop();
        ticks.Sort();
        double Us(int quantile) => ticks[ticks.Count * quantile / 100] * 1e6 / System.Diagnostics.Stopwatch.Frequency;
        var f = w.frontier03;
        int all = w.Alive + f.cities.Sum(c => c.locals.Count(p => !p.dead)) + f.trips.Sum(t => t.party.Count);
        int discovered = f.cities.SelectMany(c => c.knowledge).Where(q => q.learned != 0).Select(q => q.key).Distinct().Count();
        byte[] save = Save.Encode(w);
        CheckWorld(Load(Save.Decode(save)));
        long memory = GC.GetTotalMemory(true);
        GC.KeepAlive(s);
        GC.KeepAlive(save);
        GC.KeepAlive(ticks);
        Console.WriteLine(FormattableString.Invariant(
            $"seed={seed} start={people} days={days} h={days * 24} cities={f.cities.Count} home={w.Alive} peak={high} all={all} moves={f.migrants} shortage={f.shortages} recover={f.recoveries} deliveries={f.deliveries} tech={discovered} loss={f.losses} dead={w.deaths + f.cities.Sum(c => c.deaths)} save={save.Length} managedMiB={memory / 1048576.0:F2} p50us={Us(50):F2} p95us={Us(95):F2} seconds={watch.Elapsed.TotalSeconds:F2}"));
    }

    static void Sweep()
    {
        Console.WriteLine($"{System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription} {Environment.OSVersion} cores={Environment.ProcessorCount}");
        RunRegion(7841, 20, 480);
        foreach (int seed in seeds)
            foreach (int n in new[] { 20, 40, 100 })
                RunRegion(seed, n, 3);
        for (int i = 1; i <= 16; i++)
            RunRegion(19237 * i - 101019, 20, 1, false);
        Console.WriteLine("16 additional regions x 24 hours");
    }
}
