using System;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryDirector03
    {
        // Local rows reuse the actual cast. A relative, partner or former apprentice is
        // selected by the event binder before this fallback is needed.
        string Counterpart(string trigger, Person lead)
        {
            var v = voices[P(lead.id)];
            var group = world.people.Where(x => x.id != lead.id && !x.dead && Ready(P(x.id)) &&
                voices[P(x.id)].town == v.town && voices[P(x.id)].cooldown <= Now);
            int Relevance(Person p)
            {
                var q = voices[P(p.id)];
                int affinity = lead.Affinity(p.id);
                int rival = q.house != v.house ? 12 : 0;
                switch (trigger)
                {
                    case "Legacy": return (p.clan == lead.clan ? 45 : 0) + q.drive - affinity;
                    case "Guardian": return (p.clan == lead.clan ? 45 : 0) + q.generosity + affinity;
                    case "Build": return p.building + q.influence;
                    case "Shortage": return p.harvests + p.farming + q.influence;
                    case "Lesson": return p.Skill(lead.job) + (p.job == lead.job ? 40 : 0);
                    case "Work": return p.building + p.mining + q.influence;
                    default: return rival + q.influence + q.drive / 2 - affinity;
                }
            }
            return group.OrderByDescending(Relevance).ThenBy(p => p.id).Select(p => P(p.id)).FirstOrDefault() ?? "";
        }

        // Political permission and a material shipment are distinct transitions.
        bool CanAsk(Thread03 a, Town03 donor, Road03 road)
        {
            var government = Realm(donor.owner);
            if (government == null || !Ready(government.Authority)) return false;
            var consenter = voices[government.Authority];
            var relation = book.relations.Find(x => x.road == road.id);
            if (relation?.treaty == "war" || relation?.treaty == "embargo") return false;
            var pick = Decide(a, consenter.id,
                new Option03 { key = "authorize", label = "поручиться за поставку", goal = 37,
                    temper = consenter.generosity / 4, loyalty = (relation?.trust ?? 0) / 3,
                    distance = road.minutes / 180, risk = road.access == "unsafe" ? 16 : 0,
                    need = donor.food > 2L * donor.people ? 22 : 0 },
                new Option03 { key = "keep", label = "сберечь запасы для своего города", goal = 20,
                    temper = consenter.caution / 5, need = donor.food < 2L * donor.people ? 28 : 0 });
            return pick.key == "authorize";
        }

        void RememberTrade(Thread03 a, string result, Page03 last)
        {
            if (a.family != "cargo") return;
            var t = Town(a.town);
            if (result == "relief" || result == "purchase") t.tension = Clamp(t.tension - 12);
            else if (result == "failed" || result == "inquiry" || result == "refused") t.tension = Clamp(t.tension + 15);
            if (a.route == "") return;
            var pair = book.relations.FirstOrDefault(x => x.road == a.route);
            if (pair == null) return;
            bool relief = result == "relief" || result == "purchase";
            if (!relief && result != "refused" && result != "failed") return;
            pair.cause = last.id;
            pair.trust = Clamp(pair.trust + (relief ? 20 : -15), -100, 100);
            pair.grudge = Clamp(pair.grudge + (relief ? -15 : 20));
            if (result == "purchase") return;
            if (relief)
                pair.debt = Clamp(pair.debt + (pair.origin == a.town ? 1 : -1) * (int)Math.Min(a.quantity, 100), -100, 100);
            else pair.grievance = "После потери каравана поставка сорвалась. Совет требует возмещения.";
        }
    }
}
