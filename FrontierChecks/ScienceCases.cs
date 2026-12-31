using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void Science()
    {
        var s = Load(Village.Found(7841, 20));
        Hours(s);
        foreach (var rows in new[] { "a|farm|b|1|1|A\nb|farm|a|1|1|B", "a|farm|missing|1|1|A", "a|void||2|1|A" })
        {
            try
            {
                s.LoadFrontier03(rows);
                Check(false, "invalid graph");
            }
            catch (FormatException) { }
        }
        s.LoadFrontier03(Life.Discoveries03);
        var c = s.w.frontier03.cities[1];
        var control = Resume(s);
        int p = c.locals[0].id;
        s.Teach(c, "farm", p, 4);
        s.Teach(c, "farm", c.locals[1].id, 3);
        Check(c.knowledge.Single().mentor == p, "mentor");
        Hours(s, 5);
        Hours(control, 5);
        var b = control.w.frontier03.cities[1];
        Check(s.YieldTest(c) == control.YieldTest(b), "delayed");
        Hours(s);
        Hours(control);
        var k = c.knowledge.Single(q => q.key == "plough");
        Check(k.learned == s.w.minute && s.YieldTest(c) == control.YieldTest(b) + 3, "plough");
        Console.WriteLine($"c/2 plough #{k.cause} p/{k.carrier} mentor p/{k.mentor} minute={k.learned} grain={control.YieldTest(b)}->{s.YieldTest(c)}");
        for (int i = 0; i < 3; i++)
        {
            foreach (var field in new[] { "farm", "build", "metal", "haul", "army", "storage" })
                s.Teach(c, field, p, 30);
            Hours(s, 24);
        }
        Check(c.knowledge.Count(q => q.learned > 0) == 18, "reachable");
    }
}
