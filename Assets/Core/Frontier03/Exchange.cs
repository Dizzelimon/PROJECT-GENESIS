using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        List<Person> Residents03(City03 c) => c.id == "c/1" ? w.people : c.locals;
        public Person Person03(int id)
        {
            var p = w.Citizen(id);
            if (p != null)
                return p;
            foreach (var c in F03.cities)
                if ((p = c.locals.Find(q => q.id == id)) != null)
                    return p;
            foreach (var t in F03.trips)
                if ((p = t.party.Find(q => q.id == id)) != null)
                    return p;
            return null;
        }
        static int Id03(string s, string prefix)
        {
            if (s == null || !s.StartsWith(prefix, StringComparison.Ordinal) ||
                !int.TryParse(s.Substring(prefix.Length), out int n) || n < 1 || prefix + n != s)
                return 0;
            return n;
        }
        static string P03(Person p) => "p/" + p.id;
        static string Controller03(City03 c) => c.occupation != "" ? c.occupation : c.owner;
        string Address03(string owner)
        {
            if (FrontierCity03(owner) != null)
                return owner;
            if (Id03(owner, "s/") > 0)
                return w.exchange03.politics.Find(x => x.kind == "State" && x.actor == owner &&
                    FrontierCity03(x.place) is City03 c && Controller03(c) == owner)?.place;
            int id = Id03(owner, "p/");
            return F03.cities.Find(c => Residents03(c).Exists(p => p.id == id && !p.dead))?.id;
        }
        static bool Pair03(Signal03 x, string a, string b) =>
            x.actor == a && x.target == b || x.actor == b && x.target == a;
        bool Treaty03(string a, string b, string key, string war = null) =>
            w.exchange03.politics.Exists(x => x.kind == "Treaty" && x.key == key &&
                Pair03(x, a, b) && (war == null || x.place == war) && (x.amount == 0 || x.amount > w.minute));
        bool Commerce03(string a, string b) => a == b || a == "" || b == "" ||
            !Treaty03(a, b, "embargo") && !w.exchange03.politics.Exists(x => x.kind == "Treaty" && x.key == "war" &&
                Pair03(x, a, b) && (x.amount == 0 || x.amount > w.minute) && !Peace03(a, b, x.place));

        Signal03 Emit03(string kind, string actor, string target, string place, string key, long amount,
            long cause = 0, long chain = 0, long order = 0, bool snapshot = false)
        {
            var e = w.exchange03;
            long id = e.nextSignal++;
            var x = new Signal03
            {
                id = id,
                minute = w.minute,
                actor = actor,
                target = target,
                place = place,
                key = key,
                kind = kind,
                amount = amount,
                cause = cause,
                order = order,
                chain = chain == 0 ? id : chain
            };
            e.results.Add(x);
            if (!snapshot && order == 0)
            {
                if (F03.facts.Count >= 256)
                {
                    var q = F03.facts[0];
                    // Older summaries are a bounded observer cache. Receipts and causal links live separately.
                    if(F03.archive.Count>=4096)
                    {
                        int n=F03.archive.Count-3584;
                        F03.retiredFacts041+=n;
                        F03.archive.RemoveRange(0,n);
                    }
                    F03.archive.Add(new FactSummary03
                    {
                        id = q.id,
                        chain = q.chain,
                        cause = q.cause,
                        amount = q.amount,
                        minute = q.minute,
                        kind = q.kind,
                        place = q.place,
                        key = q.key
                    });
                    F03.facts.RemoveAt(0);
                }
                F03.facts.Add(x);
            }
            return x;
        }
        Receipt03 OrderRecord03(long id) => F03.orders.Find(x => x.id == id);
        void Answer03(Receipt03 r, string status, string key, long n = 0)
        {
            if (r == null || r.status != null && r.status != "Accepted")
                return;
            var reply = Emit03(status, r.actor, r.target, r.place, key, n,
                r.last == 0 ? r.id : r.last, r.chain, r.id);
            if (status == "Accepted")
                r.accepted = reply.id;
            r.answered = w.minute;
            r.status = status;
            r.result = key;
            r.last = reply.id;
            r.amount = n;
        }
        void Reject03(Receipt03 r, string key) => Answer03(r, "Rejected", key);
        partial void FrontierHour03(Exchange03 exchange)
        {
            if (F03.cities.Count == 0)
                Settle03();
            foreach (var c in F03.cities)
                c.owner = "";
            foreach (var x in exchange.politics.OrderBy(p => p.id))
            {
                if (x.kind == "State" && Id03(x.actor, "s/") != 0)
                {
                    foreach (var key in x.participants)
                        if (FrontierCity03(key) is City03 c)
                            c.owner = x.actor;
                }
                else if (x.kind != "Treaty" && F03.diagnostics.Count < 64)
                    F03.diagnostics.Add(x.id + " " + x.kind);
            }
            Council03();
            foreach (var x in exchange.commands.OrderBy(p => p.kind == "Ceasefire" && p.amount <= w.minute ? 0 : 1)
                .ThenBy(p => p.id))
            {
                if (OrderRecord03(x.id) != null)
                    continue;
                var r = new Receipt03
                {
                    id = x.id,
                    chain = x.chain == 0 ? x.id : x.chain,
                    cause = x.cause,
                    requested = x.amount,
                    created = x.minute,
                    kind = x.kind,
                    key = x.key,
                    actor = x.actor,
                    target = x.target,
                    place = x.place
                };
                F03.orders.Add(r);
                if (x.id <= 0 || x.minute > w.minute || w.minute - (long)x.minute > 60)
                    Reject03(r, "stale");
                else if (Id03(x.actor, "p/") is int id && id > 0 && Person03(id)?.dead == true)
                    Reject03(r, "dead_actor");
                else if (x.kind == "Transfer")
                    Transfer03(x, r);
                else if (x.kind == "Incident")
                    Incident03(x, r);
                else if (x.kind == "Tax")
                {
                    var c = FrontierCity03(x.place);
                    if (c == null || c.owner != x.actor || c.owner == "" || Controller03(c) != x.actor ||
                        x.amount < 0 || x.amount > 10000 || x.key != "money" && x.key != "food")
                        Reject03(r, "no_access");
                    else
                    {
                        if (x.key == "money")
                            c.pendingMoney = (int)x.amount;
                        else
                            c.pendingFood = (int)x.amount;
                        c.taxpayer = x.actor;
                        c.nextTax = checked((w.Day + 1) * 1440);
                        Answer03(r, "Completed", "rate", x.amount);
                    }
                }
                else
                    WarOrder03(x, r);
                if (r.status == null)
                    Reject03(r, "unknown_kind");
            }
            if(w.Hour==0)
            {
                foreach(var trip in F03.trips)
                    foreach(var p in trip.party.ToArray())
                    {
                        if(p.dead || p.Age(w.Day)<64+Dice.Hash(w.seed,p.id,620)%23)continue;
                        var home=FrontierCity03(trip.from);
                        trip.party.Remove(p);
                        Residents03(home).Add(p);
                        Death03(p,home,"OldAge",trip.cause,trip.chain);
                    }
            }
            foreach (var t in F03.trips.Where(t => t.type == "move").ToArray())
                Migrate03(t);
            foreach (var c in F03.cities)
            {
                if (c.id == "c/1")
                {
                    c.beds = w.houses.Count(h => h.kind == Structure.Home && h.integrity041>=50) * 5 + c.shelter041;
                    c.store = w.Capacity;
                }
                int n = Head03(c);
                c.rank = n == 0 ? "Пустошь" : n < 10 ? "Хутор" : n < 20 ? "Деревня" :
                    n >= 26 && c.exports >= 500 && F03.roads.Count(q => Open03(q) && (q.a == c.id || q.b == c.id)) >= 2
                    ? "Торговый центр" : "Город";
            }
            Develop03();
            Armies03();
            foreach (var t in F03.trips.ToArray())
                if (t.type == "cart")
                    Freight03(t);
            Snapshot03();
            LocalHour041();
        }

        void Snapshot03()
        {
            foreach (var c in F03.cities)
            {
                var people = Residents03(c);
                c.population = people.Count(p => !p.dead);
                c.dated = w.minute;
                if (c.population == 0)
                {
                    foreach (var p in people.Where(p => p.dead && !F03.deceased.Contains(p.id)))
                    {
                        F03.deceased.Add(p.id);
                        Emit03("Death", c.id, P03(p), c.id, p.cause, 1);
                    }
                    continue;
                }
                var city = Emit03("City", c.id, c.occupation, c.id, c.name, c.population, snapshot: true);
                foreach (var p in people.Where(p => !p.dead && p.Age(w.Day) >= 18)
                    .OrderByDescending(p => p.reputation).ThenBy(p => p.id).Take(3))
                    city.participants.Add(P03(p));
                foreach (var item in new[] { "food", "wood", "stone", "money" })
                    Emit03("Stock", c.id, "", c.id, item, Free03(c.id, item), snapshot: true);
                foreach (var p in people)
                {
                    if (p.dead && !F03.deceased.Contains(p.id))
                    {
                        F03.deceased.Add(p.id);
                        Emit03("Death", c.id, P03(p), c.id, p.cause, 1);
                    }
                    if (!p.dead || p.deathDay == w.Day)
                        Emit03("Citizen", P03(p), "", c.id, p.dead ? "dead" : "resident", p.Age(w.Day), snapshot: true);
                }
                bool hungry = Free03(c.id, "food") < c.population;
                var cause = F03.facts.FindLast(x => x.kind == "TradeLost" && x.place == c.id && x.minute == w.minute);
                if (hungry && (!c.hungry || cause != null))
                {
                    if (!c.hungry)
                        F03.shortages++;
                    Emit03("Shortage", c.id, "", c.id, "food", c.population - Free03(c.id, "food"),
                        cause?.id ?? 0, cause?.chain ?? 0);
                }
                if (!hungry && c.hungry)
                    F03.recoveries++;
                c.hungry = hungry;
            }
            foreach (var t in F03.trips)
                foreach (var p in t.party)
                    Emit03("Citizen", P03(p), "", t.node, t.type == "prison" ? "captive" : "away", p.Age(w.Day), snapshot: true);
            foreach (var r in F03.roads)
                Emit03("Route", r.id, r.b, r.a, !Open03(r) ? "closed" : r.unsafeRoad ? "unsafe" : "open",
                    r.minutes, snapshot: true);
        }
    }
}
