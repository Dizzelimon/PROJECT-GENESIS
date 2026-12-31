using Genesis;
using System;
using System.Linq;
using System.Collections.Generic;

namespace Genesis
{
    // Test harness only. Use the same scoring and ballot journal as a live hearing.
    public sealed partial class StoryDirector03
    {
        public string Ballot(int id)
        {
            var arc = new Thread03 { lead = P(id), family = "fixture", town = "c/1" };
            return Decide(arc,arc.lead,new Option03 { key="share",label="помочь",goal=35 },
                new Option03 { key="wait",label="ждать",goal=35 }).key;
        }
    }

    public sealed partial class Life
    {
        public Action<World,Exchange03> District;
        partial void FrontierHour03(Exchange03 exchange) => District?.Invoke(w,exchange);
    }
}

static partial class Program
{
    static void Lineage()
    {
        var sim = Load(Village.Found(7841,28));
        var w = sim.w;
        var a = sim.Beliefs04;
        Hours(sim,1);
        Check(w.people.All(p => a.Profile(p.id).look == Models.Look(p)),"founder look");
        int founder = w.people[0].id;
        Check(a.Follow(founder,true),"follow");
        Hours(sim,24*w.daysPerYear*5);
        var kids = w.people.Where(p=>p.motherId>0 && p.fatherId>0).ToArray();
        Check(kids.Length>0,"children");
        var child = kids.First();
        var tree = a.Tree(child.id,0).Single();
        Check(tree.more && tree.mother==child.motherId && tree.father==child.fatherId,"depth");
        var before = Save.Encode(w);
        var old = a.History(420);
        Check(old != null && a.History(0)==null && old.rows.Any(e=>!e.located),"unknown location");
        old.rows[0].text = "changed";
        a.Profile(founder).eyes = -1;
        a.Tree(founder);
        a.CultureMap();
        a.Biography(founder);
        a.Era(420);
        Check(before.SequenceEqual(Save.Encode(w)),"mutating query");
        int linked = kids.Count(p=>a.Profile(p.id).hair==a.Profile(p.motherId).hair || a.Profile(p.id).hair==a.Profile(p.fatherId).hair);
        Check(linked*2>kids.Length,"heredity");
        foreach (var group in kids.GroupBy(c=>c.motherId))
            Check(group.Select(c=>a.Profile(c.id)).Select(q=>(q.hair,q.eyes,q.face,q.build,q.height,q.skin)).Distinct().Count()==group.Count(),"clones");
        child.guardianId = child.id;
        child.childIds.Add(9999999);
        Check(a.Tree(child.id,12).Any(r=>r.missing),"missing relative");
        Console.WriteLine($"PASS lineage children={kids.Length} inheritedHair={linked}, safe queries, missing and cyclic links");
        foreach (var path in new[]{"Checks/Fixtures/seed7841-v1.b64","StoryChecks/Fixtures/seed7841-v2.b64"})
        {
            var migrated = Load(Save.Decode(Convert.FromBase64String(System.IO.File.ReadAllText(path))));
            Hours(migrated,1);
            Check(migrated.w.beliefs04.profiles.Count==20,"migration");
        }
    }

