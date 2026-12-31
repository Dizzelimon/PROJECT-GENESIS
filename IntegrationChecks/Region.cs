using Genesis;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

partial class Program
{
    static void DualHarvest()
    {
        var s=Start();
        var w=s.w;
        var fields=w.houses.Where(h=>h.kind==Structure.Field && h.parcel041!=0)
            .GroupBy(h=>h.parcel041).OrderByDescending(g=>g.Count()).First().Take(2).ToArray();
        Check(fields.Length==2,"paired strips");
        for(int i=0;i<2;i++){
            var h=fields[i];var p=w.people[i];
            p.job=Job.Farmer;p.goal=ActionKind.Harvest;p.at=p.target=h.Door;p.subject=h.id;
            p.remaining=p.duration041=18+10*i;
            p.hunger=p.thirst=p.fatigue=0;
            h.growth=300;
        }
        s=Load(Save.Decode(Save.Encode(w)));
        Step(s,12);
        Check(s.WorkClaims>=2 && s.w.houses.Count(x=>x.cut041>0)>=2,"partial rows");
        var copy=Load(Save.Decode(Save.Encode(s.w)));
        Step(s,17);Step(copy,17);
        Check(s.w.ledger.harvested==s.w.people.Take(2).Sum(p=>p.grain) && s.w.people.Take(2).All(p=>p.harvests==1),"one harvest per strip");
        Console.WriteLine($"strips field={fields[0].parcel041} {fields[0].id}@{fields[0].at} + {fields[1].id}@{fields[1].at} grain={s.w.ledger.harvested}");
        Step(s,300);Step(copy,300);
        Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)),"two harvest replay");
    }
    static void Mortality()
    {
        foreach(int length in new[]{12,360}){
            var w=Village.Found(7841,20);
            w.daysPerYear=length;
            foreach(var q in w.people)q.yearLength=length;
            var p=w.people[0];
            int threshold=64+(int)(Dice.Hash(w.seed,p.id,620)%23);
            p.birth=1-threshold*length;
            w.minute=1379;
            var s=Load(w);
            Step(s,60);
            Check(!p.dead && p.Age(w.Day)==threshold-1,"before threshold");
            var copy=Load(Save.Decode(Save.Encode(w)));
            Step(s,1);Step(copy,1);
            Check(p.dead&&p.home==0&&w.deaths==1&&w.Census041().deaths==1 && w.Census041().Balanced,"old age");
            Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)),"death replay");
            Console.WriteLine($"mortality calendar={length} p/{p.id} threshold={threshold} day={p.deathDay} cause={p.cause}");
        }
        var last=Village.Found(3559,20);
        last.people.RemoveRange(1,last.people.Count-1);
        last.people[0].birth=1-90*12;
        last.minute=1379;
        var end=Load(last);
        Step(end,121);
        Check(last.Alive==0 && last.deaths==1 && last.Mayor041().elder==0,"vacancy");
        Step(Load(Save.Decode(Save.Encode(last))),60);
    }

    static void Construction()
    {
        var s=Start(7841,40);
        Step(s,90);
        var w=s.w;var v=w.village041;
        var resident=w.people.First(p=>p.id!=w.Mayor041().elder);
        v.applicants.Add(resident.id);
        int address=resident.home;
        v.alarmUntil=w.minute+5*1440;
        House order=null;int first=w.Mayor041().elder;
        for(int i=0;i<96;i++){
            Step(s,60);
            order=w.houses.Find(h=>h.kind==Structure.Site && h.planned==Structure.Home);
            if(order!=null)break;
        }
        Check(order!=null,"request");
        w.Mayor041().trust=0;
        Step(s,60);
        Check(first!=w.Mayor041().elder && w.HouseById(order.id)!=null,"succession");
        for(int i=0;i<96 && order.kind==Structure.Site;i++)Step(s,60);
        Check(order.kind==Structure.Home && resident.home==order.id && resident.home!=address,"address");
        Console.WriteLine($"home p/{resident.id} {address}->{order.id}@{order.at} order={order.ordered041} opened={order.opened041} mayor={first}->{w.Mayor041().elder}");
        var gate=v.wall.Find(q=>q.gate);
        bool crossed=false;
        for(int i=0;i<24 && !crossed;i++){
            gate=v.wall.Find(q=>q.gate);
            if(gate!=null && s.Gate041(gate.at,true) && s.Gate041(gate.at,false))crossed=true;
            else Step(s,60);
        }
        Check(crossed,"gate reachability "+v.wall.Count);
        Console.WriteLine($"gate {gate.at} segments={v.wall.Count} time={w.minute}");
        var copy=Load(Save.Decode(Save.Encode(w)));
        Step(s,600);Step(copy,600);
        Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)),"building replay");
    }

    static byte[] Travel(int seed,int people,int speed,bool fly)
    {
        var s=Start(seed,people);var lens=s.w.camera;var clock=new Clock();
        Check(clock.Advance(1,0,s.AdvanceAge04)==0,"pause");
        for(int i=0;i<2880;i+=speed){
            Check(clock.Advance(.125,speed,s.AdvanceAge04)==speed,"rate");
            if(fly && i%60==0){
                int a=(i<1440?1:-1)*2600366;
                s.w.camera=new Lens{x=a,z=8800060};
                s.FrontierView03(new Cell(a-40,8800020),new Cell(a+40,8800100));
                if(i==1440)s=Load(Save.Decode(Save.Encode(s.w)));
            }
        }
        s.w.camera=lens;
        Audit(s);
        return Save.Encode(s.w);
    }
    static void Matrix()
    {
        foreach(int seed in seeds)foreach(int n in new[]{20,40,100}){
            var bytes=Travel(seed,n,1,false);
            foreach(int r in new[]{2,5,10,20})
                Check(bytes.SequenceEqual(Travel(seed,n,r,true)),$"speed/restart {seed} {n} x{r}");
            Console.WriteLine($"PASS {seed} n={n} x1/2/5/10/20 pause flight restart");
        }
    }
}
