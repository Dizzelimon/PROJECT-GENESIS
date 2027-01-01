using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class StoryDirector03
    {
        // Per director, for comparisons in StoryChecks. Never stored on World.
        internal bool DisableSocial05 { get; set; }

        static int Confidence05(Belief03 teller, int trust, int gain, int fear) =>
            Clamp(teller.confidence - 20 + trust / 4 + gain - fear / 3);

        // At most one more listener at the same conversation, not another relay hop.
        // Use the teller's actual position and the same trust calculation as Relay.
        void NearbyDoubt05(Secret03 s, Thread03 a, Belief03 teller, Voice03 speaker)
        {
            var person = PersonOf(speaker.id);
            if (person == null || person.dead || s.know.Count >= 8) return;
            Voice03 listener = null;
            int confidence = 0;
            foreach (var p in world.people)
            {
                if (p.dead || p.at.Distance(person.at) > 2) continue;
                string id = P(p.id);
                if (id == s.suspect || id == a.judge || !Ready(id) ||
                    voices[id].town != speaker.town || s.know.Exists(k => k.who == id)) continue;
                var v = voices[id];
                int trust = Confidence05(teller, v.Bond(speaker.id)?.trust ?? 0,
                    v.ambition == "office" ? 18 : 0, v.Bond(s.suspect)?.fear ?? 0);
                if (trust >= 50 || listener != null && Number(listener.id) <= p.id) continue;
                listener = v;
                confidence = trust;
            }
            if (listener == null) return;
            // Keep the direct recipient last for the next Relay.
            s.know.Insert(s.know.Count - 1, new Belief03 { who = listener.id, from = speaker.id,
                version = s.claim, confidence = confidence, minute = Now });
            var doubt = Page(a, "doubt", Name(speaker.id) + " → " + Name(listener.id) +
                ". " + s.claim + " Рассказ вызвал сомнения (" + confidence + "/100).", certainty: "rumor");
            doubt.audience.AddRange(new[] { speaker.id, listener.id });
            doubt.actors.Add(listener.id);
            doubt.social05 = new SocialNote05(listener.id, s.suspect, confidence);
        }

        Page03 Evidence05(Secret03 s, Belief03 k)
        {
            bool cleared = k.version == "cleared";
            return book.pages.FindLast(p => p.family == "cargo" && p.chain == s.fact &&
                p.minute == k.minute && p.audience.LastOrDefault() == k.who &&
                (cleared ? p.kind == "correction" : (p.kind == "rumor" || p.kind == "doubt")
                    && p.audience.FirstOrDefault() == k.from));
        }

        int AddedSpite05(Secret03 s, Belief03 k) => Evidence05(s, k)?.social05?.addedSpite ?? 12;

        sealed class Motive05
        {
            internal Page03 evidence;
            internal string suspect;
            internal int weight, grudge, confidence;
        }

        // Only consider personal news for this job. Independent resentment is counted
        // once, net of Relay's increases. Multiple reports cannot stack their penalties.
        Dictionary<string, Motive05> Motives05(Voice03 lead)
        {
            var result = new Dictionary<string, Motive05>();
            var added = new Dictionary<string, int>();
            foreach (var s in book.secrets)
            {
                if (Now >= s.expires || string.IsNullOrEmpty(s.claim) ||
                    !voices.TryGetValue(s.suspect, out var other)) continue;
                var k = s.know.FindLast(x => x.who == lead.id);
                if (k == null || k.minute > Now || k.version != s.claim && k.version != "cleared") continue;
                var page = Evidence05(s, k);
                int weight = 0;
                if (k.version == s.claim && k.confidence >= 50)
                {
                    added.TryGetValue(s.suspect, out int sum);
                    added[s.suspect] = sum + (page?.social05?.addedSpite ?? 12);
                    int family = lead.house != "" && lead.house == other.house ? 4 : 0;
                    int risk = (Clamp(k.confidence) - 40) / 3 + lead.caution / 25 - family;
                    weight = -Clamp(risk, 1, 20);
                    if (Now - k.minute >= World.TicksPerDay) weight = -((-weight + 1) / 2);
                }
                if (!result.TryGetValue(s.suspect, out var previous) || weight <= previous.weight)
                    result[s.suspect] = new Motive05 { evidence = page, suspect = s.suspect,
                        confidence = Clamp(k.confidence), weight = weight };
            }
            foreach (var m in result.Values)
            {
                added.TryGetValue(m.suspect, out int relay);
                m.grudge = Clamp((lead.Bond(m.suspect)?.spite ?? 0) - relay) / 5;
            }
            return result;
        }

        string Partner05(Voice03 lead, IEnumerable<Person> group, Func<Person, int> relevance,
            out Motive05 motive)
        {
            var motives = Motives05(lead);
            Person baseline = null, chosen = null;
            int best = 0, adjusted = 0, count = 0;
            foreach (var p in group)
            {
                int score = relevance(p);
                if (baseline == null || score > best || score == best && p.id < baseline.id)
                {
                    best = score;
                    baseline = p;
                }
                if (motives.TryGetValue(P(p.id), out var m)) score += m.weight - m.grudge;
                if (chosen == null || score > adjusted || score == adjusted && p.id < chosen.id)
                {
                    adjusted = score;
                    chosen = p;
                }
                count++;
            }
            motive = null;
            if (count > 1) motives.TryGetValue(P(baseline.id), out motive);
            return chosen == null ? "" : P(chosen.id);
        }

        bool BeginPair05(string trigger, Person lead)
        {
            string who = P(lead.id);
            string other = Counterpart(trigger, lead, out var m);
            int start = book.pages.Count;
            if (!Begin(trigger, "c/1", who, other)) return false;
            if (m?.evidence == null) return true;
            bool together = other == m.suspect;
            string why = m.evidence.kind == "correction" ? "Совет опроверг обвинение." :
                m.weight == 0 ? "Рассказ о грузе вызвал сомнения." : "Учтён слух о присвоении груза.";
            string line = Name(who) + " выбирает напарника — " + Name(other) + ". " + why +
                " Кандидат — " + Name(m.suspect) + ". " +
                (m.weight == 0 ? "Слух не снизил оценку." : "Влияние слуха " + m.weight + ".") +
                (m.grudge == 0 ? "" : " Прежняя обида −" + m.grudge + ".");
            // A private branch of the loss, never the public job's next cause.
            var note = new Thread03 { chain = m.evidence.chain, last = m.evidence.id,
                town = voices[who].town, family = "cargo", lead = who, other = m.suspect };
            var page = Page(note, together ? "cooperate" : "avoid", line, certainty: "private");
            page.related = book.pages[start].id;
            page.audience.Add(who);
            page.social05 = new SocialNote05(who, m.suspect, m.confidence) { weight = m.weight };
            return true;
        }
    }
}
