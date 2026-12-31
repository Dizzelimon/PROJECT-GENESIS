using Genesis;
using System;
using System.Linq;
using System.Collections.Generic;

static partial class Program
{
    static World Fixture(int seed = 7841)
    {
        var w = Village.Found(seed, 20);
        // Reserve p/1..5 in this test world only, before Life or any histories exist.
        for (int i = 1; i <= 5; i++)
        {
            var h = w.HouseById(i);
            h.id = w.nextId++;
            foreach (var p in w.people.Where(q => q.home == i)) p.home = h.id;
            w.people[i - 1].id = i;
        }
        // The second claimant is an ambitious, disgruntled adult in this fixture.
        w.Citizen(5).mood = 25;
        w.Citizen(5).bonds.Add(new Bond { id = 1, affinity = -20 });
        return w;
    }
    static Signal03 Fact(World w, string kind, string actor, string town, string key = "", long amount = 0, string target = "")
    {
        var e = w.exchange03;
        var m = new Signal03 { id = e.nextSignal++, minute = w.minute, kind = kind,
            actor = actor, place = town, key = key, amount = amount, target = target };
        e.results.Add(m);
        return m;
    }
    static void Markets(World w, bool open, int stock = 40)
    {
        Fact(w, "City", "c/1", "c/1", "Брод", 19).participants.AddRange(new[] { "p/1", "p/5" });
        Fact(w, "City", "c/2", "c/2", "Дозор", 8).participants.Add("p/2");
        Fact(w, "Citizen", "p/2", "c/2", "resident", 40);
        Fact(w, "Stock", "c/1", "c/1", "food", 0);
        Fact(w, "Stock", "c/2", "c/2", "food", stock);
        Fact(w, "Route", "r/1", "c/1", open ? "open" : "closed", 120, "c/2");
    }
    sealed class Pass
    {
        public bool gift, open = true, witness = true, reject, death, annex;
        public int coins = 120, paid;
        public int source = 40, destination, loads;
        public long order;
        public Signal03 sent;
        public readonly HashSet<long> applied = new HashSet<long>();
        public void Handle(World w, Signal03 m)
        {
            if (!applied.Add(m.id)) return;
            order = m.id;
            sent = m;
            var answer = Fact(w, reject ? "Rejected" : "Accepted", m.actor, m.place, reject ? "no_stock" : "food", reject ? 0 : m.amount);
            answer.order = answer.cause = m.id;
            if (reject) return;
            if (gift)
            {
                Check(m.kind == "Incident" && m.key == "relief" && m.actor == w.story03.towns.First(t => t.id == "c/1").owner && m.target == m.place, "local gift");
                answer.kind = "Completed";
                answer.key = "relief";
                source -= 12;
                destination += 12;
                loads++;
                return;
            }
            Check(m.actor == "c/2" && m.target == "c/1" && m.key == "food" && m.amount == 12, "invalid trade");
            source -= (int)m.amount;
            loads++;
        }
        public void Feed(World w, Exchange03 e)
        {
            Markets(w, open, source);
            Fact(w, "Stock", "c/1", "c/1", "money", gift ? 0 : coins);
            if (w.minute == 420)
            {
                var loss = Fact(w, "TradeLost", "p/3", "c/1", "frost", 12);
                if (witness) loss.participants.Add("p/4");
                Fact(w, "Shortage", "c/1", "c/1", "food", 12).cause = loss.id;
            }
            if (w.minute == 480 && death) Fact(w, "Death", "", "c/1", "cold", 0, "p/3");
            foreach (var m in e.commands.Where(q => q.kind == "Transfer" || q.key == "relief")) Handle(w, m);
            if (w.minute == 720 && !gift && sent != null && !reject)
            {
                Handle(w, sent);
                var ack = Fact(w, annex ? "Cancelled" : "Completed", "c/2", "c/1", annex ? "stale" : "food", annex ? 0 : 12);
                ack.order = ack.cause = order;
                if (annex) source += 12;
                else { destination += 12; coins -= 36; paid += 36; } // fixture price including transport
                e.results.Add(ack);
            }
        }
    }
    static void Winter(bool verbose)
    {
        byte[] Run(Pass f, bool resume)
        {
            var l = Load(Fixture(), f.Feed);
            for (int i = 0; i < 7; i++)
            {
                Hours(l, 1);
                if (resume) l = Load(Save.Decode(Save.Encode(l.w)), f.Feed);
            }
            var b = l.w.story03;
            var pages = b.pages.Where(p => p.family == "cargo").ToList();
            var end = f.death ? "abandoned" : !f.open ? "inquiry" : f.annex || f.reject ? "failed" : f.gift ? "relief" : "purchase";
            Check(b.pending.All(a => a.family != "cargo") && pages.Last().kind == end, "winter " + end);
            Check(f.source + f.destination == 40 && f.destination == (end == "relief" || end == "purchase" ? 12 : 0), "food balance");
            Check(pages.First().actors.Contains("p/1") && pages.First().actors.Contains("p/3"), "judge and trader");
            var secret = b.secrets[0];
            Check(!secret.know.Any(k => k.who == "p/3"), "secret leaked");
            if (f.witness && !f.death)
            {
                Check(secret.verdict == "cleared" && secret.know.Any(k => k.who == "p/1"), "hearing");
                Check(pages.Any(p => p.kind == "rumor" && p.audience.Count == 2), "relay");
                Check(secret.know.All(k => k.version != secret.claim), "unrefuted");
            }
            Check(f.coins + f.paid == 120 && f.paid == (end == "purchase" ? 36 : 0), "money");
            var trader = b.voices.Find(x => x.id == "p/3");
            Check(b.relations.Single().debt == 0 && (trader.Bond("c/2")?.debt ?? 0) == 0, "no purchase debt");
            Check(trader.ties.Sum(t => t.debt) == (end == "relief" ? 12 : 0), "local gratitude");
            Check(f.loads <= 1 && pages.Count(p => p.kind == "Completed") <= 1, "duplicate");
            if (!f.witness) Check(b.secrets[0].verdict == "unproven", "no evidence");
            if (verbose && resume)
            {
                foreach (var p in pages) Console.WriteLine($"{p.minute} #{p.id} <- {p.cause} {p.kind}: {p.line}");
                Console.WriteLine($"PASS {end}, order={f.order} c/1={f.destination} c/2={f.source} loads={f.loads}");
            }
            return Save.Encode(l.w);
        }
        foreach (var make in new Func<Pass>[] { () => new Pass(), () => new Pass { open = false },
            () => new Pass { reject = true }, () => new Pass { death = true }, () => new Pass { annex = true },
            () => new Pass { gift = true }, () => new Pass { gift = true, reject = true }, () => new Pass { witness = false } })
            Check(Run(make(), false).SequenceEqual(Run(make(), true)), "winter replay");
        Console.WriteLine("PASS winter x8 incl. save at each hour and duplicate delivery");
    }
}
