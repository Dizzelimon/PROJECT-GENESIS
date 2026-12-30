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
                  frame.partnerId == 0 && frame.weatherKey == "Clear" && frame.childIds.Count == 0, "legacy frame");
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
                    if (farmer != null) harvest = w.minute;
                }
                else if (farmer.food > 0 && farmer.goal == ActionKind.Deliver)
                {
                    if (farmer.path.Count > 0 && cargo == 0) cargo = w.minute;
                    if (farmer.at.Equals(w.Find(Structure.Depot).Door)) arrived = w.minute;
                    Check(Models.Cargo(farmer) == Part.Bundle, "cargo");
                }
                else if (arrived > 0 && farmer.food == 0) break;
            }
            Check(arrived > cargo && cargo > harvest && farmer.food == 0, "delivery");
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
        var fixture = new World();
        fixture.people.AddRange(new[] { new Person { id = 77, dead = true }, new Person { id = 12 }, new Person { id = 8 } });
        var f = host.Observe(fixture, 77);
        f.parentIds.Add(8);
        f.childIds.Add(12);
        f.ageYears[12] = 5;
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
