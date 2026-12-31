using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    [Serializable]
    public sealed class Mark04
    {
        public int minute, x, z;
        public bool located;
        public string kind, actor, target, text;
        public long cause, page03;
        public Mark04 Copy() => (Mark04)MemberwiseClone();
    }

    [Serializable]
    public sealed class Frame04
    {
        public int minute;
        public List<Mark04> rows = new List<Mark04>();
    }

    [Serializable]
    public sealed class Watch04
    {
        public int id;
        public bool inherit;
    }

    public sealed partial class Legacy04
    {
        public List<Watch04> watches = new List<Watch04>();
        public List<Frame04> frames = new List<Frame04>();
        public List<Mark04> events = new List<Mark04>();
        public int lastWatch = -1;
    }

    public sealed class Family04
    {
        public int id, mother, father, guardian, partner, heir;
        public bool missing, more;
        public int[] children;
    }

    public sealed partial class LegacyDirector04
    {
        public Profile04 Profile(int id) => Get(id)?.Copy();
        public string[] Dynasty(int id)
        {
            var house = world.story03.houses.Find(h => h.id == Get(id)?.house);
            return house == null ? Array.Empty<string>() : new[] { house.id, house.name, house.branchOf, house.founder }
                .Concat(data.relics.Where(i => i.house == house.id).Select(i => i.id + " · " + i.keeper)).ToArray();
        }
        public Custom04 Culture(int id) => Custom(Get(id)?.culture)?.Copy();
        public Faith04 Belief(int id) => Faith(Get(id)?.faith)?.Copy();
        public Dictionary<int,string> CultureMap() => data.profiles.Where(r => !r.deceased).ToDictionary(r => r.id,r => r.culture);
        public string[] Knowledge(int observer) => data.accounts.Where(a => a.person == observer)
            .Select(a => a.topic + " · " + a.story + " · " + a.confidence + " · " +
                (a.direct ? "очевидец" : a.hidden ? "источник скрыт" : P(a.source))).ToArray();
        public Mark04[] Biography(int id) => data.events.Where(e => e.actor == P(id) || e.target == P(id)).Select(e => e.Copy()).ToArray();
        public Family04[] Tree(int id,int depth = 3)
        {
            var result = new List<Family04>();
            var queue = new Queue<(int id,int level)>();
            var seen = new HashSet<int>();
            queue.Enqueue((id,0));
            while (queue.Count > 0 && result.Count < 256)
            {
                var node = queue.Dequeue();
                if (node.id <= 0 || !seen.Add(node.id)) continue;
                var p = FindPerson(node.id);
                if (p == null) { result.Add(new Family04 { id = node.id, missing = true, children = Array.Empty<int>() }); continue; }
                var item = new Family04 { id = p.id, mother = p.motherId, father = p.fatherId, guardian = p.guardianId,
                    partner = p.partnerId, children = p.childIds.ToArray(), heir = p.heirId };
                result.Add(item);
                foreach (int child in new[]{item.mother,item.father,item.guardian,item.partner,item.heir}.Concat(item.children))
                {
                    if (child <= 0 || seen.Contains(child)) continue;
                    if (node.level >= Math.Min(depth,6) || result.Count+queue.Count >= 256) item.more = true;
                    else queue.Enqueue((child,node.level+1));
                }
            }
            return result.ToArray();
        }
        public bool Follow(int id,bool inherit)
        {
            if (FindPerson(id) == null || data.watches.Count >= 32 || data.watches.Any(w => w.id == id)) return false;
            data.watches.Add(new Watch04 { id = id, inherit = inherit });
            return true;
        }
        public void Unfollow(int id) => data.watches.RemoveAll(w => w.id == id);

        static bool State(string kind) => kind == "city" || kind == "rule" || kind == "war" || kind == "site" || kind == "kin";
        void Event(string kind,string actor,string target,string text,long cause,int? x = null,int? z = null,long page = 0)
        {
            data.events.Add(new Mark04 { minute = world.minute, kind = kind, actor = actor, target = target,
                text = text, cause = cause, page03 = page, located = x.HasValue && z.HasValue, x = x ?? 0, z = z ?? 0 });
        }

        public Frame04 History(int minute)
        {
            if (minute > world.minute || data.frames.Count == 0 || minute < data.frames[0].minute) return null;
            var frame = data.frames.Last(f => f.minute <= minute);
            var view = new Frame04 { minute = minute };
            var map = frame.rows.ToDictionary(e => (e.kind,e.actor));
            foreach (var e in data.events.Where(e => e.minute >= frame.minute && e.minute <= minute && State(e.kind)))
                map[(e.kind,e.actor)] = e;
            view.rows.AddRange(map.Values.OrderBy(e => e.kind,StringComparer.Ordinal).ThenBy(e => e.actor,StringComparer.Ordinal)
                .Select(e => e.Copy()));
            return view;
        }
        public Mark04[] Changes(int from,int through) => data.events.Where(e => e.minute >= from && e.minute <= through)
            .Select(e => e.Copy()).ToArray();
        public string Era(int minute)
        {
            var e = data.events.FindLast(q => q.minute <= minute && (q.kind == "split" || q.kind == "war" ||
                q.kind == "faith" || q.kind == "rule" || q.kind == "culture"));
            if (e == null || History(minute) == null) return "Неизвестно";
            return (e.kind switch { "split" => "Век раскола", "war" => "Век походов", "faith" => "Век обетов",
                "culture" => "Век переселений", _ => "Время правителей" }) + " · " + e.actor + " · " + e.text + " · " + e.minute;
        }

        readonly Dictionary<string,string> cache = new Dictionary<string,string>();
        void Record()
        {
            if (cache.Count == 0 && data.frames.Count > 0)
                foreach (var e in History(world.minute).rows) cache[e.kind+e.actor] = e.target+"|"+e.text;
            void Update(string kind,string key,string value,string text)
            {
                if (cache.TryGetValue(kind+key,out var old) && old == value+"|"+text) return;
                cache[kind+key] = value+"|"+text;
                Event(kind,key,value,text,0);
            }
            foreach (var t in world.story03.towns)
                Update("city",t.id,t.owner,t.people == 0 ? "Нет жителей" : t.name);
            foreach (var s in world.story03.states)
                Update("rule",s.id,s.retired ? "" : s.ruler,s.retired ? "Угасло" : s.law+" "+s.regent);
            foreach (var d in world.story03.relations)
                Update("war",d.road,d.war,d.treaty);
            if (data.last < 0 || world.Hour == 0 || data.profiles.Count != recorded || world.events.Count > 0 && world.events[world.events.Count-1].when > data.last)
            {
                foreach (var r in data.profiles)
                {
                    var p = FindPerson(r.id);
                    if (p != null) Update("kin",P(r.id),r.house,$"{p.motherId}/{p.fatherId}/{p.guardianId}/{p.partnerId}/{p.heirId}/{p.deathDay}");
                }
                recorded = data.profiles.Count;
            }
            if (data.watches.Count > 0)
            {
                foreach (var watch in data.watches)
                {
                    foreach (var e in world.story03.pages.Where(e => e.minute > data.lastWatch && e.audience.Count == 0 &&
                        e.certainty == "fact" && e.actors.Contains(P(watch.id))))
                        Event("watch",P(watch.id),e.town,e.line,0,page:e.id);
                    var p = FindPerson(watch.id);
                    if (watch.inherit && p?.dead == true)
                    {
                        int next = p.childIds.FirstOrDefault(Alive);
                        if (next != 0 && !data.watches.Exists(x => x.id == next))
                        {
                            Event("heir",P(p.id),P(next),"Слежение перешло к потомку",0);
                            watch.id = next;
                        }
                    }
                }
            }
            data.lastWatch = world.minute;
            if (data.frames.Count == 0) data.frames.Add(new Frame04 { minute = world.minute });
            if (data.frames[0].rows.Count == 0 || world.minute - data.frames.Last().minute >= 4*Year*1440)
            {
                var frame = History(world.minute);
                if (data.frames[0].rows.Count == 0) data.frames[0] = frame;
                else data.frames.Add(frame);
                if (data.frames.Count > 16)
                {
                    data.frames.RemoveAt(0);
                    data.events.RemoveAll(e => e.minute < data.frames[0].minute);
                }
            }
        }
        int recorded;
    }
}
