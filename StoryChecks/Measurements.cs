using Genesis;
using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

static partial class Program
{
    static partial void Analytics(string mode)
    {
        if (mode == "quick" || mode == "replay")
        {
            Privacy();
            AdditionalCases();
            Replay(mode == "replay");
            if (mode == "replay") ProcessRestart();
        }
        if (mode == "sweep")
        {
            Horizon(7841, 28, 40);
            Horizon(3559, 20, 10);
            Horizon(-313, 40, 10);
            Horizon(-721, 40, 10);
            Horizon(2027, 100, 10);
            FrontierYears();
        }
        Check(new[] { "winter", "quick", "sweep", "replay" }.Contains(mode), "use winter, replay or sweep");
    }

    sealed class Writer : IChronicleWriter03
    {
        public string Paraphrase(string line) => "Из летописи. " + line;
    }
    static void Privacy()
    {
        var pass = new Pass();
        var sim = Load(Fixture(), pass.Feed);
        Hours(sim, 6);
        var w = sim.w;
        var before = Save.Encode(w);
        var all = new Chronicle03(w);
        var r = w.story03.pages.First(p => p.kind == "rumor");
        var speaker = new Chronicle03(w, r.audience[0]);
        var merchant = new Chronicle03(w, "p/3");
        Check(!all.Thread(r.chain).Any(p => p.kind == "rumor") &&
              !merchant.Recent().Any(p => p.kind == "rumor") &&
              speaker.Thread(r.chain).Any(p => p.kind == "rumor"), "visibility");
        Check(!all.Recent().Any(x => x.cause == r.id), "leaked edge");
        Check(merchant.Knowledge().Length == 0 && speaker.Knowledge().Length == 1 &&
            all.Knowledge().Length == 0 && all.Factions("s/1").Length > 0 &&
            !merchant.Commitments().Any(x => x.links.Contains("c/2")), "personal knowledge");
        var decision = w.story03.pages.First(p => p.kind == "choice" && p.family == "cargo");
        Check(all.Decisions(decision.id).Length == 3 && all.Borders().Length == 2 &&
            all.Members().Length == 20 && all.Houses().Length > 0 && all.Diplomacy().Length == 1 &&
            all.Pretenders("s/1").Length > 0 && all.Thrones().Length == 2 && all.Peace().Length > 0, "UI rows");
        foreach (var row in speaker.Biography("p/4"))
        {
            row.Display(new Writer());
            if (row.links.Length > 0) row.links[0] = "changed";
        }
        Check(Save.Encode(w).SequenceEqual(before), "observer side effects");
        Console.WriteLine("PASS personal vs public, hidden edges, read-only cards and writer");
    }
    static void Replay(bool all)
    {
        var seeds = all ? new[] { 7841, 3559, -313, -721, 2027 } : new[] { 7841 };
        foreach (var seed in seeds)
            foreach (var n in all ? new[] { 20, 40, 100 } : new[] { 28 })
            {
                byte[] Run(int speed)
                {
                    var clock = new Clock();
                    var l = Load(Village.Found(seed, n));
                    int start = l.w.minute;
                    Check(clock.Advance(10, 0, l.AdvanceAge03) == 0 && l.w.minute == start, "pause");
                    for (int i = 0; i < 4320; i += speed)
                    {
                        clock.Advance(.125, speed, l.AdvanceAge03);
                        if (i + speed == 2240 && speed == 20)
                            l = Load(Save.Decode(Save.Encode(l.w)));
                    }
                    Check(l.w.minute == start + 4320 && l.w.story03.lastHour == 4680, "clock mismatch");
                    return Save.Encode(l.w);
                }
                Check(Run(1).SequenceEqual(Run(20)), "speed/restore at seed " + seed + " n=" + n);
                Console.WriteLine($"PASS replay seed={seed} people={n} x1=x20 with restart, 4320 ticks");
            }
    }

