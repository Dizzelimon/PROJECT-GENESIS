using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public partial class World
    {
        public Landscape04 nature04=new Landscape04();
    }
    [Serializable]
    public sealed class Landscape04
    {
        public int revision, next=1, power=1200, cost=1, radius=2, dry, restored, damage, wood, stone, labor, money;
        public bool sandbox;
        public int nextRepair, cursor, runoff, waterReserve=100, domestic, wild, births, deaths;
        public List<Threat04> hazards=new List<Threat04>();
        public List<Recovery04> ruins=new List<Recovery04>();
        public List<Decision04> receipts=new List<Decision04>();
        public List<Note04> history=new List<Note04>();
        public List<Escape04> displaced=new List<Escape04>();
        public List<Ground04> land=new List<Ground04>();
        public List<Herd04> herds=new List<Herd04>();
        public List<string> diagnostics=new List<string>();
    }
    [Serializable]
    public sealed class Ground04
    {
        public Cell at;
        public Cover regrow;
        public int moisture, fuel, soil=100, snow, water, ash, burn, damage, stamp, stampDay;
    }
    [Serializable]
    public sealed class Herd04
    {
        public Cell at;
        public int id, initial, animals, births, deaths, stress;
    }
    [Serializable]
    public sealed class Threat04
    {
        public int id, began, due, strength, age, end;
        public long signal, order;
        public string kind, town, phase="warning";
        public Cell at;
        public List<Cell> front=new List<Cell>();
        public List<Cell> reached=new List<Cell>();
        public string Key => "hazard/"+id;
    }
    [Serializable]
    public sealed class Recovery04
    {
        public int id, minute, ready, work, worker, restored, house, assigned;
        public bool done;
        public string town, target, type, reason, name;
        public Cell at;
        public long cause;
        public bool bridge, pier, settlement;
        public List<Cell> traces=new List<Cell>();
        public string Key => "site/"+id;
    }
    [Serializable]
    public sealed class Escape04
    {
        public int person, home, hazard, start, returned, shelter;
        public Cell at;
    }
    [Serializable]
    public sealed class Decision04
    {
        public long id, cause, accepted, last;
        public string status, key, result, town;
        public bool mitigated;
        public int amount, delivered, minute, index, radius, price, site;
        public Cell at;
        public List<Cell> cells=new List<Cell>();
    }

    public sealed partial class Life
    {
        Landscape04 N04=>w.nature04;
        List<string> Witness04(string town,Cell at)
        {
            var c=FrontierCity03(town);
            if(c==null)return new List<string>();
            return Residents03(c).Where(p=>!p.dead && p.at.Distance(at)<=12).OrderBy(p=>p.id)
                .Take(12).Select(P03).ToList();
        }
        Note04 Report04(string kind,string actor,string target,string city,string key,int amount,Cell at,
            long cause=0,long order=0,List<string> people=null)
        {
            var e=w.exchange04;
            var m=new Note04{id=e.nextId++,minute=w.minute,kind=kind,actor=actor,target=target,city=city,key=key,
                amount=amount,x=at.x,z=at.z,cause=cause,order=order,people=people??Witness04(city,at)};
            e.facts.Add(m);
            if(N04.history.Count>=384)N04.history.RemoveAt(0);
            N04.history.Add(m);
            N04.revision++;
            return m;
        }
        internal Threat04 StartThreat04(string kind,string town,Cell at,int strength,long order=0)
        {
            var hazard=new Threat04{id=N04.next++,kind=kind,town=town,strength=Math.Max(1,Math.Min(1000,strength)),
                at=at,began=w.minute,due=w.minute+60,order=order,front={at},reached={at}};
            N04.hazards.Add(hazard);
            return hazard;
        }
        void Break04(Threat04 h,FrontierRoad03 r)
        {
            if(!Open03(r) || N04.ruins.Exists(q=>q.target==r.id && q.restored==0))return;
            var ruin=new Recovery04{id=N04.next++,minute=w.minute,ready=w.minute+360,target=r.id,
                bridge=r.bridge,pier=r.pier,type=r.span>0?"bridge":"road",at=h.at,town=h.town,reason=h.kind,
                name=FrontierCity03(h.town).name};
            N04.ruins.Add(ruin);
            RoadStatus03(r.id,true,true,false,false);
            var loss=Report04("Loss",h.Key,r.id,h.town,"road",1,h.at,h.signal);
            ruin.cause=Report04("Ruin",ruin.Key,r.id,h.town,ruin.type,1,h.at,loss.id).id;
            N04.damage++;
            Evacuate04(h);
        }

        void Evacuate04(Threat04 h,House hit=null)
        {
            var c=FrontierCity03(h.town);
            if(c.id!="c/1")
            {
                var safe=F03.cities.Skip(1).FirstOrDefault(b=>b!=c && Head03(b)<b.beds && Duration03(c.id,b.id)>0);
                if(safe!=null)Relocate03(c,safe,3);
                return;
            }
            var home=hit??w.houses.Where(b=>b.kind==Structure.Home && w.people.Exists(p=>!p.dead && p.home==b.id))
                .OrderBy(b=>b.at.Distance(h.at)).FirstOrDefault();
            if(home==null || home.at.Distance(h.at)>34)return;
            var group=w.people.Where(p=>!p.dead && p.home==home.id).ToList();
            foreach(var kid in w.people.Where(q=>!q.dead && q.Age(w.Day)<16))
            {
                var parent=w.Citizen(kid.guardianId);
                if(parent==null)continue;
                if(group.Contains(parent) && !group.Contains(kid))group.Add(kid);
                if(group.Contains(kid)&&!group.Contains(parent))group.Add(parent);
            }
            var shelter=w.houses.Where(b=>b.kind==Structure.Home && b.integrity041>=50 && b!=home && b.at.Distance(h.at)>6 &&
                w.people.Count(p=>!p.dead && p.home==b.id)+group.Count<=6)
                .OrderByDescending(b=>group.Any(p=>p.family.Exists(id=>w.Citizen(id)?.home==b.id)))
                .ThenBy(b=>w.people.Count(p=>p.home==b.id && !p.dead)).FirstOrDefault();
            Cell dest=shelter?.Door??fire.Door;
            var moved=new List<string>();
            foreach(var p in group)
            {
                if(N04.displaced.Exists(x=>x.person==p.id && x.returned==0))continue;
                N04.displaced.Add(new Escape04{person=p.id,home=p.home,hazard=h.id,start=w.minute,
                    shelter=shelter?.id??0,at=dest});
                if(shelter!=null)MoveIn(p,shelter.id,"Убежище у соседей");
                else MoveIn(p,fire.id,"Временный лагерь у очага");
                EvacuationWalk04(p,dest);
                moved.Add(P03(p));
            }
            if(moved.Count>0) Report04("Displaced",c.id,c.id,c.id,"shelter",moved.Count,dest,h.signal,0,moved);
        }
        void EvacuationWalk04(Person p,Cell dest)
        {
            Release(p);
            if(!nav.Route(p,dest))return;
            p.goal=ActionKind.Rest;p.target=dest;p.remaining=45;p.routeLength=p.path.Count;
            Begin041(p);p.decisionReason="Иду в безопасный двор";
        }
        void ReturnFamilies04()
        {
            foreach(var x in N04.displaced)
            {
                if(x.returned>0 || w.minute-x.start<360 || N04.hazards.Exists(h=>h.id==x.hazard && h.end==0))continue;
                var home=w.HouseById(x.home);
                if(home==null || home.integrity041<50 || !nav.Reachable(home.Door))continue;
                var p=w.Citizen(x.person);
                if(p==null)continue;
                x.returned=w.minute;
                if(p.dead)continue;
                MoveIn(p,home.id,"Возвращение домой");
                EvacuationWalk04(p,home.Door);
                Report04("Returned","c/1","c/1","c/1","home",1,home.at,
                    N04.hazards.Find(h=>h.id==x.hazard)?.signal??0,0,new List<string>{P03(p)});
            }
        }

        partial void FinishRepair041(Person p)
        {
            var r=N04.ruins.Find(x=>x.restored==0 && x.assigned==p.id && !x.done);
            if(r!=null){r.done=true;p.work++;}
        }
        bool Repair04(Recovery04 r)
        {
            var c=FrontierCity03(r.town);
            if(r.settlement || c==null || r.restored!=0 || w.minute<r.ready ||
                N04.hazards.Exists(x=>x.end==0 && x.kind!="drought" && x.kind!="frost" && x.kind!="illness" && x.at.Distance(r.at)<6 && x.phase=="active"))return false;
            var worker=Residents03(c).Find(p=>p.id==r.assigned && !p.dead);
            if(worker!=null && !r.done && worker.goal==ActionKind.Repair)return false;
            if(Free03(c.id,"money")<1 || Free03(c.id,"wood")<1 || Free03(c.id,"stone")<1)return false;
            if(c.id=="c/1" && (worker==null || !r.done))
            {
                worker=w.people.Where(p=>!p.dead && p.Adult(w.Day) && !N04.ruins.Exists(x=>x.assigned==p.id && x.done) && p.health>=50 && p.sickUntil<=w.minute &&
                    p.waitingUntil==0 && !p.hasTool && p.food+p.grain+p.stone+p.wood==0 &&
                    (p.goal==ActionKind.Rest || p.goal==ActionKind.Decide || p.goal==ActionKind.Chat ||
                     p.goal==ActionKind.Visit || p.goal==ActionKind.Guard)).OrderBy(p=>p.at.Distance(r.at)).FirstOrDefault();
                if(worker==null)return false;
                Release(worker);
                Cell point=nav.Reachable(r.at)?r.at:w.HouseById(r.house)?.Door??depot.Door;
                if(!nav.Route(worker,point))return false;
                r.assigned=worker.id;r.done=false;
                worker.goal=ActionKind.Repair;worker.target=point;worker.remaining=36;worker.routeLength=worker.path.Count;
                worker.decisionReason="Восстановление · "+r.target;Begin041(worker);
                return true;
            }
            if(c.id!="c/1")worker=Residents03(c).Find(p=>Eligible03(c,p));
            if(worker==null)return false;
            r.done=false;r.assigned=0;
            Post03(c.id,"","wood",1,"repair",r.cause);
            Post03(c.id,"","stone",1,"repair",r.cause);
            Post03(c.id,P03(worker),"money",1,"repair",r.cause);
            N04.wood++;N04.stone++;N04.money++;N04.labor+=36;
            r.worker=worker.id;
            r.ready=w.minute+60;
            if(++r.work<3)return true;
            var road=F03.roads.Find(q=>q.id==r.target);
            if(road!=null)RoadStatus03(road.id,false,false,r.bridge,r.pier);
            var house=w.HouseById(r.house);
            if(house!=null){house.integrity041=100;revision++;}
            r.restored=w.minute;N04.restored++;
            Report04("Restored",r.Key,r.target,c.id,r.type,1,r.at,r.cause);
            return true;
        }

        partial void NatureHour04(Exchange04 exchange)
        {
            Requests04(exchange);
            foreach(var h in N04.hazards.ToArray())
            {
                if(h.end!=0)continue;
                if(h.signal==0)h.signal=Report04("Hazard",h.Key,h.town,h.town,h.kind,h.strength,h.at,h.order).id;
                if(h.due>w.minute)continue;
                h.due=w.minute+60;h.age++;
                if(h.phase=="recovery")
                {h.end=w.minute;h.phase="safe";N04.revision++;continue;}
                h.phase="active";
                if(h.kind=="fire")
                {
                    if(w.weather.kind==WeatherKind.Rain || w.weather.kind==WeatherKind.Storm)h.strength=Math.Max(0,h.strength-200);
                    if(h.age==2 && h.strength>=450 && GroundAt04(h.at).ash>0)
                        foreach(var road in F03.roads.Where(r=>r.path.Any(p=>p.Distance(h.at)<=3)))Break04(h,road);
                }
                Effects04(h);
                if(h.strength<=0 || h.age>=Duration04(h))h.phase="recovery";
                N04.revision++;
            }
            foreach(var c in F03.cities)
                c.pressure041=Math.Min(8,N04.ruins.Count(r=>r.town==c.id && r.restored==0)*3+
                    N04.hazards.Count(h=>h.town==c.id && h.end==0)*2);
            // Rotate the queue so that abandoned or resource-starved towns cannot block every other job.
            int budget=4;
            for(int i=0;i<N04.ruins.Count && budget>0;i++)
            {
                if(N04.nextRepair>=N04.ruins.Count)N04.nextRepair=0;
                var r=N04.ruins[N04.nextRepair++];
                if(r.restored!=0 || r.settlement || w.minute<r.ready)continue;
                if(Repair04(r))budget--;
            }
            ReturnFamilies04();
            LandscapeHour04();
            if(N04.history.Any(m=>m.minute==w.minute && m.kind=="Loss" && m.key=="life")){CensusHour041();CouncilHour041();}
        }
        partial void LandscapeHour04();
        partial void Effects04(Threat04 h);
        int Duration04(Threat04 h)=>h.kind=="frost"?w.daysPerYear*14:h.kind=="drought"?48:h.kind=="quake"?1:6;
    }
}
