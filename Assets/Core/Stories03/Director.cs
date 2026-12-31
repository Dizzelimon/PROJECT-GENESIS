using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {
        StoryDirector03 stories;
        public StoryDirector03 Stories03 => stories ??= new StoryDirector03(w);
        partial void StoryHour03(Exchange03 exchange) => Stories03.Advance(exchange);
    }

    // One observer-independent director per loaded Life. All persistent fields live on World.
    public sealed partial class StoryDirector03
    {
        readonly World world;
        readonly StoryBook03 book;
        readonly Dictionary<string, Voice03> voices = new Dictionary<string, Voice03>();
        readonly Dictionary<string, Town03> towns = new Dictionary<string, Town03>();
        Exchange03 bus;
        int Now => world.minute;
        internal StoryDirector03(World w)
        {
            world = w;
            bus = w.exchange03;
            book = w.story03;
            foreach (var t in book.towns) towns.Add(t.id, t);
            foreach (var v in book.voices) voices.Add(v.id, v);
        }

        static string P(int id) => "p/" + id.ToString(CultureInfo.InvariantCulture);
        static int Number(string key) => key != null && key.Length > 2 &&
            int.TryParse(key.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out int i) ? i : 0;
        internal Func<int, Person> PersonLookup04;
        internal Func<int, string, int> Experience04;
        internal Func<int, int> Support04;
        internal Func<string, bool> Council04;
        Person PersonOf(string id) => id.StartsWith("p/", StringComparison.Ordinal) ? (PersonLookup04 ?? world.Citizen)(Number(id)) : null;
        int Roll(int n) => Dice.Below(ref book.rng, n);
        long Id() => bus.nextSignal++;
        static int Clamp(int x, int lo = 0, int hi = 100) => Math.Max(lo, Math.Min(hi, x));
        bool Ready(string key) => voices.TryGetValue(key, out var v) && v.Available && PersonOf(key)?.dead != true;
        string Name(string key) => voices.TryGetValue(key, out var v) ? v.name :
            towns.TryGetValue(key, out var t) ? t.name : key;
        void Warn(string message)
        {
            if (book.diagnostics.Count >= 32) book.diagnostics.RemoveAt(0);
            book.diagnostics.Add(message);
        }
        Voice03 Voice(string key)
        {
            if (!voices.TryGetValue(key, out var v))
            {
                v = new Voice03 { id = key, name = "Житель №" + Number(key) };
                voices.Add(key, v);
                book.voices.Add(v);
            }
            return v;
        }
        Town03 Town(string key)
        {
            if (!towns.TryGetValue(key, out var t))
            {
                t = new Town03 { id = key, name = key };
                towns.Add(key, t);
                book.towns.Add(t);
            }
            return t;
        }
        void Residents()
        {
            var home = Town("c/1");
            if (home.stamp == 0)
            {
                home.name = world.name;
                home.people = world.Alive;
                home.food = world.food;
            }
            foreach (var p in world.people)
            {
                var v = Voice(P(p.id));
                v.name = p.Name;
                v.age = p.Age(world.Day);
                if (p.dead) v.status = "dead";
            }
        }

        bool Snapshot(Signal03 m)
        {
            switch (m.kind)
            {
                case "City":
                    var t = Town(m.actor);
                    if (m.minute < t.stamp) return true;
                    t.name = m.key;
                    t.occupying = m.target;
                    t.people = (int)Math.Min(int.MaxValue, Math.Max(0, m.amount));
                    t.stamp = m.minute;
                    t.leaders = m.participants.Distinct().OrderBy(Number).ToList();
                    return true;
                case "Citizen":
                    var v = Voice(m.actor);
                    if (v.status == "dead" || m.minute < v.stamp) return true;
                    v.status = m.key;
                    v.stamp = m.minute;
                    v.town = m.place;
                    v.age = (int)Math.Min(999, Math.Max(0, m.amount));
                    return true;
                case "Stock":
                    var city = Town(m.actor);
                    if (m.minute < city.stamp) return true;
                    if (m.key == "food") city.food = m.amount;
                    if (m.key == "money") city.money = m.amount;
                    return true;
                case "Route":
                    var r = book.roads.Find(x => x.id == m.actor);
                    if (r == null) book.roads.Add(r = new Road03 { id = m.actor });
                    if (m.minute < r.stamp) return true;
                    r.a = m.place;
                    r.b = m.target;
                    r.access = m.key;
                    r.minutes = (int)Math.Min(525600, Math.Max(1, m.amount));
                    r.stamp = m.minute;
                    return true;
                default: return false;
            }
        }

        internal void Advance(Exchange03 exchange)
        {
            if (book.lastHour >= Now) return;
            bus = exchange;
            if (book.lastHour < 0) book.rng = Dice.Hash(world.seed, 303, 719);
            if (rules == null && book.lastHour < 0) Warn("Chronicles.txt missing. Configure Stories03 before ticking.");
            if (book.lastHour < 0 || world.Hour == 0 || world.people.Count > voices.Count) Residents();
            var facts = new List<Signal03>();
            foreach (var m in bus.results.OrderBy(m => m.minute).ThenBy(m => m.id))
            {
                if (Snapshot(m)) continue;
                int index = book.processed.BinarySearch(m.id);
                if (index >= 0) continue;
                book.processed.Insert(~index, m.id);
                if (m.kind == "Death") Voice(m.target).status = "dead";
                facts.Add(m);
            }
            Society();
            foreach (var m in facts) Input(m);
            foreach (var arc in book.pending.ToArray())
            {
                if (arc.due > Now && arc.expires > Now && Ready(arc.lead)) continue;
                if (arc.order != 0)
                {
                    if (Now >= arc.expires) Finish(arc, "timeout", "Вестей о доставке нет. Итог остаётся неизвестным.");
                    continue;
                }
                if (!Ready(arc.lead) || arc.expires <= Now)
                    Finish(arc, "abandoned", "Дело закрыто. Инициатор выбыл или истёк срок решения.");
                else if (arc.family == "cargo") Hear(arc);
                else Develop(arc);
            }
            Ambient();
            Government();
            Archive();
            book.lastHour = Now;
        }
        partial void Society();
        partial void Ambient();
        partial void Develop(Thread03 a);
        partial void Government();
        partial void Archive();
        partial void Consequence(Thread03 a, string code, Page03 page);
        partial void OtherFact(Signal03 m, ref bool handled);

        Page03 Page(Thread03 a, string kind, string line, long id = 0, string certainty = "fact")
        {
            if (id == 0) id = Id();
            if (a.chain == 0) a.chain = id;
            var page = new Page03 { id = id, chain = a.chain, cause = a.last, minute = Now,
                family = a.family, kind = kind, line = line, town = a.town, certainty = certainty };
            foreach (string key in new[] { a.lead, a.other, a.judge, a.witness, a.ally })
                if (key.Length > 0 && !page.actors.Contains(key) &&
                    !(a.family == "cargo" && key == a.witness && kind != "witness" && kind != "hearing")) page.actors.Add(key);
            book.pages.Add(page);
            switch(kind)
            {
                case "war": case "peace": case "reform": case "border": case "claim":
                case "break": case "alliance": case "trade": case "reign": case "embargo":
                    world.Note042(kind,a.town,line);
                    break;
            }
            a.last = id;
            return page;
        }
        Option03 Decide(Thread03 a, string who, params Option03[] options)
        {
            foreach (var o in options)
            {
                o.chance = Roll(13) - 6;
                o.loyalty += Experience04?.Invoke(Number(who), o.key) ?? 0;
            }
            var winner = options.OrderByDescending(o => o.Score).ThenBy(o => o.key, StringComparer.Ordinal).First();
            var page = Page(a, "choice", Name(who) + " — " + winner.label + ".");
            if (!page.actors.Contains(who)) page.actors.Add(who);
            page.options.AddRange(options);
            return winner;
        }
        void Finish(Thread03 a, string code, string line)
        {
            var p = Page(a, code, line);
            book.pending.Remove(a);
            foreach (string id in new[] { a.lead, a.other }.Distinct())
            {
                var person = PersonOf(id);
                if (person != null && !person.dead && voices[id].status != "dead") world.Recall03(person, line);
            }
            Consequence(a, code, p);
        }
    }
}
