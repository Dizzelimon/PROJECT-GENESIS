using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        bool Peace03(string side, string enemy, string war) =>
            F03.stops.Exists(x => x.key == war && Pair03(x, side, enemy) && x.amount <= w.minute) ||
            Treaty03(side, enemy, "truce") || Treaty03(side, enemy, "alliance");

        bool War03(Trip03 t) => Treaty03(t.side, t.enemy, "war", t.war) && !Peace03(t.side, t.enemy, t.war);
        void Council03()
        {
            foreach (var stop in F03.stops)
                if (stop.amount <= w.minute && OrderRecord03(stop.id)?.status == "Accepted")
                    Answer03(OrderRecord03(stop.id), "Completed", "truce", 1);
            foreach (var c in F03.cities)
                if (c.occupation != "" && c.owner == c.occupation)
                    c.occupation = "";
        }

        void WarOrder03(Signal03 x, Receipt03 r)
        {
            if (x.kind != "Mobilize" && x.kind != "Campaign" && x.kind != "Return" && x.kind != "Ceasefire")
                return;
            if (Id03(x.key, "w/") == 0 || Id03(x.actor, "s/") == 0 ||
                !w.exchange03.politics.Exists(q => q.kind == "State" && q.actor == x.actor))
            {
                Reject03(r, "no_access");
                return;
            }
            if (x.kind == "Ceasefire")
            {
                if (x.amount < 0 || x.amount > int.MaxValue || !Treaty03(x.actor, x.target, "war", x.key) &&
                    !Treaty03(x.actor, x.target, "truce", x.key))
                {
                    Reject03(r, "no_access");
                    return;
                }
                F03.stops.Add(new Signal03 { id = x.id, actor = x.actor, target = x.target, key = x.key, amount = x.amount });
                Answer03(r, x.amount <= w.minute ? "Completed" : "Accepted", "truce", 1);
                return;
            }
            var home = FrontierCity03(x.place);
            var active = F03.trips.Where(t => t.type == "army" && t.war == x.key && t.side == x.actor && t.from == x.place).ToArray();
            if (x.kind == "Return")
            {
                if (active.Length == 0 || active.Any(t => t.returning != 0))
                {
                    Reject03(r, "stale");
                    return;
                }
                Answer03(r, "Accepted", "recall", active.Sum(t => t.party.Count));
                r.amount = 0;
                foreach (var t in active)
                {
                    t.returning = x.id;
                    Retreat03(t, "recall");
                }
                return;
            }
            string enemy = x.kind == "Campaign" ? FrontierCity03(x.target)?.owner : x.target;
            if (home == null || home.owner != x.actor || Controller03(home) != x.actor ||
                Id03(enemy, "s/") == 0 || enemy == x.actor || x.amount < 1)
            {
                Reject03(r, "no_access");
                return;
            }
            if (Peace03(x.actor, enemy, x.key))
            {
                Reject03(r, "truce");
                return;
            }
            if (!Treaty03(x.actor, enemy, "war", x.key))
            {
                Reject03(r, "no_access");
                return;
            }
            int cap = (int)Math.Min(x.amount, 64);
            if (x.kind == "Mobilize")
            {
                if (active.Any(q => q.phase == "gather" || q.phase == "garrison"))
                {
                    Reject03(r, "stale");
                    return;
                }
                int limit = Math.Min(cap, Math.Min(Head03(home) - 2, Free03(home.id, "food")));
                var group = Residents03(home).Where(p => Eligible03(home, p)).OrderBy(p => p.id).Take(limit).ToArray();
                if (group.Length == 0)
                {
                    Reject03(r, limit <= 0 ? "no_stock" : "no_access");
                    return;
                }
                var t = new Trip03
                {
                    id = F03.nextTrip++,
                    type = "army",
                    phase = "gather",
                    side = x.actor,
                    enemy = enemy,
                    war = x.key,
                    from = x.place,
                    node = x.place,
                    goal = x.place,
                    to = x.place,
                    order = x.id,
                    chain = r.chain,
                    speed = 8,
                    due = w.minute + 60,
                    nextMeal = w.minute + 1440,
                    assembled = w.minute
                };
                F03.trips.Add(t);
                foreach (var p in group)
                    Board03(home, t, p);
                t.gear = Math.Min(group.Length, Free03(home.id, "metal"));
                t.rations = Math.Min(Free03(home.id, "food"), group.Length * 2);
                Post03(home.id, t.Account, "food", t.rations, "muster", x.id);
                Post03(home.id, t.Account, "metal", t.gear, "equip", x.id);
                Answer03(r, "Accepted", "gather", group.Length);
                t.cause = r.last;
                return;
            }
            var army = active.FirstOrDefault(t => t.phase == "garrison" && t.enemy == enemy);
            if (army == null)
            {
                Reject03(r, "stale");
                return;
            }
            int duration = Duration03(x.place, x.target);
            if (duration < 0)
            {
                Reject03(r, "blocked");
                return;
            }
            int size = Math.Min(cap, army.party.Count);
            int provisions = DailyCost03(home, size) * (1 + duration / 1152);
            if (provisions > army.rations + Free03(home.id, "food"))
            {
                Reject03(r, "no_stock");
                return;
            }
            if (army.party.Count > size)
            {
                foreach (var p in army.party.Skip(size).ToArray())
                {
                    army.party.Remove(p);
                    Residents03(home).Add(p);
                }
            }
            int extra = Math.Max(0, provisions - army.rations);
            Post03(home.id, army.Account, "food", extra, "supply", x.id);
            army.rations += extra;
            army.phase = "march";
            army.goal = army.to = x.target;
            army.due = w.minute + 60;
            army.order = x.id;
            army.chain = r.chain;
            Answer03(r, "Accepted", "march", size);
            army.cause = r.last;
        }

        void Retreat03(Trip03 t, string why)
        {
            if (t.reason != "")
                return;
            t.reason = why;
            t.goal = t.from;
            t.phase = "return";
            Answer03(OrderRecord03(t.order), "Cancelled", why);
        }

        void Hurt03(Person p, City03 c, Trip03 t, int n, long cause, long chain)
        {
            if (p.dead)
                return;
            p.health -= n;
            if (p.health > 0)
                return;
            if (t != null)
            {
                t.party.Remove(p);
                c = FrontierCity03(t.from);
                Residents03(c).Add(p);
            }
            Death03(p, c, "Ранение", cause, chain);
        }
        void Prison03(Person p, City03 at, City03 home, Trip03 old)
        {
            var t = new Trip03
            {
                id = F03.nextTrip++,
                type = "prison",
                phase = "captive",
                node = at.id,
                from = home.id,
                to = at.id,
                goal = home.id,
                side = old?.side,
                enemy = old?.enemy,
                war = old?.war
            };
            if (old == null)
                Board03(home, t, p);
            else
            {
                old.party.Remove(p);
                t.party.Add(p);
            }
            F03.trips.Add(t);
        }
        void Civil03(Signal03 x, Receipt03 r)
        {
            var c = FrontierCity03(x.place);
            if (x.key == "relief")
            {
                string source = x.actor == "" ? c.owner : x.actor;
                if (Address03(source) == null || source == x.target || Address03(x.target) != c.id)
                {
                    Reject03(r, "no_access");
                    return;
                }
                int n = (int)Math.Min(x.amount, Math.Min(Free03(source, "food"), Room03(x.target, "food")));
                if (n == 0)
                {
                    Reject03(r, "no_stock");
                    return;
                }
                if (Address03(source) != c.id)
                {
                    var donor=FrontierCity03(Address03(source));
                    if(!Commerce03(Controller03(donor),Controller03(c))) {Reject03(r,"no_access");return;}
                    Send03(donor, c, source, x.target, "food", n, r, true);
                    return;
                }
                Post03(source, x.target, "food", n, "relief", x.id);
                Answer03(r, "Completed", "relief", n);
                return;
            }
            if (x.key != "injury" && x.key != "arrest" && x.key != "release")
                return;
            var p = Person03(Id03(x.target, "p/"));
            var t = F03.trips.Find(q => q.party.Contains(p));
            if (p == null || p.dead || (t != null ? t.node != c.id : !Residents03(c).Contains(p)))
            {
                Reject03(r, "no_access");
                return;
            }
            if (x.key == "injury")
            {
                int n = (int)Math.Min(p.health, x.amount);
                Hurt03(p, c, t, n, x.id, r.chain);
                Answer03(r, "Completed", "injury", n);
            }
            else if (x.key == "arrest" && t == null && Eligible03(c, p))
            {
                Prison03(p, c, c, null);
                Answer03(r, "Completed", "arrest", 1);
            }
            else if (x.key == "release" && t?.type == "prison")
            {
                t.type = "freed";
                t.phase = "return";
                t.due = w.minute + 60;
                t.returning = x.id;
                Answer03(r, "Accepted", "release", 1);
            }
            else
                Reject03(r, "no_access");
        }
    }
}