    static void Ash()
    {
        var w = Village.Found(7841,20);
        int[] ids = w.people.Where(p=>p.Adult(w.Day)).Take(6).Select(p=>p.id).ToArray();
        string P(int id) => "p/"+id;
        var start = Save.Encode(w);
        int stock = 12;
        bool closed = false;
        void Markets(World u,Exchange03 e)
        {
            void Add(string kind,string actor,string place,string key,int amount,string target = "") =>
                e.results.Add(new Signal03 { id=e.nextSignal++,minute=u.minute,kind=kind,actor=actor,place=place,key=key,amount=amount,target=target });
            Add("City","c/1","c/1","Брод",19);
            Add("City","c/2","c/2","Склон",1);
            Add("Citizen",P(ids.Last()),"c/2","resident",30);
            Add("Stock","c/1","c/1","food",24);
            Add("Stock","c/2","c/2","food",stock);
            Add("Route","r/1","c/1",closed?"closed":"open",60,"c/2");
        }
        Life Restore(byte[] bytes)
        {
            var result = Load(Save.Decode(bytes));
            result.District = Markets;
            return result;
        }
        void Send(Life l, Note04 note)
        {
            l.NatureTest = (u,e) => {
                if (note.id == 0) note.id=e.nextId++;
                if (note.minute==0) note.minute=u.minute;
                e.facts.Add(note);
            };
            Hours(l,1);
            l.NatureTest = null;
        }
        var sim = Restore(start);
        Hours(sim,1);
        var d = sim.w.beliefs04;
        var first = d.profiles.Find(x=>x.id==ids[0]);
        first.values = 50;
        first.sceptic = 12;
        d.profiles.Find(x=>x.id==ids[1]).values = 22;
        var fire = new Note04 { kind="Hazard",actor="hazard/1",key="fire",amount=800,city="c/1",
            x=w.center.x,z=w.center.z,people=ids.Take(2).Select(P).ToList() };
        Send(sim,fire);
        Check(d.accounts.Count(a=>a.fact==fire.id)==2,"private origin");
        var after = Save.Encode(sim.w);
        var test = Restore(after);
        Check(test.Beliefs04.Tell(ids[0],ids[2],fire.id) && test.Beliefs04.Tell(ids[1],ids[3],fire.id),"relay");
        Check(test.Beliefs04.Knowledge(ids[2])[0]!=test.Beliefs04.Knowledge(ids[3])[0],"different stories");
        Check(test.Beliefs04.Tell(ids[1],ids[4],fire.id,true,true) &&
              test.Beliefs04.Knowledge(ids[4])[0].Contains("скрыт") &&
              test.Beliefs04.Tell(ids[0],ids[4],fire.id) && !test.Beliefs04.Knowledge(ids[4])[0].Contains("моя заслуга"),"lie and correction");
        Check(test.Beliefs04.Knowledge(ids[5]).Length==0,"leak");
        Send(test,fire);
        Check(test.w.beliefs04.causes.Count==1,"repeat");
        string Variant(bool requested,bool witnessed,bool success)
        {
            var l = Restore(after);
            var e = l.w.exchange04;
            var rain = new Note04 { kind="Intervention",actor="player",key="rain",id=e.nextId++,minute=l.w.minute,
                cause=fire.id,x=fire.x,z=fire.z,amount=800,city="c/1" };
            if (requested)
            {
                e.requests.Add(rain);
                Check(l.Beliefs04.TrackRain(rain),"track");
            }
            l = Restore(Save.Encode(l.w));
            Send(l,new Note04 {kind="Accepted",order=rain.id});
            l = Restore(Save.Encode(l.w));
            var final = new Note04 {kind=success?"Completed":"Rejected",order=rain.id,city="c/1",key=success?"success":"blocked",
                amount=success?20:0,cause=fire.id,people=witnessed?ids.Take(3).Select(P).ToList():new List<string>()};
            Send(l,final);
            int count = l.w.beliefs04.accounts.Count(a=>a.topic=="rain");
            Check(count==(requested && witnessed && success?2:0) && l.w.beliefs04.faiths.Count==0,"rain evidence");
            string pick = l.Stories03.Ballot(ids[0]);
            Console.WriteLine($"FIXTURE fire #{fire.id} -> order #{rain.id} -> #{final.id} requested={requested} seen={count} success={success} voter={P(ids[0])} {pick}");
            return pick;
        }
        var weather = Variant(false,true,true);
        Check(weather==Variant(true,false,true) && weather==Variant(true,true,false),"unseen or failed intervention");
        Check(weather!=Variant(true,true,true),"experience did not change vote");

        foreach (var condition in new[]{"open","blocked","no_stock"})
        {
            closed = condition=="blocked";
            stock = condition=="no_stock"?0:12;
            var l = Restore(after);
            var p=l.w.Citizen(ids[0]);
            p.bonds.Add(new Bond { id=ids[1],affinity=90 });
            Send(l,new Note04 { kind="Loss",actor="hazard/1",key="home",city="c/1",amount=1,cause=fire.id,people=new List<string>{P(ids[0])} });
            Hours(l,48-l.w.Hour);
            var petition = l.w.exchange04.requests.Single(x=>x.kind=="Petition");
            l=Restore(Save.Encode(l.w));
            Send(l,new Note04 { kind="Accepted",order=petition.id });
            l=Restore(Save.Encode(l.w));
            bool ok = !closed && stock>0;
            if (ok) stock--;
            var receipt = new Note04 { kind=ok?"Completed":"Rejected",key=ok?"success":condition,order=petition.id,
                cause=petition.cause,amount=ok?1:0 };
            Send(l,receipt);
            Send(l,receipt);
            Check(l.Beliefs04.Profile(ids[0]).stage==(ok?3:-1) && l.w.beliefs04.events.Count(x=>x.kind=="petition")==1,"receipt");
            Console.WriteLine($"FIXTURE {condition} loss #{petition.cause} petition #{petition.id} receipt #{receipt.id} stock={stock}");
        }
    }
}
