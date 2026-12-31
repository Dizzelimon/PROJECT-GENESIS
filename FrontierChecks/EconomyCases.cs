using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void Economy()
    {
        var s = Winter();
        s.Spend("c/2", "money", 10000);
        Order(s, "Transfer", "c/1", "c/2", "", "food", 2);
        Hours(s);
        Check(s.w.frontier03.orders.Single().result == "no_stock" && s.w.food == 12, "insolvent");
        s = Winter();
        var held = s.Person03(5);
        held.goal = ActionKind.Eat;
        held.target = held.at;
        held.remaining = 300;
        s = Resume(s);
        Check(s.Free03("c/1", "food") == 11, "meal booking");
        Order(s, "Transfer", "c/1", "c/2", "", "food", 12);
        Hours(s);
        Check(s.w.frontier03.orders.Single().result == "no_stock" && s.w.food == 12, "last reserved portion");
        s = Winter();
        Order(s, "Tax", "s/2", "", "c/2", "money", 250);
        Hours(s);
        Check(s.Free03("s/2", "money") == 0, "tax delayed");
        Hours(s, 16);
        Check(s.Free03("s/2", "money") == 250, "first levy");
        s = Load(Village.Found(7841, 20));
        Hours(s);
        var c = s.w.frontier03.cities[1];
        s.Spend(c.id, "grain", s.Free03(c.id, "grain"));
        Hours(s, 8);
        Check(!c.jobs.Exists(j => j.product == "flour" || j.product == "grain"), "no seed");
        Hours(s, 64);
        var f = s.w.frontier03;
        foreach (var item in new[] { "grain", "flour", "food", "plank", "cart", "clay", "pot", "fiber", "cloth", "ore", "metal", "tools" })
            Check(f.accounts.Any(b => b.item == item && b.made > 0), "output " + item);
        Check(f.accounts.Where(b => b.item == "money").Sum(b => b.stock - b.opening) == 0, "money conservation");
        var bad = f.accounts.First(b => b.owner == "c/2" && b.item == "wood");
        bad.stock++;
        Check(s.Audit03().Contains("c/2/wood"), "first discrepancy");
    }
}
