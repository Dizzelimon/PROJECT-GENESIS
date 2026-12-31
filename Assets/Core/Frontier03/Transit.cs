using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        readonly Dictionary<(string, string), FrontierRoad03> routes03 = new Dictionary<(string, string), FrontierRoad03>();
        int cached03 = -1;
        static bool Open03(FrontierRoad03 r) => !r.closed && (r.span == 0 || r.bridge || r.pier);

        public bool RoadStatus03(string id, bool closed, bool unsafeRoad, bool bridge, bool pier)
        {
            var r = F03.roads.Find(x => x.id == id);
            if (r == null)
                return false;
            r.closed = closed;
            r.unsafeRoad = unsafeRoad;
            r.bridge = bridge;
            r.pier = pier;
            F03.revision++;
            return true;
        }

        FrontierRoad03 Route03(string start, string end)
        {
            if (cached03 != F03.revision || routes03.Count >= 64)
            {
                routes03.Clear();
                cached03 = F03.revision;
            }
            if (routes03.TryGetValue((start, end), out var found))
                return found;
            var dist = new Dictionary<string, int> { [start] = 0 };
            var first = new Dictionary<string, FrontierRoad03>();
            var seen = new HashSet<string>();
            while (true)
            {
                string key = null;
                int best = int.MaxValue;
                foreach (var c in F03.cities)
                    if (!seen.Contains(c.id) && dist.TryGetValue(c.id, out int cost) && cost < best)
                    {
                        key = c.id;
                        best = cost;
                    }
                if (key == null || key == end)
                    break;
                seen.Add(key);
                foreach (var r in F03.roads)
                {
                    if (!Open03(r) || key != r.a && key != r.b)
                        continue;
                    string next = key == r.a ? r.b : r.a;
                    int d = best + r.minutes * (r.unsafeRoad ? 2 : 1);
                    if (dist.TryGetValue(next, out int known) && known <= d)
                        continue;
                    dist[next] = d;
                    first[next] = key == start ? r : first[key];
                }
            }
            first.TryGetValue(end, out found);
            return routes03[(start, end)] = found;
        }

        static string Other03(FrontierRoad03 r, string node) => r.a == node ? r.b : r.a;
        int Duration03(string start, string end)
        {
            int sum = 0;
            while (start != end)
            {
                var r = Route03(start, end);
                if (r == null)
                    return -1;
                sum += r.minutes;
                start = Other03(r, start);
            }
            return sum;
        }

        // Step is a distance in nominal minutes measured from the last visited node.
        bool Travel03(Trip03 t)
        {
            if (t.road == "" && t.node == t.goal)
                return true;
            if (t.due > w.minute)
                return false;
            t.due = checked(w.minute + 60);
            int step = Math.Max(1, t.speed * (w.weather.kind == WeatherKind.Storm ? 3 : 6));
            var road = F03.roads.Find(x => x.id == t.road);
            if (road != null && (!Open03(road) || t.goal == t.node || t.phase == "backtrack"))
            {
                t.phase = "backtrack";
                t.step = Math.Max(0, t.step - step);
                if (t.step == 0)
                {
                    t.road = "";
                    t.phase = "waiting";
                    return t.goal == t.node;
                }
                return false;
            }
            road ??= Route03(t.node, t.goal);
            if (road == null)
            {
                t.phase = "waiting";
                if (++t.wait >= 3)
                {
                    t.goal = t.from;
                    t.reason = "blocked";
                }
                return false;
            }
            t.wait = 0;
            t.phase = t.goal == t.from ? "return" : "travel";
            t.road = road.id;
            // A raid may query the position before the arrival below changes nodes.
            t.step = Math.Min(road.minutes, checked(t.step + step));
            if (t.type == "cart" && road.unsafeRoad && Dice.Below(ref F03.rng, 100) < 24 - 8 * t.guards)
                Lose03(t, (t.amount + 2) / 3, "raid");
            if (t.step < road.minutes)
                return false;
            t.node = Other03(road, t.node);
            t.road = "";
            t.step = 0;
            return t.node == t.goal;
        }

        public Cell Position03(Trip03 t)
        {
            var r = F03.roads.Find(x => x.id == t.road);
            if (r == null)
                return FrontierCity03(t.node).at;
            int k = t.step * (r.path.Count - 1) / r.minutes;
            return r.path[t.node == r.a ? k : r.path.Count - 1 - k];
        }

        bool Eligible03(City03 c, Person p, bool household = false)
        {
            if (w.Mayor041(c.id)?.elder==p.id || c.jobs.Exists(j => j.worker == p.id) || p.dead || p.health < 55 || p.Age(w.Day) < 18 || p.Age(w.Day) > 65 ||
                p.wood + p.stone + p.food + p.grain > 0 || p.hasTool || p.waitingUntil != 0 ||
                p.goal != ActionKind.Rest && p.goal != ActionKind.Decide && p.goal != ActionKind.Chat ||
                w.exchange03.politics.Exists(x => x.kind == "State" && x.target == P03(p)))
                return false;
            if (Residents03(c).Exists(q => !q.dead && (q.subject == p.id ||
                (!household || c.id == "c/1") && q.Age(w.Day) < 18 && (q.guardianId == p.id || q.motherId == p.id || q.fatherId == p.id))))
                return false;
            // Keep every v2 parent and partner addressable by Save.Decode.
            return c.id != "c/1" || p.partnerId == 0 && p.childIds.Count == 0 && w.people.Count > 1;
        }

        void Board03(City03 c, Trip03 t, Person p)
        {
            if (c.id == "c/1")
                Release(p);
            if (!Residents03(c).Remove(p))
                throw new InvalidOperationException(P03(p));
            t.party.Add(p);
        }

        void Land03(Trip03 t, City03 c)
        {
            foreach (var p in t.party)
            {
                p.at = c.id == "c/1" ? w.HouseById(p.home).Door : c.at;
                Residents03(c).Add(p);
            }
            t.party.Clear();
        }
    }
}
