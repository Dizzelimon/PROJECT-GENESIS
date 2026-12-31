using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryBook03
    {
        public int nextHouse = 1;
        public List<Household03> houses = new List<Household03>();
    }

    [Serializable]
    public sealed class Household03
    {
        public string id = "", founder = "", name = "", branchOf = "", interest = "";
        public int prestige, allies, debts, grudges;
        public List<long> archives = new List<long>();
    }

    public sealed partial class Voice03
    {
        public string house = "", ambition = "", epithet = "";
        public int influence, esteem, drive, caution, generosity, honours, cooldown;
        public List<Tie03> ties = new List<Tie03>();
        public Tie03 Bond(string id) => ties.Find(x => x.with == id);
    }

    [Serializable]
    public sealed class Tie03
    {
        public string with = "", promise = "";
        public int trust, fear, spite, debt, expires;
        public long reason;
    }

    public sealed partial class StoryDirector03
    {
        Household03 HouseOf(Voice03 v) => book.houses.Find(h => h.id == v.house);
        Tie03 Link(Voice03 v, string who)
        {
            var tie = v.Bond(who);
            if (tie != null) return tie;
            if (v.ties.Count >= 12)
            {
                var old = v.ties.OrderBy(x => (x.promise != "" ? 500 : 0) + Math.Abs(x.trust) + x.debt + x.spite + x.fear).First();
                v.ties.Remove(old);
            }
            tie = new Tie03 { with = who };
            v.ties.Add(tie);
            return tie;
        }

        void JoinFamily(Voice03 v, Person p)
        {
            var mentor = p == null ? null : new[] { p.guardianId, p.motherId, p.fatherId, p.mentorId }
                .Select(i => voices.TryGetValue(P(i), out var q) ? q : null).FirstOrDefault(q => q != null && q.house != "");
            int seed = world.seed;
            int id = Number(v.id);
            int Bias(int salt) => (int)(Dice.Hash(seed, id, salt) % 40);
            v.drive = 30 + Bias(21) + (p?.trait == Trait.Diligent ? 21 : 0);
            v.caution = 25 + Bias(22) + (p?.trait == Trait.Quiet ? 22 : 0);
            v.generosity = 22 + Bias(23) + (p?.trait == Trait.Gentle ? 30 : 0);
            v.ambition = v.drive > 64 ? "office" : v.generosity > 51 ? "care" :
                p?.job == Job.Builder || p?.job == Job.Mason ? "craft" : "fortune";
            var lineage = mentor == null ? null : HouseOf(mentor);
            var clan = p?.clan ?? "Род " + id;
            var house = lineage ?? book.houses.Find(h => h.name == clan && h.branchOf == "");
            // Younger branches start with a share of the old reputation, never a new family edge.
            if (house == null || lineage != null && p.generation >= 2 && Bias(31) < 12)
            {
                house = new Household03 { id = "h/" + book.nextHouse++, founder = v.id,
                    name = lineage == null ? clan : clan + " · ветвь " + p.first,
                    interest = v.ambition, branchOf = lineage?.id ?? "", prestige = (lineage?.prestige ?? 0) / 3 };
                book.houses.Add(house);
            }
            v.house = house.id;
            if (mentor == null) return;
            v.drive = (2 * v.drive + mentor.drive) / 3;
            v.generosity = (2 * v.generosity + mentor.generosity) / 3;
            foreach (var t in mentor.ties.Where(t => t.with != v.id && (t.debt > 0 || t.spite >= 25 || t.promise != "")).Take(3))
            {
                var inherited = Link(v, t.with);
                inherited.trust = t.trust / 2;
                inherited.spite = t.spite / 3;
                inherited.reason = t.reason;
                if (t.debt > 0 || t.promise != "") inherited.promise = "память об обязательстве семьи";
                inherited.expires = Now + world.daysPerYear * 1440;
            }
        }

        partial void Society()
        {
            bool daily = book.lastHour < 0 || world.Hour == 0;
            foreach (var v in book.voices)
            {
                if (!daily && v.house != "") continue;
                var p = PersonOf(v.id);
                bool first = v.house == "";
                if (first) JoinFamily(v, p);
                if (v.status == "dead") continue;
                v.esteem = Clamp(35 + (p?.reputation ?? 0) + v.honours * 5 + (p?.helps ?? 0) / 3);
                v.influence = Clamp(v.esteem / 2 + v.drive / 4 + Math.Min(v.age, 48) / 3 +
                    (HouseOf(v).prestige / 6) + (p?.memories.Count(x => x.kind == "Friend" || x.kind == "Aid") ?? 0));
                if (p != null)
                {
                    foreach (var edge in p.bonds.OrderByDescending(x => Math.Abs(x.affinity)).Take(4))
                    {
                        var tie = Link(v, P(edge.id));
                        if (tie.reason == 0) tie.trust = Clamp(edge.affinity, -100, 100);
                    }
                }
                foreach (var t in v.ties)
                {
                    if (t.promise != "" && t.expires <= Now)
                    {
                        t.promise = "";
                        t.trust = Math.Max(-100, t.trust - 5);
                    }
                    t.fear = Math.Max(0, t.fear - 1);
                    t.spite = Math.Max(0, t.spite - 1);
                }
            }
            foreach (var s in book.secrets)
            {
                if (Now >= s.expires || s.verdict != "" || s.know.Count >= 8) continue;
                Relay(s);
            }
        }

        // News takes one hop per hour. Witnesses and later listeners can disagree.
        void Relay(Secret03 s)
        {
            if (s.know.Count == 0) return;
            var teller = s.know[s.know.Count - 1];
            if (!Ready(teller.who)) return;
            var v = voices[teller.who];
            var a = book.pending.Find(x => x.chain == s.fact);
            if (a == null) return;
            var listener = book.voices.Where(x => x.Available && x.id != s.suspect && x.id != a.judge &&
                !s.know.Exists(y => y.who == x.id))
                .OrderByDescending(x => (x.town == v.town ? 25 : 0) + (v.Bond(x.id)?.trust ?? 0)
                    + (x.ambition == "office" ? 15 : 0) + (towns.TryGetValue(v.town, out var t) && t.leaders.Contains(x.id) ? 30 : 0))
                .ThenBy(x => Number(x.id)).FirstOrDefault();
            if (listener == null) return;
            if (listener.town != v.town && !book.roads.Exists(r => r.Other(v.town) == listener.town &&
                    r.access != "closed" && Now - teller.minute >= r.minutes)) return;
            var tie = Link(listener, v.id);
            int gain = listener.ambition == "office" ? 18 : 0;
            int retaliation = listener.Bond(s.suspect)?.fear ?? 0;
            int trust = Clamp(teller.confidence - 20 + tie.trust / 4 + gain - retaliation / 3);
            bool distortion = teller.version == s.claim || Roll(100) < 25 + gain + (100 - v.caution) / 4;
            string version = distortion ? s.claim : teller.version;
            s.know.Add(new Belief03 { who = listener.id, from = v.id, version = version, confidence = trust, minute = Now });
            var rumor = Page(a, "rumor", Name(v.id) + " → " + Name(listener.id) + ". " +
                (distortion ? s.claim : "Есть сведения о потере груза в пути.") +
                (trust >= 50 ? " Рассказу доверяют" : " Рассказ вызвал сомнения") +
                " (" + trust + "/100). Доверие " + tie.trust + ", выгода " + gain + ", страх " + retaliation + ".", certainty: "rumor");
            rumor.audience.AddRange(new[] { v.id, listener.id });
            rumor.actors.Add(listener.id);
            if (!distortion || trust < 50) return;
            var distrust = Link(listener, s.suspect);
            distrust.reason = rumor.id;
            distrust.spite = Clamp(distrust.spite + 12);
        }

        void Correct(Secret03 s, Thread03 a)
        {
            foreach (var believer in s.know.Where(k => k.version == s.claim))
            {
                if (!Ready(believer.who) || voices[believer.who].town != a.town) continue;
                var tie = voices[believer.who].Bond(s.suspect);
                if (tie != null && believer.confidence >= 50) tie.spite = Math.Max(0, tie.spite - 12);
                believer.version = "cleared";
                believer.confidence = s.proof;
                believer.from = a.judge;
                believer.minute = Now;
                var correction = Page(a, "correction", Name(believer.who) + " получает опровержение от совета.");
                correction.audience.Add(believer.who);
            }
        }

        void FamilyRecord(Household03 h, long id)
        {
            if (h.archives.Count == 12) h.archives.RemoveAt(0);
            h.archives.Add(id);
        }

        partial void Consequence(Thread03 a, string code, Page03 page)
        {
            RememberTrade(a, code, page);
            if (!voices.TryGetValue(a.lead, out var v)) return;
            var house = HouseOf(v);
            FamilyRecord(house, page.id);
            if (code == "relief")
            {
                house.debts++;
                var tie = Link(v, a.ally);
                tie.debt = Clamp(tie.debt + (int)Math.Min(a.quantity, 100));
                tie.promise = "ответная помощь";
                tie.expires = Now + 1440 * world.daysPerYear;
                tie.reason = page.id;
            }
            if (code == "failed") house.prestige = Clamp(house.prestige - 4, -100, 100);
            if (code != "relief" && code != "accord" && code != "reform") return;
            house.prestige = Clamp(house.prestige + 4, -100, 100);
            if (!v.Available) return;
            v.honours++;
            if (v.honours == 3)
            {
                v.epithet = PersonOf(v.id)?.female == true ? "Хранительница слова" : "Хранитель слова";
                Page(a, "honour", Name(v.id) + " получает прозвище «" + v.epithet + "».");
            }
        }
    }
}
