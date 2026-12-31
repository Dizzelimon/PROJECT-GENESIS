using System;

namespace Genesis
{
    [Serializable]
    public sealed class Ledger
    {
        public bool ready;
        public int startFood, startWood, startStone, startGrain;
        public int cut, mined, harvested, sown, ground, baked, milk, eaten, spoiled, logsBurned;
        public int toolsMade, wear, construction, delivered, newSites, completed;
        public bool Balanced(World w)
        {
            int food = w.food, wood = w.wood, stone = w.stone, grain = w.grain;
            foreach (var p in w.people)
            {
                food += p.food;
                wood += p.wood;
                stone += p.stone;
                grain += p.grain;
            }
            return food == startFood + milk + 12 * baked - eaten - spoiled &&
                wood == startWood + cut - logsBurned - toolsMade * 2 - construction * 4 &&
                stone == startStone + mined - toolsMade * 2 - construction * 2 &&
                grain == startGrain + harvested - sown - 6 * ground &&
                w.flour == 6 * (ground - baked) && w.durability == toolsMade * 24 - wear &&
                Math.Min(Math.Min(food, wood), Math.Min(stone, grain)) >= 0 &&
                w.flour >= 0 && w.durability >= 0 && w.grain >= 0;
        }
    }

    public partial class World
    {
        public Ledger ledger = new Ledger();
        public int grain, flour, durability;
        public int Capacity => houses.FindAll(h => h.kind == Structure.Depot).Count * 360 + houses.FindAll(h=>h.kind==Structure.Granary && h.integrity041>0).Count * 180;
        public int FoodDays => food / Math.Max(1, 4 * Alive);
    }
    public partial class Person
    {
        public int grain;
        public bool hasTool;
        public int waitingUntil;
    }

    public sealed partial class Life
    {
        // Claims are reconstructed from active tasks. Stock leaves the ledger only
        // on successful completion. Cancelling a task releases its claim exactly once.
        int woodHeld, stoneHeld, grainHeld, flourHeld, toolsHeld;
        int Wood => w.wood - woodHeld;
        int Stone => w.stone - stoneHeld;
        int Grain => w.grain - grainHeld;
        int Flour => w.flour - flourHeld;
        int seedFloor, capacity;
        public bool ReservationsValid => Wood >= 0 && Stone >= 0 && Grain >= 0 && Flour >= 0 &&
            w.durability >= toolsHeld && w.food >= meals && Math.Min(meals, toolsHeld) >= 0 &&
            Math.Min(Math.Min(woodHeld, stoneHeld), Math.Min(grainHeld, flourHeld)) >= 0;
        void Inventory()
        {
            seedFloor = 2 * w.houses.FindAll(h => h.kind == Structure.Field).Count;
            capacity = w.Capacity;
            var l = w.ledger;
            if (l.ready)
                return;
            l.ready = true;
            w.grain = seedFloor;
            l.startGrain = w.grain;
            l.startWood = w.wood;
            l.startStone = w.stone;
            l.startFood = w.food;
            foreach (var p in w.people)
            {
                l.startFood += p.food;
                l.startWood += p.wood;
                l.startStone += p.stone;
            }
        }
        void Claim(Person p, int sign)
        {
            if (p.waitingUntil > 0)
                return;
            if (p.hasTool)
                toolsHeld += sign;
            switch (p.goal)
            {
                case ActionKind.Forge:
                    woodHeld += sign * 2;
                    stoneHeld += sign * 2;
                    break;
                case ActionKind.Build:
                    woodHeld += sign * 4;
                    stoneHeld += sign * 2;
                    break;
                case ActionKind.Plant:
                    grainHeld += sign;
                    break;
                case ActionKind.Mill:
                    grainHeld += sign * 6;
                    break;
                case ActionKind.Bake:
                    flourHeld += sign * 6;
                    break;
            }
        }
        // Legacy builders could reserve the same timber. Keep their place in the
        // queue without assigning resources twice, then time out and replan.
        bool Waiting(Person p)
        {
            if (p.waitingUntil == 0)
                return false;
            if (Wood >= 4 && Stone >= 2)
            {
                p.waitingUntil = 0;
                Claim(p, 1);
                Explain(p);
                return false;
            }
            if (w.minute >= p.waitingUntil)
                Release(p);
            return true;
        }
        void Process(Person p)
        {
            switch (p.goal)
            {
                case ActionKind.Forge:
                    w.wood -= 2;
                    w.stone -= 2;
                    w.ledger.toolsMade++;
                    w.durability += 24;
                    break;
                case ActionKind.Mill:
                    w.grain -= 6;
                    w.flour += 6;
                    w.ledger.ground++;
                    break;
                case ActionKind.Bake:
                    w.flour -= 6;
                    w.food += 12;
                    w.ledger.baked++;
                    break;
            }
            p.work++;
        }
        void Morning()
        {
            int homes = 0;
            foreach (var h in w.houses)
                if (h.kind == Structure.Home)
                    homes++;
            int wanted = homes * (w.weather.Cold ? 3 : 1);
            int fuel = Math.Min(Wood, wanted);
            w.fuelShortage = wanted - fuel;
            w.wood -= fuel;
            w.ledger.logsBurned += fuel;
            int rot = Math.Max(0, w.food - meals) / (w.weather.degrees >= 30 ? 24 : w.weather.Cold ? 96 : 48);
            w.food -= rot;
            w.ledger.spoiled += rot;
            foreach(var field in w.houses)
                if(field.kind==Structure.Field)field.soil041=Math.Min(100,field.soil041+(field.growth==0?16:6));
            PlanSite(homes);
        }
    }
}
