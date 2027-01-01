using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    // Optional on old pages. Correct overwrites Belief03, so preserve the original
    // confidence here, with the same lifetime and access rules as the message.
    public sealed partial class Page03
    {
        public SocialNote05 social05;
    }

    [Serializable]
    public sealed class SocialNote05
    {
        public string actor = "", other = "";
        public int confidence = -1, weight, addedSpite;
        public SocialNote05() { }
        internal SocialNote05(string actor, string other, int confidence)
        {
            this.actor = actor;
            this.other = other;
            this.confidence = confidence;
        }
    }

    public static class SocialRead05
    {
        static SocialNote05 Legacy(StoryBook03 book, Page03 page)
        {
            string actor = page.audience.LastOrDefault();
            string other = page.actors.FirstOrDefault();
            if (string.IsNullOrEmpty(actor) || string.IsNullOrEmpty(other)) return null;
            var secret = book.secrets.FindLast(s => s.fact == page.chain && s.suspect == other);
            // A correction may share the same minute as the original rumor.
            var belief = secret?.know.Find(k => k.who == actor && k.minute == page.minute &&
                (page.kind == "correction" ? k.version == "cleared" :
                    page.kind == "witness" ? actor == secret.source :
                    k.version != "cleared" && k.from == page.audience[0]));
            return new SocialNote05(actor, other, belief?.confidence ?? -1);
        }

        public static SocialRow05[] Rows(World world, string viewer)
        {
            var book = world?.story03;
            if (book?.pages == null || string.IsNullOrEmpty(viewer)) return Array.Empty<SocialRow05>();
            var result = new List<SocialRow05>();
            var heard = new Dictionary<long, SocialRow05>();
            foreach (var p in book.pages)
            {
                // All six kinds are personal in this director. Fail closed if a
                // legacy private page lost its audience. Never follow a hidden edge.
                if (p.family != "cargo" || p.audience == null || !p.audience.Contains(viewer)) continue;
                bool decision = p.kind == "avoid" || p.kind == "cooperate";
                bool report = p.kind == "rumor" || p.kind == "doubt";
                if (!decision && !report && p.kind != "witness" && p.kind != "correction") continue;
                var n = p.social05 ?? Legacy(book, p);
                if (n == null || !p.audience.Contains(n.actor) || string.IsNullOrEmpty(n.other)) continue;
                string source = "", kind = p.kind;
                if (report)
                {
                    if (p.audience.Count == 2 && p.audience[1] == n.actor) source = p.audience[0];
                    if (n.confidence >= 0 && n.confidence < 50) kind = "doubt";
                }
                if (decision)
                {
                    if (viewer != n.actor || !heard.TryGetValue(p.cause, out var cause) ||
                        cause.chain != p.chain || cause.actor != n.actor || cause.other != n.other ||
                        cause.minute > p.minute) continue;
                    source = cause.source;
                }
                string certainty = report ? "rumor" : kind == "correction" ? "fact" : "private";
                var row = new SocialRow05(p.chain, p.id, p.minute, viewer, n.actor, n.other,
                    source, kind, certainty, Math.Max(-1, Math.Min(100, n.confidence)), decision ? n.weight : 0);
                if (report || kind == "correction") heard[p.id] = row;
                result.Add(row);
            }
            return result.ToArray();
        }
    }
}
