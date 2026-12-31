using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        int Next03(int limit) => Dice.Below(ref F03.rng,limit);
        int Head03(City03 c) => Residents03(c).Count(p => !p.dead);

        City03 Survey03(Cell at)
        {
            var centre = atlas.Read(at,edits);
            if (centre.Wet) return null;
            var c = new City03 {at=at};
            int steep = 0;
            for (int i=-12;i<=12;i+=3)
                for (int j=-12;j<=12;j+=3)
                {
                    var q = atlas.Read(at.Offset(i,j),edits);
                    if (q.Wet) { c.water++; continue; }
                    if (q.Tree) c.forest++;
                    if (q.cover == Cover.Ore || q.cover == Cover.Rock) c.rock++;
                    if (Math.Abs(q.y-centre.y)>4) steep++;
                    else if (q.Fertile) c.soil++;
                }
            if (c.water == 0 || steep > 40 || c.water > 42) return null;
            c.specialty = c.soil > 38 ? "grain" : c.forest >= 5 ? "wood" :
                c.rock >= 2 ? "ore" : "clay";
            return c;
        }

        // Two deterministic raster walks. Reject cliffs and deep sea crossings.
        Road03 Trace03(City03 a, City03 b, bool horizontal)
        {
            var r = new Road03 { a=a.id,b=b.id };
            Cell p=a.at;
            int y=atlas.Read(p,edits).y, wet=0, distance=p.Distance(b.at), dx=Math.Abs(b.at.x-p.x);
            r.path.Add(p);
            for (int i=1;i<=distance;i++)
            {
                bool x = horizontal ? Math.Abs(p.x-a.at.x)*distance < i*dx :
                    Math.Abs(p.z-a.at.z)*distance >= i*(distance-dx);
                p = x ? p.Offset(Math.Sign(b.at.x-p.x),0) : p.Offset(0,Math.Sign(b.at.z-p.z));
                var q = atlas.Read(p,edits);
                int rise=Math.Abs(y-Math.Max(q.water,q.y));
                if (rise>5 || q.biome==Habitat.Ocean) return null;
                r.climb+=rise;
                y=Math.Max(q.water,q.y);
                wet=q.Wet ? wet+1 : 0;
                r.span=Math.Max(r.span,wet);
                r.path.Add(p);
            }
            if (r.span>42) return null;
            r.bridge=r.span>0 && r.span<=12;
            r.pier=r.span>12;
            r.minutes=distance*3+6*r.climb+5*r.span;
            r.unsafeRoad=r.climb>distance/3 || r.span>16;
            return r;
        }

        City03 Colonia03()
        {
            City03 best=null;
            int high=int.MinValue;
            for (int k=0;k<64;k++)
            {
                var cell=atlas.Bank(Next03(610)-320,(Next03(2)==0?-1:1)*(6+Next03(12)));
                int d=F03.cities.Min(c=>cell.Distance(c.at));
                if (d<48 || d>300) continue;
                var c=Survey03(cell);
                if (c==null) continue;
                int score=Math.Min(c.water,10)+Math.Min(16,c.soil)+c.forest+c.rock-d/9+
                    (F03.cities.Any(q=>q.specialty==c.specialty)?0:20);
                if (score>high) { high=score; best=c; }
            }
            if (best==null) return null;
            best.id="c/"+(F03.cities.Count+1);
            string[] roots={"Речное","Ключи","Сосновка","Белый Яр","Ольхово","Мельницы","Дубки","Слобода"};
            best.name=roots[Dice.Hash(w.seed,best.at.x,best.at.z)%roots.Length]+" "+(best.at.z<0?"Север":"Юг")+"-"+F03.cities.Count;
            int links=0;
            foreach (var a in F03.cities.OrderBy(c=>c.at.Distance(best.at)))
            {
                if (a.at.Distance(best.at)>340) break;
                var r=Trace03(a,best,true) ?? Trace03(a,best,false);
                if (r==null) continue;
                r.id="r/"+(F03.roads.Count+1);
                F03.roads.Add(r); F03.revision++;
                if (++links==2) break;
            }
            if (links==0) return null;
            F03.cities.Add(best);
            return best;
        }

        Site03 Plot03(City03 c,string kind)
        {
            int id=c.buildings.Count+c.queue.Count+1;
            var b=new Site03 {id=id,kind=kind,district=kind=="home"?"homes":kind=="hall" || kind=="well"?"square":"work"};
            for(int i=0;i<100;i++)
            {
                int k=(i+id*13)%100;
                b.at=c.at.Offset((k%10-5)*3,(k/10-5)*3);
                if (!atlas.Read(b.at,edits).Wet && !c.buildings.Concat(c.queue).Any(x=>x.at.Equals(b.at))) return b;
            }
            return null;
        }
        void Build03(City03 c,Site03 b)
        {
            if (b==null) return;
            c.buildings.Add(b);
            if (b.kind=="home") c.beds+=5;
            if (b.kind=="store") c.store+=90;
        }

        Person New03(City03 c,int age,Person parent=null)
        {
            string[] first={"Мирон","Ярина","Макар","Дарья","Тихон","Анна","Лев","Вера"};
            int k=Next03(first.Length);
            var p=new Person {id=checked(w.nextId++),at=c.at,birth=w.Day-age*w.daysPerYear,
                yearLength=w.daysPerYear,job=age<16?Job.Child:(Job)Next03(5),first=first[k],female=k%2==1,
                clan=parent?.clan??c.name,origin=c.name,home=parent?.home??1+c.locals.Count/5};
            if (parent!=null)
            {
                parent.childIds.Add(p.id);
                if (parent.female) p.motherId=parent.id; else p.fatherId=parent.id;
                p.guardianId=parent.id;
                p.generation=parent.generation+1;
            }
            c.locals.Add(p);
            return p;
        }

        partial void Settle03()
        {
            F03.rng=Dice.Hash(w.seed,303,171);
            var a=new City03 {id="c/1",at=w.center,name=w.name,water=1,specialty="grain"};
            a.founders.AddRange(w.people.Select(p=>p.id));
            F03.cities.Add(a);
            Bin(a.id,"money",16000);
            foreach (var item in new[]{"food","wood","stone","grain"}) Bin(a.id,item);
            int target=3+Next03(4);
            for(int k=0;k<10 && F03.cities.Count<target;k++)
            {
                var c=Colonia03();
                if (c==null) continue;
                int n=8+Next03(11);
                for (int i=0;i<n;i++) c.founders.Add(New03(c,18+Next03(32)).id);
                for (int i=0;i<n;i+=5) Build03(c,Plot03(c,"home"));
                foreach (var kind in new[]{"hall","well","mill","kiln","forge","loom","saw","oven"})
                    Build03(c,Plot03(c,kind));
                Bin(c.id,"money",12000);
                Bin(c.id,"food",n*(4+Next03(8)));
                Bin(c.id,"wood",8+c.forest*2);
                Bin(c.id,"stone",12+c.rock);
                Bin(c.id,"grain",12+c.soil);
                Emit03("Founded",c.id,"",c.id,c.specialty,n).participants.AddRange(c.founders.Select(id=>"p/"+id));
            }
        }

        void Relocate03(City03 a,City03 b,int count)
        {
            int days=Duration03(a.id,b.id);
            if (days<0 || F03.trips.Any(q=>q.type=="move" && q.to==b.id)) return;
            var movers=Residents03(a).Where(p=>Eligible03(a,p)).Take(count).ToArray();
            if (movers.Length==0 || Head03(b)+movers.Length>b.beds) return;
            int packs=days/1440+1;
            if (Free03(a.id,"food")<packs+2 || Free03(a.id,"wood")<2) return;
            var t=new Trip03 {id=F03.nextTrip++,type="move",from=a.id,node=a.id,to=b.id,goal=b.id,
                speed=8,due=w.minute+60,nextMeal=w.minute+1440,rations=packs,item="food",amount=2,receiver=Control(b)};
            F03.trips.Add(t);
            foreach(var p in movers) Board03(a,t,p);
            Post03(a.id,t.Account,"food",packs+2,"pack");
            Post03(a.id,t.Account,"wood",2,"pack");
        }

        void Migrate03(Trip03 t)
        {
            var b=City(t.to);
            if (Control(b)!=t.receiver || Head03(b)+t.party.Count>b.beds) t.goal=t.from;
            if (w.minute>=t.nextMeal)
            {
                t.nextMeal+=1440;
                if (t.rations==0) t.goal=t.from;
                else { t.rations--; Post03(t.Account,"","food",1,"meal"); }
            }
            if (!Travel03(t)) return;
            var c=City(t.node);
            foreach(var item in new[]{"wood","food"})
            {
                int n=Free03(t.Account,item),give=Math.Min(n,Room03(c.id,item));
                Post03(t.Account,c.id,item,give,"settle");
                Post03(t.Account,"",item,n-give,"overflow",0,true);
            }
            if (c.id==t.to)
                foreach(var p in t.party)
                {
                    int address=c.buildings.First(x=>x.kind=="home" && c.locals.Count(q=>!q.dead && q.home==x.id)
                        + t.party.TakeWhile(q=>q!=p).Count(q=>q.home==x.id)<5).id;
                    F03.moves.Add(new Move03 {person=p.id,job=p.job,from=t.from,to=c.id,previousHome=p.home,
                        minute=w.minute,address=address});
                    p.home=address;
                    F03.migrants++;
                    if (c.founders.Count==0) c.founders.Add(p.id);
                }
            Land03(t,c);
            Archive03(t);
        }
    }
}
