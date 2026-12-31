using Genesis;
using System;
using System.IO;
using System.Linq;
partial class Program
{
    static void Inspect042(Life s)
    {
        var w=s.w;
        var alive=w.people.Where(p=>!p.dead).ToArray();
        var r=w.frontier03;
        Console.WriteLine($"events={w.history042.Count} wars={w.wars042} battles={w.battles042} crowned={w.crowns042} migrations={w.resettled042}");
        Console.WriteLine($"seed={w.seed} min={w.minute} day={w.Day} year={w.YearAt(w.Day)} dpy={w.daysPerYear} alive={alive.Length} births={w.births} deaths={w.deaths} old={w.people.Count(p=>p.cause==text["OldAge"])} other={string.Join(",",w.people.Where(p=>p.dead).GroupBy(p=>p.cause).Select(g=>g.Key+g.Count()))} food={w.food} wood={w.wood} stone={w.stone} grain={w.grain} center={w.center}");
        Console.WriteLine("ages "+string.Join(" ",alive.OrderByDescending(p=>p.Age(w.Day)).Take(10).Select(p=>$"{p.id}:{p.Age(w.Day)}/{64+Dice.Hash(w.seed,p.id,620)%23}")));
        Console.WriteLine(string.Join(",",w.houses.GroupBy(h=>h.kind).Select(g=>g.Key+"="+g.Count()))+" obstacle="+w.village041.obstacle+" applicants="+w.village041.applicants.Count+" walls="+w.village041.wall.Count);
        Console.WriteLine("jobs "+string.Join(",",alive.GroupBy(p=>p.job).Select(g=>g.Key+"="+g.Count()))+" sites="+string.Join(",",w.houses.Where(h=>h.kind==Structure.Site).Select(h=>$"{h.id}:{h.planned}({h.progress})")));
        Console.WriteLine($"trips={r.trips.Count} battles={r.battles.Count} moves={r.moves.Count} deliveries={r.deliveries} politics={w.exchange03.politics.Count} roads={r.roads.Count} audit={s.Audit03()}");
        foreach(var c in r.cities)Console.WriteLine(c.id+" "+string.Join(" ",new[]{"food","wood","grain","flour","money","tools"}.Select(i=>i+":"+s.Free03(c.id,i)))+" adults="+c.locals.Count(p=>!p.dead&&p.Age(w.Day)>=16)+" jobs="+c.jobs.Count+" cause="+string.Join(",",c.locals.Where(p=>p.dead).GroupBy(p=>p.cause).Select(g=>g.Key+g.Count())));
        foreach(var q in w.story03.states)Console.WriteLine($"{q.id} {q.law} r={q.ruler} heir={q.heir} leg={q.legitimacy} retired={q.retired}");
        foreach(var d in w.story03.relations)Console.WriteLine($"{d.origin}-{d.target} {d.treaty} {d.phase} trust={d.trust} grudge={d.grudge}");
        foreach(var road in r.roads)Console.Write($"{road.a}-{road.b}:{road.closed} ");
        Console.WriteLine();
        foreach(var c in r.cities)Console.WriteLine($"{c.id} {c.name} at={c.at} n={c.population} locals={c.locals.Count} b={c.buildings.Count} deaths={c.deaths} births={c.births} owner={c.owner} rank={c.rank} hungry={c.hungry}");
    }

    static void CheckEra042(string file)
    {
        var data=Save.Encode(file=="new"?Village.Found(7841,20):Save.Load(file));
        var s=Load(Save.Decode(data)); var w=s.w;
        int now=w.minute;
        var before=w.frontier03.cities.Count(c=>c.population>0);
        var houses=w.houses.Count;
        try{s.AdvanceYears042(10,()=>true);throw new Exception("cancel failed");}
        catch(OperationCanceledException){Check(w.minute==now,"cancel changed world");}
        for(int i=1;i<=3;i++)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            s.AdvanceYears042(10);
            Check(w.minute==now+10*i*w.daysPerYear*1440,"calendar");
            Audit(s);
            var snap=Save.Encode(w);
            var live=w.frontier03.cities.Count(c=>c.population>0);
            Console.WriteLine($"PASS +{10*i} yrs {timer.ElapsedMilliseconds}ms alive={w.Alive} houses={houses}->{w.houses.Count} homes={w.houses.Count(h=>h.kind==Structure.Home)} fields={w.houses.Count(h=>h.kind==Structure.Field)} towns={before}->{live}/{w.frontier03.cities.Count} births={w.births} deaths={w.deaths} old={w.people.Count(p=>p.dead&&p.cause==text["OldAge"])} wars={w.wars042} battles={w.battles042} crowned={w.crowns042} moves={w.resettled042} deliveries={w.frontier03.deliveries} events={w.history042.Count} bytes={snap.Length}");
            var resumed=Load(Save.Decode(snap));
            Check(resumed.w.history042.Count==w.history042.Count && resumed.w.minute==w.minute,"timeline lost");
            if(i==1)
            {
                var control=Load(Save.Decode(data));
                for(int k=0;k<10*1440*w.daysPerYear;k++)control.AdvanceAge04();
                Check(Save.Encode(control.w).SequenceEqual(snap),"skip diverged");
                Console.WriteLine("PASS skip x10 = exact minute replay");
            }
            s=resumed; w=s.w;
        }
        Check(w.people.Any(p=>p.dead && p.cause==text["OldAge"]),"age");
        Check(w.history042.Count>0 && w.houses.Count>houses && w.frontier03.cities.Count(c=>c.population>0)>1,"growth");
    }
}
