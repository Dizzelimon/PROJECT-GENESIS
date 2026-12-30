using Genesis;
using System;
using System.Linq;

partial class Program
{
    static void ClaimTests()
    {
        var world = Village.Found(7841, 20);
        world.food = 1;
        foreach (var p in world.people)
        {
            p.hunger = 900;
            p.thirst = 0;
        }
        var s = new Life(world, text, names);
        s.Tick();
        Check(s.MealsReserved == 1 && world.people.Count(p => p.goal == ActionKind.Eat) == 1, "one portion, one owner");
        Audit(s);
        var original = Start(7841);
        var worker = original.w.people[0];
        worker.goal = ActionKind.Forge;
        worker.remaining = 30;
        worker.target = worker.at;
        worker.thirst = 1100;
        var sim = new Life(Save.Decode(Save.Encode(original.w)), text, names);
        sim.Tick();
        Check(sim.w.people[0].goal == ActionKind.Drink && sim.w.ledger.toolsMade == 0 && sim.w.wood == 8 &&
            sim.w.stone == 5 && sim.ReservationsValid, "emergency returns materials");
        var bad = Start(7841);
        var lost = bad.w.people[1];
        lost.goal = ActionKind.Harvest;
        lost.target = lost.at;
        lost.subject = 9999;
        lost.remaining = 1;
        var fixedState = new Life(Save.Decode(Save.Encode(bad.w)), text, names);
        Check(fixedState.w.people[1].goal == ActionKind.Decide && fixedState.WorkClaims == 0, "missing target");
        var a = Start(3559);
        var b = Start(3559);
        for (int i = 0; i < 5000; i++)
        {
            a.Tick();
            b.Tick();
            if (i % 20 != 0)
                continue;
            b.w.camera.x = i * 154.75;
            b.atlas.Sample(i, -i);
            b.w.StockLines(text);
            b.w.VillageSummary(text);
            b.w.people[0].SkillSummary(text);
        }
        b.w.camera.x = a.w.camera.x;
        Check(Save.Encode(a.w).SequenceEqual(Save.Encode(b.w)), "observer changes simulation");
        Console.WriteLine("PASS last portion, emergency interruption, invalid target and observer independence");
    }
}
