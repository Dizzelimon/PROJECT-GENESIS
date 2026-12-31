using Genesis;
using System;
using System.Linq;
using System.IO;

namespace Genesis
{
    // Fixtures live outside the Unity package. The simulation has no special seed branches.
    public sealed partial class Life
    {
        public void EmptyStoreFixture(string city)
        {
            int n=Free03(city,"food");
            if(n>0)Post03(city,"","food",n,"fixture");
        }
        public void HoldMeal(Person p)
        {
            Release(p);p.target=p.at;p.goal=ActionKind.Eat;p.remaining=240;
            p.progressed041=w.minute;p.duration041=240;meals++;
        }
        public void DimFixture(Cell at)
        {
            foreach(var p in w.people)
            {
                Release(p);p.at=at;p.target=at;p.goal=ActionKind.Rest;p.remaining=180;
            }
        }
        public bool AccessibleFixture(Cell at)=>nav.Reachable(at);
    }
}
partial class Program
{
    static void Sight()
    {
        var s=Load(Village.Found(7841,20));Hour(s);
        var w=s.w;
        var at=w.houses.First(h=>h.kind==Structure.Home).Door;
        var far=w.houses.First(h=>h.at.Distance(at)>18).Door;
        var slot=Save.Encode(w);
        foreach(bool visible in new[]{true,false})
        {
            s=Load(Save.Decode(slot));w=s.w;s.DimFixture(visible?at:far);
            s.StartThreat04("fire","c/1",at,750);Hour(s);
            var order=s.Intervene04("rain",at,1000);Hour(s);
            var done=w.nature04.receipts.Single(d=>d.id==order);
            int count=w.beliefs04.accounts.Count(m=>m.direct && m.fact==done.last && m.topic=="rain");
            Check((count>0)==visible && done.status=="Completed","witness");
            Console.WriteLine($"witness={visible} direct={count} order={order} damage={w.nature04.damage}");
        }
    }

