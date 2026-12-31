using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public sealed partial class Life
    {
        static int Clamp04(int value)=>Math.Max(0,Math.Min(100,value));
        static Cell Neighbour04(Cell p,int i)=> (i&3) switch
        {0=>p.Offset(1,0),1=>p.Offset(0,1),2=>p.Offset(-1,0),_=>p.Offset(0,-1)};

        // Sparse overlay, independent of the loaded render chunks. Only trees change the resource index.
        void Vegetation04(Ground04 g,Cover replacement)
        {
            if(busy.Contains(g.at))return;
            var t=atlas.Read(g.at,edits);
            if(t.Wet || t.cover==Cover.Road || t.cover==Cover.Rock || t.cover==Cover.Ore)return;
            if(edits.TryGetValue(g.at,out var prev))w.changes.Remove(prev);
            var e=new Edit{at=g.at,height=t.y,cover=replacement};
            edits[g.at]=e;w.changes.Add(e);
            if(nav.Free(g.at))
            {
                nav.trees.Remove(g.at);
                if(atlas.Read(g.at,edits).Tree)nav.Restore(atlas.Read(g.at,edits),g.at);
            }
            TerrainChanged?.Invoke(g.at);
        }

        void Wave04(Threat04 h)
        {
            var next=new List<Cell>();
            int wind=(int)(Dice.Hash(w.seed,h.began,51)%4);
            foreach(var at in h.front.Take(16))
            {
                var t=atlas.Read(at,edits);
                var g=GroundAt04(at);
                bool flood=h.kind=="flood";
                if(flood)
                {
                    if(h.age==1 && !t.Wet && N04.runoff<6 && g.snow==0 &&
                        !Enumerable.Range(0,4).Any(i=>atlas.Read(Neighbour04(at,i),edits).Wet))continue;
                    g.water=Math.Max(1,h.strength/200);g.moisture=100;
                }
                else
                {
                    if(t.Wet || g.fuel<1 || h.strength<=6*g.moisture)continue;
                    g.burn=Math.Min(g.fuel,h.strength/10);g.ash+=g.burn;g.fuel-=g.burn;
                    g.damage=Clamp04(g.damage+g.burn);g.soil=Math.Max(10,g.soil-20);
                    if(t.Tree && !busy.Contains(at)){g.regrow=t.cover;Vegetation04(g,Cover.Bare);}
                }
                if(h.age>=2 && h.strength>=500)
                    foreach(var r in F03.roads.Where(r=>r.path.Contains(at)))Break04(h,r);
                for(int k=0;k<4 && next.Count<16 && h.reached.Count<64;k++)
                {
                    var q=Neighbour04(at,wind+k);
                    if(h.reached.Contains(q))continue;
                    var u=atlas.Read(q,edits);
                    if(flood ? u.y>Math.Max(t.y,t.water) : u.Wet || u.cover==Cover.Rock || u.cover==Cover.Ore)continue;
                    if(!flood && k>0 && Dice.Hash(w.seed^h.began,q.x,q.z)%100>(u.Tree?78:35))continue;
                    h.reached.Add(q);next.Add(q);
                }
            }
            h.front=next;
        }

        void Damage04(Threat04 h,City03 c)
        {
            int radius=h.kind=="quake"?18:8;
            if(h.at.Distance(c.at)>radius+24)return;
            int force=h.strength;
            if(h.kind=="fire" && GroundAt04(h.at).ash==0 || h.kind=="flood" && GroundAt04(h.at).water==0)return;
            if(h.kind=="fire" || h.kind=="flood" || h.kind=="eruption")
            {
                int n=Math.Min(Math.Max(0,Free03(c.id,"food")),force/120);
                if(n>0)
                {
                    Post03(c.id,"","food",n,h.kind,h.signal,true);
                    Report04("Loss",h.Key,c.id,c.id,"food",n,h.at,h.signal);
                }
            }
            if(h.kind!="fire" && force>=650)
                foreach(var road in F03.roads.Where(q=>q.path.Any(p=>p.Distance(h.at)<=3)))Break04(h,road);
            if(c.id!="c/1"){if(force>=800)Evacuate04(h);return;}
            foreach(var b in w.houses.Where(b=>b.at.Distance(h.at)<=radius && b.kind!=Structure.Hearth &&
                b.kind!=Structure.Site && b.integrity041>0).OrderBy(b=>b.at.Distance(h.at)).Take(4))
            {
                if(busy.Contains(b.Door) || w.people.Exists(p=>!p.dead && p.target.Equals(b.Door) &&
                    p.goal!=ActionKind.Rest && p.goal!=ActionKind.Sleep && p.goal!=ActionKind.Decide))continue;
                int resistance=b.kind==Structure.Well || b.kind==Structure.Watchtower?2:1;
                int loss=Math.Max(0,force-65*b.at.Distance(h.at))/(8*resistance);
                if(loss==0)continue;
                b.integrity041=Math.Max(b.kind==Structure.Home?0:1,b.integrity041-loss);revision++;
                if(N04.ruins.Exists(x=>x.house==b.id && x.restored==0))continue;
                var r=new Recovery04{id=N04.next++,minute=w.minute,ready=w.minute+360,target="building/"+b.id,
                    type=b.kind.ToString(),at=b.at,town=c.id,reason=h.kind,name=c.name,house=b.id};
                N04.ruins.Add(r);N04.damage++;
                r.cause=h.signal;
                if(b.integrity041<50)
                {
                    if(b.kind==Structure.Home)
                    {
                        r.cause=Report04("Loss",h.Key,r.target,c.id,"home",1,b.at,h.signal).id;
                        Evacuate04(h,b);
                    }
                    r.cause=Report04("Ruin",r.Key,r.target,c.id,r.type,1,b.at,r.cause).id;
                }
            }
            foreach(var b in V041.wall.Where(x=>x.at.Distance(h.at)<radius))
                b.condition=Math.Max(0,b.condition-force/(b.stone?22:9));
            if(V041.wall.Count>0)Reconnect041();
        }

        partial void Effects04(Threat04 h)
        {
            var c=FrontierCity03(h.town);
            if(c==null || h.strength<=0){h.phase="recovery";return;}
            if(h.kind=="fire" || h.kind=="flood")Wave04(h);
            if(h.kind=="eruption")
            {
                var g=GroundAt04(h.at);g.ash=100;g.damage=100;g.fuel=0;g.soil=5;
            }
            if(h.kind=="quake")GroundAt04(h.at).damage=h.strength/10;
            if(h.age==(h.kind=="fire"?2:1) && (h.kind=="fire" || h.kind=="quake" || h.kind=="flood" || h.kind=="eruption"))
                Damage04(h,c);
            if(h.kind=="drought" || h.kind=="frost")
            {
                if(h.age%12!=1)return;
                if(c.id=="c/1")
                {
                    foreach(var b in w.houses.Where(x=>x.kind==Structure.Field))
                        b.soil041=Math.Max(35,b.soil041-h.strength/150);
                    if(h.kind=="drought")N04.waterReserve=Clamp04(N04.waterReserve-h.strength/40);
                }
                if(h.kind=="frost")
                {
                    var g=GroundAt04(h.at);g.snow=Clamp04(g.snow+20);
                    if(Free03(c.id,"wood")>0)Post03(c.id,"","wood",1,"winter",h.signal);
                    else if(c.id=="c/1")w.fuelShortage++;
                }
                return;
            }
            if(h.age!=1 || h.kind=="fire" || h.kind=="flood")return;
            foreach(var p in Residents03(c).Where(p=>!p.dead && (h.kind=="illness" || p.at.Distance(h.at)<=3))
                .OrderBy(p=>p.at.Distance(h.at)).ThenBy(p=>p.id).Take(3).ToArray())
            {
                if(h.kind=="illness"){p.sickUntil=w.minute+480;w.sickness++;}
                p.health-=h.strength/(h.kind=="illness"?60:24);
                if(p.health>0)continue;
                Death03(p,c,"Disaster",h.signal,h.signal);
                Report04("Loss",h.Key,P03(p),c.id,"life",1,p.at,h.signal);
            }
        }

        void HerdDay04()
        {
            if(N04.herds.Count==0)
                foreach(var c in F03.cities)
                    N04.herds.Add(new Herd04{id=N04.next++,at=c.at.Offset(32,12),initial=12,animals=12});
            foreach(var herd in N04.herds.Where(x=>x.animals>0))
            {
                int best=int.MinValue;
                var dest=herd.at;
                for(int i=0;i<4;i++)
                {
                    var at=Neighbour04(herd.at,i);
                    var t=atlas.Read(at,edits);
                    if(t.Wet || t.cover==Cover.Rock)continue;
                    int forage=t.Fertile?30:t.Tree?16:4;
                    var patch=N04.land.Find(q=>q.at.Equals(at));
                    int score=forage+(patch?.moisture??w.weather.moisture)-(patch?.damage??0);
                    if(Enumerable.Range(0,4).Any(j=>atlas.Read(Neighbour04(at,j),edits).Wet))score+=35;
                    if(score>best){best=score;dest=at;}
                }
                herd.at=dest;
                herd.stress=Math.Max(0,herd.stress+(best<25?2:-1));
                if(herd.stress>6){herd.animals--;herd.deaths++;N04.deaths++;}
                else if(best>65 && herd.animals<24 && w.Day%6==0){herd.animals++;herd.births++;N04.births++;}
            }
            N04.domestic=w.animals.Count(a=>a.species==Species.Sheep);
            N04.wild=N04.herds.Sum(q=>q.animals);N04.revision++;
        }

        partial void LandscapeHour04()
        {
            bool storm=w.weather.kind==WeatherKind.Storm;
            bool wet=storm || w.weather.kind==WeatherKind.Rain;
            N04.dry=wet?0:w.weather.moisture<25?N04.dry+1:Math.Max(0,N04.dry-1);
            N04.runoff=Clamp04(N04.runoff+(storm?3:wet?1:-1));
            N04.waterReserve=Clamp04(N04.waterReserve+(wet?5:N04.dry>15?-1:1));
            for(int i=0;i<Math.Min(32,N04.land.Count);i++)
            {
                if(N04.cursor>=N04.land.Count)N04.cursor=0;
                var g=N04.land[N04.cursor++];
                g.burn=Math.Max(0,g.burn-20);
                if(g.water>0)g.water--;
                int days=w.Day-g.stampDay;
                if(days>0)
                {
                    var t=atlas.Read(g.at,edits);
                    int rate=(t.Fertile?6:t.biome==Habitat.Taiga?3:2)*(w.Season==3?1:2)*days;
                    int melt=w.weather.degrees>0?Math.Min(g.snow,days*15):0;
                    g.moisture=Clamp04(g.moisture+(w.weather.moisture-g.moisture)/2+melt);
                    g.snow=Clamp04(g.snow-melt+(w.weather.kind==WeatherKind.Snow?days*20:0));
                    if(melt>0 && g.at.Distance(w.center)<40)N04.runoff=Clamp04(N04.runoff+melt/5);
                    g.soil=Clamp04(g.soil+rate);g.damage=Clamp04(g.damage-rate);g.ash=Clamp04(g.ash-rate);
                    if(!t.Wet && t.cover!=Cover.Rock)g.fuel=Clamp04(g.fuel+rate);
                    if(g.regrow!=Cover.Bare && g.fuel>=95 && !busy.Contains(g.at))
                    {Vegetation04(g,g.regrow);g.regrow=Cover.Bare;}
                    g.stampDay=w.Day;
                }
                g.stamp=++N04.revision;
            }
            if(w.Hour!=0)return;
            HerdDay04();
            foreach(var c in F03.cities)
            {
                var old=N04.ruins.Find(x=>x.settlement && x.town==c.id && x.restored==0);
                if(Head03(c)==0 && old==null && !F03.trips.Exists(t=>t.from==c.id && t.party.Any(p=>!p.dead)))
                {
                    var r=new Recovery04{id=N04.next++,town=c.id,name=c.name,at=c.at,type="town",target=c.id,
                        minute=w.minute,reason=N04.hazards.FindLast(x=>x.town==c.id)?.kind??"vacant",settlement=true,
                        traces=c.id=="c/1"?w.houses.Select(b=>b.at).ToList():c.buildings.Select(b=>b.at).ToList()};
                    r.cause=Report04("Ruin",r.Key,c.id,c.id,"town",1,c.at).id;N04.ruins.Add(r);
                }
                if(Head03(c)>0 && old!=null)
                {old.restored=w.minute;Report04("Restored",old.Key,c.id,c.id,"town",1,c.at,old.cause);}
                if(Head03(c)==0 || N04.hazards.Any(h=>h.town==c.id && (h.end==0 || w.minute-h.end<14400)))continue;
                uint roll=Dice.Hash(w.seed,c.at.x^c.at.z,w.Day);
                var at=c.at.Offset((int)(roll%23)-11,(int)(roll/23%23)-11);
                var t=atlas.Read(at,edits);
                string kind=roll%4001==0?"quake":t.biome==Habitat.Alpine && roll%900==0?"eruption":
                    N04.runoff>=8 && roll%28==0?"flood":N04.dry>18 && roll%12==0?"drought":
                    N04.waterReserve<45 && !t.Wet && roll%19==0?"fire":
                    w.Season==3 && w.weather.Cold && roll%300==0?"frost":roll%700==0?"illness":"";
                if(kind!="")StartThreat04(kind,c.id,at,350+(int)(roll/1000%550));
            }
        }
    }
}
