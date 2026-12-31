using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryBook03
    {
        public int nextState = 1, nextWar = 1;
        public List<Polity03> states = new List<Polity03>();
        public List<Reign03> reigns = new List<Reign03>();
        public List<Border03> borders = new List<Border03>();
        public List<Relation03> relations = new List<Relation03>();
    }

    [Serializable]
    public sealed class Polity03
    {
        public string id = "", capital = "", law = "council", ruler = "", regent = "", heir = "";
        public int legitimacy = 620, vote, reform, founded, nextPoll;
        public bool retired;
        public List<Claim03> claims = new List<Claim03>();
        public string Authority => regent != "" ? regent : ruler;
    }

    [Serializable]
    public sealed class Claim03
    {
        public string person = "", party = "";
        public int support;
    }

    [Serializable]
    public sealed class Reign03
    {
        public string state = "", ruler = "", regent = "", law = "", name = "";
        public long page;
        public int start, end = -1;
    }

    [Serializable]
    public sealed class Border03
    {
        public int minute;
        public string city = "", from = "", to = "", reason = "";
        public long page;
    }

    public sealed partial class StoryDirector03
    {
        Polity03 Realm(string key) => book.states.Find(s => s.id == key && !s.retired);
        bool Located(Polity03 s, string key) => voices.TryGetValue(key, out var v) && v.status == "resident" &&
            towns.TryGetValue(v.town, out var city) && city.owner == s.id;
        Page03 Bulletin(string family, string kind, string town, string line, string actor = "", string other = "", long cause = 0)
        {
            var a = new Thread03 { town = town, family = family, lead = actor, other = other, last = cause };
            return Page(a, kind, line);
        }

        Polity03 Constitute(Town03 town, string reason)
        {
            var s = new Polity03 { id = "s/" + book.nextState++, capital = town.id, founded = Now,
                reform = Now + world.daysPerYear * 1440 };
            book.states.Add(s);
            MoveBorder(town, s, reason);
            return s;
        }

        void MoveBorder(Town03 town, Polity03 to, string reason)
        {
            if (town.owner == to.id) return;
            var old = Realm(town.owner);
            var note = Bulletin("law", "border", town.id, Name(town.id) + " · " + reason, to.id, town.owner);
            book.borders.Add(new Border03 { minute = Now, from = town.owner, to = to.id,
                city = town.id, page = note.id, reason = reason });
            town.owner = to.id;
            town.tension = 12;
            if (old == null) return;
            var capital = book.towns.FirstOrDefault(t => t.owner == old.id);
            if (capital == null)
            {
                old.retired = true;
                EndReign(old);
            }
            else if (old.capital == town.id) old.capital = capital.id;
            old.nextPoll = 0;
            to.nextPoll = 0;
        }

        void Candidates(Polity03 state)
        {
            var candidates = book.voices.Where(v => Ready(v.id) && Located(state, v.id)).ToList();
            var families = candidates.GroupBy(v => v.house).ToDictionary(g => g.Key, g => g.Count());
            var parties = candidates.GroupBy(v => v.ambition).ToDictionary(g => g.Key, g => g.Count());
            state.claims = candidates.Select(v =>
            {
                int ties = v.ties.Sum(t => t.trust - t.spite) / 30;
                int votes = (Support04?.Invoke(Number(v.id)) ?? 0) + families[v.house] * 4 + v.influence + ties + v.esteem / 4 +
                    Math.Min(16, parties[v.ambition] * 2);
                if (towns[v.town].leaders.Contains(v.id)) votes += 120;
                return new Claim03 { person = v.id, support = votes, party = v.ambition };
            }).OrderByDescending(x => x.support).ThenBy(x => Number(x.person)).Take(8).ToList();
        }

        string Successor(Polity03 s, string id)
        {
            var p = PersonOf(id);
            if (p == null) return "";
            return p.childIds.Select(child=>PersonOf(P(child))).Where(k => k != null && !k.dead && Located(s, P(k.id)))
                .OrderBy(k => k.birth).ThenBy(k => k.id).Select(k => P(k.id)).FirstOrDefault() ?? "";
        }
        void EndReign(Polity03 s)
        {
            var prior = book.reigns.FindLast(r => r.state == s.id && r.end < 0);
            if (prior != null) prior.end = Now;
        }
        void Resolve(Polity03 s)
        {
            var town = towns[s.capital];
            bool absent = !Located(s, s.ruler);
            bool minor = !absent && voices[s.ruler].age < 16;
            bool needRegent = minor && (!Ready(s.regent) || !Located(s, s.regent));
            bool fullAge = !minor && s.regent != "";
            bool poll = s.nextPoll <= Now || s.claims.Any(c => !Ready(c.person) || !Located(s, c.person));
            if (!poll && !absent && !needRegent && !fullAge) return;
            Candidates(s);
            s.nextPoll = Now + (24 - world.Hour) * 60;
            int year = world.daysPerYear * 1440;
            bool recall = (town.tension >= 65 || s.legitimacy <= 240) && Now >= s.vote - year / 2;
            if (poll && Now >= s.reform)
            {
                string law = s.law;
                if (book.towns.Count(x => x.owner == s.id) > 1) law = "union";
                else if (s.legitimacy < 420 || town.people < 26 || Council04?.Invoke(town.id) == true) law = "council";
                else if (town.people >= 36 && s.legitimacy >= 650 && Successor(s, s.ruler) != "") law = "crown";
                if (law != s.law)
                {
                    var line = law == "crown" ? "Возникло королевство. Правящий дом закрепил за детьми право на трон." :
                        law == "union" ? "Города учредили союз. У столицы больше нет исключительного голоса." :
                        "Сход вернул выборность власти после ослабления правящего дома.";
                    Bulletin("law", "reform", town.id, line, s.ruler, s.id);
                    s.law = law;
                }
                s.reform = Now + year;
            }
            string chief = s.ruler;
            string reason = "Решение совета";
            if (absent || recall || s.law != "crown" && Now >= s.vote)
            {
                string heir = absent && !recall && s.law == "crown" ? Successor(s, chief) : "";
                var winner = s.claims.FirstOrDefault(c => !recall || c.person != s.ruler);
                if (heir != "") { chief = heir; reason = "Право старшего ребёнка"; }
                else if (winner != null)
                {
                    chief = winner.person;
                    reason = recall ? "Вотум недоверия" : s.law == "crown" ? "Прямая линия прервалась, выбор домов" : "Выборы";
                    if (recall)
                    {
                        town.tension /= 3;
                        s.legitimacy = 510;
                    }
                }
                else if (absent) chief = "";
                s.vote = Now + year;
            }
            string regent = chief != "" && voices[chief].age < 16 ? s.claims.FirstOrDefault()?.person ?? "" : "";
            s.heir = s.law == "crown" ? Successor(s, chief) : "";
            if (s.ruler == chief && s.regent == regent &&
                (chief == "" || (book.reigns.FindLast(x => x.state == s.id)?.law ?? s.law) == s.law)) return;
            EndReign(s);
            s.ruler = chief;
            s.regent = regent;
            if (chief == "")
            {
                Bulletin("law", "vacant", town.id, "Власть временно перешла к общему собранию.", s.id);
                return;
            }
            var name = Name(chief);
            string title = s.law == "crown" ? PersonOf(chief)?.female == true ? "Королева" : "Король" :
                s.law == "union" ? "Председатель союза" : "Староста";
            var note = Bulletin("law", "reign", town.id, (fullAge && !absent ? "Совершеннолетие" : reason) +
                ". " + title + " — " + name + "." + (regent == "" ? "" : " Регент — " + Name(regent) + "."), chief, regent);
            FamilyRecord(HouseOf(voices[chief]), note.id);
            book.reigns.Add(new Reign03 { state = s.id, ruler = chief, regent = regent, law = s.law, name = name,
                start = Now, page = note.id });
        }
    }
}