    static void ProcessRestart()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "genesis-" + Guid.NewGuid().ToString("N")));
        try
        {
            var start = Path.Combine(dir.FullName, "before.genesis");
            var end = Path.Combine(dir.FullName, "continued.genesis");
            var live = Load(Village.Found(7841, 28));
            for (int i = 0; i < 144 && !live.w.story03.pending.Any(x => x.stage > 0); i++) Hours(live, 1);
            Check(live.w.story03.pending.Any(x => x.stage > 0), "need active debate");
            Save.Write(start, live.w);
            int minute = live.w.minute;
            var psi = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            psi.ArgumentList.Add(typeof(Program).Assembly.Location);
            psi.ArgumentList.Add("continue-slot");
            psi.ArgumentList.Add(start);
            psi.ArgumentList.Add(end);
            using var child = Process.Start(psi);
            Hours(live, 48);
            if (!child.WaitForExit(90000))
            {
                child.Kill(true);
                throw new TimeoutException("child replay");
            }
            Check(child.ExitCode == 0 && File.ReadAllBytes(end).SequenceEqual(Save.Encode(live.w)), "disk continuation");
            Console.WriteLine($"PASS .NET process restart from minute {minute}, active debate, 48 hours byte-identical");
        }
        finally { dir.Delete(true); }
    }

    static void Horizon(int seed, int n, int years)
    {
        var sim = Load(Village.Found(seed, n));
        int hours = years * sim.w.daysPerYear * 24;
        var sw = Stopwatch.StartNew();
        var samples = new List<double>();
        var reasons = new Dictionary<string, int>();
        var paths = new Dictionary<long, (int minute, string theme)>();
        var lengths = new List<int>();
        var seen = new HashSet<long>();
        long heap = GC.GetTotalMemory(true);
        var ending = new HashSet<string>(StoryRules03.Effects) { "deferred", "withdrawn", "prevented", "abandoned", "failed", "fire", "averted" };
        int wars = 0, peaceful = 0, printed = 0;
        for (int i = 0; i < hours; i++)
        {
            long t = Stopwatch.GetTimestamp();
            Hours(sim, 1);
            samples.Add((Stopwatch.GetTimestamp() - t) * 1000d / Stopwatch.Frequency);
            var w = sim.w;
            var b = w.story03;
            Check(w.ledger.Balanced(w) && sim.ReservationsValid, "balance " + seed + " hour " + i);
            Check(b.pending.Count <= 24 && b.voices.All(v => v.ties.Count <= 12), "caps");
            if (b.relations.All(x => x.treaty != "war")) peaceful++;
            foreach (var p in b.pages.AsEnumerable().Reverse().TakeWhile(p => p.minute == w.minute).Reverse())
            {
                Check(seen.Add(p.id), "duplicate page " + p.id);
                if (p.kind == "war") wars++;
                if (Rules.families.ContainsKey(p.family) && !paths.ContainsKey(p.chain))
                {
                    paths[p.chain] = (p.minute, p.family);
                    reasons[p.family] = reasons.GetValueOrDefault(p.family) + 1;
                }
                if (ending.Contains(p.kind) && paths.TryGetValue(p.chain, out var first))
                {
                    lengths.Add(w.minute - first.minute);
                    if (printed < 5 && seed == 7841 && StoryRules03.Effects.Contains(p.kind) &&
                        reasons[p.family] == 1)
                    {
                        var rows = new Chronicle03(w).Thread(p.chain);
                        Console.WriteLine("LIVE " + p.family + " " + string.Join(" / ", rows.Select(x => x.id + " " + x.text)));
                        printed++;
                    }
                }
            }
            if (i == hours / 2)
            {
                var bytes = Save.Encode(w);
                sim = Load(Save.Decode(bytes));
                Check(bytes.SequenceEqual(Save.Encode(sim.w)), "mid-run restart " + seed);
            }
        }
        sw.Stop();
        if (seed == 7841)
        {
            Check(reasons.GetValueOrDefault("master") <= years + 1, "mentor flood");
            Check(reasons.Count >= 5 && printed == 5, "limited narrative variety");
        }
        samples.Sort();
        int size = Save.Encode(sim.w).Length;
        var s = sim.w.story03;
        double mb = (GC.GetTotalMemory(true) - heap) / 1048576d;
        Console.WriteLine($"WORLD seed={seed} n={n} years={years} alive={sim.w.Alive} stories={paths.Count} mean={lengths.DefaultIfEmpty().Average():F1}min pages={s.pages.Count} digests={s.summaries.Count} reigns={s.reigns.Count} wars={wars} peace={peaceful}/{hours}h wall={sw.ElapsedMilliseconds}ms hourP50={samples[hours/2]:F3}ms hourP95={samples[hours*95/100]:F3}ms managedDelta={mb:F2}MiB gzip={size}B");
        Console.WriteLine("ROOTS " + string.Join(" ", reasons.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Key + "=" + r.Value)));
    }

    static void FrontierYears()
    {
        // Test the difference between civil stability and protracted insecurity on the same road.
        foreach (bool safe in new[] { true, false })
        {
            var l = Load(Fixture(), (w, e) =>
            {
                Capitals(w, e);
                if (!safe) e.results.Single(x => x.kind == "Route").key = "unsafe";
                foreach (var m in e.commands)
                {
                    var ack = Fact(w, "Completed", m.actor, m.place, m.key, m.amount);
                    ack.order = ack.cause = m.id;
                }
            });
            int wars = 0, peace = 0;
            for (int hour = 0; hour < 24 * 12 * 5; hour++)
            {
                Hours(l, 1);
                var b = l.w.story03;
                wars += b.pages.AsEnumerable().Reverse().TakeWhile(x => x.minute == l.w.minute).Count(x => x.kind == "war");
                if (!b.relations.Any(x => x.treaty == "war")) peace++;
            }
            Check(safe ? wars == 0 : wars > 0, "international control " + safe);
            Console.WriteLine($"PASS fixture safe={safe} years=5 wars={wars} peacefulHours={peace}/1440");
        }
    }
}
