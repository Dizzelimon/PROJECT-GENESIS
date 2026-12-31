using Genesis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Genesis { public sealed partial class Life { public void TwoTownsFixture() => Settle03(); } }

partial class Program
{
    static readonly Words ru=new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static readonly StoryRules03 rules=new StoryRules03(File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt"));
    static readonly string traditions=File.ReadAllText("Assets/Resources/Beliefs04/Traditions.txt");
    static Life Load(World w)
    {
        var s=new Life(w,ru,new Names(File.ReadAllText("Assets/Resources/Cultures.txt"),ru));
        s.Stories03.Configure(rules);
        s.Beliefs04.Configure(traditions,s.Person03);
        return s;
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static Life Resume(Life s)=>Load(Save.Decode(Save.Encode(s.w)));
    static void Hour(Life s,int n=1)
    {
        for(int i=0;i<n;i++)
        {
            do s.AdvanceAge04();while(s.w.minute%60!=0);
            string err=s.Audit03();Check(err=="",err);
        }
    }
    static Signal03 Order(Life s,string kind,string from,string to,string key,int n)
    {
        var e=s.w.exchange03;
        var x=new Signal03{id=e.nextSignal++,minute=s.w.minute,kind=kind,actor=from,target=to,place=to,key=key,amount=n};
        x.chain=x.id;e.commands.Add(x);return x;
    }
    static void Ash()
    {
        var s=Load(Village.Found(7841,20));
        s.TwoTownsFixture();
        var f=s.w.frontier03;
        f.cities.RemoveRange(2,f.cities.Count-2);f.roads.RemoveAll(r=>r.id!="r/1");
        f.accounts.RemoveAll(x=>x.owner!="c/1"&&x.owner!="c/2");
        s.w.village041.residents.Clear();
        s.w.village041.councils.RemoveAll(x=>x.town!="c/1" && x.town!="c/2");
        s.w.village041.years.Clear();s.w.village041.initialized=false;
        var road=f.roads.Single();road.span=Math.Max(1,road.span);
        s.RoadStatus03(road.id,false,false,true,false);
        Hour(s);
        var at=road.path.First(p=>p.Distance(s.w.center)>=7 && !s.atlas.Read(p,s.edits).Wet);
        s.w.weather.until=s.w.minute+1800;s.w.weather.kind=WeatherKind.Clear;s.w.weather.moisture=5;s.w.weather.degrees=33;
        var slot=Save.Encode(s.w);
        // Change just the departure time of the relief cart.
        var late=Load(Save.Decode(slot));
        late.StartThreat04("drought","c/1",at,680);
        late.StartThreat04("fire","c/1",at,800);
        Hour(late,2);
        Check(late.w.frontier03.roads.Single().closed,"bridge still open");
        var request=Order(late,"Incident","c/2","c/1","relief",4);
        Hour(late);
        var rejection=late.w.frontier03.orders.Single(o=>o.id==request.id);
        Check(rejection.status=="Rejected" && rejection.result=="blocked","late appeal");
        Console.WriteLine($"late departure #{request.id} {rejection.status} {rejection.result}");
        foreach(int rain in new[]{-1,1,3})
        {
            s=Load(Save.Decode(slot));
            var w=s.w;
            var a=s.StartThreat04("drought","c/1",at,680);
            var fire=s.StartThreat04("fire","c/1",at,800);
            var x=Order(s,"Incident","c/2","c/1","relief",4);
            Hour(s);
            var n=w.nature04;
            var checkpoint=Resume(s);
            var corpse=n.history.First(q=>q.id==fire.signal).people.First();
            var injury=Order(checkpoint,"Incident","c/1",corpse,"injury",100);
            injury.place="c/1";
            long shower=checkpoint.Intervene04("rain",at,1000);
            Hour(checkpoint);
            int lostId=int.Parse(corpse.Substring(2));
            Check(checkpoint.Person03(lostId).dead && !checkpoint.w.beliefs04.accounts.Any(ac=>ac.person==lostId &&
                ac.fact==checkpoint.w.nature04.receipts.First(q=>q.id==shower).last),"dead witness");
            s=Resume(s);w=s.w;n=w.nature04;
            var tr=w.frontier03.orders.Single(o=>o.id==x.id);
            Check(tr.status=="Accepted","cart "+tr.result);
            Console.WriteLine($"seed=7841 fire #{fire.signal} at {at} order #{x.id} accepted #{tr.accepted} witnesses={string.Join(",",n.history.First(q=>q.id==fire.signal).people)}");
            long order=0;
            for(int i=1;i<=48;i++)
            {
                if(i==rain)order=s.Intervene04("rain",at,1000);
                if(i==2)w.exchange03.commands.Add(x);
                Hour(s);

                if(i==rain){
                    var d=n.receipts.Single(q=>q.id==order);
                    var memory=w.beliefs04.accounts.FirstOrDefault(q=>q.topic=="rain" && q.fact==d.last && q.direct);
                    Check(memory!=null,"missing direct memory");
                    var reaction=w.beliefs04.profiles.First(q=>q.id==memory.person);
                    Console.WriteLine($"hazard #{fire.signal} rain #{order} completed #{d.last} memory p/{memory.person} {memory.story} hope={reaction.hope} gratitude={reaction.gratitude}");
                }
                if(i==2)Check(w.frontier03.roads[0].closed==(rain!=1),"crossing");
                if(i==3||i==6||i==7){s=Resume(s);w=s.w;n=w.nature04;}
            }
            Check((rain==1?n.damage==0:n.damage>0 && n.restored>0),"free="+s.Free03("c/1","stone")+"/"+s.Free03("c/1","wood")+" work="+n.ruins.FirstOrDefault()?.work+" damage/repair "+n.damage+"/"+n.restored);
            Check(n.displaced.All(q=>q.returned>0),"return");
            Check(order==0 || n.receipts.Count(q=>q.id==order && q.status=="Completed")==1,"rain");
            Check(w.frontier03.orders.First(q=>q.id==x.id).result==(rain==1?"delivered":"blocked"),"physical delivery");
            Check(w.frontier03.orders.Count(q=>q.id==x.id)==1,"repeat");
            Console.WriteLine($"rain={rain} road={w.frontier03.roads[0].id} losses={n.damage} restored={n.restored} wood={n.wood} stone={n.stone} wages={n.money} labor={n.labor} displaced={n.displaced.Count} rainOrder={order} cargo={w.frontier03.orders.First(q=>q.id==x.id).result}");
        }
    }
    static void Main(string[] args)
    {
        string mode=args.FirstOrDefault()??"ash";
        switch(mode)
        {
            case "ash": Ash();Sight();break;
            case "seams": Seams();break;
            case "replay": Replay();break;
            case "sweep": Sweep();break;
            default: throw new ArgumentException(mode);
        }
        Console.WriteLine("PASS "+mode);
    }
}
