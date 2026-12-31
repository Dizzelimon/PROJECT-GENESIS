using System;
using System.Collections.Generic;
namespace Genesis
{
    public sealed partial class Life : IRegionSimulation
    {
        public readonly World w;
        public readonly Atlas atlas;
        public readonly Dictionary<Cell, Edit> edits = new Dictionary<Cell, Edit>();
        readonly Words text;
        readonly IIdentitySource names;
        Navigation nav;
        readonly HashSet<Cell> busy = new HashSet<Cell>();

        readonly House well, depot, fire;
        public Action<Cell> TerrainChanged;
        public int revision;
        public Life(World world, Words words, IIdentitySource source)
        {
            w = world;
            text = words;
            names = source;
            atlas = new Atlas(w.seed);
            if (w.name == null)
                names.Initialize(w);
            foreach (var e in w.changes)
                edits[e.at] = e;
            nav = new Navigation(w, atlas, edits);
            localClimate = atlas.Read(w.center).biome;
            w.weather.Forecast(w, localClimate);
            Inventory();
            RestoreTasks();
            well = w.Find(Structure.Well);
            depot = w.Find(Structure.Depot);
            fire = w.Find(Structure.Hearth);
        }
        public static bool Exclusive(ActionKind a) => a == ActionKind.Guard || a == ActionKind.Mine || a == ActionKind.Chop ||
            a == ActionKind.Harvest || a == ActionKind.Plant || a == ActionKind.Build || a == ActionKind.Tend || a == ActionKind.Help || a == ActionKind.Care;

