using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using Genesis;

partial class Program
{
    static void CalendarTest()
    {
        var old = Convert.FromBase64String(File.ReadAllText("Checks/Fixtures/seed7841-v1.b64"));
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
        try
        {
            string path = Path.Combine(dir, "slot");
            File.WriteAllBytes(path, old);
            World w = Save.Load(path);
            Check(w.version == 2 && w.seed == 7841 && w.minute == 408 && w.daysPerYear == 360 &&
                w.people.Count == 20 && w.people[0].id == 14 && w.people[0].Age(0) == 34 &&
                w.people.Count(p => Life.Exclusive(p.goal)) == 11 && w.food == 100 && w.wood == 8 && w.stone == 5, "v1 facts");
            var a = new Life(w, text, names);
            Save.Write(path, w);
            Check(File.ReadAllBytes(path + ".v1").SequenceEqual(old), "original retained");
            var b = new Life(Save.Load(path), text, names);
            Run(a, 500); Run(b, 500);
            Check(Save.Encode(a.w).SequenceEqual(Save.Encode(b.w)), "migration replay");
            File.WriteAllText(path, "corrupt");
            Check(Save.Load(path).minute == 408, "v1 backup");
            using (var gz = new GZipStream(File.Create(path), CompressionMode.Compress))
            using (var sw = new StreamWriter(gz)) sw.Write("<World><version>99</version><unknown/></World>");
            int refused = 0;
            try { Save.Load(path); } catch (NotSupportedException) { refused++; }
            try { Save.Write(path, w); } catch (NotSupportedException) { refused++; }
            Check(refused == 2, "future version guard");
            var modern = Start(7841).w;
            var child = new Person();
            Check(modern.YearAt(-1) == 99 && modern.Ordinal(-1) == 11 && modern.DayAtMinute(-1) == -1 &&
                child.Age(191) == 15 && child.Age(276480 / 1440) == 16, "calendar");
            Console.WriteLine("PASS v1 seed 7841: 11 claims, ages, migration, backup, v99 refusal and 12-day calendar");
        }
        finally { Directory.Delete(dir, true); }
    }
}
