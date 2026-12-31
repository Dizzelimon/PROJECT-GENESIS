using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryDirector03
    {
        void Declare(Relation03 d)
        {
            d.treaty = "war";
            d.phase = "levy";
            d.started = Now;
            d.war = "w/" + book.nextWar++;
            d.deadline = Now + Math.Max(1440, world.daysPerYear * 360);
            d.fatigue = 0;
            d.troops = Math.Max(1, towns[d.origin].people / 6);
            Page(d.arc, "war", "После отказа от возмещения объявлена война за контроль переправы у города " + Name(d.target) + ".");
            d.order = Send(d.arc, "Mobilize", d.a, d.b, d.war, d.troops, "Совет запросил сбор ополчения.").id;
        }

        void Peace(Relation03 d, string cause)
        {
            if (d.treaty != "war") return;
            var target = towns[d.target];
            var from = towns[d.origin];
            var victor = Realm(d.a);
            bool holds = target.occupying == d.a && from.occupying == "" && victor != null;
            var settlement = Decide(d.arc, Ready(d.envoyB) ? d.envoyB : Realm(d.b)?.Authority ?? "",
                new Option03 { key = "withdraw", label = "сохранить прежние границы", goal = 45,
                    loyalty = target.tension / -5, risk = d.fatigue / 8 },
                new Option03 { key = "cession", label = "передать город в обмен на мир", goal = holds ? 55 : 0,
                    need = target.tension / 4, risk = holds ? 5 : 100 });
            bool transfer = holds && settlement.key == "cession" && !book.relations.Any(x =>
                x != d && (x.a == d.b || x.b == d.b) && x.phase != "");
            d.phase = "";
            d.order = 0;
            d.treaty = "truce";
            d.until = d.due = Now + world.daysPerYear * 1440;
            var note = Page(d.arc, "peace", cause + (transfer ? " Мирный договор меняет границу." : " Границы сохранены."));
            d.cause = note.id;
            d.trust = -12;
            d.grudge = transfer ? 35 : 18;
            d.grievance = transfer ? "Прежний владелец требует возврата города." : "Спор о пошлинах остался без решения.";
            Send(d.arc, "Ceasefire", d.a, d.b, d.war, Now, "Приказ о прекращении огня передан.");
            foreach (var side in new[] { d.a, d.b })
            {
                d.arc.town = side == d.a ? d.origin : d.target;
                Send(d.arc, "Return", side, "", d.war, 0, "Предписано вернуть выживших домой.");
            }
            d.arc.town = d.origin;
            if (transfer) MoveBorder(target, victor, "Переход по условиям мирного договора.");
        }

        partial void OnAnswer(Signal03 m, ref bool handled)
        {
            var d = book.relations.Find(x => x.order != 0 && x.order == m.order);
            if (d == null)
            {
                var old = book.pages.FindLast(p => p.id == m.order && p.family == "foreign");
                if (old == null) return;
                handled = true;
                if (book.pages.Any(p => p.cause == m.order && (p.kind == "Completed" || p.kind == "Cancelled" || p.kind == "Rejected"))) return;
                var arc = new Thread03 { chain = old.chain, last = old.id, family = "foreign", town = old.town };
                Page(arc, m.kind, m.kind == "Completed" ? "Получен отчёт об исполнении приказа." :
                    m.kind == "Accepted" ? "Приказ принят." : Reason(m.key), m.id);
                return;
            }
            handled = true;
            if (m.kind == "Accepted")
            {
                Page(d.arc, "Accepted", "Приказ принят. Ожидается результат.", m.id);
                return;
            }
            bool ok = m.kind == "Completed" && m.amount > 0;
            Page(d.arc, m.kind, ok ? "Подтверждено исполнение в объёме " + m.amount + "." :
                "Исполнение не подтверждено. " + Reason(m.key), m.id);
            d.order = 0;
            if (d.treaty != "war")
            {
                d.phase = "";
                if (!ok) d.trust = Clamp(d.trust - 5, -100, 100);
                else if (d.aim == "aid") Page(d.arc, "purchase", "Завершена платная поставка. Порций — " + m.amount + ".");
                else if (d.aim == "tribute") d.grudge /= 3;
                return;
            }
            if (!ok)
            {
                Peace(d, "У похода нет снабжения или разрешения.");
                return;
            }
            if (d.phase == "levy")
            {
                // Wait for this hour's deaths, changes of authority and truce decisions
                // before releasing a campaign. No second command on an Accepted response.
                d.troops = (int)Math.Min(d.troops, m.amount);
                d.phase = "ready";
            }
            else d.phase = "field";
        }

        partial void PoliticalFact(Signal03 m, ref bool handled)
        {
            if (m.kind == "Occupied" && towns.TryGetValue(m.place, out var city))
            {
                city.occupying = m.actor;
                city.tension = Clamp(city.tension + 15);
            }
            if (m.kind == "TradeLost" || m.kind == "Shortage") return;
            if (m.kind != "Battle" && m.kind != "Occupied" && m.kind != "Returned") return;
            var d = book.relations.Find(x => x.war != "" &&
                (x.war == m.key || x.arc.chain == m.chain || x.a == m.actor && x.target == m.place));
            if (d != null)
            {
                var report = Page(d.arc, m.kind, m.kind == "Battle" ? "Получены сведения о бое у города " + Name(m.place) + "." :
                    m.kind == "Occupied" ? "Город под военным контролем. Граница пока не менялась." : "Получены сведения о возвращении отряда.", m.id);
                report.town = m.place;
                report.actors.AddRange(m.participants.Where(p => !report.actors.Contains(p)));
                if (d.treaty == "war" && m.kind != "Returned") d.fatigue += 22;
                handled = true;
            }
            if (m.kind == "Occupied" || m.kind == "Returned") handled = true;
            if (m.kind == "Battle" && d != null)
            {
                string lead = Candidate(m.place);
                Begin("Battle", m.place, lead, Candidate(m.place, lead), cause: m.id, linked: d.arc.chain);
            }
        }

        partial void KeepActive(HashSet<long> active)
        {
            foreach (var r in book.relations)
                if (r.phase != "" || r.treaty == "truce") active.Add(r.arc.chain);
        }
    }
}