        public void Tick()
        {
            finished041.Clear();
            w.minute++;
            Conditions();
            if (w.minute % 1440 == 0)
            {
                Families();
                Staff();
            }
            if (w.minute % 1440 == 360)
                Morning();
            if (w.minute % 30 == 0)
            {
                for (int i = w.changes.Count - 1; i >= 0; i--)
                {
                    Edit e = w.changes[i];
                    if (e.restore == 0 || e.restore > w.minute)
                        continue;
                    w.changes.RemoveAt(i);
                    edits.Remove(e.at);
                    TerrainChanged?.Invoke(e.at);
                    if (atlas.Read(e.at).y != e.height)
                    {
                        e.cover = atlas.Read(e.at).cover;
                        e.restore = 0;
                        edits[e.at] = e;
                        w.changes.Add(e);
                    }
                    var t = atlas.Read(e.at);
                    nav.Restore(t, e.at);
                }
            }
            foreach (var h in w.houses)
                if (h.kind == Structure.Field && h.growth > 0 && h.growth < 300 && w.weather.Growing(w.minute))
                {
                    h.growth++;
                    if (h.growth % 75 == 0)
                        revision++;
                }
            if (w.minute % 12 == 0)
                foreach (var a in w.animals)
                {
                    if (busy.Contains(a.at))
                        continue;
                    int dir = w.Roll(4);
                    Cell to = a.at.Offset(dir == 0 ? 1 : dir == 1 ? -1 : 0, dir == 2 ? 1 : dir == 3 ? -1 : 0);
                    if (nav.Free(to) && to.Distance(a.range) < 6 && !busy.Contains(to))
                        a.at = to;
                }
            foreach (var p in w.people)
            {
                if (p.dead)
                    continue;
                p.hunger++;
                p.thirst += 2;
                p.social = Math.Min(950, p.social + 1);
                if (p.goal != ActionKind.Sleep && (p.trait != Trait.Hardy || w.minute % 4 != 0))
                    p.fatigue++;
                if (w.minute % 10 == 0)
                {
                    p.mood = Math.Max(0, 100 - (p.hunger + p.thirst + p.fatigue + p.social) / 40);
                    if (p.hunger > 1500 || p.thirst > 1900)
                        p.health -= 2;
                    else if (p.mood > 45)
                        p.health = Math.Min(100, p.health + 1);
                    if (p.health <= 0)
                    {
                        Die(p, p.thirst > 1900 ? "Dehydrated" : "Starved");
                        continue;
                    }
                }
                bool blocked = Reconsider041(p) || p.path.Count > 0 && !nav.Step(p.at, p.path[p.path.Count - 1]);
                if (blocked || Emergency(p))
                {
                    if (blocked)
                    {
                        p.failed041=p.target;
                        p.cooldown041=w.minute+45;
                        Trace041(p,"Пересмотр пути или цели");
                    }
                    p.nextTask = p.goal;
                    Release(p);
                    w.interrupted++;
                }
                if (Waiting(p))
                    continue;
                p.progressed041=w.minute;
                if (p.goal == ActionKind.Decide)
                    Choose(p);
                else if (p.path.Count > 0)
                {
                    int last = p.path.Count - 1;
                    p.at = p.path[last];
                    p.path.RemoveAt(last);
                }
                else
                {
                    p.remaining--;
                    if(p.goal==ActionKind.Harvest || p.goal==ActionKind.Plant) WorkPlot041(p);
                    if(p.remaining<=0){Finish(p);Release(p);}
                }
            }
        }
        void Release(Person p)
        {
            Claim(p, -1);
            p.hasTool = false;
            p.waitingUntil = 0;
            if (Meal(p.goal))
                meals--;
            if (Exclusive(p.goal))
                busy.Remove(p.target);
            p.goal = ActionKind.Decide;
            p.path.Clear();
            p.subject = 0;
            p.remaining = 0;
            p.decisionReason = text["Decide"];
        }
        // Each person chooses a place around the square, so the crowd can spread.
        Cell Square(Person p)
        {
            int side = (w.Roll(4) + p.id) % 4;
            int k = w.Roll(7) - 3;
            return fire.at.Offset(side < 2 ? k : side == 2 ? 3 : -3, side >= 2 ? k : side == 0 ? 3 : -3);
        }
        void Choose(Person p)
        {
            int best = int.MinValue;
            void Offer(ActionKind goal, int utility, Cell at, int duration, int subject = 0)
            {
                if (!nav.Reachable(at) || Exclusive(goal) && busy.Contains(at) ||
                    p.cooldown041>w.minute && p.failed041.Equals(at) && utility<1800)
                    return;
                // Continue a feasible production chain. Urgent needs still outrank this bonus.
                int score = utility - p.at.Distance(at) * 3 + (p.nextTask == goal ? 75 : 0);
                if (score <= best) return;
                if (goal == ActionKind.Mill || goal == ActionKind.Bake || goal == ActionKind.Forge)
                {
                    int stations = goal == ActionKind.Mill ? 1+w.houses.FindAll(h=>h.kind==Structure.MillHouse).Count*2 :
                        goal == ActionKind.Bake ? 1+w.houses.FindAll(h=>h.kind==Structure.Bakery).Count*2 : 1;
                    if (w.people.FindAll(q=>!q.dead && q.goal==goal && q.id!=p.id).Count>=stations) return;
                }
                if (Exclusive(goal) || goal==ActionKind.Deliver)
                {
                    int distance=nav.Distance041(p.at,at);
                    if (distance<0) return;
                    score -= Math.Max(0,distance-p.at.Distance(at))*3;
                }
                if (score <= best)
                    return;
                best = score;
                p.goal = goal;
                p.target = at;
                p.remaining = duration;
                p.subject = subject;
            }
            var home = w.HouseById(p.home);
            bool night = w.Hour >= 22 || w.Hour < 5;
            var depot = Service041(Structure.Depot,p,this.depot);
            var well = Service041(Structure.Well,p,this.well);
            Offer(ActionKind.Rest, 95 + p.fatigue / 6, home.Door, 54);
            if (p.thirst > 440)
                Offer(ActionKind.Drink, p.thirst + (p.thirst > 790 ? 4000 : 0), well.Door, 8);
            if (p.hunger > MealThreshold && w.food > meals)
                Offer(ActionKind.Eat, p.hunger + 85 + (p.hunger > 650 ? 3000 : 0), depot.Door, 13);
            if (p.fatigue > 790 || night && p.fatigue > 250)
                Offer(ActionKind.Sleep, p.fatigue + (night ? 410 : 0), home.Door, night ? 190 : 100);
            if (p.sickUntil > w.minute)
                Offer(ActionKind.Sleep, 2500, home.Door, 60);
            if (p.wood + p.stone + p.food + p.grain > 0)
                Offer(ActionKind.Deliver, 1380, depot.Door, 6);
            else if (p.Adult(w.Day))
            {
                int work = (p.trait == Trait.Diligent ? 105 : 0) + (night ? -145 : 0) + w.Roll(70);
                int Profession(Job job) => work + (p.health-100)*2 + (w.durability>toolsHeld?20:0) - (w.weather.Stress?25:0) + p.Skill(job) + (p.job == job ? 130 : 0);
                if (p.social>180 && !night)
                {
                    var relative=w.Citizen(p.partnerId) ?? w.Citizen(p.guardianId);
                    if (relative!=null && !relative.dead && p.nextVisit041<=w.minute && relative.path.Count==0)
                        Offer(ActionKind.Visit, p.social/2+142, relative.at,32,relative.id);
                    if(w.people.FindAll(q=>q.goal==ActionKind.Chat).Count<Math.Max(4,w.Alive/4))
                        Offer(ActionKind.Chat,p.social/2+(p.trait==Trait.Sociable?148:0),Yard041(p,(w.Find(Structure.Hall)??fire).Door,2),42);
                }
                int n = w.Alive;
                int targetFood = Math.Min(capacity, n * (w.Season == 2 ? 15 : 10));
                int demand = w.food < 4 * n ? 860 : 405;
                if (Grain >= seedFloor + 6 && w.food + w.flour * 2 < targetFood)
                    Offer(ActionKind.Mill, Profession(Job.Farmer) + demand, Service041(Structure.MillHouse,p,depot).Door, 18);
                if (Flour >= 6 && w.food + 2 * flourHeld < targetFood)
                    Offer(ActionKind.Bake, Profession(Job.Farmer) + demand + 30, Service041(Structure.Bakery,p,fire).Door, 20);
                if (Wood >= 2 && Stone >= 2 && w.durability - toolsHeld < 6 && !w.people.Exists(q => q.goal == ActionKind.Forge))
                    Offer(ActionKind.Forge, Profession(Job.Mason) + 456, Service041(Structure.Workshop,p,depot).Door, w.Find(Structure.Workshop)==null?30:20);
                if(w.village041.alarmUntil>w.minute && w.food>meals+1 && p.Age(w.Day)>=18)
                    foreach(var gate in w.village041.wall)
                        if(gate.gate && gate.condition>0 && gate.guard==0)
                            Offer(ActionKind.Guard,690,gate.at.Offset(0,gate.at.z>w.center.z?-1:1),90);
                foreach (var h in w.houses)
                {
                    if(h.integrity041==0)continue;
                    if (h.kind == Structure.Field && (h.growth == 0 && Grain > 0 && w.weather.Plantable && w.minute>=h.fallow041 || h.growth == 300 && w.grain<capacity) && w.food + 2 * (w.grain + w.flour) < targetFood + 3 * n)
                        Offer(h.growth == 0 ? ActionKind.Plant : ActionKind.Harvest, Profession(Job.Farmer) + demand, h.Door, 28, h.id);
                    if (h.kind == Structure.Site && Wood >= 4 && Stone >= 2 && (w.food>0 || h.planned==Structure.Field))
                        Offer(ActionKind.Build, Profession(Job.Builder) + 360 + h.priority041, h.Door, 42, h.id);
                }
                void Gather(List<Cell> nodes, ActionKind goal, int stock, int bias)
                {
                    foreach (var q in w.people)
                        stock += goal == ActionKind.Chop ? q.wood + (q.goal == goal ? 4 : 0) : q.stone + (q.goal == goal ? 3 : 0);
                    if (stock >= n * 2)
                        return;
                    foreach (var q in nodes)
                    {
                        if (!nav.Reachable(q))
                            continue;
                        Offer(goal, bias + (stock < 12 ? 460 : 270), q, 22);
                    }
                }
                Gather(nav.trees, ActionKind.Chop, w.wood, Profession(Job.Woodcutter) + (w.fuelShortage > 0 ? 240 : 0));
                Gather(nav.rocks, ActionKind.Mine, w.stone, Profession(Job.Mason));
                if (w.food < n * 5)
                    foreach (var a in w.animals)
                        if (a.species == Species.Sheep)
                            Offer(ActionKind.Tend, Profession(Job.Shepherd) + (w.food < n * 3 ? 700 : 227), a.at, 48, a.id);
                foreach (var other in w.people)
                {
                    if (!other.dead && other.Age(w.Day) < 6 && w.food > meals &&
                        (other.thirst > 620 || other.hunger > 390) && (p.id == other.guardianId || other.thirst > 920))
                        Offer(ActionKind.Care, 1700 + (other.guardianId == p.id ? 200 : 0), other.at, 12, other.id);
                    if (p.id == other.id || other.dead || other.path.Count > 0 || other.remaining < 14)
                        continue;
                    if (other.health < 80 || other.thirst > 800 || other.hunger > 600 || other.fatigue > 940)
                        Offer(ActionKind.Help, (p.trait == Trait.Gentle ? 580 : 290), other.at, 8, other.id);
                }
            }
            p.decisionUtility = best;
            if (!p.Adult(w.Day))
                Childhood(p);
            if (p.goal == ActionKind.Learn || p.Age(w.Day) < 6)
                p.decisionUtility = 0;
            if (!nav.Route(p, p.target))
            {

                p.failed041=p.target; p.cooldown041=w.minute+45;
                p.goal = ActionKind.Rest;
                p.target = p.at;
                p.remaining = 6;
                p.subject = 0;
                p.decisionUtility = 0;
            }
            if (Exclusive(p.goal))
                busy.Add(p.target);
            if (Meal(p.goal))
                meals++;
            var trade = Trade(p.goal);
            if (trade != Job.Child)
            {
                p.hasTool = w.durability > toolsHeld && p.goal != ActionKind.Forge;
                p.remaining = Math.Max(5, p.remaining * (120 - p.Skill(trade) / 2) / 100);
                if (p.hasTool)
                    p.remaining = p.remaining * 3 / 4;
            }
            p.routeLength = p.path.Count;
            switch (p.goal)
            {
                case ActionKind.Harvest:
                case ActionKind.Chop:
                case ActionKind.Mine:
                case ActionKind.Tend:
                    p.nextTask = ActionKind.Deliver;
                    break;
                case ActionKind.Mill:
                    p.nextTask = ActionKind.Bake;
                    break;
                case ActionKind.Deliver:
                    p.nextTask = p.grain > 0 ? ActionKind.Mill : ActionKind.Decide;
                    break;
                case ActionKind.Eat:
                case ActionKind.Drink:
                case ActionKind.Sleep:
                    break;
                default:
                    p.nextTask = ActionKind.Decide;
                    break;
            }
            if(p.goal==ActionKind.Plant)w.HouseById(p.subject).cut041=0;
            Claim(p, 1);
            if (p.Age(w.Day) >= 6)
                Explain(p);
            if (w.Rationing && (trade == Job.Farmer || trade == Job.Shepherd))
            {
                w.emergencyShifts++;
                p.decisionReason = text["Rations"] + " " + p.decisionReason;
            }
            Begin041(p);
        }
        void Meet(Person p, Person other)
        {
            if (other == null || other.dead || other.at.Distance(p.at) > 4)
                return;
            bool dispute = p.Age(w.Day) >= 16 && other.Adult(w.Day) && p.trait != other.trait &&
                (p.mood < 60 || other.mood < 60) && w.Roll(12) == 0;
            Bond Add(Person a, Person b)
            {
                var bond = a.bonds.Find(j => j.id == b.id);
                if (bond == null)
                {
                    bond = new Bond { id = b.id };
                    a.bonds.Add(bond);
                }
                bond.affinity = Math.Max(-100, Math.Min(100, bond.affinity + (dispute ? -20 : 10)));
                a.social = 0;
                return bond;
            }
            int level = Add(p, other).affinity;
            Add(other, p);
            if (dispute && level <= -20)
            {
                if (level == -20)
                {
                    w.Record(text, "Feud", p, other);
                    w.feuds++;
                }
                p.mood = Math.Max(0, p.mood - 10);
            }
            if (level == 10 || level == 50)
                w.Record(text, level == 10 ? "Meet" : "Friend", p, other);
        }
        partial void FinishRepair041(Person p);
        void Finish(Person p)
        {
            int beforeWork = p.work;
            House h = null;
            if (p.subject > 0)
                h = w.HouseById(p.subject);
            switch (p.goal)
            {
                case ActionKind.Mill:
                case ActionKind.Bake:
                case ActionKind.Forge:
                    Process(p);
                    break;
                case ActionKind.Care:
                    Care(p);
                    break;
                case ActionKind.Learn:
                    Lesson(p);
                    break;
                case ActionKind.Drink:
                    p.thirst = 0;
                    break;
                case ActionKind.Eat:
                    if (w.food > 0)
                    {
                        w.food--;
                        w.ledger.eaten++;
                        p.hunger = 0;
                    }
                    break;
                case ActionKind.Repair:
                    FinishRepair041(p);
                    break;
                case ActionKind.Rest:
                    p.fatigue = Math.Max(0, p.fatigue - 78);
                    break;
                case ActionKind.Sleep:
                    p.fatigue = 0;
                    p.sickUntil = 0;
                    break;
                case ActionKind.Chop:
                case ActionKind.Mine:
                    var t = atlas.Read(p.target, edits);
                    var e = new Edit { height = t.y, at = p.target, cover = Cover.Bare, restore = w.minute + (t.Tree ? 4320 : 7200) };
                    if (edits.ContainsKey(e.at))
                    {
                        int index = w.changes.FindIndex(change => change.at.Equals(e.at));
                        w.changes[index] = e;
                    }
                    else
                        w.changes.Add(e);
                    edits[e.at] = e;
                    if (t.Tree)
                    {
                        p.wood = 4;
                        w.ledger.cut += 4;
                        nav.trees.Remove(e.at);
                    }
                    else
                    {
                        p.stone = 3;
                        w.ledger.mined += 3;
                        nav.rocks.Remove(e.at);
                    }
                    Completed041(p,t.Tree?p.wood:p.stone);
                    TerrainChanged?.Invoke(p.target);
                    p.work++;
                    break;
                case ActionKind.Plant:
                    w.grain--;
                    w.ledger.sown++;
                    h.growth = 1;
                    h.tilled041=h.seeded041=h.cells041;
                    h.cut041=0;
                    revision++;
                    p.work++;
                    break;
                case ActionKind.Harvest:
                    p.grain = Reap041(h,p);
                    w.ledger.harvested += p.grain;
                    Completed041(p,p.grain);
                    h.growth = 0;
                    revision++;
                    p.harvests++;
                    p.work++;
                    break;
                case ActionKind.Deliver:
                    int unloaded=p.grain+p.wood+p.food+p.stone;
                    w.grain += p.grain;
                    p.grain = 0;
                    w.ledger.delivered++;
                    w.wood += p.wood;
                    w.food += p.food;
                    w.stone += p.stone;
                    p.wood = p.food = p.stone = 0;
                    Completed041(p,unloaded);
                    break;
                case ActionKind.Build:
                    if (w.wood < 4 || w.stone < 2)
                        break;
                    w.ledger.construction++;
                    w.wood -= 4;
                    w.stone -= 2;
                    h.progress++;
                    Completed041(p,1);
                    h.builder041=p.id;
                    p.work++;
                    revision++;
                    if (h.progress == 4)
                        OpenBuilding(h, p);
                    break;
                case ActionKind.Guard:
                    if(w.food>meals){w.food--;w.ledger.eaten++;p.hunger=0;p.reputation++;}
                    break;
                case ActionKind.Visit:
                    Meet(p,w.Citizen(p.subject)); p.nextVisit041=w.minute+240;
                    break;
                case ActionKind.Play:
                    p.social=Math.Max(0,p.social-100);
                    Meet(p,w.Citizen(p.guardianId));
                    break;
                case ActionKind.Chat:
                    p.social=Math.Max(0,p.social-120);
                    int start = w.Roll(w.people.Count);
                    for (int i = 0; i < w.people.Count; i++)
                    {
                        var q = w.people[(start + i) % w.people.Count];
                        if (!q.dead && q != p && q.at.Distance(p.at) <= 4)
                        {
                            Meet(p, q);
                            break;
                        }
                    }
                    break;
                case ActionKind.Help:
                    var other = w.Citizen(p.subject);
                    if (other==null || other.dead || other.at.Distance(p.at) > 2)
                        break;
                    other.fatigue = Math.Max(0, other.fatigue - 260);
                    other.health = Math.Min(100, other.health + 10);
                    p.helps++;
                    p.reputation += 2;
                    Meet(p, other);
                    w.Record(text, "Aid", p, other);
                    break;
                case ActionKind.Tend:
                    p.food = 1;
                    w.ledger.milk++;
                    p.sheep++;
                    p.work++;
                    break;
            }
            if (p.work > beforeWork)
            {
                if (p.hasTool)
                {
                    w.durability--;
                    w.ledger.wear++;
                }
                var job = Trade(p.goal);
                p.Practice(job, job == p.aptitude ? 2 : 1);
            }
            string nick = p.nick.Length == 0 ? names.Epithet(p) : p.nick;
            if (nick != p.nick || p.title.Length == 0 && p.work >= 48 && p.nick.Length > 0)
            {
                string old = p.Name;
                if (nick != p.nick)
                    p.nick = nick;
                else
                    p.title = text[p.female ? "TitleF" : "TitleM"];
                w.Record(text, "Named", p, null, p.Name, null, old);
            }
        }
    }
}
