using System;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryDirector03
    {
        void Input(Signal03 m)
        {
            if (m.kind == "Accepted" || m.kind == "Completed" || m.kind == "Rejected" || m.kind == "Cancelled")
            {
                bool consumed = false;
                OnAnswer(m, ref consumed);
                if (consumed) return;
                var arc = book.pending.Find(a => a.order != 0 && a.order == m.order);
                if (arc == null) { Warn("orphan response " + m.id); return; }
                bool cargo = arc.family == "cargo";
                string result = m.kind == "Accepted" ? "Приказ принят, исполнение ещё не подтверждено." :
                    m.kind == "Completed" ? cargo ? (arc.plan == "gift" ? "Выдано на месте порций — " : "Доставлено порций — ") + m.amount + "." :
                        "Исполнение подтверждено. Количество — " + m.amount + "." :
                        "Приказ не исполнен. " + Reason(m.key);
                Page(arc, m.kind, result, m.id);
                if (m.kind == "Accepted") return;
                if (arc.family == "weather")
                {
                    bool fire = m.kind == "Completed" && m.amount > 0;
                    Finish(arc, fire ? "fire" : "averted", fire ? "Дозор подтверждает пожар." : "Пожар не подтверждён.");
                    if (fire) Begin("Fire", arc.town, arc.lead, Candidate(arc.town, arc.lead), cause: arc.last, linked: arc.chain);
                    return;
                }
                if (m.kind != "Completed" || m.amount <= 0)
                    Finish(arc, "failed", "Совет отозвал обещание. " + Reason(m.key));
                else if (cargo)
                {
                    arc.quantity = m.amount;
                    if (arc.plan == "gift" && m.key == "relief")
                        Finish(arc, "relief", Name(arc.town) + " получает дар из местного резерва.");
                    else Finish(arc, "purchase", Name(arc.town) + " получает оплаченный товар.");
                }
                else Finish(arc, "unknown", "Исполнение зарегистрировано.");
                return;
            }
            if (m.kind == "TradeLost")
            {
                Lost(m);
                return;
            }
            if (m.kind == "Shortage")
            {
                var loss = book.pending.Find(a => a.family == "cargo" && a.town == m.place);
                if (loss != null)
                {
                    if (loss.obstacle != "shortage")
                    {
                        loss.obstacle = "shortage";
                        Page(loss, "shortage", "В городе " + Name(m.place) + " не хватает продовольствия.", m.id).related = m.cause;
                    }
                    return;
                }
            }
            bool handled = false;
            OtherFact(m, ref handled);
            if (!handled) Warn(m.id + " " + m.kind + " " + m.key);
        }
        partial void OnAnswer(Signal03 m, ref bool handled);

        static string Reason(string code) => code switch
        {
            "no_stock" => "Склад не смог выделить запасы.",
            "no_access" => "У отправителя нет полномочий.",
            "dead_actor" => "Инициатор погиб.",
            "blocked" => "Путь закрыт.",
            "truce" => "Вступило в силу перемирие.",
            "stale" => "Обстоятельства изменились.",
            _ => "Причина требует уточнения."
        };

        Signal03 Send(Thread03 a, string kind, string actor, string target, string key, long amount, string line)
        {
            var order = new Signal03 { id = Id(), cause = a.last, chain = a.chain, kind = kind,
                actor = actor, target = target, key = key, amount = amount, minute = Now, place = a.town };
            bus.commands.Add(order);
            Page(a, kind, line, order.id, "pending");
            a.order = order.id;
            return order;
        }

        string Candidate(string town, params string[] exclude) =>
            book.voices.Where(v => v.Available && v.town == town && !exclude.Contains(v.id))
                .OrderBy(v => towns.TryGetValue(town, out var t) && t.leaders.Contains(v.id) ? 0 : 1)
                .ThenBy(v => Number(v.id)).Select(v => v.id).FirstOrDefault() ?? "";

        void Lost(Signal03 m)
        {
            if (!towns.ContainsKey(m.place)) { Warn("no town for loss " + m.id); return; }
            string lead = Ready(m.actor) && voices[m.actor].town == m.place ? m.actor : Candidate(m.place);
            string witness = m.participants.FirstOrDefault(k => k != lead && Ready(k) && voices[k].town == m.place) ?? "";
            var a = new Thread03 { chain = m.chain == 0 ? m.id : m.chain, last = m.cause, start = Now,
                due = Now + 60, expires = Now + 2880, family = "cargo", town = m.place,
                lead = lead, witness = witness, quantity = Math.Max(1, m.amount) };
            a.judge = Candidate(m.place, lead, witness);
            string loss = rules?.For("TradeLost", 0)?[4] ?? "В пути пропал груз.";
            Page(a, "TradeLost", Name(m.place) + " · " + loss + " Недостача — " + m.amount + ".", m.id);
            var prior = book.pending.Find(x => x.town == a.town && x.family == "cargo");
            if (prior != null)
            {
                Page(prior, "linked", "Ещё одна потеря на том же пути.", certainty: "fact").related = m.id;
                return;
            }
            if (a.judge == "" || lead == "")
            {
                Finish(a, "vacant", "Нет независимого судьи. Разбирательство отложено.");
                return;
            }
            if (book.pending.Count >= 24 || voices[lead].Bond(a.judge)?.promise == "поручительство за стражу")
            {
                Finish(a, "prevented", "Открывать спор не стали. Запись об утрате сохранили.");
                return;
            }
            book.pending.Add(a);
            var secret = new Secret03 { fact = a.chain, source = witness, suspect = lead, expires = a.expires,
                claim = "Торговец мог присвоить груз.", truth = m.key, proof = witness == "" ? 0 : 85 };
            book.secrets.Add(secret);
            if (witness != "")
            {
                secret.know.Add(new Belief03 { who = witness, version = m.key, confidence = 85, minute = Now });
                Page(a, "witness", "Свидетель на месте потери — " + Name(witness) + ".", certainty: "private").audience.Add(witness);
            }
        }

        void Hear(Thread03 a)
        {
            if (!Ready(a.judge) || voices[a.judge].town != a.town) a.judge = Candidate(a.town, a.lead, a.witness);
            if (a.judge == "") { Finish(a, "vacant", "Разбирательство осталось без судьи."); return; }
            if (a.witness != "" && (!Ready(a.witness) || voices[a.witness].town != a.town)) a.witness = "";
            var s = book.secrets.FindLast(x => x.fact == a.chain);
            if (a.stage == 0)
            {
                var hearing = Page(a, "hearing", Name(a.judge) + " созывает совет. " +
                    (Ready(a.witness) ? "Свидетель приглашён." : "Свидетелей нет."));
                if (Ready(a.witness))
                {
                    s.know.Add(new Belief03 { who = a.judge, from = a.witness, version = s.truth, confidence = s.proof, minute = Now });
                    s.verdict = s.truth == "frost" || s.truth == "storm" || s.truth == "flood" ? "cleared" : "unproven";
                    if (s.verdict == "cleared") Correct(s, a);
                    if (s.verdict == "cleared") hearing.line += " Показания опровергают обвинение в краже.";
                }
                else s.verdict = "unproven";
                a.stage++;
                a.due = Now + 60;
                return;
            }
            var road = book.roads.Where(r => r.Other(a.town) != "" && r.access != "closed" &&
                towns.TryGetValue(r.Other(a.town), out var city) && city.food > city.people)
                .OrderBy(r => r.minutes).ThenBy(r => Number(r.id)).FirstOrDefault();
            var town = Town(a.town);
            var options = new System.Collections.Generic.List<Option03>
            {
                new Option03 { key = "inquiry", label = "проверить накладные", goal = 34, risk = 4,
                    loyalty = Ready(a.witness) ? 10 : 0, temper = PersonOf(a.judge)?.trait == Trait.Diligent ? 7 : 0 },
                new Option03 { key = "wait", label = "отложить дело", goal = 20, risk = town.food == 0 ? 14 : 0 }
            };
            var realm = Realm(town.owner);
            if (town.money <= 0 && town.food < town.people && realm?.capital == town.id &&
                town.occupying == "" && Ready(realm.Authority))
                options.Add(new Option03 { key = "gift", label = "просить дар из местного резерва", goal = 28, need = 75 });
            if (road != null && town.money > 0)
                options.Add(new Option03 { key = "help", label = "купить продовольствие у соседей", goal = 22,
                    need = town.food < town.people ? 65 : 0, risk = road.access == "unsafe" ? 22 : 5,
                    distance = road.minutes / 60, temper = PersonOf(a.judge)?.trait == Trait.Gentle ? 8 : 0 });
            string pick = Decide(a, a.judge, options.ToArray()).key;
            if (pick == "gift")
            {
                a.ally = town.owner;
                a.plan = "gift";
                a.expires = Now + 2880;
                Send(a, "Incident", town.owner, town.id, "relief", a.quantity, "Совет просит открыть местный резерв.");
            }
            else if (pick == "help")
            {
                a.ally = road.Other(a.town);
                a.route = road.id;
                if (!CanAsk(a, towns[a.ally], road))
                {
                    Finish(a, "refused", Name(a.ally) + " не разрешает выделить припасы. Груз остался на месте.");
                    return;
                }
                long quantity = Math.Min(a.quantity, towns[a.ally].food - towns[a.ally].people);
                a.expires = Now + 2880 + road.minutes * 2;
                Send(a, "Transfer", a.ally, a.town, "food", quantity,
                    Name(a.ally) + " получает предложение о покупке. Порций — " + quantity + ".");
            }
            else Finish(a, pick, pick == "wait" ? "Решение отложили до следующего каравана." :
                "Совет проверил накладные. Помощь не отправлена, недостача остаётся.");
        }
    }
}
