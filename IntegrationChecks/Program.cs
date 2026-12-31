using Genesis;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;

partial class Program
{
    static readonly Words text = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static readonly StoryRules03 rules = new StoryRules03(File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt"));
    static readonly string traditions = File.ReadAllText("Assets/Resources/Beliefs04/Traditions.txt");
    static readonly int[] seeds = {7841,3559,-313,-721,2027};
    static Life Load(World w)
    {
        var s=new Life(w,text,new Names(File.ReadAllText("Assets/Resources/Cultures.txt"),text));
        s.Stories03.Configure(rules);
        s.Beliefs04.Configure(traditions,s.Person03);
        return s;
    }
    static void Check(bool ok,string key) { if(!ok) throw new Exception(key); }
    static Life Start(int seed=7841,int count=20) => Load(Village.Found(seed,count));
    static void Audit(Life s)
    {
        var err=s.Audit03();
        Check(err=="",err);
        var w=s.w;
        var ids = new HashSet<int>();
        foreach(var p in w.people.Concat(w.frontier03.cities.SelectMany(c=>c.locals)).Concat(w.frontier03.trips.SelectMany(t=>t.party)))
            Check(ids.Add(p.id) && p.id<w.nextId,"duplicate "+p.id);
    }
    static void Step(Life s,int ticks)
    {
        for(int i=0;i<ticks;i++){
            s.AdvanceAge04();
            if(s.w.minute%60==0)Audit(s);
        }
    }
    static void Observe(int seed,int n,int days)
    {
        var s=Start(seed,n);
        var w=s.w;
        var samples=new List<long>();
        var moves=new Dictionary<int,(Cell last,Cell from,ActionKind goal,int cargo,int work,int need)>();
        var idle=new Dictionary<int,int>();
        int loops=0, stalled=0;
        for(int i=0;i<days*1440;i++)
        {
            long t=Stopwatch.GetTimestamp();
            s.AdvanceAge04();
            samples.Add(Stopwatch.GetTimestamp()-t);
            if(w.minute%60==0) Audit(s);
            foreach(var p in w.people)
            {
                if(p.dead)continue;
                int cargo=p.food+p.grain+p.stone+p.wood;
                int need=p.thirst/100+p.hunger/100;
                if(moves.TryGetValue(p.id,out var m)){
                    if(m.last.Equals(p.at)){
                        if(p.goal==ActionKind.Decide || p.waitingUntil>0 && p.waitingUntil<w.minute ||
                            p.goal==ActionKind.Rest && p.Age(w.Day)>=3 && p.sickUntil<=w.minute && p.target.Equals(p.at)){
                            idle.TryGetValue(p.id,out int d);
                            if(++d==1440)stalled++;
                            idle[p.id]=d%1440;
                        }else idle[p.id]=0;
                        continue;
                    }
                    if(m.from.Equals(p.at)&&m.goal==p.goal&&m.work==p.work&&m.cargo==cargo&&m.need==need)loops++;
                }
                idle[p.id]=0;
                moves[p.id]=(p.at,m.last,p.goal,cargo,p.work,need);
            }
        }
        samples.Sort();
        double Us(int q)=>samples[samples.Count*q/100]*1e6/Stopwatch.Frequency;
        string causes=string.Join(",",w.people.Where(p=>p.dead).GroupBy(p=>p.cause).Select(g=>g.Key+"="+g.Count()));
        Console.WriteLine(FormattableString.Invariant($"seed={seed} n={n} days={days} live={w.Alive} idle={stalled} aba={loops} harvest={w.ledger.harvested} built={w.ledger.completed} births={w.births} deaths={w.deaths} moves={w.frontier03.migrants} p50={Us(50):F2} p95={Us(95):F2} MiB={GC.GetTotalMemory(true)/1048576d:F2} lost={w.lostGrain041} elections={w.village041.councils.Sum(x=>x.changes)} damage={w.nature04.damage} repairs={w.nature04.restored} causes={causes}"));
        GC.KeepAlive(w);
    }
    static void Door()
    {
        var w=Village.Found(7841,20);
        var p=w.people[0]; p.job=Job.Child; p.birth=-4*w.daysPerYear; p.guardianId=w.people[1].id;
        p.home=w.people[1].home; p.at=w.HouseById(p.home).Door;
        var s=Load(w);
        var start=p.at;
        int still=0;
        for(int i=0;i<1440;i++){
            s.AdvanceAge04();
            if(start.Equals(p.at))still++;
        }
        Console.WriteLine($"door seed=7841 p/{p.id} age={p.Age(w.Day)} home={p.home} start={start} end={p.at} doorMinutes={still} goal={p.goal} work={p.work} dead={p.dead}");
        Check(!p.dead&&p.work==0&&still<1440,"child");
    }
    static void Main(string[] args)
    {
        if(args.Contains("replay")) {Matrix();return;}
        if(args.Contains("handoff")) {DualHarvest();Mortality();Construction();Console.WriteLine("PASS joint");return;}
        Door();
        if(args.Contains("observe")) foreach(int seed in seeds)foreach(int n in new[]{20,40,100})Observe(seed,n,3);
        if(args.Contains("century")) Observe(7841,20,1200);
    }
}
