using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public partial class World
    {
        public Legacy04 beliefs04 = new Legacy04();
    }

    [Serializable]
    public sealed partial class Legacy04
    {
        public int schema = 1, last = -1;
        public List<Profile04> profiles = new List<Profile04>();
        public List<Relic04> relics = new List<Relic04>();
        public List<string> extinct = new List<string>();
        public List<Marriage04> contracts = new List<Marriage04>();
    }

    [Serializable]
    public sealed class Marriage04
    {
        public int a, b, day, end = -1;
        public string dowry = "";
    }

    [Serializable]
    public sealed class Relic04
    {
        public string id, house, keeper, name;
        public int contestedUntil;
    }

    [Serializable]
    public sealed partial class Profile04
    {
        public int id, look, hair, eyes, skin, height, build, face, recovery, teacher;
        public string home, culture, house;
        public bool deceased;
        public Profile04 Copy() => (Profile04)MemberwiseClone();
    }

    public sealed partial class Life
    {
        LegacyDirector04 legacy;
        public LegacyDirector04 Beliefs04 => legacy ??= new LegacyDirector04(w, Stories03);
        partial void BeliefsHour04(Exchange04 exchange) => Beliefs04.Hour(exchange);
    }

    public sealed partial class LegacyDirector04
    {
        readonly World world;
        readonly Legacy04 data;
        readonly Dictionary<int,Profile04> profiles = new Dictionary<int,Profile04>();
        readonly Dictionary<int,Voice03> voices = new Dictionary<int,Voice03>();
        Func<int, Person> lookup;
        readonly Dictionary<int,Person> local = new Dictionary<int,Person>();
        Person FindPerson(int id) => local.TryGetValue(id,out var cached) ? cached : lookup(id);
        int Day => world.Day;
        int Year => world.daysPerYear;
        static string P(int id) => "p/" + id;
        static int Id(string key) => key != null && key.StartsWith("p/", StringComparison.Ordinal) &&
            int.TryParse(key.AsSpan(2), out int n) && n > 0 ? n : 0;
        static int Limit(int x) => Math.Max(0, Math.Min(100, x));
        int Draw(int id, int salt, int count) => (int)(Dice.Hash(world.seed, id, salt) % count);
        Profile04 Get(int id) => profiles.TryGetValue(id, out var p) ? p : null;
        Voice03 Voice(int id) => voices.TryGetValue(id, out var v) ? v : null;
        bool Alive(int id) => Voice(id) is Voice03 v && v.status != "dead" && FindPerson(id)?.dead == false;
        bool Here(int id, string town) => Voice(id)?.town == town && Voice(id)?.status == "resident" && Alive(id);
        bool Adult(int id, string town) => Here(id, town) && FindPerson(id).Age(Day) >= 18;

        internal LegacyDirector04(World w, StoryDirector03 stories)
        {
            world = w;
            data = w.beliefs04 ??= new Legacy04();
            if (data.schema != 1) throw new NotSupportedException("Beliefs04 schema");
            foreach (var row in data.profiles) profiles.Add(row.id,row);
            foreach (var v in w.story03.voices) voices[Id(v.id)] = v;
            recorded = data.profiles.Count;
            lookup = w.Citizen;
            stories.PersonLookup04 = id => FindPerson(id);
            stories.Experience04 = Weight;
            stories.Support04 = Support;
            stories.Council04 = Council;
        }

        public void Configure(string customs, Func<int,Person> lookup = null)
        {
            this.lookup = lookup ?? world.Citizen;
            traditions = Parse(customs);
        }

        internal void Hour(Exchange04 exchange)
        {
            if (data.last >= world.minute) return;
            bool daily = data.last < 0 || world.Hour == 0;
            if (voices.Count != world.story03.voices.Count || daily)
                foreach (var v in world.story03.voices) voices[Id(v.id)] = v;
            if (daily || profiles.Count < voices.Count || exchange.facts.Count > 0 ||
                world.exchange03.results.Any(x => x.kind == "Death" || x.kind == "Citizen"))
                Sync();
            if (exchange.facts.Count > 0)
                foreach (var fact in exchange.facts.OrderBy(x => x.minute).ThenBy(x => x.id)) Receive(fact);
            // The local list is stable only inside this simulation step. Caravans still use the global lookup.
            try
            {
                if (daily)
                {
                    foreach (var person in world.people) local[person.id] = person;
                    Families();
                    Community(exchange);
                    foreach (var row in data.profiles)
                        if (Here(row.id,row.home)) Learn(row,exchange);
                }
                Record();
            }
            finally
            {
                if (daily) local.Clear();
            }
            data.last = world.minute;
        }

        void Sync()
        {
            foreach (var v in world.story03.voices)
            {
                int id = Id(v.id);
                if (Get(id) is Profile04 existing)
                {
                    if (existing.home != v.town && v.status == "resident")
                    {
                        existing.home = v.town;
                        existing.moved = true;
                    }
                    continue;
                }
                var p = FindPerson(id);
                if (p == null) continue;
                var m = Get(p.motherId);
                var f = Get(p.fatherId);
                var teacher = Get(p.guardianId) ?? m ?? f;
                int Gene(int? mother, int? father, int salt, int count, int initial)
                {
                    if (mother == null && father == null) return initial;
                    if (Draw(id, salt+500, 48) == 0) return Draw(id,salt+900,count);
                    return (Draw(id,salt,2) == 0 ? mother ?? father : father ?? mother) ?? initial;
                }
                int look = Models.Look(p);
                var row = new Profile04 {
                    id = id, home = v.town, house = v.house, look = look,
                    hair = Gene(m?.hair,f?.hair,101,12,look), skin = Gene(m?.skin,f?.skin,102,12,look),
                    eyes = Gene(m?.eyes,f?.eyes,103,8,Draw(id,p.look+3,8)),
                    height = Gene(m?.height,f?.height,104,21,Draw(id,p.look+4,21)),
                    build = Gene(m?.build,f?.build,105,9,Draw(id,p.look+5,9)),
                    face = Gene(m?.face,f?.face,106,16,Draw(id,p.look+6,16)),
                    recovery = Gene(m?.recovery,f?.recovery,109,3,Draw(id,808,3)),
                    teacher = teacher?.id ?? 0, culture = teacher?.culture ?? "culture/" + (1+Draw(id,607,6)),
                    values = p.trait == Trait.Gentle ? 80 : 25 + Draw(id,706,51),
                    sceptic = Draw(id,747,100), hope = 50
                };
                if (m != null || f != null)
                    foreach (var other in data.profiles.Where(r => r.house == v.house))
                        if (row.hair == other.hair && row.eyes == other.eyes && row.face == other.face &&
                            row.height == other.height && row.build == other.build && row.skin == other.skin)
                            row.face = (row.face + 1) % 16;
                profiles.Add(id,row);
                data.profiles.Add(row);
                if (!p.dead && !data.relics.Exists(r => r.house == v.house))
                    data.relics.Add(new Relic04 { id = "relic/" + (data.relics.Count+1), house = v.house,
                        keeper = v.id, name = Draw(id,331,2) == 0 ? "Резная печать" : "Медная пряжка" });
            }
        }

        void Families()
        {
            foreach (var pact in data.contracts.Where(c => c.end < 0))
                if (!Alive(pact.a) || !Alive(pact.b) || FindPerson(pact.a).partnerId != pact.b) pact.end = Day;
            foreach (var r in data.profiles)
            {
                var p = FindPerson(r.id);
                if (p == null || r.deceased) continue;
                if (p.dead || Voice(r.id)?.status == "dead")
                {
                    r.deceased = true;
                    foreach (var item in data.relics.Where(i => i.keeper == P(p.id)))
                    {
                        var heirs = p.childIds.Where(Alive).OrderByDescending(Support).ThenBy(i => i).ToList();
                        int heir = Alive(p.heirId) ? p.heirId : heirs.FirstOrDefault();
                        item.keeper = heir > 0 ? P(heir) : r.house;
                        if (heirs.Count > 1)
                        {
                            item.contestedUntil = Day + Year;
                            Conflict("division",Get(heirs.First(i => i != heir)),item.id,0);
                        }
                        Event("legacy",item.id,item.keeper,"Смена хранителя",0);
                    }
                    foreach (int child in p.childIds)
                        if (Get(child) is Profile04 orphan) orphan.grief = Limit(orphan.grief + 60);
                    continue;
                }
                int mate = p.partnerId;
                if (mate <= r.id || !Adult(r.id,r.home) || !Adult(mate,r.home) ||
                    data.contracts.Any(c => c.a == r.id && c.b == mate && c.end < 0)) continue;
                var q = FindPerson(mate);
                if (q.partnerId != r.id || world.Related(p,q) || p.Affinity(mate) < 30 || q.Affinity(r.id) < 30) continue;
                var union = new Marriage04 { a = r.id, b = mate, day = Day };
                data.contracts.Add(union);
                var token = data.relics.Find(i => i.keeper == P(p.id) && i.contestedUntil <= Day);
                if (token != null && r.values >= 50)
                {
                    token.keeper = P(mate);
                    union.dowry = token.id;
                }
                Event("union",P(r.id),P(mate),"Семейный договор " + union.dowry,0);
            }
            var active = new HashSet<string>(data.profiles.Where(r => !r.deceased).Select(r => r.house));
            foreach (var house in world.story03.houses)
                if (!active.Contains(house.id) && !data.extinct.Contains(house.id) && data.profiles.Exists(r => r.house == house.id))
                {
                    data.extinct.Add(house.id);
                    Event("extinct",house.id,"","Последняя ветвь угасла",0);
                }
        }
    }
}