    static void Seams()
    {
        foreach(int sign in new[]{-1,1})
        {
            var s=Load(Village.Found(7841,20));Hour(s);
            s.w.weather.moisture=0;s.w.weather.kind=WeatherKind.Clear;s.w.weather.until=s.w.minute+1440;
            Threat04 fire=null;
            for(int i=1;i<200 && fire==null;i++)
            {
                var p=new Cell(sign*i*24-1,sign*31);
                if(Enumerable.Range(-2,6).All(j=>{var t=s.atlas.Read(p.Offset(j,0));return !t.Wet && t.cover!=Cover.Rock && t.cover!=Cover.Ore;}) &&
                    Dice.Hash(s.w.seed,s.w.minute,51)%4==0)fire=s.StartThreat04("fire","c/1",p,1000);
                if(i%10==0 && fire==null)Hour(s);
            }
            Check(fire!=null,"seam search");
            Hour(s);
            Check(fire.reached.Contains(fire.at.Offset(1,0)) && fire.reached.Distinct().Count()==fire.reached.Count,"seam crossing");
            var min=fire.at.Offset(-8,-8);var max=fire.at.Offset(8,8);
            var frame=s.NatureView04(min,max);
            var here=s.NatureView04(min,max,frame);
            Check(here.marks.All(q=>q.change=="same") && frame.marks.Count>0,"same");
            var away=s.NatureView04(new Cell(-2600490,8800000),new Cell(-2600390,8800100),frame);
            Check(frame.marks.Count==away.removed.Count,"deletion");
            var copy=Resume(s);Hour(s,12);Hour(copy,12);
            Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)),"seam replay");
            Console.WriteLine($"seam {fire.at} cells={fire.reached.Count} removed={away.removed.Count}");
        }
    }

    static void Replay()
    {
        var s=Load(Village.Found(-313,40));Hour(s);
        var w=s.w;var at=w.center.Offset(70,0);
        while(s.atlas.Read(at).Wet)at=at.Offset(1,0);
        var before=Save.Encode(w);
        var preview=s.PreviewNature04("raise",at,400,5);
        Check(preview.cells.Count>16 && s.PreviewNature04("plant",at,1001,99).cells.Count==0,"bounds");
        Check(before.SequenceEqual(Save.Encode(w)),"preview pure");
        w.nature04.radius=5;
        long id=s.Intervene04("raise",at,400);var x=w.exchange04.requests.Last();
        Hour(s);
        Check(w.nature04.receipts.Single(q=>q.id==id).status=="Accepted","accepted");
        w.exchange04.requests.Add(x);
        var copy=Resume(s);Hour(s,8);Hour(copy,8);
        Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)),"mid edit");
        var done=w.nature04.receipts.Single(q=>q.id==id);
        Check(done.status=="Completed" && w.nature04.power==1200-preview.price,"one payment");
        foreach(var u in done.cells)Check(!s.atlas.Read(u,s.edits).Wet,"unsupported water");
        w.nature04.radius=0;
        s.Intervene04("lower",at);s.Intervene04("plant",at);
        var patient=w.people[0];patient.health=65;
        s.Intervene04("heal",patient.at,500,"p/"+patient.id);Hour(s);
        Check(patient.health>65 && s.atlas.Read(at,s.edits).Tree,"healing and vegetation");
        Check(w.people.All(q=>q.dead || s.AccessibleFixture(q.at)),"stranded");
        Console.WriteLine($"receipt #{done.id} accepted #{done.accepted} completed #{done.last} cells={done.delivered} cost={done.price}");
    }
    static void Relief()
    {
        var s=Load(Village.Found(7841,20));Hour(s);
        var w=s.w;
        var x=Order(s,"Incident","c/2","c/1","relief",4);
        Hour(s);
        var t=w.frontier03.trips.Single(q=>q.order==x.id);
        int crew=t.party.First().id;
        Check(t.aid041 && t.Payer041=="c/2" && t.price==0 && t.escrow==t.amount*t.fee &&
            s.Person03(crew)==t.party.First() && s.Free03(t.Account,"food")==t.amount+t.rations,"aid contract");
        var checkpoint=Save.Encode(w);
        foreach(bool control in new[]{false,true})
        {
            s=Load(Save.Decode(checkpoint));w=s.w;
            if(control)w.frontier03.cities[0].occupation="s/9876";
            w.exchange03.commands.Add(x);
            var fees=new System.Collections.Generic.List<Entry03>();
            for(int i=0;i<40;i++)
            {
                Hour(s);
                fees.AddRange(w.frontier03.journal.Where(e=>e.minute==w.minute && e.from=="c/2" && e.to=="p/"+crew && e.reason=="haul"));
            }
            var order=w.frontier03.orders.Single(q=>q.id==x.id);
            Console.WriteLine($"fee check {fees.Count} total {fees.Sum(e=>e.count)} due {t.fee*order.amount}");
            Check(order.status==(control?"Cancelled":"Completed"),"control "+order.status+" "+order.result);
            Check(control?fees.Count==0:fees.Count==1 && fees[0].count==t.fee*order.amount,"one invoice");
            Console.WriteLine($"aid {t.Account} courier={crew} payer={t.Payer041} controlChanged={control} result={order.result} haul={fees.Sum(e=>e.count)}");
        }
        var depot=Load(Village.Found(7841,20));Hour(depot);
        var store=depot.w.Find(Structure.Depot);
        foreach(var p in depot.w.people.Take(2))
        {
            depot.HoldMeal(p);
        }
        depot.EmptyStoreFixture("c/1");
        Check(depot.w.food==depot.MealsReserved && depot.MealsReserved>=2,"reserve");
        depot.w.weather.kind=WeatherKind.Clear;depot.w.weather.until=depot.w.minute+240;
        depot.w.weather.moisture=0;
        depot.StartThreat04("fire","c/1",store.at,1000);
        Hour(depot,2);
        Check(depot.MealsReserved>=2 && depot.w.food>=depot.MealsReserved,"reserved stock lost");
        Console.WriteLine($"burning depot #{store.id} held={depot.MealsReserved} stock={depot.w.food}");
    }

    static void Sweep()
    {
        foreach(string kind in new[]{"quake","flood","drought","eruption","illness","frost","fire"})
        {
            var s=Load(Village.Found(7841,20));Hour(s);
            var w=s.w;w.nature04.runoff=30;w.weather.moisture=3;
            var b=w.Find(Structure.Depot);
            var h=s.StartThreat04(kind,"c/1",b.at,1000);
            Hour(s,2);
            var resumed=Resume(s);
            int n=kind=="frost"?175:60;
            Hour(s,n);Hour(resumed,n);
            Check(h.end>0 && Save.Encode(w).SequenceEqual(Save.Encode(resumed.w)),"replay "+kind);
            Check(w.nature04.herds.All(q=>q.initial+q.births-q.deaths==q.animals),"herd balance");
            Console.WriteLine($"{kind} start={h.began} end={h.end} damage={w.nature04.damage} restored={w.nature04.restored} wild={w.nature04.wild}");
        }
        var travel=Load(Village.Found(7841,20));Hour(travel);
        var order=Order(travel,"Incident","c/2","c/1","relief",4);Hour(travel);
        var cart=travel.w.frontier03.trips.Single(t=>t.order==order.id);
        var messenger=cart.party.First();
        cart.due=1500;
        messenger.birth=1-(64+(int)(Dice.Hash(travel.w.seed,messenger.id,620)%23))*travel.w.daysPerYear;
        Hour(travel,15);
        Check(!messenger.dead && cart.party.Contains(messenger),"alive at 23h");
        var checkpoint=Resume(travel);
        Hour(travel,12);Hour(checkpoint,12);
        Check(messenger.dead && messenger.home==0 && !cart.party.Contains(messenger) &&
            travel.w.frontier03.deceased.Count(id=>id==messenger.id)==1 &&
            Save.Encode(travel.w).SequenceEqual(Save.Encode(checkpoint.w)),"death in transit");
        Console.WriteLine($"passenger p/{messenger.id} death={messenger.deathDay} cause={messenger.cause} ship={cart.Account}");
        var a=Load(Village.Found(2027,20));Hour(a);
        a.EmptyStoreFixture("c/2");
        var cmd=Order(a,"Incident","c/2","c/1","relief",100000);
        Hour(a);
        Check(a.w.frontier03.orders.Single(q=>q.id==cmd.id).status=="Rejected","empty");
        Relief();
        foreach(int seed in new[]{3559,-313,7841,-721,2027})
        {
            var calm=Load(Village.Found(seed,20));Hour(calm,288);
            Console.WriteLine($"natural {seed} days=12 region={calm.w.nature04.hazards.Count} home={calm.w.nature04.hazards.Count(q=>q.town=="c/1")}");
        }
    }
}
