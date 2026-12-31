using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public sealed class Mark03
    {
        public string id, kind, key, phase, change, from, to;
        public Cell at;
        public int minute, progress, amount;
        public Cell[] path;
        internal bool Same(Mark03 b) => b.at.Equals(at) && b.kind == kind && b.key == key && b.phase == phase &&
            b.progress == progress && b.amount == amount && b.from == from && b.to == to;
    }
    public sealed class View03
    {
        public int minute;
        public List<Mark03> marks = new List<Mark03>();
        public List<string> removed = new List<string>();
    }
    public sealed class Stock03
    {
        public string item;
        public long opening, made, received, used, sent, lost, closing;
        public int free, reserved, capacity, staged;
    }
    public sealed class Quote03
    {
        public int basePrice = 8, supply, demand, scarcity, season, distance, duty, price, haul;
    }
    public sealed class Supply03
    {
        public string phase, reason, destination;
        public int count, food, daily, nextMeal, morale, equipment, nextMove;
        public int[] people;
    }

    public sealed partial class Life
    {
        public View03 FrontierView03(Cell min, Cell max, View03 previous = null)
        {
            var frame = new View03 { minute = w.minute };
            var old = previous?.marks.ToDictionary(m => m.id) ?? new Dictionary<string, Mark03>();
            bool Visible(Cell at) => at.x >= min.x && at.z >= min.z && at.x <= max.x && at.z <= max.z;
            void Mark(string id, string kind, string key, Cell at, int n, string phase = "", int progress = 0,
                string from = "", string to = "", FrontierRoad03 road = null)
            {
                if (road == null ? !Visible(at) : !road.path.Any(Visible))
                    return;
                var m = new Mark03
                {
                    id = id,
                    kind = kind,
                    key = key,
                    at = at,
                    amount = n,
                    phase = phase,
                    progress = progress,
                    from = from,
                    to = to,
                    minute = frame.minute,
                    path = road?.path.ToArray()
                };
                m.change = old.TryGetValue(id, out var before) ? (m.Same(before) ? "same" : "changed") : "new";
                frame.marks.Add(m);
                old.Remove(id);
            }
            foreach (var c in F03.cities)
            {
                Mark(c.id, "city", c.name, c.at, Head03(c), c.rank);
                if (c.hungry)
                    Mark(c.id + "/need", "indicator", "food", c.at, Free03(c.id, "food"));
                if (c.occupation != "")
                    Mark(c.id + "/flag", "indicator", c.occupation, c.at, 1);
                if (c.id == "c/1")
                    foreach (var h in w.houses)
                        Mark("building/" + h.id, "building", h.kind.ToString(), h.at, h.progress);
                foreach (var b in c.buildings.Concat(c.queue))
                    Mark(c.id + "/b/" + b.id, "building", b.kind, b.at, b.hours, b.district);
            }
            foreach (var r in F03.roads)
                Mark(r.id, "road", r.pier ? "pier" : r.bridge ? "bridge" : r.climb > 10 ? "pass" : "road", r.path[0], r.minutes,
                    !Open03(r) ? "closed" : r.unsafeRoad ? "unsafe" : "open", 0, r.a, r.b, r);
            foreach (var t in F03.trips)
            {
                var r = F03.roads.Find(q => q.id == t.road);
                Mark(t.Account, t.type, t.item ?? t.war ?? "", Position03(t), t.type == "cart" ? t.amount : t.party.Count, t.phase,
                    r == null ? 0 : t.step * 1000 / r.minutes, t.from, t.goal);
            }
            if (previous != null)
                foreach (var m in previous.marks)
                    if (old.ContainsKey(m.id))
                        frame.removed.Add(m.id);
            return frame;
        }

        public Quote03 QuoteFrontier03(string owner, string item, int minutes)
        {
            var c = FrontierCity03(owner);
            if (c == null || minutes < 0)
                return null;
            var q = new Quote03
            {
                supply = Free03(owner, item),
                demand = Math.Max(1, Head03(c) * (item == "food" ? 6 : 2)),
                season = item == "food" && w.Season == 3 ? 3 : 0,
                distance = Math.Min(5, minutes / 360),
                duty = c.moneyTax / 2500,
                haul = 1 + minutes / 360
            };
            q.scarcity = Math.Max(-4, 8 - (int)Math.Min(12L, 8L * q.supply / q.demand));
            q.price = Math.Max(2, Math.Min(30, q.basePrice + q.scarcity + q.season + q.distance + q.duty + (item=="food"?c.pressure041:0)));
            return q;
        }

        public Stock03 BalanceFrontier03(string owner, string item)
        {
            var b = Lookup03(owner, item);
            var c = FrontierCity03(owner);
            var s = new Stock03
            {
                item = item,
                free = Free03(owner, item),
                capacity = c == null || item == "money" ? int.MaxValue : c.store,
                opening = b?.opening ?? 0,
                made = b?.made ?? 0,
                received = b?.received ?? 0,
                used = b?.used ?? 0,
                sent = b?.sent ?? 0,
                lost = b?.lost ?? 0,
                closing = b?.stock ?? 0
            };
            if (owner == "c/1")
            {
                var l = w.ledger;
                if (b == null && BaseGoods03(item))
                    s.opening = LedgerStart03(item);
                switch (item)
                {
                    case "food":
                        s.made += l.milk + 12L * l.baked;
                        s.used += l.eaten;
                        s.lost += l.spoiled;
                        s.closing = w.food + w.people.Sum(p => p.food);
                        break;
                    case "grain":
                        s.made += l.harvested;
                        s.used += l.sown + 6L * l.ground;
                        s.closing = w.grain + w.people.Sum(p => p.grain);
                        break;
                    case "wood":
                        s.made += l.cut;
                        s.used += l.logsBurned + 2L * l.toolsMade + 4L * l.construction;
                        s.closing = w.wood + w.people.Sum(p => p.wood);
                        break;
                    case "stone":
                        s.made += l.mined;
                        s.used += 2L * (l.toolsMade + l.construction);
                        s.closing = w.stone + w.people.Sum(p => p.stone);
                        break;
                    case "tools":
                        s.made = 24L * l.toolsMade;
                        s.used = l.wear;
                        s.closing = w.durability;
                        break;
                    case "flour":
                        s.made = 6L * l.ground;
                        s.used = 6L * l.baked;
                        s.closing = w.flour;
                        break;
                }
            }
            s.reserved = checked((int)(s.closing - s.free));
            s.staged = F03.trips.Where(t => t.phase == "loading" && t.source == owner && t.item == item).Sum(t => t.amount);
            return s;
        }

        public Supply03 Supplies03(int trip)
        {
            var t = F03.trips.Find(x => x.id == trip);
            return t == null ? null : new Supply03
            {
                phase = t.phase,
                reason = t.reason,
                destination = t.goal,
                count = t.party.Count,
                food = t.rations,
                daily = t.type == "army" ? DailyCost03(FrontierCity03(t.from), t.party.Count) : 1,
                nextMeal = t.nextMeal,
                morale = t.morale,
                equipment = t.gear,
                nextMove = t.due,
                people = t.party.Select(p => p.id).ToArray()
            };
        }
        public Battle03[] Battles03(string city) => F03.battles.Where(q => q.city == city).Select(q => q.Copy()).ToArray();
        public Study03[] DiscoveriesAt03(string city) => FrontierCity03(city)?.knowledge.Select(k => k.Copy()).ToArray() ?? Array.Empty<Study03>();
    }
}
