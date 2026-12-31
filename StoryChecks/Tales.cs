using Genesis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static partial class Program
{
    static readonly string Table = File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt");
    static readonly StoryRules03 Rules = new StoryRules03(Table);
    static partial void Configure(Life life) => life.Stories03.Configure(Rules);
    static void InvalidRules()
    {
        foreach (var bad in new[] { Table.Replace("merchant,witness", "merchant,"),
            Table.Replace("accord|rift|pledge","@civil|rift|pledge"), Table.Replace("@guild", "@missing"),
            Table + "\npath|unreachable|rift|strike|mutiny", Table.Replace("defence|quell","defence|bogus") })
        {
            bool refused = false;
            try { new StoryRules03(bad); } catch (InvalidDataException) { refused = true; }
            Check(refused, "invalid tables");
        }
        Check(Rules.Count == 16, "families");
        Console.WriteLine("PASS 16 families, broken roles, references, cycles and unreachable paths rejected");
    }
    static void Matrix(bool full)
    {
        // Use the exact same base geography. Vary only the state of the council and social links.
        var template = Load(Fixture());
        Hours(template, 1);
        var original = Save.Encode(template.w);
        var tally = new Dictionary<string, int>();
        var paths = new HashSet<string>();
        var times = new List<int>();
        int cases = 0;
        foreach (var f in Rules.families.Values.Where(f => f[1] != "cargo"))
        {
            var ends = new HashSet<string>();
            for (int i = 0; i < (full ? 96 : 6); i++)
            {
                var sim = Load(Save.Decode(original));
                var w = sim.w;
                var b = w.story03;
                b.rng = Dice.Hash(7841, i, 67);
                var lead = b.voices.First(v => v.id == "p/3");
                var other = b.voices.First(v => v.id == "p/4");
                var judge = b.voices.First(v => v.id == "p/1");
                lead.ties.Clear();
                other.ties.Clear();
                int intent = i % 2, reply = i / 2 % 3;
                lead.ambition = intent == 1 ? "office" : "care";
                lead.generosity = intent == 1 ? 10 : 95;
                lead.drive = 100 - lead.generosity;
                lead.caution = i % 17 == 8 ? 100 : 15;
                lead.ties.Add(new Tie03 { with = other.id, trust = i == 0 ? 80 : intent == 1 ? -25 : 30,
                    promise = i == 0 ? "защита" : "", expires = w.minute + 600 });
                other.drive = reply == 1 ? 95 : 15;
                other.caution = reply == 2 ? 99 : 5;
                other.generosity = reply == 0 ? 90 : 15;
                other.ties.Add(new Tie03 { with = lead.id, trust = reply == 0 ? 80 : reply == 1 ? -80 : 0 });
                other.ties.Add(new Tie03 { with = judge.id, trust = reply == 2 ? 85 : 0 });
                judge.generosity = i % 12 >= 6 ? 95 : 10;
                judge.drive = 100 - judge.generosity;
                int before = b.pages.Count;
                Check(sim.Stories03.Begin(f[2], "c/1", lead.id, other.id, witness:"p/5"), "trigger " + f[1]);
                long root = b.pages[before].chain;
                bool crisis = i % 24 >= 12;
                if (crisis)
                {
                    sim.Feed03 = (state, exchange) =>
                    {
                        if (state.minute != 600) return;
                        Fact(state, "Stock", "c/1", "c/1", "food", 1);
                        Fact(state, "Shortage", "c/1", "c/1", "food", 12);
                    };
                }
                Hours(sim, 14);
                var pages = b.pages.Where(p => p.chain == root).ToList();
                var last = pages.Last();
                if (i == 0) Check(last.kind == "prevented", "promise ignored");
                else if (Rules.endings.ContainsKey(last.kind)) ends.Add(last.kind);
                Check(!b.pending.Any(a => a.chain == root), "timeout " + f[1]);
                Check(pages.All(p => p.options.Count == 0 || p.options.Count >= 2 && p.options.Count <= 5), "choices");
                foreach (var node in pages.Where(p => p.options.Count > 0))
                    Check(node.line.Contains(node.options.OrderByDescending(o => o.Score).ThenBy(o => o.key, StringComparer.Ordinal).First().label), "wrong motive");
                var choices = pages.Where(p => p.options.Count > 0).Select(p => p.options.OrderByDescending(o => o.Score)
                    .ThenBy(o => o.key, StringComparer.Ordinal).First().key);
                string signature = f[2] + "/" + f[3] + "/" + string.Join("/", choices) + "/" + last.kind;
                paths.Add(signature);
                tally[last.kind] = tally.GetValueOrDefault(last.kind) + 1;
                times.Add(last.minute - pages[0].minute);
                cases++;
            }
            Check(ends.Count >= 2, "outcomes " + f[1]);
        }
        Console.WriteLine($"PASS controlled casts={cases} distinct={paths.Count} repeats={cases-paths.Count} mean={times.Average():F1} min");
        Console.WriteLine(string.Join(" ", tally.Select(t => t.Key + "=" + t.Value)));
    }
    static partial void More(string mode)
    {
        if (mode == "quick" || mode == "sweep")
        {
            InvalidRules();
            Matrix(mode == "sweep");
        }
        States(mode);
    }
    static partial void States(string mode);
}
