using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        static bool Knows03(City03 c, string key) => c != null && c.knowledge.Exists(k => k.key == key && k.learned > 0);
        int Shelf03(City03 c) => 4320 + (Knows03(c, "cellar") ? 1440 : 0) + (Knows03(c, "salt") ? 2880 : 0);

        // A work order consumes its inputs once. A blocked output remains on its bench.
        internal sealed class Recipe03
        {
            public readonly string item, shop, first, second, field;
            public readonly int n, a, b, hours;
            public readonly Job job;
            public Recipe03(string item, int n, string shop, Job job, string field, int hours,
                string first = "", int a = 0, string second = "", int b = 0)
            {
                this.item = item;
                this.n = n;
                this.shop = shop;
                this.job = job;
                this.field = field;
                this.hours = hours;
                this.first = first;
                this.a = a;
                this.second = second;
                this.b = b;
            }
        }
        static readonly Recipe03[] crafts03 = {
            new Recipe03("food",12,"oven",Job.Farmer,"storage",3,"flour",6),
            new Recipe03("flour",6,"mill",Job.Farmer,"storage",3,"grain",6),
            new Recipe03("grain",12,"well",Job.Farmer,"farm",7,"grain",1),
            new Recipe03("wood",4,"saw",Job.Woodcutter,"build",6),
            new Recipe03("stone",3,"forge",Job.Mason,"build",6),
            new Recipe03("tools",24,"forge",Job.Builder,"metal",6,"wood",2,"stone",2),
            new Recipe03("plank",4,"saw",Job.Builder,"haul",5,"wood",2),
            new Recipe03("cart",1,"saw",Job.Builder,"haul",7,"plank",4,"metal",1),
            new Recipe03("clay",4,"well",Job.Mason,"storage",4),
            new Recipe03("pot",3,"kiln",Job.Mason,"storage",5,"clay",3,"wood",1),
            new Recipe03("fiber",4,"well",Job.Farmer,"farm",5),
            new Recipe03("cloth",2,"loom",Job.Shepherd,"army",6,"fiber",3),
            new Recipe03("ore",4,"forge",Job.Mason,"metal",7),
            new Recipe03("metal",2,"forge",Job.Mason,"metal",6,"ore",3,"wood",1)
        };
        int Yield03(City03 c, Recipe03 r)
        {
            switch (r.item)
            {
                case "grain":
                    return Math.Max(5, 9 + c.soil / 12 + (Knows03(c, "plough") ? 3 : 0) +
                    (Knows03(c, "rotation") ? 4 : 0) - (w.Season == 3 && !Knows03(c, "irrigation") ? 4 : 0));
                case "wood":
                    return r.n + c.forest / 6;
                case "stone":
                    return r.n + c.rock / 3;
                case "ore":
                    return r.n + c.rock / 4 + (Knows03(c, "mine") ? 2 : 0);
                case "metal":
                    return r.n + (Knows03(c, "smelt") ? 1 : 0);
                case "tools":
                    return r.n + (Knows03(c, "steel") ? 8 : 0);
                case "plank":
                    return r.n + (Knows03(c, "saw") ? 2 : 0);
                default:
                    return r.n;
            }
        }
        int Need03(City03 c, string item, int pop) => item switch
        {
            "food" => pop * 8,
            "flour" => pop * 2,
            "grain" => pop * 3 + 2,
            "wood" => 26,
            "stone" => 18,
            "pot" => 6,
            "cart" => 2,
            "cloth" => 6,
            "tools" => 20,
            "metal" => 6,
            _ => 10
        };

        void Work03(City03 c)
        {
            int n = Head03(c);
            foreach (var j in c.jobs.Where(q => q.due <= w.minute).ToArray())
            {
                var p = c.locals.Find(q => q.id == j.worker);
                if (p == null || p.dead)
                {
                    c.jobs.Remove(j);
                    continue;
                }
                if (Room03(c.id, j.product) < j.count)
                    continue;
                var r = crafts03.First(q => q.item == j.product);
                Post03("", c.id, j.product, j.count, "craft");
                c.output += j.count;
                p.Practice(r.job, 1);
                Study03(c, r.field, p.id, 2);
                c.jobs.Remove(j);
            }
            if (n == 0)
                return;
            int max = Math.Min(8, Math.Max(1, n / 2));
            foreach (var r in crafts03)
            {
                if (c.jobs.Count >= max) break;
                // Subsistence work can be done in kind. A bankrupt council cannot pay
                // wages but a family can still mill its own grain and bake its bread.
                bool staple=r.item=="grain" || r.item=="flour" || r.item=="food";
                bool wage=Free03(c.id,"money")>0;
                if(!wage && !staple)continue;
                if (Free03(c.id, r.item) >= Need03(c, r.item, n) || !c.buildings.Exists(q => q.kind == r.shop) ||
                    c.jobs.Count(q => q.product == r.item) >= (staple && n>23 ? 2 : 1) ||
                    Free03(c.id, r.first) < r.a + (r.item == "flour" ? 2 : 0) ||
                    Free03(c.id, r.second) < r.b)
                    continue;
                var p = c.locals.Where(q => !q.dead && q.Age(w.Day) >= 16 && q.health >= 35 && !c.jobs.Exists(j => j.worker == q.id))
                    .OrderByDescending(q => q.job == r.job).ThenByDescending(q => q.Skill(r.job)).ThenBy(q => q.id).FirstOrDefault();
                if (p == null)
                    break;
                Post03(c.id, "", r.first, r.a, "input");
                Post03(c.id, "", r.second, r.b, "input");
                if(wage)Post03(c.id, P03(p), "money", 1, "wage");
                bool tool = Free03(c.id, "tools") > 0;
                if (tool)
                    Post03(c.id, "", "tools", 1, "wear");
                int hours = Math.Max(1, r.hours - (tool ? 1 : 0) - (p.Skill(r.job) >= 60 ? 1 : 0) -
                    (r.item == "flour" && Knows03(c, "stones") ? 1 : 0));
                c.jobs.Add(new Work03 { worker = p.id, product = r.item, count = Yield03(c, r), due = w.minute + hours * 60 });
            }
        }

        void Projects03(City03 c)
        {
            int n = Head03(c);
            if (n == 0)
                return;
            if (c.queue.Count == 0)
            {
                string kind = c.beds <= n + 2 && c.beds < 40 ? "home" : crafts03.Select(r => r.shop)
                    .FirstOrDefault(s => !c.buildings.Exists(q => q.kind == s));
                if (kind == null && c.store < 450)
                    kind = "store";
                if (kind == null && !c.buildings.Exists(q => q.kind == "wall"))
                    kind = "wall";
                if (kind != null && Plot03(c, kind) is Site03 b)
                {
                    b.hours = Knows03(c, "frame") ? 10 : 18;
                    c.queue.Add(b);
                }
            }
            if (c.queue.Count == 0 || !c.locals.Any(p => Eligible03(c, p)))
                return;
            var site = c.queue[0];
            if (site.hours > 1)
            {
                site.hours--;
                return;
            }
            int stone = Knows03(c, "masonry") ? 1 : 2;
            if (Free03(c.id, "wood") < 4 || Free03(c.id, "stone") < stone)
                return;
            Post03(c.id, "", "wood", 4, "build");
            Post03(c.id, "", "stone", stone, "build");
            c.queue.RemoveAt(0);
            site.hours = 0;
            Build03(c, site);
        }

        void Taxes03(City03 c)
        {
            if (c.taxpayer == "" || c.taxpayer != Controller03(c) || w.minute < c.nextTax)
                return;
            if (c.pendingFood >= 0)
                c.foodTax = c.pendingFood;
            if (c.pendingMoney >= 0)
                c.moneyTax = c.pendingMoney;
            c.pendingFood = c.pendingMoney = -1;
            foreach (string item in new[] { "money", "food" })
            {
                int reserve=item=="money"?Head03(c)*4:Head03(c)*3;
                int stock=Free03(c.id,item);
                int n=Math.Min(Math.Max(0,stock-reserve),(int)((long)stock*(item=="money"?c.moneyTax:c.foodTax)/10000));
                Post03(c.id, c.taxpayer, item, n, "tax");
            }
        }

        void Daily03(City03 c)
        {
            int n = Head03(c);
            if (n == 0)
                return;
            var food = Account03(c.id, "food");
            int rotten = food.lots.TakeWhile(q => q.expiry <= w.minute).Sum(q => q.quantity);
            Post03(c.id, "", "food", rotten, "spoil", 0, true);
            int need=2*n;
            // Cook an emergency communal meal from real stocks. Keep seed and held lots.
            int shortfall=need-Free03(c.id,"food");
            if(shortfall>0 && c.locals.Exists(p=>!p.dead && p.Age(w.Day)>=16) &&
                c.buildings.Exists(b=>b.kind=="oven"))
            {
                int batches=Math.Min((shortfall+1)/2,Room03(c.id,"food")/2);
                int flour=Math.Min(batches,Free03(c.id,"flour"));
                int grain=c.buildings.Exists(b=>b.kind=="mill") ?
                    Math.Min(batches-flour,Math.Max(0,Free03(c.id,"grain")-2)):0;
                Post03(c.id,"","flour",flour,"communal oven");
                Post03(c.id,"","grain",grain,"emergency milling");
                Post03("",c.id,"food",2*(flour+grain),"communal oven");
            }
            int meal=Math.Min(need,Free03(c.id,"food"));
            Post03(c.id, "", "food", meal, "eat");
            foreach (string item in new[] { "cloth", "pot" })
                Post03(c.id, "", item, Math.Min(1, Free03(c.id, item)), "household");
            foreach (var p in c.locals)
            {
                if (p.dead)
                    continue;
                if (p.job == Job.Child && p.Age(w.Day) >= 16)
                    p.job = (Job)Next03(5);
                // Short rations are not the same as a day with no food.
                int share=meal*100/need;
                p.health=Math.Min(100,p.health+(share>=95 ? 3 : share>=75 ? 0 :
                    -(1+(74-share)/10+(int)(Dice.Hash(w.seed,p.id,w.Day)%4))));
                if (p.health <= 0 || p.Age(w.Day) >= 64 + Dice.Hash(w.seed,p.id,620)%23)
                    Death03(p, c, p.health <= 0 ? "Голод" : "OldAge", 0, 0);
            }
            if (BedsUsed03(c) < c.beds && n < 38 && Free03(c.id, "food") >= n * 3 && Next03(w.daysPerYear) < 2)
            {
                var parent = c.locals.Find(q => !q.dead && q.Age(w.Day) >= 19 && q.Age(w.Day) <= 42);
                if (parent != null)
                {
                    New03(c, 0, parent);
                    c.births++;
                }
            }
            // Recycle money only through actual purchases by households.
            foreach (var p in c.locals)
                if (!p.dead && Free03(P03(p), "money") > 0 && meal == need)
                    Post03(P03(p), c.id, "money", Math.Min(3, Free03(P03(p), "money")), "board");
        }

        void Market03()
        {
            foreach (var b in F03.cities)
            {
                int pop = Head03(b);
                if (pop == 0)
                    continue;
                foreach (string item in new[] { "food", "wood", "stone", "grain", "metal", "cloth", "cart" })
                {
                    if (b.id == "c/1" && !BaseGoods03(item))
                        continue;
                    int want = item == "food" ? pop * 4 : item == "grain" ? 8 : 4;
                    int shortfall = want - Free03(b.id, item);
                    if (shortfall <= 0 || F03.trips.Exists(q => q.to == b.id && q.item == item))
                        continue;
                    foreach (var a in F03.cities.Where(c => c != b && Head03(c) > 3 &&
                        Commerce03(Controller03(c), Controller03(b))).OrderBy(c => Price03(c.id, item, c.at.Distance(b.at) * 3)))
                    {
                        if (a.id == "c/1" && !BaseGoods03(item))
                            continue;
                        int spare = Free03(a.id, item) - (item == "food" ? Head03(a) * 5 : item == "grain" ? 10 : 5);
                        int n = Math.Min(24, Math.Min(spare, shortfall));
                        if (n > 0 && Send03(a, b, a.id, b.id, item, n, null))
                            break;
                    }
                    break;
                }
            }
        }

        void Expansion03()
        {
            var sponsors=F03.cities.Skip(1).Where(c=>Head03(c)>=12 && Free03(c.id,"food")>Head03(c)*2 &&
                Free03(c.id,"wood")>=2 && c.locals.Count(p=>!p.dead && p.Age(w.Day)>=18)>=5)
                .OrderByDescending(Head03).ToArray();
            if(sponsors.Length==0)return;
            // A ruined bridge to the first village must not block all other migration.
            foreach(var donor in sponsors)
            {
                foreach(var dest in F03.cities.Skip(1).Where(c=>c!=donor && Head03(c)<5 && c.beds>=5 &&
                    c.occupation=="" && Commerce03(Controller03(donor),Controller03(c)))
                    .OrderBy(c=>Head03(c)).ThenBy(c=>c.at.Distance(donor.at)))
                {
                    int previous=F03.nextTrip;
                    Relocate03(donor,dest,Math.Min(6,Head03(donor)/4));
                    if(F03.nextTrip!=previous)return;
                }
            }
            var a=sponsors[0];
            City03 b=null;
            if (F03.cities.Count < 10 && Head03(a) >= 18 && Free03(a.id, "food") > Head03(a) * 3)
            {
                b = Colonia03();
                if (b == null)
                    return;
                foreach (var kind in new[] { "home", "well", "mill", "oven", "saw" })
                    Build03(b, Plot03(b, kind));
                Post03(a.id, b.id, "money", Math.Min(500, Free03(a.id, "money")), "charter");
                Emit03("Founded", a.id, b.id, b.id, "daughter", 0);
            }
            if (b != null && Free03(a.id, "food") > Head03(a) * 2)
                Relocate03(a, b, 3);
        }

        void Develop03()
        {
            Adopt03();
            foreach (var c in F03.cities)
            {
                if (w.Hour == 0)
                    Taxes03(c);
                if (c.id == "c/1")
                {
                    HomePractice03(c);
                    continue;
                }
                if (w.Hour == 0)
                    Daily03(c);
                Work03(c);
                Projects03(c);
            }
            if (w.Hour == 0 && w.Ordinal(w.Day) == 0)
                Expansion03();
            if (w.Hour == 6)
                Market03();
        }

        void Death03(Person p, City03 c, string reason, long cause, long chain)
        {
            if (p.dead)
                return;
            if (c.id == "c/1")
            {
                Die(p, reason);
            }
            else
            {
                p.dead = true;
                p.health = 0;
                p.deathDay = w.Day;
                p.cause = reason=="OldAge" || reason=="Disaster"?text[reason]:reason;
                p.home=0;
                var mate=Person03(p.partnerId);
                if(mate!=null && mate.partnerId==p.id)mate.partnerId=0;
                p.partnerId=0;
                var heir=p.childIds.Select(Person03).FirstOrDefault(q=>q!=null && !q.dead)??mate;
                if(heir!=null && !heir.dead){p.heirId=heir.id;heir.heirlooms+=p.heirlooms;}
                p.heirlooms=0;
                foreach(var q in F03.trips.SelectMany(t=>t.party).Where(q=>q.guardianId==p.id))
                    q.guardianId=F03.trips.Find(t=>t.party.Contains(q))?.party.Find(a=>!a.dead && a.Adult(w.Day))?.id??0;
                c.jobs.RemoveAll(q => q.worker == p.id);
                c.deaths++;
                foreach (var child in c.locals.Where(q => q.guardianId == p.id && !q.dead))
                    child.guardianId = c.locals.Find(q => !q.dead && q.Adult(w.Day))?.id ?? 0;
            }
            F03.deceased.Add(p.id);
            Emit03("Death", c.id, P03(p), c.id, reason, 1, cause, chain);
        }
    }
}
