using Genesis;
using System;
using System.Linq;

static partial class Program
{
    static void AdditionalCases()
    {
        // Keep the factual cause unchanged, but give a potential rival an incentive to distort it.
        var pass = new Pass();
        var l = Load(Fixture(), pass.Feed);
        Hours(l, 1);
        var b = l.w.story03;
        b.rng = 1; // first draw is 23, within the distortion threshold
        var heir = b.voices.First(v => v.id == "p/5");
        heir.ambition = "office";
        heir.ties.Add(new Tie03 { with = "p/4", trust = 95 });
        Hours(l, 1);
        var rumor = b.pages.Single(p => p.kind == "rumor");
        Check(rumor.line.Contains("присвоить") && rumor.audience.Contains("p/5"), "distorted account");
        Check(b.secrets.Single().truth == "frost" && b.pages.Any(p => p.kind == "correction"), "correction");
        Check(new Chronicle03(l.w, "p/5").Knowledge().Single().text.Contains("опровергнуто"), "correction view");
        l = Load(Save.Decode(Save.Encode(l.w)), pass.Feed);
        b = l.w.story03;
        b.relations.Single().treaty = "embargo";
        Hours(l, 1);
        Check(b.pages.Any(p => p.kind == "refused") && !l.w.exchange03.commands.Any(o => o.kind == "Transfer"),
            "political permission before stock check");

        var old = new Signal03 { id = b.secrets[0].fact, actor = "p/3", kind = "TradeLost", minute = 420, place = "c/1" };
        l.Feed03 = (u, e) =>
        {
            e.results.Add(old);
            Fact(u, "UnknownExtension", "", "c/1");
        };
        Hours(l, 1);
        Check(b.pages.Count(p => p.kind == "TradeLost") == 1 && b.diagnostics.Any(x => x.Contains("UnknownExtension")),
            "deduplication and extension");

        // Test a discontinuous arrival independently of gameplay. Private hearing details
        // must never appear in the shortened public record.
        for (int i = 0; i < 770; i++)
        {
            long id = l.w.exchange03.nextSignal++;
            b.pages.Add(new Page03 { id = id, chain = id, minute = l.w.minute, line = "Состояние города" });
        }
        l.Feed03 = Capitals;
        Hours(l, 24 - l.w.Hour);
        var summary = new Chronicle03(l.w).Thread(old.id).Single();
        Check(summary.certainty == "archive" && !summary.text.Contains("присвоить"), "digest privacy");
        Check(Save.Decode(Save.Encode(l.w)).story03.summaries.Count > 0, "archive save");
        Console.WriteLine("PASS distorted evidence, correction, embargo, old delivery, unknown signal and archive");

        // Label test IDs as synthetic. The native village is not modified in production.
        var sim = TwoTowns();
        var state = sim.w.story03;
        var mayor = state.states.First();
        var before = mayor.ruler;
        mayor.legitimacy = 180;
        mayor.vote = sim.w.minute;
        mayor.nextPoll = 0;
        Hours(sim, 1);
        Check(before != mayor.ruler && state.pages.Last(x => x.kind == "reign").line.Contains("Вотум"), "recall");

        // Replay one debate across every phase including the delayed materialisation of the outcome.
        var who = state.voices.Single(x => x.id == "p/3");
        who.generosity = 95;
        Check(sim.Stories03.Begin("Build", "c/1", "p/3", "p/4"), "build");
        var checkpoint = Save.Encode(sim.w);
        Hours(sim, 16);
        var copy = Load(Save.Decode(checkpoint), Capitals);
        for (int i = 0; i < 16; i++)
        {
            Hours(copy, 1);
            copy = Load(Save.Decode(Save.Encode(copy.w)), Capitals);
        }
        Check(Save.Encode(copy.w).SequenceEqual(Save.Encode(sim.w)), "decision replay");
        Console.WriteLine("PASS no confidence and staged debate replay");
    }
}
