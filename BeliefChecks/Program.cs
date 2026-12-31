using Genesis;
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Genesis
{
    public sealed partial class Life
    {
        public Action<World,Exchange04> NatureTest;
        partial void NatureHour04(Exchange04 exchange) => NatureTest?.Invoke(w,exchange);
    }
}

static partial class Program
{
    static readonly Words Russian = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static readonly StoryRules03 Rules = new StoryRules03(File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt"));
    static readonly string Customs = File.ReadAllText("Assets/Resources/Beliefs04/Traditions.txt");
    static Life Load(World w)
    {
        var life = new Life(w, Russian, new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), Russian));
        life.Stories03.Configure(Rules);
        life.Beliefs04.Configure(Customs,w.Citizen);
        return life;
    }
    static void Check(bool ok,string detail) { if (!ok) throw new Exception(detail); }
    static void Hours(Life sim,int hours)
    {
        int end = (sim.w.minute/60+hours)*60;
        while (sim.w.minute < end) sim.AdvanceAge04();
    }
    static void Main(string[] args)
    {
        var mode = args.FirstOrDefault() ?? "quick";
        if (mode == "continue-slot")
        {
            var next = Load(Save.Load(args[1]));
            Hours(next,48);
            Save.Write(args[2],next.w);
            return;
        }
        Check(new[]{"quick","ash","lineage","replay","sweep"}.Contains(mode),"mode");
        if (mode == "quick" || mode == "lineage") Lineage();
        if (mode == "quick" || mode == "ash") Ash();
        if (mode == "quick" || mode == "replay")
        {
            Replay(mode == "replay");
            ProcessRestart();
        }
        if (mode == "sweep")
        {
            // Warm both schedulers outside the recorded interval.
            var warm = Load(Village.Found(7841,20));
            Hours(warm,72);
            Horizon(7841,28,40);
            foreach (int n in new[]{20,40,100}) Horizon(2027,n,3);
            Compare();
        }
    }

    static void Compare()
    {
        foreach (bool enhanced in new[]{false,true,true,false})
        {
            var w = Village.Found(2027,100);
            var life = new Life(w,Russian,new Names(File.ReadAllText("Assets/Resources/Cultures.txt"),Russian));
            life.Stories03.Configure(Rules);
            if (enhanced) life.Beliefs04.Configure(Customs);
            Action tick = enhanced ? life.AdvanceAge04 : life.AdvanceAge03;
            var costs = new long[864];
            int i = 0;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();
            for (int j=0;j<51840;j++)
            {
                long t = Stopwatch.GetTimestamp();
                tick();
                if (w.minute%60 == 0) costs[i++] = Stopwatch.GetTimestamp()-t;
            }
            timer.Stop();
            allocated = GC.GetAllocatedBytesForCurrentThread()-allocated;
            Array.Sort(costs);
            Console.WriteLine($"enhanced={enhanced} total={timer.ElapsedMilliseconds}ms allocated={allocated}B hourlyP95={costs[820]*1000.0/Stopwatch.Frequency:F4}ms");
        }
    }

    static void Horizon(int seed,int n,int years)
    {
        var l = Load(Village.Found(seed,n));
        var w = l.w;
        var d = w.beliefs04;
        int ticks = years*w.daysPerYear*1440;
        var timings = new long[ticks];
        var hourly = new List<long>();
        var heap = GC.GetTotalMemory(true);
        var timer = Stopwatch.StartNew();
        for (int i=0;i<ticks;i++)
        {
            long start = Stopwatch.GetTimestamp();
            l.AdvanceAge04();
            timings[i] = Stopwatch.GetTimestamp()-start;
            if (w.minute%60 == 0) hourly.Add(timings[i]);
        }
        timer.Stop();
        var delta = GC.GetTotalMemory(true)-heap;
        Array.Sort(timings);
        hourly.Sort();
        double Ms(long t) => t*1000.0/Stopwatch.Frequency;
        var bytes = Save.Encode(w);
        var same = Load(Save.Decode(bytes));
        var depth = w.people.Max(p => p.generation);
        Console.WriteLine($"seed={seed} n={n} years={years} gen={depth} alive={w.Alive} profiles={d.profiles.Count} relics={d.relics.Count} pacts={d.contracts.Count} faiths={d.faiths.Count} turns={d.events.Count(x=>x.kind=="convert")} splits={d.events.Count(x=>x.kind=="split")} marks={d.events.Count} frames={d.frames.Count} gzip={bytes.Length} heap={delta} time={timer.ElapsedMilliseconds}ms tick_p50={Ms(timings[ticks/2]):F5}ms p95={Ms(timings[ticks*95/100]):F5}ms hourly_p95={Ms(hourly[hourly.Count*95/100]):F4}ms max={Ms(timings.Last()):F3}ms");
        if (years >= 40)
        {
            Check(depth >= 2 && d.frames.Count >= 10,"generations");
            foreach (var e in d.events.Where(e=>e.kind!="kin" && e.kind!="city" && e.kind!="war")
                .GroupBy(e=>e.kind).Select(g=>g.Last()).Take(9))
                Console.WriteLine($"NORMAL {e.minute} {e.actor} {e.target} {e.kind} {e.text} cause={e.cause}");
        }
        Check(d.relics.All(r=>r.keeper != "") && d.relics.Select(r=>r.id).Distinct().Count()==d.relics.Count,"custody");
        Hours(l,48);
        Hours(same,48);
        Check(Save.Encode(w).SequenceEqual(Save.Encode(same.w)),"long save");
    }
    static void Replay(bool all)
    {
        foreach (int seed in all ? new[]{7841,3559,-313,-721,2027} : new[]{7841})
        foreach (int n in all ? new[]{20,40,100} : new[]{20})
        {
            byte[] Run(int speed)
            {
                var sim = Load(Village.Found(seed,n));
                var clock = new Clock();
                var pause = Save.Encode(sim.w);
                clock.Advance(10,0,sim.AdvanceAge04);
                Check(pause.SequenceEqual(Save.Encode(sim.w)),"pause");
                for (int t=0;t<4320;t+=speed)
                {
                    clock.Advance(.125,speed,sim.AdvanceAge04);
                    if (speed==20 && t==2220) sim = Load(Save.Decode(Save.Encode(sim.w)));
                }
                return Save.Encode(sim.w);
            }
            Check(Run(1).SequenceEqual(Run(20)),"restart " + seed);
            Console.WriteLine($"PASS replay {seed} n={n}");
        }
    }
    static void ProcessRestart()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var l = Load(Village.Found(7841,28));
            Hours(l,68);
            string start = Path.Combine(dir.FullName,"start"), end = Path.Combine(dir.FullName,"end");
            Save.Write(start,l.w);
            var psi = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            foreach (string a in new[]{typeof(Program).Assembly.Location,"continue-slot",start,end}) psi.ArgumentList.Add(a);
            using var child = Process.Start(psi);
            Hours(l,48);
            Check(child.WaitForExit(90000) && child.ExitCode == 0 && File.ReadAllBytes(end).SequenceEqual(Save.Encode(l.w)),"disk replay");
            Console.WriteLine("PASS new process +48h");
        }
        finally { dir.Delete(true); }
    }
}
