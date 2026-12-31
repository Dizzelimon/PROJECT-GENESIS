using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    [Serializable]
    public sealed class Digest03
    {
        public long chain, last;
        public int minute;
        public string family = "", town = "", summary = "";
    }

    public sealed partial class StoryBook03
    {
        public List<Digest03> summaries = new List<Digest03>();
        public int suppressed, attempted;
    }

    public sealed partial class StoryDirector03
    {
        // Only a test in this assembly can feed a synthetic cast. The live scheduler binds
        // roles to the actors in actual facts, recent memories and current relationships.
        internal bool Begin(string trigger, string town, string lead, string other, long fact = 0,
            long cause = 0, string witness = "", long linked = 0)
        {
            var f = rules?.For(trigger, book.attempted);
            if (f == null || !Ready(lead) || !Ready(other) || lead == other || !towns.ContainsKey(town)) return false;
            // One lesson is not a new guild dispute. Let less frequent historical
            // events through even in large settlements with many apprentices.
            int year = world.daysPerYear * World.TicksPerDay;
            int quiet = trigger == "Lesson" ? year : trigger == "Triangle" || trigger == "Division" ? year / 2 :
                trigger == "Work" || trigger == "Build" ? year / 4 : 0;
            if (quiet > 0 && book.pages.Any(p => p.family == f[1] && p.town == town && p.kind == trigger &&
                (Now - p.minute < quiet || Now - p.minute < 2 * year && p.actors.Contains(lead) && p.actors.Contains(other)))) return false;
            var v = voices[lead];
            var q = voices[other];
            if (v.town != town || q.town != town || v.cooldown > Now || q.cooldown > Now ||
                book.pending.Count >= 24 || book.pending.Any(x => x.town == town && x.family == f[1] ||
                    x.lead == other || x.other == lead || x.other == other || x.lead == lead)) return false;
            var a = new Thread03 { family = f[1], town = town, lead = lead, other = other, witness = witness, start = Now,
                due = Now + 120, expires = Now + 1440, last = cause, related = linked,
                judge = Candidate(town, lead, other, witness) };
            var prior = book.pending.LastOrDefault(x => x.town == town && (x.judge == lead || x.judge == other));
            if (a.related == 0 && prior != null) a.related = prior.last;
            string cast = Name(lead) + " и " + Name(other);
            if (trigger == "Triangle" && witness != "") cast += ". В браке — " + Name(lead) + " и " + Name(witness);
            var start = Page(a, trigger, Name(town) + " · " + cast + ". " + f[4], fact);
            start.related = a.related;
            book.attempted++;
            var tie = v.Bond(other);
            v.cooldown = q.cooldown = Now + 1440;
            if (tie != null && tie.trust >= 68 && tie.spite < 10 && tie.promise != "")
            {
                book.suppressed++;
                Finish(a, "prevented", "Прежнее обещание позволило снять вопрос без разбирательства.");
                return true;
            }
            book.pending.Add(a);
            return true;
        }

        partial void Ambient()
        {
            if (rules == null || world.Hour != 8 || book.lastHour < 0) return;
            var home = towns["c/1"];
            if (home.food < home.people && Roll(3) != 0 && Local("Shortage", Job.Farmer)) return;
            if (home.tension >= 30 && Local("Division")) return;
            // Each morning sees the preceding day exactly once. Birth and marriage dates
            // from before founding do not seed fabricated disputes.
            foreach (var e in world.events.AsEnumerable().Reverse().TakeWhile(e => e.when > Now - 1440)
                .Where(e => e.kind == "Legacy" || e.kind == "Guardian" || e.kind == "Feud" ||
                    e.kind == "Union" || e.kind == "Opened" || e.kind == "Mentor")
                .OrderBy(e => e.kind == "Mentor" ? 2 : e.kind == "Union" || e.kind == "Opened" ? 1 : 0))
            {
                var who = P(e.a);
                if (e.kind == "Guardian" || e.kind == "Mentor") who = P(e.b);
                if (!Ready(who)) continue;
                string other = e.kind == "Guardian" ? "" : P(e.b);
                string trigger = e.kind switch
                {
                    "Legacy" => "Legacy", "Union" => "Union", "Feud" => "Feud",
                    "Guardian" => "Guardian", "Opened" => "Build", "Mentor" => "Lesson", _ => ""
                };
                if (trigger == "" || Roll(4) == 0) continue;
                if (!Ready(other) || other == who)
                {
                    other = Counterpart(trigger, PersonOf(who));
                }
                if (Begin(trigger, "c/1", who, other)) return;
            }
            if (Roll(100) < 52) return;
            switch (Roll(8))
            {
                case 0:
                    foreach (var p in world.people.Where(x => x.partnerId > 0 && !x.dead))
                    {
                        var rival = p.bonds.FirstOrDefault(b => b.id != p.partnerId && b.affinity > 15 &&
                            Ready(P(b.id)) && !world.Related(p, world.Citizen(b.id)));
                        if (rival != null && Ready(P(p.partnerId)) && Begin("Triangle", "c/1", P(p.id), P(rival.id), witness: P(p.partnerId))) return;
                    }
                    break;
                case 1:
                    if (world.houses.Exists(h => h.kind == Structure.Site)) Local("Build", Job.Builder);
                    break;
                case 2:
                    if (world.teaching > 0) Local("Lesson", null, p => p.lessons > 0 || p.Skill(p.job) >= 55);
                    break;
                case 3:
                    if (world.weather.kind == WeatherKind.Storm && world.wood > 0)
                        RequestFire();
                    else if (world.feuds > 0) Local("Feud", null, p => p.bonds.Any(b => b.affinity < 0));
                    break;
                case 4:
                    if (world.people.Exists(x => x.reputation > 0 && !x.dead)) Local("Division");
                    break;
                case 5:
                    Local("Work", null, p => (p.job == Job.Builder || p.job == Job.Mason) && p.work > 3);
                    break;
                case 7:
                    if (book.roads.Any(r => r.Other("c/1") != "" && r.access != "open")) Local("Route");
                    break;
                case 6:
                    foreach (var s in book.secrets.Where(x => x.expires > Now && x.verdict != "cleared"))
                        foreach (var k in s.know.Where(x => x.version == s.claim))
                            if (Begin("Gossip", "c/1", k.who, k.from, linked: s.fact)) return;
                    break;
            }
        }

        bool Local(string trigger, Job? job = null, Func<Person, bool> filter = null)
        {
            var residents = world.people.Where(p => !p.dead && (!job.HasValue || p.job == job) &&
                (filter == null || filter(p)) && Ready(P(p.id))).OrderBy(p => p.id).ToArray();
            if (residents.Length == 0) return false;
            var lead = residents[Roll(residents.Length)];
            string id = P(lead.id);
            string other = trigger == "Feud" ? P(lead.bonds.First(b => b.affinity < 0).id) : Counterpart(trigger, lead);
            return Begin(trigger, "c/1", id, other);
        }

        void RequestFire()
        {
            string lead = Candidate("c/1");
            if (lead == "" || book.pending.Any(x => x.family == "weather")) return;
            var a = new Thread03 { family = "weather", town = "c/1", lead = lead, start = Now, expires = Now + 720 };
            Page(a, "storm", "Гроза над крышами. Дозор проверяет очаги.");
            Send(a, "Incident", "", "c/1", "fire", 1, "Дозор проверяет сообщение о дыме.");
            book.pending.Add(a);
        }

        partial void OtherFact(Signal03 m, ref bool handled)
        {
            PoliticalFact(m, ref handled);
            if (handled) return;
            if (m.kind == "Shortage" && m.key == "food")
            {
                var debate = book.pending.Find(x => x.town == m.place && x.stage > 0 && x.family != "cargo" && x.family != "grain");
                if (debate != null)
                {
                    handled = true;
                    if (debate.obstacle == "")
                    {
                        debate.obstacle = "famine";
                        Page(debate, "Shortage", "Во время переговоров из амбара сообщили о нехватке продовольствия.", m.id).related = m.cause;
                    }
                    return;
                }
            }
            string trigger = m.kind switch
            {
                "Shortage" => "Shortage", "Battle" => "Battle", "Discovery" => "Discovery",
                "Death" => "Legacy", "Founded" => "Build", "TradeLost" => "TradeLost", _ => ""
            };
            if (trigger == "") return;
            handled = true;
            string who = Ready(m.actor) && voices[m.actor].town == m.place ? m.actor : Candidate(m.place);
            string second = m.participants.FirstOrDefault(x => x != who && Ready(x)) ?? Candidate(m.place, who);
            if (trigger == "Legacy")
            {
                var p = PersonOf(m.target);
                if (p == null || p.heirId == 0) return;
                who = P(p.heirId);
                second = Candidate(m.place, who);
            }
            Begin(trigger, m.place, who, second, m.id, m.cause, linked: m.chain == m.id ? 0 : m.chain);
        }
        partial void PoliticalFact(Signal03 m, ref bool handled);

        partial void Develop(Thread03 a)
        {
            if (rules == null || !rules.families.TryGetValue(a.family, out var f) || !Ready(a.other) ||
                voices[a.other].town != a.town || voices[a.lead].town != a.town ||
                a.family == "hearts" && !Ready(a.witness))
            {
                Finish(a, "abandoned", "Стороны разошлись. Совет закрыл дело без решения.");
                return;
            }
            Voice03 first = voices[a.lead], second = voices[a.other];
            var town = towns[a.town];
            if (a.stage == 0)
            {
                var tie = first.Bond(second.id);
                int distance = PersonOf(first.id) is Person p && PersonOf(second.id) is Person q ? p.at.Distance(q.at) / 4 : 0;
                int loyalty = (tie?.trust ?? 0) / 4 + (first.house == second.house ? 8 : 0);
                int need = town.food < town.people ? 14 : 0;
                var pick = Decide(a, first.id,
                    new Option03 { key = "share", label = f[5], goal = 31, loyalty = loyalty, need = need,
                        temper = first.generosity / 3, distance = distance, risk = (tie?.spite ?? 0) / 4 },
                    new Option03 { key = "press", label = f[7], goal = 28 + first.drive / 3,
                        risk = first.caution / 5 + (tie?.fear ?? 0) / 4, loyalty = -loyalty,
                        temper = first.ambition == "office" ? 9 : 0, distance = distance, need = town.tension / 6 },
                    new Option03 { key = "delay", label = "взять время на размышление", goal = 12,
                        temper = first.caution / 3, risk = need });
                if (pick.key == "delay")
                {
                    Finish(a, "deferred", "Обсуждение отложено. Обязательств никто не взял.");
                    return;
                }
                a.plan = pick.key;
                a.route = pick.key == "share" ? f[6] : f[8];
                // Both messengers travel toward a meeting place, so only half of the distance is a delay.
                a.due = Now + (1 + (distance + 1) / 2) * 60;
                a.stage = 1;
                return;
            }

            if (a.stage == 1 || a.stage == 2)
            {
                var who = a.stage == 1 ? second : voices.TryGetValue(a.judge, out var j) && j.Available ? j : null;
                if (who == null)
                {
                    Finish(a, "abandoned", "Независимый посредник выбыл. Обе стороны свободны от обещаний.");
                    return;
                }
                var bond = who.Bond(first.id);
                int trust = (bond?.trust ?? 0) / 3;
                int anger = (bond?.spite ?? 0) / 3;
                int cost = a.plan == "share" ? 4 : 14;
                var options = new List<Option03>
                {
                    new Option03 { key = "accept", label = "поддержать предложение", goal = 31,
                        loyalty = trust, risk = cost + anger, temper = who.generosity / 3, need = town.food < town.people ? 9 : 0 },
                    new Option03 { key = "oppose", label = "отвергнуть условия", goal = 17 + cost, loyalty = -trust,
                        risk = (bond?.fear ?? 0) / 2, temper = who.drive / 5, need = anger }
                };
                if (a.stage == 1 && Ready(a.judge) && a.judge != a.lead && a.judge != a.other)
                    options.Add(new Option03 { key = "mediate", label = "передать дело посреднику", goal = 21,
                        temper = who.caution / 3, loyalty = (who.Bond(a.judge)?.trust ?? 0) / 4 });
                string pick = Decide(a, who.id, options.ToArray()).key;
                string result = rules.Edge(a.route, pick == "accept" ? 0 : pick == "oppose" ? 1 : 2);
                if (result[0] == '@')
                {
                    a.route = result.Substring(1);
                    a.stage = 2;
                }
                else
                {
                    a.outcome = result;
                    a.stage = 3;
                }
                a.due = Now + 60;
                return;
            }
            // A new shortage can displace an otherwise settled question. No food is
            // created here. Only a pledge or a political withdrawal is recorded.
            if (a.obstacle == "famine" && town.food < town.people)
            {
                var pick = Decide(a, a.lead,
                    new Option03 { key = "shelter", label = "взять семьи соседей под защиту", goal = 19,
                        need = 12, risk = first.caution / 4, temper = first.generosity / 3 },
                    new Option03 { key = "withdraw", label = "снять вопрос ради своего дома", goal = 16,
                        need = 6, loyalty = first.drive / 3 },
                    new Option03 { key = "insist", label = "сохранить прежнее решение", goal = 24,
                        loyalty = (first.Bond(second.id)?.trust ?? 0) / 3, risk = town.tension / 4 });
                if (pick.key == "withdraw")
                {
                    HouseOf(first).prestige = Clamp(HouseOf(first).prestige - 6, -100, 100);
                    town.tension = Clamp(town.tension + 5);
                    Finish(a, "withdrawn", "Переговоры сорваны. Дом отказался от чужих обязательств и потерял влияние.");
                    return;
                }
                if (pick.key == "shelter") a.outcome = "pledge";
            }
            ApplySettlement(a, first, second, town);
        }

        void ApplySettlement(Thread03 a, Voice03 first, Voice03 second, Town03 town)
        {
            string effect = a.outcome;
            bool agreement = effect == "accord" || effect == "pledge" || effect == "guild" || effect == "reform" || effect == "quell";
            foreach (var side in new[] { first, second })
            {
                var tie = Link(side, side == first ? second.id : first.id);
                tie.reason = a.last;
                var house = HouseOf(side);
                tie.trust = Clamp(tie.trust + (agreement ? 14 : -18), -100, 100);
                if (agreement)
                {
                    tie.spite = Math.Max(0, tie.spite - 25);
                    if (effect == "accord") house.allies++;
                    if (effect == "pledge" || effect == "guild" || effect == "quell")
                    {
                        tie.promise = effect == "guild" ? "делиться опытом" : effect == "quell" ? "поручительство за стражу" : "защита";
                        tie.expires = Now + 1440 * world.daysPerYear;
                        if (effect == "guild") side.esteem = Clamp(side.esteem + 3);
                        if (effect == "quell") tie.fear /= 2;
                    }
                }
                else
                {
                    tie.spite = Clamp(tie.spite + 30);
                    tie.fear = Clamp(tie.fear + (effect == "mutiny" ? 35 : 8));
                    tie.promise = "";
                    house.grudges++;
                }
            }
            town.tension = Clamp(town.tension + (effect == "challenge" ? 32 : effect == "mutiny" ? 45 :
                effect == "strike" ? 24 : agreement ? -12 : 8));
            if (effect == "reform") first.influence = Clamp(first.influence + 12);
            Finish(a, effect, Name(a.town) + " · " + rules.endings[effect]);
        }

        partial void Archive()
        {
            if (world.Hour != 0) return;
            book.secrets.RemoveAll(s => s.expires < Now - 1440 * world.daysPerYear && !book.pending.Any(a => a.chain == s.fact));
            if (book.pages.Count < 750) return;
            var active = new HashSet<long>(book.pending.Select(x => x.chain));
            KeepActive(active);
            var retired = new HashSet<long>();
            foreach (var group in book.pages.GroupBy(x => x.chain))
            {
                if (active.Contains(group.Key)) continue;
                var first = group.FirstOrDefault(x => x.audience.Count == 0);
                var last = group.LastOrDefault(x => x.audience.Count == 0);
                if (last == null) continue;
                book.summaries.Add(new Digest03 { chain = group.Key, last = last.id, town = last.town,
                    family = first.family, minute = last.minute, summary = first == last ? last.line : first.line + " " + last.line });
                retired.Add(group.Key);
                if (retired.Count >= 48) break;
            }
            book.pages.RemoveAll(x => retired.Contains(x.chain));
            if (book.summaries.Count > 320) book.summaries.RemoveRange(0, book.summaries.Count - 320);
        }
        partial void KeepActive(HashSet<long> active);
    }
}
