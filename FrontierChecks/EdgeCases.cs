using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void Edges()
    {
        var raid = Winter();
        var road = raid.w.frontier03.roads.Single();
        road.minutes = 47;
        raid.RoadStatus03(road.id, false, true, true, false);
        raid.w.frontier03.rng = 0;
        Order(raid, "Transfer", "c/1", "c/2", "", "food", 6);
        Hours(raid, 2);
        Check(raid.w.frontier03.facts.Any(x => x.kind == "TradeLost" && x.key == "raid") &&
            raid.Free03("c/2", "food") == 44, "raid on final step");
        var s = Load(Village.Found(7841, 20));
        Hours(s);
        var f = s.w.frontier03;
        var link = s.RouteTest("c/1", "c/2");
        s.RoadStatus03(link.id, true, false, false, false);
        var other = s.RouteTest("c/1", "c/2");
        Check(other != null && link != other, "alternate route");
        var a = f.cities.Skip(1).First(c => c.beds > c.locals.Count);
        var b = f.cities.Skip(1).First(c => c != a && c.beds >= c.locals.Count + 2);
        var parent = a.locals.First(p => !a.jobs.Exists(j => j.worker == p.id));
        var child = s.ChildTest(a, parent);
        s.MoveTest(a, b, 2);
        var trip = f.trips.Single(t => t.type == "move");
        Check(trip.party.Contains(parent) && trip.party.Contains(child), "guardian travels");
        Hours(s, 48);
        Check(b.locals.Contains(parent) && b.locals.Contains(child) && child.guardianId == parent.id &&
            parent.childIds.Contains(child.id), "family at destination");
        s = Winter();
        var e = s.w.exchange03;
        var old = Order(s, "Transfer", "c/1", "c/2", "", "food", 1);
        old.minute -= 120;
        Order(s, "Transfer", "c/1", "c/2", "", "money", long.MaxValue);
        Order(s, "Transfer", "c/01", "c/2", "", "food", 1);
        Order(s, "Tax", "s/2", "", "c/1", "money", 1);
        e.politics.Add(new Signal03 { id = e.nextSignal++, kind = "UnknownFact" });
        Hours(s);
        Check(s.w.frontier03.orders.Select(x => x.result).SequenceEqual(
            new[] { "stale", "no_stock", "no_access", "no_access" }) && s.w.frontier03.diagnostics.Count == 1, "bad commands");
        var money = Order(s, "Transfer", "c/1", "p/4", "", "money", 120);
        Hours(s);
        s = Resume(s);
        s.w.exchange03.commands.Add(money);
        Hours(s);
        Check(s.Free03("p/4", "money") == 120 && !s.w.exchange03.results.Any(q => q.order == money.id), "final duplicate");
        s = Winter();
        Order(s, "Incident", "s/1", "p/3", "c/1", "arrest", 1);
        Hours(s);
        Check(s.w.frontier03.trips.Single().type == "prison", "arrest");
        Order(s, "Incident", "s/1", "p/3", "c/1", "release", 1);
        Hours(s);
        Check(s.w.Citizen(3) != null && s.w.frontier03.orders.Last().status == "Completed", "release");
        s = Muster(2);
        Order(s, "Ceasefire", "s/1", "s/2", "", "w/1", s.w.minute + 180);
        Order(s, "Campaign", "s/1", "c/2", "c/1", "w/1", 2);
        Hours(s);
        s = Resume(s);
        Hours(s, 6);
        Check(s.w.frontier03.orders.Single(q => q.kind == "Ceasefire").status == "Completed" &&
            s.w.frontier03.orders.Single(q => q.kind == "Campaign").status == "Cancelled" &&
            !s.w.frontier03.trips.Any(), "deferred truce");
        Order(s, "Transfer", "c/1", "c/2", "", "food", 1);
        Hours(s);
        Check(s.w.frontier03.orders.Last().status == "Accepted", "peace reopens trade");
    }
}
