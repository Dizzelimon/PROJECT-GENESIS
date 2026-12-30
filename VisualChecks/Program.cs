using Genesis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Genesis
{
    // Test host for the real bridge. No Unity or alternate simulation.
    public sealed partial class GenesisGame
    {
        World W;
        readonly Words ru = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
        int selected, speed = 20;
        bool paused => false;
        float ObserverTime => 0;

        public PresentationFrame Observe(World world, int id)
        {
            W = world;
            selected = id;
            RefreshPresentation(true);
            return frame;
        }
    }
}

static class Program
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }
    static void Main()
    {
        var words = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
        var names = new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), words);
        var host = new GenesisGame();
        foreach (int seed in new[] { 7841, 3559, -721 })
        {
            var w = Village.Found(seed);
            var life = new Life(w, words, names);
            var original = Save.Encode(w);
            var p = w.people.Last();
            var frame = host.Observe(w, p.id);
            Check(frame.ageYears[p.id] == p.Age(w.Day) && frame.selectedId == p.id && frame.parentIds.Count == 0 &&
                  frame.partnerId == 0 && frame.weatherKey == w.weather.kind.ToString() && frame.childIds.Count == 0 &&
                  frame.daysPerYear == 12 && frame.stockLines.SequenceEqual(w.StockLines(words)) &&
                  frame.villageSummary == w.VillageSummary(words), "initial frame");
            foreach (var h in w.houses)
            {
                var m = new Voxels();
                Models.Building(m, h, 0, 0, 0, seed);
                Check(m.points.Count > 0 && m.points.Count % 4 == 0 && m.points.All(v =>
                    Math.Abs(v.x) <= 2.5 && Math.Abs(v.z) <= 2.5 && float.IsFinite(v.y)), "lot");
                Check(!m.points.Any(v => v.z < -1.7 && Math.Abs(v.x) < .31 && v.y > .18 && v.y < 1.56), "entrance");
            }
            Check(Save.Encode(w).SequenceEqual(original), "observer modified world");
            Person farmer = null;
            int harvest = 0, cargo = 0, arrived = 0;
            for (int i = 0; i < 14400; i++)
            {
                life.Tick();
                if (farmer == null)
                {
                    farmer = w.people.Find(q => q.job == Job.Farmer && q.goal == ActionKind.Harvest && q.path.Count == 0);
                    if (farmer != null)
                    {
                        harvest = w.minute;
                        int id = farmer.id;
                        w = Save.Decode(Save.Encode(w));
                        life = new Life(w, words, names);
                        farmer = w.Citizen(id);
                        Check(farmer.goal == ActionKind.Harvest && w.minute == harvest, "harvest restore");
                    }
                }
                else if (farmer.grain > 0 && farmer.goal == ActionKind.Deliver)
                {
                    if (farmer.path.Count > 0 && cargo == 0) cargo = w.minute;
                    if (farmer.at.Equals(w.Find(Structure.Depot).Door)) arrived = w.minute;
                    Check(Models.Cargo(farmer) == Part.Bundle, "cargo");
                }
                else if (arrived > 0 && farmer.grain == 0) break;
            }
            Check(arrived > cargo && cargo > harvest && farmer.grain == 0, "delivery");
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".genesis");
            try
            {
                Save.Write(path, w);
                var restored = Save.Load(path);
                Check(Save.Encode(restored).SequenceEqual(Save.Encode(w)), "save");
            }
            finally { File.Delete(path); }
            Console.WriteLine($"PASS seed {seed}, farmer #{farmer.id}, harvest {harvest}, carrying {cargo}, depot {arrived}, unloaded {w.minute}, round trip");
        }
        var old = Save.Decode(Convert.FromBase64String(File.ReadAllText("Checks/Fixtures/seed7841-v1.b64")));
        Check(host.Observe(old, 0).daysPerYear == 360, "v1 calendar");
        var village = Village.Found(7841);
        var run = new Life(village, words, names);
        while (village.Day < 40) run.Tick();
        village = Save.Decode(Save.Encode(village));
        var before = Save.Encode(village);
        var child = village.people.First(q => q.motherId > 0 && q.fatherId > 0);
        var view = host.Observe(village, child.id);
        Check(view.parentIds.SequenceEqual(new[] {child.motherId, child.fatherId}) &&
              view.decisionReason == child.decisionReason && view.skillSummary == child.SkillSummary(words), "loaded child");
        var parent = village.Citizen(child.motherId);
        view = host.Observe(village, parent.id);
        Check(view.partnerId == parent.partnerId && view.childIds.Contains(child.id) && view.parentIds.Count == 0 &&
              view.year == 103 && view.season == 1 && view.dayOfYear == 5 && view.daysPerYear == 12 &&
              view.weatherKey == village.weather.kind.ToString() && view.intensity == village.weather.Intensity, "loaded parent");
        view = host.Observe(village, 0);
        Check(view.childIds.Count == 0 && view.partnerId == 0 && view.skillSummary == "" &&
              view.decisionReason == "" && before.SequenceEqual(Save.Encode(village)), "observer reset");
        Console.WriteLine("PASS loaded birth, parents, weather, skills, v1/v2 calendars, no observer mutation");
        var fixture = new World { daysPerYear = 360 };
        fixture.people.AddRange(new[] { new Person { id = 77, dead = true, motherId = 8, cause = "test" },
            new Person { id = 12, yearLength = 360, birth = -1800 }, new Person { id = 8 } });
        fixture.Citizen(77).childIds.Add(12);
        var f = host.Observe(fixture, 77);
        Check(f.decisionReason == "test", "death archive");
        Check(fixture.Citizen(f.parentIds.Single()).id == 8 && fixture.Citizen(f.childIds.Single()).id == 12 &&
              Models.Stage(f.ageYears[12]) == 0 && Models.Stage(68) == 2, "family fixture");
        for (int i = 0; i < 8; i++)
        {
            fixture.minute = i * 90 * 1440;
            f = host.Observe(fixture, 12);
            Check(f.year == 100 + i / 4 && f.season == i % 4 && f.dayOfYear == 1 + (i % 4) * 90 &&
                f.parentIds.Count == 0 && f.childIds.Count == 0, "calendar/reset");
        }
        var storage = new Voxels();
        Models.Stores(storage, 0, 0, 0);
        Check(storage.points.Count == 0, "empty store");
        Models.Stores(storage, 55, 10, 4);
        Check(storage.points.Count > 0, "full store");
        var fallback = new Voxels();
        Models.Building(fallback, new House { kind = (Structure)999 }, 0, 0, 0);
        Check(fallback.points.Count > 0, "fallback");
        Console.WriteLine("PASS family fixture, calendar, stores, fallback");
    }
}
