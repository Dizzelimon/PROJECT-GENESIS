using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    [Serializable]
    public sealed class Faith04
    {
        public string id, parent = "", city, topic, symbol, rite, taboo, site, teaching;
        public int founder, keeper, day, authority, last, closed, holiday, nextSplit;
        public bool faded;
        public long cause;
        public Faith04 Copy() => (Faith04)MemberwiseClone();
    }

    [Serializable]
    public sealed class Custom04
    {
        public string id, name, rite, naming, funeral, feast, craft, authority, parent;
        public int welcome;
        public Custom04 Copy() => (Custom04)MemberwiseClone();
    }

    public sealed partial class Legacy04
    {
        public List<Faith04> faiths = new List<Faith04>();
        public List<Custom04> offshoots = new List<Custom04>();
        public int lastCommunity = -1;
        public long nextLocal = -1;
    }

    public sealed partial class LegacyDirector04
    {
        Custom04[] traditions = Array.Empty<Custom04>();
        static Custom04[] Parse(string text)
        {
            var set = new List<Custom04>();
            foreach (var line in text.Split('\n'))
            {
                if (line.Trim() == "" || line.StartsWith("#", StringComparison.Ordinal)) continue;
                var c = line.Trim().Split('|');
                if (c.Length != 8 || !int.TryParse(c[5],out int n) || n < 0 || n > 100)
                    throw new FormatException("Traditions.txt");
                set.Add(new Custom04 { id = "culture/" + (1+set.Count), name = c[0], rite = c[1], naming = c[2],
                    funeral = c[3], feast = c[4], welcome = n, craft = c[6], authority = c[7] });
            }
            if (set.Count < 6) throw new FormatException("Six traditions required");
            return set.ToArray();
        }
        Custom04 Custom(string id) => Array.Find(traditions,c => c.id == id) ?? data.offshoots.Find(c => c.id == id);
        Faith04 Faith(string id) => data.faiths.Find(f => f.id == id && !f.faded);
        bool Open(Profile04 r) => Faith(r.faith) is Faith04 f && f.closed <= Day;
        int Support(int id)
        {
            var r = Get(id);
            if (r == null) return 0;
            return (Open(r) ? Faith(r.faith).authority/8 : 0) + r.gratitude/12 - r.grief/8;
        }
        bool Council(string city)
        {
            var group = data.profiles.Where(r => r.home == city && !r.deceased).ToArray();
            return group.Count(r => Open(r) && Custom(r.culture)?.authority == "совет") * 2 > group.Length;
        }

        void Conflict(string kind,Profile04 r,string target,long cause)
        {
            if (r == null || !Adult(r.id,r.home) ||
                data.events.Any(e => e.kind == kind && e.actor == P(r.id) && world.minute-e.minute < Year*1440)) return;
            bool peace = Weight(r.id,"mediate") + (Custom(r.culture)?.welcome ?? 50)/5 >= 10;
            string line = kind switch {
                "ruins" => "Спор за руины",
                "division" => "Раздел реликвии",
                "prophecy" => "Несбывшееся предсказание",
                "succession" => "Два наследника хранителя",
                "return" => "Возвращение семьи",
                "mercy" => "Отказ от мести",
                _ => "Паломничество"
            };
            var city = world.story03.towns.Find(t => t.id == r.home);
            if (city != null) city.tension = Limit(city.tension + (peace ? -4 : 6));
            if (peace) r.gratitude = Limit(r.gratitude+12);
            else r.grief = Limit(r.grief+12);
            var f = Faith(r.faith);
            if (f != null)
            {
                f.authority = Limit(f.authority + (kind == "prophecy" ? -15 : peace ? 4 : -5));
                f.closed = peace ? Day : Day + Math.Max(2,Year/2);
            }
            Event(kind,P(r.id),target,line + (peace ? " · соглашение" : " · отказ"),cause);
        }

        void Mix(Profile04 r)
        {
            if (r.moved || (Day % Year == 0 && world.story03.roads.Exists(x => x.Other(r.home) != "" && x.access == "open")))
            {
                var contact = data.profiles.Find(q => q.culture != r.culture && Here(q.id,q.home) &&
                    (r.moved ? q.home == r.home : world.story03.roads.Exists(x => x.Other(r.home) == q.home && x.access == "open")));
                if (contact != null) r.second = contact.culture;
                r.moved = false;
            }
            var p = FindPerson(r.id);
            var a = Custom(r.culture);
            var b = Custom(r.second);
            if (a == null || b == null || a == b || a.parent != null && a.parent != "" ||
                p.generation < 1 || p.Age(Day) < 16 || Day % Year != r.id % Year) return;
            string pair = a.id + "+" + b.id;
            var mixed = data.offshoots.Find(q => q.parent == pair);
            if (mixed == null)
            {
                if (data.offshoots.Count >= 24) return;
                mixed = a.Copy();
                mixed.id = "culture/" + (100+data.offshoots.Count);
                mixed.parent = pair;
                mixed.name = a.name + " · " + b.feast;
                mixed.rite = b.rite;
                mixed.craft = b.craft;
                mixed.welcome = (a.welcome + b.welcome)/2;
                data.offshoots.Add(mixed);
                Event("culture",P(r.id),mixed.id,mixed.name,0);
            }
            r.culture = mixed.id;
            r.second = "";
        }

        void Community(Exchange04 exchange)
        {
            foreach (var o in data.pending.Where(o => world.minute-o.minute > 1440*Year).ToArray())
            {
                data.pending.Remove(o);
                foreach (var r in data.profiles.Where(r => r.order == o.id))
                {
                    r.order = 0;
                    r.reason = "Нет ответа";
                    r.stage = -1;
                }
            }
            foreach (var a in data.accounts)
                if (Day-a.day > Year && a.confidence > 0) a.confidence--;
            data.accounts.RemoveAll(a => a.confidence == 0 && Get(a.person)?.cause != a.fact);
            // Private local memories are negative IDs, separate from both exchanges.
            foreach (var e in world.events.Where(e => e.when > data.lastCommunity && e.when <= world.minute &&
                (e.kind == "Aid" || e.kind == "Feud" || e.kind == "Opened" || e.kind == "Legacy")))
            {
                var key = data.nextLocal--;
                foreach (int id in new[]{e.a,e.b})
                {
                    var r = Get(id);
                    if (r == null || !Here(id,r.home)) continue;
                    Remember(r,key,e.kind,e.kind == "Feud" ? "обида" : e.kind == "Opened" ? "труд мастеров" :
                        e.kind == "Legacy" ? "память предков" : "взаимопомощь",0,95);
                    if (e.kind == "Aid") r.gratitude = Limit(r.gratitude+8);
                    if (e.kind == "Feud") Conflict("mercy",r,P(id == e.a ? e.b : e.a),key);
                }
            }
            data.lastCommunity = world.minute;
            var groups = data.accounts.Where(a => a.confidence >= 40 && a.story != "погода")
                .ToLookup(a => a.person);
            foreach (var r in data.profiles)
            {
                if (!Here(r.id,r.home)) continue;
                Mix(r);
                if (r.sceptic >= 68 || !Adult(r.id,r.home)) continue;
                if (!groups.Contains(r.id) || groups[r.id].Count() < 2) continue;
                // Remember enforces one entry per (person, fact).
                var theme = groups[r.id].GroupBy(a => a.topic).FirstOrDefault(g => g.Count() >= 2);
                if (theme == null) continue;
                var v = Voice(r.id);
                var faith = data.faiths.Find(f => !f.faded && f.city == r.home && f.topic == theme.Key && f.parent == "");
                if (faith == null && v.influence >= 38 && theme.Any(a => a.direct) && data.faiths.Count < 64)
                {
                    var origin = theme.First();
                    var custom = Custom(r.culture);
                    faith = new Faith04 { id = "faith/" + (data.faiths.Count+1), founder = r.id, keeper = r.id,
                        city = r.home, topic = theme.Key, cause = origin.fact, day = Day, holiday = Day%Year,
                        symbol = theme.Key == "rain" ? "Серебряная капля" : "Два кольца",
                        teaching = theme.Key == "rain" ? "Небо хранит долину" : r.values > 50 ? "Община хранит дом" : "Память предков даёт защиту",
                        site = r.home, authority = v.influence, rite = custom?.rite ?? "сход", taboo = "отказ в приюте", last = Day };
                    data.faiths.Add(faith);
                    Event("faith",P(r.id),faith.id,faith.teaching,origin.fact);
                }
                if (faith == null || r.faith == faith.id || Faith(r.faith)?.parent == faith.id || !Adult(faith.keeper,r.home)) continue;
                if (faith.keeper == r.id || (v.Bond(P(faith.keeper))?.trust ?? 0)+faith.authority > r.sceptic+15 &&
                    (r.faith == "" || faith.authority > (Faith(r.faith)?.authority ?? 0)+25))
                {
                    r.faith = faith.id;
                    Event("convert",P(r.id),r.faith,faith.rite,faith.cause);
                }
            }
            foreach (var f in data.faiths.ToArray())
            {
                if (f.faded) continue;
                var flock = data.profiles.Where(r => r.faith == f.id && Adult(r.id,f.city))
                    .OrderByDescending(r => Voice(r.id).influence).ThenBy(r => r.id).ToArray();
                if (flock.Length == 0)
                {
                    if (Day-f.last >= Year)
                    {
                        f.faded = true;
                        foreach (var r in data.profiles.Where(r => r.faith == f.id && !r.deceased)) r.faith = "";
                        Event("fade",f.id,f.city,"Угасание общины",f.cause);
                    }
                    continue;
                }
                f.last = Day;
                if (!flock.Any(r => r.id == f.keeper))
                {
                    f.keeper = flock[0].id;
                    if (flock.Length >= 2) Conflict("succession",flock[1],f.id,f.cause);
                }
                if (Day <= f.day || Day%Year != f.holiday) continue;
                var ruler = world.story03.states.Find(s => s.capital == f.city && !s.retired);
                if (ruler != null) ruler.legitimacy = Math.Max(0,Math.Min(1000,ruler.legitimacy +
                    (flock.Any(r => P(r.id) == ruler.Authority) ? 8 : -2)));
                if (f.closed <= Day) Conflict("pilgrimage",flock[0],f.site,f.cause);
                if (flock.Length < 2) continue;
                int spread = flock.Max(r => r.values) - flock.Min(r => r.values);
                var parent = Faith(f.parent);
                if (parent != null && spread < 24 && parent.closed <= Day && Day-f.day >= Year*2)
                {
                    foreach (var r in flock) r.faith = parent.id;
                    f.faded = true;
                    parent.nextSplit = Day + Year*6;
                    Event("reconcile",f.id,parent.id,"Примирение на соборе",f.cause);
                }
                else if (f.parent == "" && Day >= f.nextSplit && flock.Length >= 4 && spread >= 44 && data.faiths.Count < 64 &&
                    !data.faiths.Exists(q => q.parent == f.id && !q.faded))
                {
                    var child = f.Copy();
                    child.id = "faith/" + (data.faiths.Count+1);
                    child.parent = f.id;
                    child.founder = child.keeper = flock.OrderBy(r => r.values).First().id;
                    child.day = Day;
                    child.rite = "тихий обет";
                    foreach (var r in flock.Where(r => r.values < 50)) r.faith = child.id;
                    data.faiths.Add(child);
                    Event("split",f.id,child.id,"Собор разделился",f.cause);
                }
                else
                {
                    f.authority = Limit(f.authority + (spread < 36 ? 5 : -5));
                    f.rite = Custom(flock[0].culture)?.rite ?? f.rite;
                    Event("reform",f.id,f.city,"Собор утвердил обряд · " + f.rite,f.cause);
                }
            }
        }
    }
}
