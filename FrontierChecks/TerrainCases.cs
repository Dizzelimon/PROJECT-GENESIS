using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static readonly int[] seeds = { 7841, 3559, -313, -721, 2027 };
    static void Geography()
    {
        foreach (int seed in seeds)
        {
            var s = Load(Village.Found(seed, 20));
            Hours(s);
            var f = s.w.frontier03;
            Console.WriteLine($"{seed} cities={f.cities.Count} roads={f.roads.Count}");
            Check(f.cities.Count >= 3 && f.cities.Count <= 6, "geography");
            foreach (var r in f.roads)
            {
                Check(r.path.First().Equals(f.cities.Single(c => c.id == r.a).at) &&
                    r.path.Last().Equals(f.cities.Single(c => c.id == r.b).at), "endpoints");
                Check(r.path.Zip(r.path.Skip(1)).All(p => p.First.Distance(p.Second) == 1), "path");
                Check(r.span == 0 || r.pier || r.bridge, "water");
            }
            var b = f.cities.Skip(1).FirstOrDefault(c => c.beds > c.locals.Count);
            if (b == null)
                continue;
            var a = f.cities.Skip(1).First(c => c != b);
            s.MoveTest(a, b);
            var t = f.trips.Single(q => q.type == "move");
            int id = t.party.Single().id;
            Check(!a.locals.Any(p => p.id == id), "departure");
            var copy = Resume(s);
            Hours(s, 48);
            Hours(copy, 48);
            Check(f.moves.Any(x => x.person == id && x.to == b.id) && b.locals.Any(p => p.id == id), "arrival");
            Check(Save.Encode(s.w).SequenceEqual(Save.Encode(copy.w)), "move replay");
        }
    }
}
