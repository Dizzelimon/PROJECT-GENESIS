using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        static int DailyCost03(City03 c, int n) => Knows03(c, "ration") ? (3 * n + 3) / 4 : n;

        void Disband03(Trip03 t)
        {
            var c = FrontierCity03(t.from);
            foreach (string item in new[] { "food", "metal" })
            {
                int n = Free03(t.Account, item), room = Math.Min(n, Room03(c.id, item));
                Post03(t.Account, c.id, item, room, "demobilize", t.cause);
                Post03(t.Account, "", item, n - room, "overflow", t.cause, true);
            }
            int count = t.party.Count;
            var fact = Emit03("Returned", t.side ?? c.id, "", c.id, t.reason == "" ? "release" : t.reason, count, t.cause, t.chain);
            fact.participants.AddRange(t.party.Select(P03));
            Land03(t, c);
            Archive03(t);
            var r = OrderRecord03(t.returning);
            if (r == null)
                return;
            r.amount += count;
            if (!F03.trips.Any(q => q.returning == r.id))
                Answer03(r, "Completed", "returned", r.amount);
        }

        void Supply03(Trip03 t)
        {
            if (w.minute < t.nextMeal || t.party.Count == 0)
                return;
            var c = FrontierCity03(t.from);
            t.nextMeal += 1440;
            t.daily = DailyCost03(c, t.party.Count);
            if (t.phase == "garrison")
            {
                int extra = Math.Min(Free03(c.id, "food"), Math.Max(0, 2 * t.daily - t.rations));
                Post03(c.id, t.Account, "food", extra, "resupply", t.cause);
                t.rations += extra;
            }
            int used = Math.Min(t.rations, t.daily);
            t.rations -= used;
            Post03(t.Account, "", "food", used, "ration", t.cause);
            if (used == t.daily)
            {
                Study03(c, "army", t.party[0].id, 3);
                t.experience = Math.Min(30, t.experience + 2);
                return;
            }
            t.morale = Math.Max(0, t.morale - 45);
            if (t.party.Count > 1 && t.reason == "")
            {
                var deserter = new Trip03
                {
                    id = F03.nextTrip++,
                    type = "freed",
                    phase = "return",
                    reason = "deserted",
                    from = t.from,
                    node = t.node,
                    road = t.road,
                    step = t.step,
                    goal = t.from,
                    due = w.minute + 60
                };
                deserter.party.Add(t.party.Last());
                t.party.RemoveAt(t.party.Count - 1);
                F03.trips.Add(deserter);
            }
            foreach (var p in t.party.ToArray())
                Hurt03(p, c, t, 20, t.cause, t.chain);
            Retreat03(t, "no_stock");
        }

        void Battle03(Trip03 t)
        {
            var c = FrontierCity03(t.to);
            var home = FrontierCity03(t.from);
            if (!War03(t) || c.owner != t.enemy || Controller03(c) != t.enemy)
            {
                Retreat03(t, "no_access");
                return;
            }
            int pop = Head03(c);
            var report = new Battle03
            {
                minute = w.minute,
                order = t.order,
                city = c.id,
                side = t.side,
                men = t.party.Count,
                skill = t.experience + (Knows03(home, "drill") ? 15 : 0) +
                    t.party.Sum(p => p.Skill(p.job)) / Math.Max(1, 5 * t.party.Count),
                morale = t.morale,
                gear = Math.Min(t.gear, t.party.Count),
                siege = ++t.siege,
                defenders = Residents03(c).Count(p => !p.dead && p.Age(w.Day) >= 18 && p.health >= 50) / 2 +
                    F03.trips.Where(q => q.type == "army" && q.node == c.id && q.phase == "garrison").Sum(q => q.party.Count),
                terrain = Math.Max(0, Math.Min(40, atlas.Read(c.at, edits).y - atlas.Read(home.at, edits).y)),
                weather = w.weather.kind == WeatherKind.Storm ? 30 : w.weather.Cold ? 15 : 0,
                walls = c.buildings.Any(b => b.kind == "wall") ? 120 : 35
            };
            int ally = F03.trips.Where(q => q != t && q.type == "army" && q.node == c.id && q.war == t.war &&
                q.side == t.side && q.phase == "siege").Sum(q => q.party.Count);
            report.attack = (report.men + ally) * (report.morale + report.skill - report.weather) + 25 * report.gear +
                (Knows03(home, "siege") ? 80 : 0);
            report.defence = report.walls + report.terrain + report.defenders * (Free03(c.id, "food") >= pop ? 100 : 52);
            bool win = report.attack > report.defence;
            bool routed = report.attack * 2 < report.defence || t.siege >= 4 || t.morale < 30;
            report.outcome = win ? "occupied" : routed ? "repelled" : "siege";
            var fact = Emit03("Battle", t.side, c.id, c.id, report.outcome, report.attack - report.defence, t.cause, t.chain);
            fact.participants.AddRange(t.party.Select(P03));
            report.id = t.cause = fact.id;
            F03.battles.Add(report);
            w.Note042("battle",c.id,(win?"Город занят":routed?"Штурм отбит":"Осада продолжается")+
                " · ополчение "+report.men+" · оборона "+report.defenders);
            if (F03.battles.Count > 128)
                F03.battles.RemoveAt(0);
            int damage = Math.Min(Free03(c.id, "food"), Math.Max(1, report.men / 2));
            Post03(c.id, "", "food", damage, "siege", fact.id, true);
            t.experience += 3;
            t.morale -= 12;
            if (win)
            {
                c.occupation = t.side;
                var x = Emit03("Occupied", t.side, c.owner, c.id, t.war, report.men, fact.id, t.chain);
                t.cause = x.id;
                var victim = Residents03(c).FirstOrDefault(p => !p.dead && p.Age(w.Day) >= 18);
                if (victim != null)
                    Hurt03(victim, c, null, 35, x.id, t.chain);
                var shelter = F03.cities.Skip(1).FirstOrDefault(b => b != c && Controller03(b) != t.side && Head03(b) < b.beds);
                if (shelter != null)
                    Relocate03(c, shelter, 1);
                Answer03(OrderRecord03(t.order), "Completed", "occupied", report.men);
                t.phase = "hold";
                return;
            }
            var wounded = t.party[Next03(t.party.Count)];
            Hurt03(wounded, home, t, routed ? 55 : 30, fact.id, t.chain);
            if (routed && t.party.Count > 0)
                Prison03(t.party[0], c, home, t);
            if (routed || t.party.Count == 0)
                Retreat03(t, "repelled");
            else
                t.due = w.minute + 360;
        }

        void Armies03()
        {
            foreach (var t in F03.trips.ToArray())
            {
                if (t.type == "prison" && (t.party.Count == 0 || t.war != null && !War03(t)))
                {
                    t.type = "freed";
                    t.phase = "return";
                    t.due = w.minute + 60;
                }
                if (t.type == "freed")
                {
                    if (Travel03(t))
                        Disband03(t);
                    continue;
                }
                if (t.type != "army")
                    continue;
                if (!War03(t))
                    Retreat03(t, "truce");
                if (t.party.Count == 0)
                    Retreat03(t, "dead_actor");
                if (Controller03(FrontierCity03(t.from)) != t.side)
                    Retreat03(t, "no_access");
                Supply03(t);
                if (t.reason != "")
                {
                    Answer03(OrderRecord03(t.order), "Cancelled", t.reason);
                    t.goal = t.from;
                    if (Travel03(t))
                        Disband03(t);
                    continue;
                }
                if (t.due > w.minute)
                    continue;
                if (t.phase == "gather")
                {
                    t.phase = "garrison";
                    Answer03(OrderRecord03(t.order), "Completed", "garrison", t.party.Count);
                    continue;
                }
                if (t.phase == "hold" || t.phase == "garrison")
                    continue;
                if (t.phase != "siege")
                {
                    if (!Travel03(t))
                        continue;
                    t.phase = "siege";
                    t.due = w.minute + 60;
                    continue;
                }
                if (t.rations < 1)
                {
                    Retreat03(t, "no_stock");
                    continue;
                }
                Battle03(t);
            }
        }
    }
}
