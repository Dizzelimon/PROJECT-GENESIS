using Genesis;
using System;
using System.Linq;
using System.Collections.Generic;

static partial class Program
{
    static partial void States(string mode)
    {
        if (mode == "quick" || mode == "winter")
        {
            Succession();
            Negotiations();
            Campaign(mode == "winter");
        }
        Analytics(mode);
    }
    static partial void Analytics(string mode);
    static void Capitals(World w, Exchange03 e)
    {
        Markets(w, true);
        e.results.First(m => m.kind == "City").participants.Remove("p/5");
        e.results.First(m => m.kind == "Stock").amount = 64;
    }
    static void Succession()
    {
        var w = Fixture();
        var l = Load(w, Capitals);
        Hours(l, 1);
        var s = w.story03.states[0];
        Check(s.ruler == "p/1", "fixture ruler " + s.ruler);
        s.law = "crown";
        foreach (int i in new[] { 3, 4, 5 })
            w.Citizen(1).childIds.Add(i);
        var youngest = w.story03.voices.Find(x => x.id == "p/5");
        youngest.age = 10;
        l.Feed03 = (u, e) =>
        {
            Capitals(u, e);
            foreach (var key in new[] { "p/1", "p/3", "p/4" })
                Fact(u, "Death", "", "c/1", "old_age", 0, key);
        };
        Hours(l, 1);
        Check(s.ruler == "p/5" && s.regent != "" && s.regent != "p/5", "minor heir");
        int count = w.story03.reigns.Count;
        l.Feed03 = Capitals;
        Hours(l, 1);
        Check(count == w.story03.reigns.Count, "double inheritance");
        youngest.age = 16;
        Hours(l, 1);
        Check(s.ruler == "p/5" && s.regent == "" && w.story03.reigns.Count == count + 1, "end regency");
        Check(w.story03.reigns.Count(r => r.state == s.id && r.end < 0) == 1, "overlapping reigns");
        Console.WriteLine("PASS simultaneous deaths, single succession, regency and maturity");
    }
    static Life TwoTowns()
    {
        var l = Load(Fixture(), Capitals);
        Hours(l, 1);
        return l;
    }
    static void Negotiations()
    {
        var l = TwoTowns();
        var d = l.w.story03.relations.Single();
        d.due = l.w.minute;
        d.treaty = "alliance";
        d.trust = -70;
        Hours(l, 1);
        Check(d.treaty == "", "alliance dissolution");
        d.trust = 75;
        d.due = l.w.minute;
        Hours(l, 1);
        Check(d.phase == "talks", "delegation");
        l.Feed03 = (u, e) =>
        {
            Capitals(u, e);
            Fact(u, "Citizen", "p/1", "c/1", "captive", 32);
        };
        Hours(l, 2);
        Check(l.w.story03.states[0].ruler != "p/1" && d.treaty == "" &&
            l.w.story03.pages.Any(p => p.kind == "stale"), "ruler changed");
        Check(!l.w.exchange03.commands.Any(m => m.kind == "Campaign"), "captive at war");
        var union = TwoTowns();
        d = union.w.story03.relations.Single();
        d.treaty = "alliance";
        d.trust = 92;
        d.due = union.w.minute;
        union.w.story03.states[1].legitimacy = 300;
        Hours(union, 1);
        Check(union.w.exchange03.politics.Count(x => x.kind == "State") == 1, "federation");
        union.w.story03.towns[1].tension = 100;
        Hours(union, 16);
        Check(union.w.exchange03.politics.Count(x => x.kind == "State") == 2, "secession");
        Console.WriteLine("PASS alliance collapse, cancelled negotiations, captive authority, federation and secession");
    }
    static void Campaign(bool verbose)
    {
        foreach (var outcome in new[] { "march", "cancel", "starve", "occupy" })
        {
            var l = TwoTowns();
            var d = l.w.story03.relations.Single();
            d.due = l.w.minute;
            d.trust = -85;
            d.grudge = 80;
            d.grievance = "Утрачена переправа.";
            Hours(l, 3);
            Check(d.treaty == "war" && d.phase == "levy", "war after talks");
            var levy = l.w.exchange03.commands.Single(x => x.kind == "Mobilize");
            Check(levy.amount > 0 && levy.key == d.war && levy.place == "c/1", "mobilization");
            void Reply(World w, string kind, long order)
            {
                var response = Fact(w, kind, "s/1", "c/1", kind == "Rejected" ? "no_stock" : "ready", 2);
                response.order = response.cause = order;
            }
            l = Load(Save.Decode(Save.Encode(l.w)), (w, e) =>
            {
                Capitals(w, e);
                Reply(w, "Accepted", levy.id);
            });
            Hours(l, 1);
            d = l.w.story03.relations.Single();
            Check(d.phase == "levy" && !l.w.exchange03.commands.Any(m => m.kind == "Campaign"), "premature campaign");
            l.Feed03 = (w, e) =>
            {
                Capitals(w, e);
                Reply(w, outcome == "starve" ? "Rejected" : "Completed", levy.id);
                if (outcome == "cancel") Fact(w, "Citizen", "p/1", "c/1", "captive", 38);
            };
            Hours(l, 1);
            if (outcome == "march" || outcome == "occupy")
            {
                var order = l.w.exchange03.commands.Single(m => m.kind == "Campaign");
                Check(order.amount == 2 && order.target == "c/2", "troop cap");
                l.Feed03 = (w, e) =>
                {
                    Capitals(w, e);
                    Reply(w, "Completed", order.id);
                    Fact(w, "Battle", "s/1", "c/2", d.war, 1);
                    if (outcome == "occupy") Fact(w, "Occupied", "s/1", "c/2", d.war);
                };
                Hours(l, 1);
                Check(l.w.story03.towns[1].owner == "s/2", "occupation is not a treaty");
                d.fatigue = 82;
                l.Feed03 = (w, e) =>
                {
                    Capitals(w, e);
                    if (outcome == "occupy") e.results.Last(m => m.kind == "City").target = "s/1";
                };
                Hours(l, 1);
            }
            var bus = l.w.exchange03;
            Check(d.treaty == "truce" && bus.commands.Count(m => m.kind == "Ceasefire") == 1 &&
                bus.commands.Count(m => m.kind == "Return") == 2 && !bus.commands.Any(m => m.kind == "Campaign"), "stop before attack");
            Check(l.w.story03.towns[1].owner == (outcome == "occupy" ? "s/1" : "s/2"), "peace borders");
            l.Feed03 = (w, e) => { Capitals(w, e); Reply(w, "Completed", levy.id); };
            Hours(l, 1);
            Check(!l.w.exchange03.commands.Any(x => x.kind == "Campaign"), "late answer");
            if (verbose) Console.WriteLine($"PASS controlled {d.war} {outcome}, truce until {d.until}");
        }
        Console.WriteLine("PASS forced diplomacy paths, mobilization, supply refusal, occupation, settlement, ceasefire priority");
    }
}
