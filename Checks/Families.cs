using System;
using System.Linq;
using Genesis;

partial class Program
{
    static void FamilyTest()
    {
        var life = Start(7841, 28);
        var w = life.w;
        Check(w.people.All(p => p.motherId == 0 && p.fatherId == 0), "unrelated founders");
        var mom = w.people[0];
        var dad = w.people[1];
        mom.female = true;
        dad.female = false;
        mom.birth = dad.birth = -25 * 12;
        mom.bonds.Add(new Bond { id = dad.id, affinity = 100 });
        dad.bonds.Add(new Bond { id = mom.id, affinity = 100 });
        for (int i = 0; i < 48 && mom.childIds.Count == 0; i++)
            Run(life, 1440);
        Check(mom.partnerId == dad.id && dad.partnerId == mom.id && mom.childIds.Count > 0, "family formed");
        var c = w.Citizen(mom.childIds[0]);
        Check(c.motherId == mom.id && c.fatherId == dad.id && w.Related(c, dad) && w.Related(mom, c), "parents");
        Check(!w.Related(dad, mom) && c.guardianId == mom.id, "kinship");
        var line = new World();
        foreach (var p in new[] {new Person{id=1},new Person{id=2,motherId=1},new Person{id=3,motherId=1},
            new Person{id=4,fatherId=2},new Person{id=5,motherId=3},new Person{id=6,motherId=5}})
            line.people.Add(p);
        Check(line.Related(line.Citizen(4), line.Citizen(5)) && line.Related(line.Citizen(6), line.Citizen(1)), "cousins and ancestors");
        mom.health = 0;
        mom.hunger = 1700;
        Run(life, 10);
        Check(mom.dead && mom.home == 0 && mom.heirId == c.id && c.heirlooms == 1 && dad.partnerId == 0 &&
            c.guardianId == dad.id && mom.memories.Any(e => e.kind == "Died"), "death and guardianship");
        var copy = Save.Decode(Save.Encode(w));
        Check(copy.Citizen(mom.id).dead && copy.Citizen(c.id).guardianId == dad.id, "family round trip");
        Console.WriteLine("PASS family, close kin, birth, guardianship, inheritance and death archive");
    }
}
