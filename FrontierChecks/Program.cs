using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

namespace Genesis
{
    public sealed partial class Life
    {
        public void Teach(City03 c, string field, int id, int n) => Study03(c, field, id, n);
        public int YieldTest(City03 c) => Yield03(c, crafts03.Single(x => x.item == "grain"));
        public void Spend(string c, string item, int n) => Post03(c, "", item, n, "fixture");
        public void MoveTest(City03 a, City03 b, int count = 1) => Relocate03(a, b, count);
        public Person ChildTest(City03 a, Person parent) => New03(a, 0, parent);
        public FrontierRoad03 RouteTest(string a, string b) => Route03(a, b);
        public Action<Life, Exchange03> story;
        partial void StoryHour03(Exchange03 exchange) => story?.Invoke(this, exchange);
        public void Seed03(string owner, string key, int n) => Account03(owner, key, n);
    }
}

partial class Program
{
    static readonly Words words = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static Life Load(World w) => new Life(w, words, new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), words));
    static Life Resume(Life s) => new Life(Save.Decode(Save.Encode(s.w)), words,
        new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), words))
    {
        story = s.story
    };
    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception(message);
    }
    static void Hours(Life s, int n = 1)
    {
        for (int i = 0; i < n; i++)
        {
            do
                s.AdvanceAge03();
            while (s.w.minute % 60 != 0);
            string err = s.Audit03();
            Check(err == "", err);
        }
    }

    static Signal03 Order(Life s, string kind, string actor, string target, string place, string key, long n)
    {
        var e = s.w.exchange03;
        long id = e.nextSignal++;
        var x = new Signal03
        {
            id = id,
            chain = id,
            minute = s.w.minute,
            kind = kind,
            actor = actor,
            target = target,
            place = place,
            key = key,
            amount = n
        };
        e.commands.Add(x);
        return x;
    }
    static void Politics(Life s, Exchange03 e)
    {
        for (int i = 1; i <= 2; i++)
        {
            var id = e.nextSignal++;
            e.politics.Add(new Signal03
            {
                id = id,
                chain = id,
                minute = s.w.minute,
                kind = "State",
                actor = "s/" + i,
                target = "p/" + i,
                place = "c/" + i,
                key = "crown",
                amount = 800,
                participants = { "c/" + i }
            });
        }
    }
    static Life Winter()
    {
        var w = Village.Found(7841, 20);
        for (int i = 0; i < 5; i++)
        {
            var h = w.houses[i];
            foreach (var q in w.people.Where(q => q.home == h.id))
                q.home = w.nextId;
            h.id = w.nextId++;
            w.people[i].id = i + 1;
        }
        foreach (var p in w.people)
        {
            p.birth = -300;
            p.target = p.at;
            p.goal = ActionKind.Rest;
            p.remaining = 950;
            p.hunger = p.thirst = p.fatigue = 0;
        }
        w.minute += 9 * World.TicksPerDay;
        w.weather.until = w.minute + 810;
        w.weather.kind = WeatherKind.Snow;
        w.weather.degrees = -3;
        var witness = w.Citizen(4);
        witness.at = witness.target = w.center.Offset(13, 0);
        w.Citizen(1).heirId = 5;
        w.Citizen(5).bonds.Add(new Bond { id = 3, affinity = -60 });
        w.animals.Clear();
        w.food = 12;
        var s = Load(w);
        var f = w.frontier03;
        var a = new City03 { id = "c/1", at = w.center, name = w.name };
        var b = new City03 { id = "c/2", at = w.center.Offset(40, 0), name = "Перевал", beds = 24 };
        f.cities.Add(a);
        f.cities.Add(b);
        foreach (var p in w.people.Where(p => p.id == 2 || p.id > 5 && p.id % 2 == 0).ToArray())
        {
            w.people.Remove(p);
            b.locals.Add(p);
            p.at = b.at;
            p.goal = ActionKind.Decide;
        }
        var road = new FrontierRoad03 { id = "r/1", a = a.id, b = b.id, minutes = 180, span = 4, bridge = true };
        for (int i = 0; i <= 40; i++)
            road.path.Add(a.at.Offset(i, 0));
        f.roads.Add(road);
        s.Seed03(b.id, "food", 40);
        foreach (var c in f.cities)
            s.Seed03(c.id, "money", 10000);
        s.story = Politics;
        Hours(s);
        return s;
    }

    static void WinterCases(bool verbose)
    {
        var s = Winter();
        var x = Order(s, "Transfer", "c/1", "c/2", "", "food", 12);
        Hours(s);
        var f = s.w.frontier03;
        Check(f.trips.Count == 1, f.orders.Single().result + " " + s.w.food + " " + s.Person03(3).goal);
        Check(f.trips.Single().party.Single().id == 3 && s.w.food == 0 && s.Free03("v/1", "food") == 12, "loading");
        int held = 10000 - s.Free03("c/2", "money");
        Check(held > 0, "escrow");
        Hours(s);
        var mid = Resume(s);
        Check(mid.w.frontier03.trips.Single().step == 60, "in transit");
        foreach (var sim in new[] { s, mid })
        {
            sim.w.exchange03.commands.Add(x);
            Hours(sim, 2);
            Check(sim.w.frontier03.orders.Single().amount == 12 && sim.Free03("c/2", "food") == 52 &&
                sim.Free03("c/2", "money") == 10000 - held && sim.w.frontier03.deliveries == 1, "one settlement");
        }
        Check(Save.Encode(s.w).SequenceEqual(Save.Encode(mid.w)), "reload");
        if (verbose)
            Console.WriteLine($"sale #{x.id} c/1=0 c/2=52 gross={held} fee={s.Free03("p/3", "money")}");
        foreach (bool closed in new[] { false, true })
        {
            s = Winter();
            x = Order(s, "Transfer", "c/1", "c/2", "", "food", 12);
            Hours(s, 2);
            s = Resume(s);
            s.w.exchange03.commands.Add(x);
            var loss = Order(s, "Incident", "", "c/1", "c/1", "loss", 12);
            loss.chain = x.id;
            loss.cause = s.w.frontier03.orders[0].accepted;
            Hours(s);
            f = s.w.frontier03;
            var lost = f.facts.Single(a => a.kind == "TradeLost");
            Check(lost.actor == "p/3" && lost.participants.Contains("p/4") && !lost.participants.Contains("p/5"), "witness");
            Check(lost.chain == x.id && lost.cause == loss.id && f.facts.Any(a => a.kind == "Shortage" && a.cause == lost.id) &&
                s.w.food == 0 && s.Free03("c/2", "food") == 40, "lost");
            s.RoadStatus03("r/1", false, false, !closed, false);
            var aid = Order(s, "Transfer", "c/2", "c/1", "", "food", 8);
            aid.chain = x.id;
            aid.cause = lost.id;
            Hours(s, 4);
            var answer = f.orders.Single(a => a.id == aid.id);
            Check(answer.status == (closed ? "Rejected" : "Completed") && s.w.food == (closed ? 0 : 8) &&
                s.Free03("c/2", "food") == (closed ? 40 : 32), "relief " + answer.result + " " + s.w.food + " " + s.Free03("c/2", "food") + " " + s.w.ledger.milk + " " + s.w.ledger.eaten);
            if (verbose)
                Console.WriteLine($"#{x.id} accepted #{f.orders[0].accepted} loss #{loss.id} TradeLost #{lost.id} Shortage #{f.facts.Single(a => a.cause == lost.id).id} relief #{aid.id} => #{answer.last} {answer.result} c/1={s.w.food} c/2={s.Free03("c/2", "food")}");
        }
        foreach (var mode in new[] { "break", "spoil", "theft", "owner", "capacity" })
        {
            s = Winter();
            f = s.w.frontier03;
            Order(s, "Transfer", "c/1", "c/2", "", "food", 12);
            Hours(s, 2);
            if (mode == "break")
                s.RoadStatus03("r/1", false, false, false, false);
            if (mode == "spoil")
                f.trips[0].expires = s.w.minute + 60;
            if (mode == "theft")
                Order(s, "Incident", "s/1", "v/1", "c/1", "theft", 4);
            if (mode == "owner")
                s.w.exchange03.politics[1].actor = "s/3";
            if (mode == "capacity")
                f.cities[1].store = 44;
            Hours(s, 5);
            int delivered = mode == "spoil" ? 9 : mode == "theft" ? 8 : mode == "capacity" ? 4 : 0;
            Check(f.orders[0].amount == delivered && s.Free03("c/2", "food") == 40 + delivered, mode);
            if (mode == "theft")
                Check(s.Free03("s/1", "food") == 4, "seizure");
        }
        s = Winter();
        Order(s, "Transfer", "c/1", "c/2", "", "food", 13);
        Order(s, "Typo", "", "", "", "", 1);
        Hours(s);
        Check(s.w.frontier03.orders.Select(r => r.result).SequenceEqual(new[] { "no_stock", "unknown_kind" }), "refusal");
    }

    static void Main(string[] args)
    {
        string mode = args.FirstOrDefault() ?? "fast";
        if (mode == "sweep")
        {
            Sweep();
            Console.WriteLine("PASS sweep");
            return;
        }
        Legacy();
        Views();
        if (mode == "replay")
        {
            Replay();
            return;
        }
        WinterCases(mode == "winter");
        Warfare(mode == "winter");
        if (mode != "winter")
        {
            Geography();
            Economy();
            Science();
            Edges();
            Prosperity();
        }
        Console.WriteLine("PASS " + mode);
    }
}
