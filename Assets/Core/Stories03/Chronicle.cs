using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    // One-way boundary for an optional local writer. It receives immutable public text
    // only. No returned value is ever stored back into the simulation or its save.
    public interface IChronicleWriter03
    {
        string Paraphrase(string confirmedLine);
    }

    public sealed class StoryRow03
    {
        public readonly string id, date, kind, text, certainty, place;
        public readonly int minute;
        public readonly long chain, cause, related;
        public readonly string[] links;
        internal StoryRow03(World w, string id, int minute, string kind, string text, string certainty,
            string place, IEnumerable<string> links, long chain = 0, long cause = 0, long related = 0)
        {
            this.id = id;
            this.minute = minute;
            this.kind = kind;
            this.text = text;
            this.certainty = certainty;
            this.place = place;
            this.chain = chain;
            this.cause = cause;
            this.related = related;
            this.links = links.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToArray();
            int day = w.DayAtMinute(minute);
            date = $"Год {w.YearAt(day)}, день {w.Ordinal(day) + 1}, {minute / 60 % 24:00}:{minute % 60:00}";
        }
        public string Display(IChronicleWriter03 writer = null) =>
            writer != null && certainty == "fact" ? writer.Paraphrase(text) ?? text : text;
    }

    // Create a reader on the observation thread, use between ticks, retain only the rows.
    public sealed class Chronicle03
    {
        readonly World world;
        readonly StoryBook03 book;
        readonly string viewer;
        readonly Dictionary<long, Page03> index;
        public Chronicle03(World w, string viewer = "")
        {
            world = w;
            book = w.story03;
            this.viewer = viewer;
            index = book.pages.ToDictionary(p => p.id);
        }
        bool Visible(Page03 p) => p.audience.Count == 0 || p.audience.Contains(viewer);
        long PublicEdge(long id)
        {
            for (int i = 0; i < 32 && id > 0; i++)
            {
                if (!index.TryGetValue(id, out var item)) return book.summaries.Any(x => x.chain == id || x.last == id) ? id : 0;
                if (Visible(item)) return id;
                id = item.cause;
            }
            return 0;
        }
        StoryRow03 Row(Page03 p) => new StoryRow03(world, "event/" + p.id, p.minute, p.kind, p.line,
            p.certainty, p.town, p.actors, p.chain, PublicEdge(p.cause), PublicEdge(p.related));
        public StoryRow03[] Recent(int limit = 30) => book.pages.AsEnumerable().Reverse()
            .Where(Visible).Take(Math.Min(200, Math.Max(0, limit))).Select(Row).ToArray();
        public StoryRow03[] Thread(long chain)
        {
            var rows = book.pages.Where(p => p.chain == chain && Visible(p)).Select(Row).ToList();
            var old = book.summaries.Find(d => d.chain == chain || d.last == chain);
            if (old != null)
                rows.Insert(0, new StoryRow03(world, "summary/" + old.chain, old.minute, old.family, old.summary,
                    "archive", old.town, Array.Empty<string>(), old.chain));
            return rows.ToArray();
        }
        public StoryRow03[] Decisions(long eventId)
        {
            if (!index.TryGetValue(eventId, out var p) || !Visible(p)) return Array.Empty<StoryRow03>();
            return p.options.OrderByDescending(x => x.Score).ThenBy(x => x.key, StringComparer.Ordinal).Select(o =>
                new StoryRow03(world, "choice/" + p.id + "/" + o.key, p.minute, "choice",
                    $"{o.label} · {o.Score}. Цель {o.goal}, риск −{o.risk}, верность {o.loyalty}, характер {o.temper}, " +
                    $"нужда {o.need}, путь −{o.distance}, случай {o.chance}.", "estimate", p.town, p.actors, p.chain, p.id)).ToArray();
        }
        public StoryRow03[] Biography(string person) => book.pages.Where(p => Visible(p) && p.actors.Contains(person)).Select(Row).ToArray();
        public StoryRow03[] Members(string house = "") => book.voices.Where(v => house == "" || v.house == house)
            .Select(v => new StoryRow03(world, v.id, world.minute, "person",
                v.name + (v.epithet == "" ? "" : " «" + v.epithet + "»") + " · " + Status(v.status) +
                (v.id == viewer ? " · " + Goal(v.ambition) : ""), "fact", v.town, new[] { v.house })).ToArray();
        public StoryRow03[] Knowledge()
        {
            if (viewer == "") return Array.Empty<StoryRow03>();
            return book.secrets.SelectMany(s => s.know.Where(k => k.who == viewer).Select(k =>
            {
                string detail = k.version == s.claim ? s.claim : k.version == "cleared" ? "Обвинение опровергнуто." :
                    k.version == "frost" ? "Груз погиб от мороза." : k.version == "storm" ? "Груз потерян в бурю." :
                    k.version == "flood" ? "Груз смыло водой." : "Обстоятельства утраты требуют проверки.";
                return new StoryRow03(world, "knowledge/" + s.fact + "/" + viewer, k.minute, "evidence",
                    detail + " Уверенность " + k.confidence + "/100.", k.version == s.claim ? "rumor" : "testimony",
                    book.pages.FirstOrDefault(x => x.chain == s.fact)?.town ?? "", new[] { k.from, viewer }, s.fact);
            })).ToArray();
        }
        public StoryRow03[] Commitments()
        {
            var v = book.voices.Find(x => x.id == viewer);
            if (v == null) return Array.Empty<StoryRow03>();
            return v.ties.Select(t => new StoryRow03(world, "tie/" + v.id + "/" + t.with, world.minute, "bond",
                $"Доверие {t.trust}, страх {t.fear}, обида {t.spite}, долг {t.debt}. " + t.promise,
                "private", v.town, new[] { v.id, t.with }, cause: PublicEdge(t.reason))).ToArray();
        }
        public StoryRow03[] Houses() => book.houses.Select(h => new StoryRow03(world, h.id, world.minute, "house",
            $"Дом {h.name} · {Goal(h.interest)} · влияние {h.prestige}, союзы {h.allies}, долги {h.debts}, обиды {h.grudges}",
            "fact", "", new[] { h.founder, h.branchOf }.Concat(h.archives.Select(id => "event/" + id)))).ToArray();
        public StoryRow03[] Factions(string state) => book.states.Where(s => s.id == state && !s.retired)
            .SelectMany(s => s.claims.GroupBy(c => c.party).Select(f => new StoryRow03(world,
                "party/" + s.id + "/" + f.Key, world.minute, "party",
                Goal(f.Key) + " · суммарная поддержка " + f.Sum(x => x.support), "estimate",
                s.capital, f.Select(x => x.person)))).ToArray();
        public StoryRow03[] Pretenders(string state) => book.states.Where(s => s.id == state && !s.retired)
            .SelectMany(s => s.claims.Select(c => new StoryRow03(world, "claim/" + s.id + "/" + c.person,
                world.minute, "claim", Name(c.person) + " · " + Goal(c.party) + " · поддержка " + c.support,
                "estimate", s.capital, new[] { c.person, s.id }))).ToArray();
        public StoryRow03[] Thrones() => book.reigns.Select(r => new StoryRow03(world, "term/" + r.page, r.start, "reign",
            r.name + " · " + Law(r.law) + (r.end == -1 ? " · у власти" : " · полномочия завершены"),
            "fact", "", new[] { r.state, r.ruler, r.regent, "event/" + r.page })).ToArray();
        public StoryRow03[] Borders() => book.towns.Select(t =>
        {
            var s = book.states.Find(x => x.id == t.owner);
            string label = s == null ? "без правительства" : Law(s.law) + " · " + Name(s.Authority) +
                " · законность " + s.legitimacy + "/1000";
            return new StoryRow03(world, t.id, world.minute, "map", t.name + " · " + label +
                (t.occupying == "" ? "" : " · оккупация " + t.occupying), "fact", t.id,
                new[] { t.owner, t.occupying, s?.ruler, s?.regent, s?.heir });
        }).ToArray();
        public StoryRow03[] Diplomacy() => book.relations.Where(d => book.states.Count(s =>
            !s.retired && (s.id == d.a || s.id == d.b)) == 2).Select(d => new StoryRow03(world, "pact/" + d.a + "/" + d.b,
                world.minute, "pact", Treaty(d.treaty) + " · доверие " + d.trust + " · усталость " + d.fatigue +
                (d.phase == "talks" ? " · идут переговоры" : "") + (d.treaty == "war" ? " · цель — переправа" : ""),
                "fact", d.origin, new[] { d.a, d.b, d.origin, d.target, d.war }, d.arc.chain)).ToArray();
        public StoryRow03[] Peace() => book.pages.Where(p => Visible(p) && (p.kind == "peace" || p.kind == "border"))
            .Select(Row).ToArray();
        string Name(string id) => book.voices.Find(x => x.id == id)?.name ?? "совет";
        static string Status(string k) => k switch
        { "away" => "в пути", "dead" => "в архиве", "captive" => "в плену", _ => "дома" };
        static string Goal(string k) => k switch
        { "office" => "власть", "care" => "забота о близких", "craft" => "мастерство", _ => "достаток" };
        static string Law(string k) => k switch
        { "crown" => "княжество", "union" => "союз городов", _ => "выборный совет" };
        static string Treaty(string k) => k switch
        { "war" => "война", "truce" => "перемирие", "alliance" => "союз", "embargo" => "эмбарго",
            "trade" => "торговый договор", _ => "без договора" };
    }
}
