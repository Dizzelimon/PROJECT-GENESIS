using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public sealed class NatureMark04
    {
        public string id, kind, phase, change, key;
        public Cell at, target;
        public int amount, snow, ash, water, burn, damage, moisture, fuel;
        internal bool Same(NatureMark04 m)=>at.Equals(m.at) && target.Equals(m.target) && phase==m.phase &&
            key==m.key && kind==m.kind && amount==m.amount && snow==m.snow && ash==m.ash && water==m.water &&
            burn==m.burn && damage==m.damage && moisture==m.moisture && fuel==m.fuel;
    }
    public sealed class View04
    {
        public int minute, revision;
        public List<NatureMark04> marks=new List<NatureMark04>();
        public List<string> removed=new List<string>();
    }
    public sealed partial class Life
    {
        public string Forecast04(string town)
        {
            var h=N04.hazards.FindLast(x=>x.town==town && x.end==0);
            if(h==null)return N04.dry>15?"Сухо · повышен риск пожара":N04.runoff>6?"Вода прибывает":"Угроз не замечено";
            string name=h.kind switch{"fire"=>"Пожар","flood"=>"Паводок","drought"=>"Засуха","frost"=>"Мороз",
                "quake"=>"Землетрясение","eruption"=>"Извержение",_=>"Недомогание"};
            return name+" · "+(h.phase=="warning"?"предупреждение":h.phase=="recovery"?"спад":"сила "+h.strength)+
                " · оценка до "+(h.due+60*Math.Max(0,Duration04(h)-h.age))+" мин";
        }
        public View04 NatureView04(Cell min,Cell max,View04 previous=null)
        {
            var f=new View04{revision=N04.revision,minute=w.minute};
            var old=previous?.marks.ToDictionary(m=>m.id)??new Dictionary<string,NatureMark04>();
            void Add(NatureMark04 m)
            {
                if(m.at.x<min.x || m.at.z<min.z || m.at.x>max.x || m.at.z>max.z)return;
                m.change=old.TryGetValue(m.id,out var before)?(m.Same(before)?"same":"changed"):"new";
                f.marks.Add(m);old.Remove(m.id);
            }
            foreach(var h in N04.hazards.Where(x=>x.end==0))
            {
                Add(new NatureMark04{id=h.Key,at=h.at,kind="hazard",key=h.kind,amount=h.strength,phase=h.phase});
                foreach(var u in h.front)Add(new NatureMark04{id=h.Key+"/"+u.x+"/"+u.z,kind="front",at=u,key=h.kind,phase=h.phase,amount=h.strength});
            }
            foreach(var g in N04.land)Add(new NatureMark04{id="land/"+g.at.x+"/"+g.at.z,at=g.at,kind="land",burn=g.burn,
                water=g.water,ash=g.ash,damage=g.damage,snow=g.snow,amount=g.soil,moisture=g.moisture,fuel=g.fuel});
            foreach(var r in N04.ruins.Where(x=>x.restored==0))
                Add(new NatureMark04{id=r.Key,kind="ruin",at=r.at,key=r.type,phase=r.work>0?"repair":"ruin",amount=r.work});
            foreach(var x in N04.displaced.Where(y=>y.returned==0))
                Add(new NatureMark04{id="evac/"+x.person,kind="evacuation",at=w.HouseById(x.home)?.Door??x.at,target=x.at,amount=x.person});
            foreach(var z in N04.herds.Where(y=>y.animals>0))
                Add(new NatureMark04{id="herd/"+z.id,kind="herd",at=z.at,amount=z.animals});
            f.removed.AddRange(old.Keys.OrderBy(x=>x,StringComparer.Ordinal));
            return f;
        }
    }
}
