using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void WarPolitics(Life s, Exchange03 e)
    {
        Politics(s, e);
        long id = e.nextSignal++;
        e.politics.Add(new Signal03 { id = id, chain = id, minute = s.w.minute, kind = "Treaty", actor = "s/1", target = "s/2", place = "w/1", key = "war" });
    }
    static Life Muster(int n)
    {
        var s = Winter();
        s.story = WarPolitics;
        s.w.exchange03.politics.Clear();
        WarPolitics(s, s.w.exchange03);
        Order(s, "Mobilize", "s/1", "s/2", "c/1", "w/1", n);
        Order(s, "Mobilize", "s/1", "s/2", "c/1", "w/1", n);
        Hours(s, 2);
        var f = s.w.frontier03;
        Check(f.orders[0].result == "garrison" && f.orders[1].result == "stale" && f.trips.Single().party.Count == n, "muster");
        return s;
    }
    static void Warfare(bool verbose)
    {
        var s = Muster(8);
        var f = s.w.frontier03;
        Order(s, "Campaign", "s/1", "c/2", "c/1", "w/1", 8);
        Order(s, "Ceasefire", "s/1", "s/2", "", "w/1", s.w.minute + 60);
        Hours(s);
        Check(f.orders.Last().result == "truce" && f.orders.Last().status == "Rejected" &&
            f.trips.Count == 0 && s.w.food == 12 && f.battles.Count == 0, "priority");
        s = Muster(8);
        f = s.w.frontier03;
        Order(s, "Campaign", "s/1", "c/2", "c/1", "w/1", 8);
        Hours(s, 5);
        Check(f.trips.Single().phase == "siege", "siege");
        var peaceful = Resume(s);
        Order(peaceful, "Ceasefire", "s/2", "s/1", "", "w/1", peaceful.w.minute);
        Hours(peaceful, 6);
        Check(peaceful.w.frontier03.battles.Count == 0 && !peaceful.w.frontier03.trips.Any(), "stop before combat");
        var starved = Resume(s);
        var army = starved.w.frontier03.trips.Single();
        int ration = army.rations;
        var damage = Order(starved, "Incident", "", army.Account, "c/2", "loss", ration);
        damage.chain = army.chain;
        damage.cause = army.cause;
        Hours(starved);
        Check(army.reason == "no_stock" && starved.w.frontier03.battles.Count == 0, "empty siege");
        if (verbose)
            Console.WriteLine($"w/1 campaign #{army.order} v/{army.id} men={army.party.Count} rations={ration}->0 {army.reason} minute={starved.w.minute}");
        Hours(starved, 5);
        Check(!starved.w.frontier03.trips.Any(), "retreat");
        Hours(s);
        var b = f.battles.Single();
        if (verbose)
            Console.WriteLine($"Battle #{b.id} attack={b.attack} defence={b.defence} {b.outcome}");
        Check(f.cities[1].occupation == "s/1" && f.cities[1].owner == "s/2", "capital");
        Order(s, "Return", "s/1", "", "c/1", "w/1", 0);
        Hours(s);
        Check(f.trips.Count == 1 && f.trips[0].step > 0, "return journey");
        Hours(s, 5);
        Check(f.trips.Count == 0 && f.orders.Last().amount == 8 && s.w.ledger.startFood == 12 &&
            f.journal.Count(x => x.reason == "demobilize" && x.count == 12) == 1, "demobilize once");
        s = Muster(1);
        Order(s, "Campaign", "s/1", "c/2", "c/1", "w/1", 1);
        Hours(s, 6);
        Check(s.w.frontier03.trips.Exists(q => q.type == "prison"), "captive");
        Order(s, "Ceasefire", "s/1", "s/2", "", "w/1", s.w.minute);
        Hours(s, 6);
        Check(!s.w.frontier03.trips.Any() && s.w.Citizen(3) != null, "prisoner release");
        s = Winter();
        Order(s, "Transfer", "c/1", "c/2", "", "food", 12);
        Hours(s, 2);
        Order(s, "Incident", "", "p/3", "c/1", "injury", 100);
        Hours(s, 3);
        Check(s.Person03(3).dead && s.w.frontier03.facts.Count(x => x.target == "p/3" && x.kind == "Death") == 1 &&
            s.w.frontier03.orders[0].status == "Cancelled" && s.Free03("c/2", "money") == 10000, "crew death");
        s = Resume(s);
        Order(s, "Transfer", "p/3", "c/1", "", "food", 1);
        Hours(s);
        Check(s.w.frontier03.orders.Last().result == "dead_actor", "dead actor");
    }
}
