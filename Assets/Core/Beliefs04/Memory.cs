using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Legacy04
    {
        public List<Note04> causes = new List<Note04>(), pending = new List<Note04>();
        public List<long> seen = new List<long>();
        public long floor;
        public List<Account04> accounts = new List<Account04>();
        public List<string> warnings = new List<string>();
    }

    [Serializable]
    public sealed class Account04
    {
        public int person, source, confidence, day;
        public long fact;
        public string topic, story;
        public bool direct, hidden;
    }

    public sealed partial class Profile04
    {
        public int fear, gratitude, grief, attachment, hope, values, sceptic, stage, deadline, next;
        public long cause, order;
        public string aim = "", reason = "", faith = "", second = "";
        public bool moved;
    }

    public sealed partial class LegacyDirector04
    {
        public int Weight(int id,string choice)
        {
            var r = Get(id);
            if (r == null) return 0;
            int give = (r.values-50)/5 + r.gratitude/3 + r.attachment/8 - r.fear/4 + (r.hope-50)/6;
            if (r.aim == "relief") give += 15;
            if (r.faith != "" && Open(r)) give += 6;
            return choice switch {
                "share" or "aid" or "accept" or "authorize" or "alliance" or "mediate" => give,
                "shelter" => give + r.grief/3 + r.fear/2,
                "press" or "insist" or "tribute" => -give + r.grief/5,
                "withdraw" or "refuse" or "delay" or "wait" or "keep" => r.fear/3 - give/2,
                _ => 0
            };
        }

        public int HouseholdBias(int id,ActionKind action) => action switch {
            ActionKind.Help or ActionKind.Care => Weight(id,"share"),
            ActionKind.Build => Weight(id,"shelter"),
            ActionKind.Rest => (Get(id)?.grief ?? 0)/6,
            _ => 0
        };

        // Called by the integrator when an actual player request enters the shared queue.
        public bool TrackRain(Note04 request)
        {
            if (request.kind != "Intervention" || request.actor != "player" || request.key != "rain" ||
                request.id <= 0 || !world.exchange04.requests.Contains(request) ||
                data.pending.Exists(x => x.id == request.id)) return false;
            data.pending.Add(request);
            return true;
        }

        void Warn(string message)
        {
            data.warnings.Add(message);
            if (data.warnings.Count > 24) data.warnings.RemoveAt(0);
        }

        void Receive(Note04 m)
        {
            if (m.id <= data.floor || data.seen.Contains(m.id) || m.minute > world.minute) return;
            data.seen.Add(m.id);
            if (data.seen.Count > 2048)
            {
                data.seen.Sort();
                data.floor = data.seen[511];
                data.seen.RemoveRange(0,512);
            }
            bool rain = false;
            if (m.kind == "Accepted" || m.kind == "Completed" || m.kind == "Rejected" || m.kind == "Cancelled")
            {
                var order = data.pending.Find(o => o.id == m.order);
                if (order == null || m.kind == "Accepted") return;
                data.pending.Remove(order);
                bool ok = m.kind == "Completed" && m.amount > 0;
                foreach (var r in data.profiles.Where(r => r.order == m.order))
                {
                    r.order = 0;
                    r.stage = ok ? 3 : -1;
                    r.reason = ok ? "Просьба исполнена" : "Отказ · " + m.key;
                    r.hope = Limit(r.hope + (ok ? 14 : -8));
                    r.next = Day+3;
                }
                if (order.kind != "Intervention")
                {
                    Event("petition",order.actor,order.target,ok ? "Исполнено · " + m.amount : "Отказ · " + m.key,m.id);
                    return;
                }
                // A shower alone is not evidence of rescue. B must link a real mitigation.
                var hazard = data.causes.Find(x => x.id == order.cause && x.kind == "Hazard" &&
                    (x.key == "fire" || x.key == "drought") && x.x == order.x && x.z == order.z);
                if (!ok || hazard == null || m.cause != hazard.id || m.city != hazard.city ||
                    m.minute < order.minute || m.minute - hazard.minute > 1440)
                {
                    if (!ok && hazard != null)
                        Conflict("prophecy",data.profiles.Find(r => r.home == hazard.city && r.faith != "" &&
                            Adult(r.id,r.home) && data.accounts.Exists(a => a.person == r.id && a.fact == hazard.id)),hazard.city,hazard.id);
                    return;
                }
                rain = true;
            }
            else if (!new[]{"Hazard","Loss","Displaced","Returned","Ruin","Restored"}.Contains(m.kind))
            {
                Warn(m.kind + " #" + m.id);
                return;
            }
            data.causes.Add(m);
            if (data.causes.Count > 512)
            {
                int i = data.causes.FindIndex(x => !data.pending.Any(o => o.cause == x.id) &&
                    !data.faiths.Any(f => f.cause == x.id) && !data.accounts.Any(a => a.fact == x.id));
                if (i >= 0) data.causes.RemoveAt(i);
            }
            if (m.kind == "Ruin" || m.kind == "Restored")
                Event("site",m.actor,m.city,m.kind == "Ruin" ? "Руины" : "Восстановлено",m.id,m.x,m.z);
            foreach (int id in m.people.Select(Id).Distinct().OrderBy(i => i))
            {
                var r = Get(id);
                if (r == null || !Alive(id)) continue;
                if (m.kind == "Displaced" || m.kind == "Returned")
                {
                    r.moved = true;
                    if (m.kind == "Returned") Conflict("return",r,m.target,m.id);
                    continue;
                }
                if (!Here(id,m.city)) continue;
                if (rain && !data.accounts.Exists(a => a.person == id && a.fact == m.cause && a.direct)) continue;
                string topic = rain ? "rain" : m.key;
                string story = rain ? r.sceptic >= 60 ? "погода" : Voice(id).drive > 68 ? "моя заслуга" : "чудо" :
                    r.values >= 50 ? "общая беда" : "предупреждение";
                Remember(r,m.id,topic,story,0,100);
                if (rain)
                {
                    r.gratitude = Limit(r.gratitude+40);
                    r.fear /= 2;
                    r.hope = Limit(r.hope + 30);
                }
                else if (m.kind == "Hazard" || m.kind == "Loss")
                {
                    r.fear = Limit(r.fear + Math.Max(5,Math.Min(45,m.amount/10)));
                    if (m.kind == "Loss") r.grief = Limit(r.grief + (m.key == "life" ? 65 : 35));
                }
                if (Adult(id,r.home) && (rain || m.kind == "Loss" || m.kind == "Ruin"))
                {
                    r.aim = m.kind == "Ruin" ? "restore" : rain || r.values + r.gratitude > r.fear + 35 ? "relief" : "shelter";
                    r.reason = story;
                    r.cause = m.id;
                    r.deadline = Day+6;
                    r.stage = 0;
                    r.next = Day;
                    if (m.kind == "Ruin")
                    {
                        Conflict("ruins",r,m.actor,m.id);
                        var faith = Faith(r.faith);
                        if (faith != null && faith.keeper == id) faith.site = m.actor;
                    }
                }
            }
        }

        void Remember(Profile04 r,long fact,string topic,string story,int source,int strength)
        {
            var mine = data.accounts.Where(a => a.person == r.id).ToArray();
            if (mine.Any(a => a.fact == fact)) return;
            if (mine.Length >= 8) data.accounts.Remove(mine.OrderBy(a => a.fact == r.cause ? 2 : a.direct ? 1 : 0)
                .ThenBy(a => a.day).First());
            data.accounts.Add(new Account04 { person = r.id, fact = fact, topic = topic, story = story,
                source = source, direct = source == 0, confidence = strength, day = Day });
        }

        internal bool Tell(int from,int to,long fact,bool conceal = false,bool lie = false)
        {
            var a = data.accounts.Find(x => x.fact == fact && x.person == from);
            var listener = Get(to);
            if (a == null || listener == null || !Here(from,listener.home) || !Here(to,listener.home) ||
                a.confidence < 30 || from == to) return false;
            var old = data.accounts.Find(x => x.person == to && x.fact == fact);
            if (old != null)
            {
                if (old.direct || !a.direct || lie || old.story == a.story) return false;
                old.story = a.story;
                old.source = from;
                old.hidden = false;
                old.confidence = 85;
                old.day = Day;
                listener.sceptic = Limit(listener.sceptic+8);
                return true;
            }
            Remember(listener,fact,a.topic,lie ? "моя заслуга" : a.story,from,a.confidence-18);
            data.accounts.Last().hidden = conceal;
            listener.attachment = Limit(listener.attachment+12);
            if (a.story == "общая беда" && !lie) listener.gratitude = Limit(listener.gratitude+12);
            else listener.fear = Limit(listener.fear+10);
            return true;
        }

        Account04 Latest(int id,int threshold = 0)
        {
            for (int i = data.accounts.Count-1; i >= 0; i--)
            {
                var a = data.accounts[i];
                if (a.person == id && a.confidence >= threshold) return a;
            }
            return null;
        }

        void Learn(Profile04 r,Exchange04 exchange)
        {
            var p = FindPerson(r.id);
            var v = Voice(r.id);
            r.grief = Limit(r.grief - 1 - r.recovery);
            r.fear = Limit(r.fear - 2);
            r.hope += Math.Sign(50-r.hope);
            r.gratitude = Limit(r.gratitude-1);
            int mentor = p.guardianId != 0 ? p.guardianId : p.mentorId;
            if (mentor != 0 && Here(mentor,r.home) && Get(mentor) is Profile04 parent)
            {
                r.teacher = mentor;
                r.values += Math.Sign(parent.values-r.values);
                if (p.Age(Day) < 16 && p.guardianId == mentor) r.culture = parent.culture;
                else if (parent.culture != r.culture) r.second = parent.culture;
                var tale = Latest(mentor,40);
                if (tale != null) Tell(mentor,r.id,tale.fact);
            }
            if (!Adult(r.id,r.home)) return;
            var account = Latest(r.id);
            if (account != null && Day % 3 == r.id % 3)
            {
                Bond contact = null;
                foreach (var bond in p.bonds)
                    if (bond.affinity > (contact?.affinity ?? 15) && Here(bond.id,r.home)) contact = bond;
                if (contact != null) Tell(r.id,contact.id,account.fact,v.caution > 60,
                    v.drive > 70 && r.values < 40 && account.day == Day-1);
            }
            if (r.aim == "" && r.faith != "" && Open(r) && Faith(r.faith).keeper == r.id &&
                world.story03.towns.Exists(c => c.id == r.home && c.food < c.people) &&
                data.causes.FindLast(x => x.city == r.home && x.kind == "Loss" && x.people.Contains(P(r.id))) is Note04 shortage)
            {
                r.aim = "relief";
                r.cause = shortage.id;
                r.deadline = Day + 6;
                r.reason = "Обет общины";
            }
            if (r.stage < 0 || r.stage >= 3 || r.aim == "" || Day < r.next || r.order != 0) return;
            if (r.deadline < Day || p.health < 25)
            {
                r.stage = -1;
                r.reason = p.health < 25 ? "Болезнь" : "Истёк срок";
                return;
            }
            if (r.stage == 0)
            {
                if (!p.bonds.Any(b => b.affinity > 0 && Adult(b.id,r.home))) return;
                r.stage = 1;
                r.reason = "Найден союзник";
                return;
            }
            var cause = data.causes.Find(x => x.id == r.cause);
            if (cause == null) { r.stage = -1; r.reason = "Нет подтверждения"; return; }
            var actor = r.faith == "" ? r.culture : r.faith;
            var order = data.pending.Find(x => x.city == r.home && x.key == r.aim && x.cause == r.cause);
            if (order == null)
            {
                order = new Note04 { kind = "Petition", actor = actor, city = r.home, cause = r.cause,
                    minute = world.minute, id = exchange.nextId++, key = r.aim, amount = 1, x = cause.x, z = cause.z,
                    target = r.aim == "restore" ? cause.actor : r.home };
                exchange.requests.Add(order);
                data.pending.Add(order);
            }
            r.order = order.id;
            r.stage = 2;
            r.reason = "Ждёт решения";
        }
    }
}
