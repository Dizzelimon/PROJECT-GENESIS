using Genesis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

partial class Program
{
    static void Audit(Life sim)
    {
        var w = sim.w;
        Check(sim.ReservationsValid && w.ledger.Balanced(w), "ledger day " + w.Day);
        var ids = new HashSet<int>();
        var reservations = new HashSet<Cell>();
        int meals = 0;
        foreach (var h in w.houses)
            Check(ids.Add(h.id), "house id");
        foreach (var a in w.animals)
            Check(ids.Add(a.id), "animal id");
        foreach (var p in w.people)
        {
            Check(ids.Add(p.id) && p.id < w.nextId, "citizen id");
            if (p.dead)
            {
                Check(p.home == 0 && p.path.Count == 0 && p.goal == ActionKind.Decide, "archive");
                continue;
            }
            if (p.goal == ActionKind.Eat || p.goal == ActionKind.Care)
                meals++;
            if (Life.Exclusive(p.goal))
                Check(reservations.Add(p.target), "overlap");
            Check(w.HouseById(p.home)?.kind == Structure.Home, "residence");
            Check(p.memories.Count <= 32 && (p.memories.Any(e => e.kind == "Birth") || p.birth == 0), "memory milestones");
            if (p.generation > 0)
            {
                foreach (int id in new[] { p.motherId, p.fatherId })
                {
                    var q = w.Citizen(id);
                    Check(q != null && q.birth < p.birth && q.childIds.Contains(p.id), "ancestry");
                }
            }
            if (p.partnerId != 0)
            {
                var q = w.Citizen(p.partnerId);
                Check(q != null && !q.dead && q.partnerId == p.id && !w.Related(p, q) && p.home == q.home, "couple");
            }
        }
        Check(reservations.Count == sim.WorkClaims && meals == sim.MealsReserved, "stale claims");
    }
    static void LongRun(int seed, int n, int years)
    {
        var s = Start(seed, n);
        var w = s.w;
        var watch = Stopwatch.StartNew();
        int max = n, min = n, maxChange = 0, previous = n, empty = 0;
        int all = years * w.daysPerYear;
        byte[] expected = null;
        for (int d = 1; d <= all; d++)
        {
            for (int i = 0; i < 24; i++)
            {
                Run(s, 60);
                if (w.food == 0)
                    empty++;
                Check(s.ReservationsValid && w.ledger.Balanced(w), "hourly balance " + d);
            }
            Audit(s);
            if (expected != null)
            {
                Check(expected.SequenceEqual(Save.Encode(w)), "uninterrupted vs restored");
                expected = null;
            }
            int pop = w.Alive;
            min = Math.Min(min, pop);
            max = Math.Max(max, pop);
            maxChange = Math.Max(maxChange, Math.Abs(pop - previous));
            previous = pop;
            if (d % 60 == 0 || d == all)
            {
                var generations = string.Join("/", w.people.Where(p => !p.dead).GroupBy(p => p.generation).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count()));
                Console.WriteLine($"seed={seed} day={d} alive={pop} born={w.births} deaths={w.deaths} living-gen:{generations} buildings={w.ledger.completed} food={w.food} care={w.careVisits} lessons={w.teaching} shifts={w.jobChanges} heapMiB={GC.GetTotalMemory(true) / 1048576.0:F2}");
            }
            if (d == all / 2)
            {
                var clone = new Life(Save.Decode(Save.Encode(w)), text, names);
                Check(Save.Encode(clone.w).SequenceEqual(Save.Encode(w)), "mid-life restore");
                Run(clone, 1440);
                expected = Save.Encode(clone.w);
            }
        }
        var causes = string.Join(", ", w.people.Where(p => p.dead).GroupBy(p => p.cause).Select(g => g.Key + "=" + g.Count()));
        Console.WriteLine($"RESULT {seed} years={years} range={min}..{max} largestDailyChange={maxChange} shortageHours={w.hungryHours} emptySamples={empty} deaths[{causes}] ms={watch.ElapsedMilliseconds} lessons={w.teaching} work={w.ledger.delivered} interruptions={w.interrupted}");
        if (years >= 40)
        {
            var scion = w.people.First(p => p.generation == 1 && p.Adult(w.Day) && p.lessons > 0 && p.childIds.Count > 0);
            Console.WriteLine($"Line: {w.Citizen(scion.motherId).Name} -> {scion.Name} (id {scion.id}, {scion.lessons} lessons, {text[scion.job]}) -> {w.Citizen(scion.childIds[0]).Name}");
            Check(w.births > 0 && w.teaching > 0 && w.careVisits > 0 && w.people.Any(p => p.generation >= 2), "multi-generation life");
            Check(w.people.Any(p => p.generation > 0 && p.lessons > 0 && p.Adult(w.Day) && p.job != Job.Child), "apprentice grows up");
        }
    }
}
