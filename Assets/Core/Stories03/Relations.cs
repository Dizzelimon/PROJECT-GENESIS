using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    [Serializable]
    public sealed class Relation03
    {
        public string a = "", b = "", road = "", treaty = "", phase = "", aim = "", war = "";
        public string envoyA = "", envoyB = "", grievance = "", target = "", origin = "";
        public int trust, grudge, debt, fatigue, until, due, deadline, started, troops;
        public int lastClaim042;
        public long cause, order;
        public Thread03 arc = new Thread03();
    }

    public sealed partial class StoryDirector03
    {
        partial void Government()
        {
            foreach (var t in book.towns.OrderBy(t => Number(t.id)))
            {
                if (t.people > 0 && t.owner == "") Constitute(t, "Основано собрание жителей.");
                var s = Realm(t.owner);
                if (s == null || world.Hour != 0 || t.people<=0) continue;
                t.tension = Clamp(t.tension + (t.food < t.people ? 7 : -2));
                s.legitimacy = Clamp(s.legitimacy + (t.tension >= 45 ? -20 : t.food >= t.people ? 6 : -6), 0, 1000);
                if (s.capital != t.id && t.tension >= 80 && !AtWar(s.id) && t.occupying == "")
                {
                    Constitute(t, "Город вышел из союза после вотума недоверия.");
                    s.legitimacy = Math.Max(0, s.legitimacy - 90);
                }
            }
            foreach (var s in book.states.Where(x => !x.retired)) Resolve(s);
            foreach (var r in book.roads.OrderBy(x => Number(x.id)))
            {
                if (!towns.TryGetValue(r.a, out var u) || !towns.TryGetValue(r.b, out var v) ||
                    u.owner == "" || v.owner == "" || u.owner == v.owner) continue;
                var relation = book.relations.Find(x => x.a == u.owner && x.b == v.owner || x.b == u.owner && x.a == v.owner);
                if (relation == null)
                {
                    book.relations.Add(new Relation03 { a = u.owner, b = v.owner, road = r.id, origin = r.a, target = r.b,
                        trust = (int)(Dice.Hash(world.seed, Number(u.owner), Number(v.owner)) % 51) - 10,
                        due = Now + 1440, started = Now });
                }
            }
            foreach (var d in book.relations.ToArray())
            {
                var a = Realm(d.a);
                var b = Realm(d.b);
                if (a == null || b == null) continue;
                if (d.treaty == "war" || d.phase != "")
                    Progress(d, a, b);
                else if (Now >= d.due) Talks(d, a, b);
            }
            foreach (var s in book.states.Where(x => !x.retired))
            {
                var state = new Signal03 { id = Id(), minute = Now, kind = "State", actor = s.id,
                    target = Ready(s.Authority) ? s.Authority : "", place = s.capital, key = s.law, amount = s.legitimacy };
                state.participants.AddRange(book.towns.Where(t => t.owner == s.id).Select(t => t.id).OrderBy(Number));
                bus.politics.Add(state);
            }
            foreach (var d in book.relations)
            {
                if (d.treaty == "" || Realm(d.a) == null || Realm(d.b) == null) continue;
                bus.politics.Add(new Signal03 { id = Id(), minute = Now, kind = "Treaty", actor = d.a,
                    target = d.b, key = d.treaty, place = d.war, amount = d.until, chain = d.arc.chain, cause = d.arc.last });
            }
        }
        bool AtWar(string id) => book.relations.Any(x => (x.a == id || x.b == id) && x.treaty == "war");

        void Talks(Relation03 d, Polity03 a, Polity03 b)
        {
            d.due = Now + 1440;
            if (d.treaty == "truce")
            {
                if (d.until > Now) return;
                d.treaty = d.war = "";
                d.until = 0;
            }
            if (!Ready(a.Authority) || !Ready(b.Authority) || AtWar(a.id) || AtWar(b.id)) return;
            var road = book.roads.Find(r => r.id == d.road);
            if (road == null || towns[d.origin].owner != a.id || towns[d.target].owner != b.id) return;
            var from = towns[d.origin];
            var to = towns[d.target];
            if(from.people<=0 || to.people<=0)return;
            // A growing crown can demand control over a neighbouring toll crossing.
            // Negotiations, provisioning, combat and treaties still use normal orders.
            int year=world.YearAt(world.Day);
            if(a.law=="crown" && from.people>=32 && to.people>=5 && road.access!="closed" &&
                d.treaty!="alliance" && d.grudge<55 && d.lastClaim042<year-3 &&
                (from.people>=to.people*2 || b.law=="crown") &&
                (Dice.Hash(world.seed,Number(d.road),year)%4)==0)
            {
                d.lastClaim042=year;
                d.grievance="Спор о праве взимать пошлину на переправе.";
                d.grudge=70;
                d.trust=Math.Min(-16,d.trust-30);
                Bulletin("foreign","claim",from.id,Name(from.id)+" требует передать сбор пошлин у "+Name(to.id)+".",a.Authority,b.Authority);
            }
            int strain = from.food < from.people ? 18 : 0;
            int blocked = road.access == "open" ? 0 : 20;
            if (blocked > 0)
            {
                d.grievance = "Закрыта или небезопасна дорога к переправе.";
                d.grudge = Clamp(d.grudge + blocked);
                d.trust = Clamp(d.trust - 12, -100, 100);
            }
            else if (d.grudge < 60)
            {
                d.trust = Clamp(d.trust + (d.treaty == "trade" ? 8 : 3), -100, 100);
                d.grudge = Math.Max(0, d.grudge - 4);
            }
            if (d.treaty == "alliance" && d.trust < 15)
            {
                d.treaty = "";
                Bulletin("foreign", "break", from.id, "Союз распался. Домам больше не доверяют.", a.Authority, b.Authority);
                return;
            }
            if (d.treaty == "alliance" && d.trust >= 88 && from.people > to.people && to.tension <= 15 &&
                b.legitimacy < 480 && book.towns.Count(t => t.owner == b.id) == 1 && !HasObligation(b.id))
            {
                MoveBorder(to, a, "Совет принял гарантии защиты и вступил в союз городов.");
                a.law = "union";
                a.nextPoll = 0;
                d.treaty = "";
                return;
            }
            bool hostile = d.grudge >= 55 && d.grievance != "";
            if (!hostile && d.treaty == "alliance" && to.food >= to.people) return;
            if (!hostile && d.treaty == "trade" && d.trust < 50 && to.food >= to.people) return;
            if (!hostile && d.treaty == "embargo" && d.trust < -20) return;
            d.envoyA = a.Authority;
            d.envoyB = b.Authority;
            d.arc = new Thread03 { town = from.id, family = "foreign", lead = a.Authority,
                other = b.Authority, ally = to.id, last = d.cause, start = Now };
            var agenda = new List<Option03>
            {
                new Option03 { key = "trade", label = "предложить торговлю и умеренные пошлины", goal = 36,
                    loyalty = d.trust / 4, distance = road.minutes / 120, risk = blocked, need = strain },
                new Option03 { key = "embargo", label = "ограничить торговлю", goal = 11 + blocked,
                    loyalty = -d.trust / 4, risk = strain },
                new Option03 { key = "wait", label = "не брать обязательств", goal = 7, temper = voices[a.Authority].caution / 7 }
            };
            if (hostile) agenda.Add(new Option03 { key = "tribute", label = "потребовать возмещения за дорогу",
                goal = d.grudge + 18, loyalty = -d.trust / 3, risk = strain, temper = voices[a.Authority].drive / 6 });
            else if (d.trust >= 45 && d.treaty != "alliance")
                agenda.Add(new Option03 { key = "alliance", label = "заключить оборонительный союз", goal = 28, loyalty = d.trust / 2 });
            if (to.food < to.people && from.food > 2L * from.people && road.access != "closed")
                agenda.Add(new Option03 { key = "aid", label = "предложить поставку за плату", goal = 28,
                    loyalty = d.trust / 4 + Math.Min(20, d.debt), temper = voices[a.Authority].generosity / 4, need = 20 });
            if (hostile) Page(d.arc, "claim", d.grievance);
            d.aim = Decide(d.arc, a.Authority, agenda.ToArray()).key;
            d.phase = "talks";
            d.due = Now + Math.Max(60, road.minutes);
        }
        bool HasObligation(string id) => book.relations.Any(x => (x.a == id || x.b == id) && x.phase != "");

        void Progress(Relation03 d, Polity03 a, Polity03 b)
        {
            if (d.treaty == "war")
            {
                if (Now % 360 == 0) d.fatigue += 7;
                if (d.fatigue >= 80 || Now >= d.deadline || a.Authority != d.envoyA || b.Authority != d.envoyB ||
                    towns[d.origin].food <= 0 || !Ready(a.Authority) || !Ready(b.Authority))
                    Peace(d, "Истекли полномочия, иссякли запасы или стороны устали от войны.");
                else if (d.phase == "ready")
                {
                    d.phase = "campaign";
                    d.order = Send(d.arc, "Campaign", d.a, d.target, d.war, d.troops, "Поход передан на проверку снабжения.").id;
                }
                return;
            }
            if (d.phase == "receipt")
            {
                if (Now >= d.deadline)
                {
                    Page(d.arc, "timeout", "Подтверждение сделки не получено.");
                    d.phase = "";
                    d.order = 0;
                }
                return;
            }
            if (Now < d.due) return;
            d.phase = "";
            d.due = Now + 1440;
            if (a.Authority != d.envoyA || b.Authority != d.envoyB || !Ready(a.Authority) || !Ready(b.Authority) ||
                towns[d.target].owner != b.id || towns[d.origin].owner != a.id || AtWar(a.id) || AtWar(b.id))
            {
                Page(d.arc, "stale", "Стороны сменились. Переговоры придётся начать заново.");
                return;
            }
            if (d.aim == "wait") return;
            if (d.aim == "embargo")
            {
                d.treaty = "embargo";
                Page(d.arc, "embargo", "Торговля приостановлена.");
                return;
            }
            var home = towns[d.origin];
            var target = towns[d.target];
            int cost = d.aim == "tribute" ? 45 : 0;
            var choice = Decide(d.arc, b.Authority,
                new Option03 { key = "accept", label = "принять предложение", goal = 45,
                    loyalty = d.trust / 3, risk = cost, temper = voices[b.Authority].generosity / 6 },
                new Option03 { key = "refuse", label = "отказать посольству", goal = 20,
                    loyalty = -d.trust / 3, need = cost / 2, temper = voices[b.Authority].drive / 8 });
            if (choice.key == "refuse")
            {
                d.trust = Clamp(d.trust - 10, -100, 100);
                if (d.aim == "tribute" && d.grudge >= 60 && d.trust < -20 && home.people >= 12 &&
                    home.food > home.people && target.people > 0 && a.legitimacy >= 400 &&
                    book.roads.Find(r => r.id == d.road)?.access != "closed")
                    Declare(d);
                else if (d.aim == "tribute")
                {
                    d.treaty = "embargo";
                    Page(d.arc, "standDown", "Совет ограничился эмбарго. Поход признан слишком дорогим.");
                }
                return;
            }
            if (d.aim == "trade" || d.aim == "alliance")
            {
                d.treaty = d.aim;
                d.trust = Clamp(d.trust + 10, -100, 100);
                Page(d.arc, d.aim, d.aim == "trade" ? "Заключён торговый договор." : "Заключён союз взаимной защиты.");
                if (d.aim == "trade") Receipt(d, "Tax", a.id, "", "money", 300, "Ставка сбора в 3% передана в казну на проверку.");
            }
            else if (d.aim == "aid")
            {
                long spare = home.food - home.people;
                if (spare <= 0) Page(d.arc, "stale", "Резерв исчерпан за время переговоров. Запрос отозван.");
                else Receipt(d, "Transfer", home.id, target.id, "food", Math.Min(12L, spare), "Отправлено предложение о продаже продовольствия.");
            }
            else Receipt(d, "Transfer", b.id, a.id, "money", 100, "Запрошено возмещение в одну монету.");
        }
        void Receipt(Relation03 d, string kind, string actor, string target, string key, long amount, string line)
        {
            d.phase = "receipt";
            d.order = Send(d.arc, kind, actor, target, key, amount, line).id;
            d.deadline = Now + 2880 + 2 * book.roads.Find(x => x.id == d.road).minutes;
        }
    }
}
