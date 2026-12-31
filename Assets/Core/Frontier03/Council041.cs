using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public sealed partial class Life
    {
        Village041 V041=>w.village041;
        void CensusHour041()
        {
            int year=w.YearAt(w.Day);
            var prior=V041.residents.ToDictionary(x=>x.id);
            var rows=new Dictionary<string,Year041>();
            Year041 Row(string key)
            {
                if(rows.TryGetValue(key,out var r))return r;
                r=w.Census041(key);
                if(r==null || r.year!=year)
                {
                    int opening=r?.end??0;
                    r=new Year041{town=key,year=year,start=opening,end=opening};
                    V041.years.Add(r);
                }
                r.end=0;
                rows[key]=r;
                return r;
            }
            var all=Row("*");
            V041.residents.Clear();
            void Count(Person p,string town)
            {
                if(p.dead)return;
                var local=Row(town);
                if(!prior.TryGetValue(p.id,out var item))
                {
                    if(!V041.initialized){all.start++;local.start++;}
                    else {all.born++;local.born++;}
                    item=new Resident041{id=p.id};
                }
                else
                {
                    prior.Remove(p.id);
                    if(item.town!=town){Row(item.town).left++;local.arrivals++;}
                }
                item.town=town;
                V041.residents.Add(item);
                local.end++;all.end++;
            }
            foreach(var c in F03.cities)
            {
                Row(c.id);
                foreach(var p in Residents03(c))Count(p,c.id);
            }
            Row("road");
            foreach(var t in F03.trips)
                foreach(var p in t.party)Count(p,"road");
            foreach(var old in prior.Values)
            {
                if(Person03(old.id)?.dead!=true)throw new InvalidOperationException("Missing p/"+old.id);
                Row(old.town).deaths++;all.deaths++;
            }
            foreach(var r in rows.Values)if(!r.Balanced)throw new InvalidOperationException(r.ToString());
            V041.initialized=true;
        }

        void CouncilHour041()
        {
            foreach(var c in F03.cities)
            {
                var m=w.Mayor041(c.id);
                if(m==null){m=new Council041{town=c.id};V041.councils.Add(m);}
                var people=Residents03(c);
                if(m.elder!=0 && people.Exists(p=>!p.dead && p.id==m.elder) && m.trust>20 && m.vote>w.Day)continue;
                int previous=m.elder;
                var next=people.Where(p=>!p.dead&&p.Age(w.Day)>=18&&p.health>=40)
                    .OrderByDescending(p=>p.reputation*5+p.helps*2+p.Skill(p.job)+p.bonds.Sum(b=>b.affinity)/5+
                        Math.Min(50,p.work/12)+(p.id==previous?(m.trust<=20?-500:-25):0))
                    .ThenBy(p=>p.id).FirstOrDefault();
                m.vote=w.Day+2*w.daysPerYear;
                if((next?.id??0)==previous){if(previous!=0)m.trust=55;continue;}
                m.previous=previous;m.elder=next?.id??0;m.began=w.minute;m.trust=65;m.changes++;
                m.outcome=next==null?"Нет кандидатов":"Совет избрал "+next.Name;
                if(next!=null)w.Record(text,"CouncilVote",next,null,c.name);
            }
        }

        // Every segment is tested with the same flood and doorway rules used for a house.
        bool Reconnect041()
        {
            var next=new Navigation(w,atlas,edits);
            if(!w.houses.TrueForAll(b=>next.Reachable(b.Door)) ||
                !w.people.TrueForAll(p=>p.dead || next.Reachable(p.at) &&
                (p.goal==ActionKind.Decide || next.Valid(p))))return false;
            nav=next;revision++;
            return true;
        }

        public bool Gate041(Cell at,bool closed)
        {
            var gate=V041.wall.Find(s=>s.gate&&s.at.Equals(at)&&s.condition>0);
            if(gate==null)return false;
            bool old=gate.closed;
            gate.closed=closed;
            if(Reconnect041()){V041.gateRevision++;return true;}
            gate.closed=old;
            return false;
        }
        void Defence041()
        {
            if(F03.trips.Exists(t=>t.type=="army"&&t.to=="c/1"&&t.from!="c/1") ||
                w.exchange03.politics.Exists(x=>x.kind=="Treaty" && x.key=="war" &&
                    (x.actor==F03.cities[0].owner||x.target==F03.cities[0].owner)))
                V041.alarmUntil=w.minute+1440;
            bool alarm=V041.alarmUntil>w.minute;
            foreach(var gate in V041.wall.Where(q=>q.gate))
            {
                var guard=w.people.Find(p=>p.goal==ActionKind.Guard && p.target.Distance(gate.at)<=2);
                gate.guard=guard?.id??0;
                if(gate.closed!=(alarm && guard!=null))Gate041(gate.at,alarm&&guard!=null);
            }
            if(!alarm || Wood<1 || Stone<1 || w.food<=meals || !w.people.Exists(p=>Eligible03(F03.cities[0],p)))return;
            int k=(115+V041.nextSegment++)%128;
            int u=k%32-16;
            Cell at=k<32?w.center.Offset(u,-16):k<64?w.center.Offset(16,u):k<96?w.center.Offset(-u,16):w.center.Offset(-16,-u);
            var old=V041.wall.Find(b=>b.at.Equals(at));
            if(old!=null)
            {
                if(old.stone&&old.condition==100)return;
                int before=old.condition;old.condition=100;
                if(!Reconnect041()){old.condition=before;return;}
                Post03("c/1","","stone",1,"wall");
                old.stone=true;
                return;
            }
            var tile=atlas.Read(at,edits);
            if(tile.Wet || w.houses.Exists(h=>Math.Abs(h.at.x-at.x)<=2 && Math.Abs(h.at.z-at.z)<=2))return;
            var wall=new Barrier041{at=at,gate=tile.cover==Cover.Road || Math.Abs(u)==3 || u==0};
            V041.wall.Add(wall);
            if(!Reconnect041()){V041.wall.Remove(wall);return;}
            Post03("c/1","","wood",1,"palisade");
        }

        void LocalHour041()
        {
            CensusHour041();CouncilHour041();Defence041();
            if(w.Hour!=0)return;
            foreach(var m in V041.councils)
                m.trust=Math.Max(0,Math.Min(100,m.trust+(FrontierCity03(m.town).hungry?-4:1)));
            foreach(var b in V041.wall)b.condition=Math.Max(0,b.condition-(b.stone?1:2));
            if(V041.wall.Exists(b=>b.condition==0))Reconnect041();
        }
    }
}
