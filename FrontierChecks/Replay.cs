using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static World V2()
    {
        var s = Load(Village.Found(7841, 20));
        using var stream = new MemoryStream(Save.Encode(s.w));
        using var reader = new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
        var xml = System.Xml.Linq.XDocument.Load(reader);
        xml.Root.Element("frontier03").Remove();
        xml.Root.Element("exchange03").Remove();
        using var bytes = new MemoryStream();
        using (var writer = new System.IO.Compression.GZipStream(bytes, System.IO.Compression.CompressionLevel.Fastest))
            xml.Save(writer);
        return Save.Decode(bytes.ToArray());
    }
    static void Legacy()
    {
        var v1 = Save.Decode(Convert.FromBase64String(File.ReadAllText("Checks/Fixtures/seed7841-v1.b64")));
        foreach (var w in new[] { v1, V2() })
        {
            int length = w == v1 ? 360 : 12;
            int[] ids = w.people.Select(p => p.id).ToArray();
            var s = Load(w);
            Hours(s, 3);
            Check(w.daysPerYear == length && w.YearAt(w.DayAtMinute(w.minute)) == 100 + w.Day / length &&
                ids.SequenceEqual(w.people.Select(p => p.id)) && w.frontier03.cities.Count >= 3, "legacy " + length);
            CheckWorld(Resume(s));
        }
    }
    static void Views()
    {
        var s = Winter();
        Cell min = s.w.center.Offset(-100, -100), max = s.w.center.Offset(100, 100);
        Order(s, "Transfer", "c/1", "c/2", "", "food", 4);
        Hours(s);
        var old = s.FrontierView03(min, max);
        Hours(s);
        var bytes = Save.Encode(s.w);
        var frame = s.FrontierView03(min, max, old);
        Check(frame.marks.Single(x => x.kind == "cart").change == "changed" &&
            frame.marks.Select(m => m.id).Distinct().Count() == frame.marks.Count, "view diff");
        Check(frame.marks.Single(x => x.kind == "road").path.Length == 41, "path");
        var gone = s.FrontierView03(new Cell(10000, 0), new Cell(10001, 1), frame);
        Check(gone.marks.Count == 0 && gone.removed.Count == frame.marks.Count, "cull");
        foreach (var c in s.w.frontier03.cities)
        {
            s.Battles03(c.id);
            s.DiscoveriesAt03(c.id);
            s.Supplies03(1);
            foreach (string item in new[] { "food", "wood", "stone", "grain", "money", "flour", "tools" })
            {
                var b = s.BalanceFrontier03(c.id, item);
                Check(b.opening + b.made + b.received == b.closing + b.used + b.sent + b.lost, "report " + c.id + " " + item);
            }
        }
        Check(bytes.SequenceEqual(Save.Encode(s.w)), "pure view");
    }
    static byte[] Trace(int seed, int people, int speed, bool fly, bool restart)
    {
        var s = Load(Village.Found(seed, people));
        var clock = new Clock();
        var original = s.w.camera;
        int n = 1440 * 3;
        Check(clock.Advance(1, 0, s.AdvanceAge03) == 0, "pause");
        for (int i = 0; i < n; i += speed)
        {
            int actual = clock.Advance(0.125, speed, s.AdvanceAge03);
            Check(actual == speed, "ticks");
            if (i < n / 2 && i + speed == n / 2 && restart)
                s = Resume(s);
            if (fly && (i + speed) % 60 == 0)
            {
                int k = i * 600;
                s.w.camera = new Lens { x = k, z = -k };
                s.FrontierView03(new Cell(k - 80, -k - 80), new Cell(k + 80, 80 - k));
                CheckWorld(s);
            }
        }
        s.w.camera = original;
        return Save.Encode(s.w);
    }
    static void Replay()
    {
        foreach (int seed in seeds)
            foreach (int n in new[] { 20, 40, 100 })
            {
                byte[] baseline = Trace(seed, n, 1, false, false);
                Check(baseline.SequenceEqual(Trace(seed, n, 20, false, false)), "speed");
                Check(baseline.SequenceEqual(Trace(seed, n, 1, true, false)), "camera");
                Check(baseline.SequenceEqual(Trace(seed, n, 20, true, true)), $"reload {seed}/{n}");
                Console.WriteLine($"PASS replay seed={seed} people={n} ticks=4320 x1/x20 camera reload");
            }
    }
}
