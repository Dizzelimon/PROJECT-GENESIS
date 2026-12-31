using Genesis;
using System;
using System.IO;
using System.Linq;

namespace Genesis
{
    // This missing half of the contract exists only in the isolated test assembly.
    public sealed partial class Life
    {
        public Action<World, Exchange03> Feed03;
        partial void FrontierHour03(Exchange03 exchange) => Feed03?.Invoke(w, exchange);
    }
}

static partial class Program
{
    static readonly Words Russian = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
    static Life Load(World w, Action<World, Exchange03> feed = null)
    {
        var life = new Life(w, Russian, new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), Russian));
        life.Feed03 = feed;
        Configure(life);
        return life;
    }
    static partial void Configure(Life life);
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }
    static void Hours(Life l, int n)
    {
        int end = (l.w.minute / 60 + n) * 60;
        while (l.w.minute < end) l.AdvanceAge03();
    }
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "continue-slot")
        {
            var resumed = Load(Save.Load(args[1]));
            Hours(resumed, 48);
            Save.Write(args[2], resumed.w);
            return;
        }
        var mode = args.FirstOrDefault() ?? "quick";
        if (mode == "quick") Envelope();
        if (mode == "quick" || mode == "winter") Winter(mode == "winter");
        foreach (var version in new[] { 1, 2 })
        {
            string dir = version == 1 ? "Checks" : "StoryChecks";
            var l = Load(Save.Decode(Convert.FromBase64String(File.ReadAllText(dir + "/Fixtures/seed7841-v" + version + ".b64"))));
            Hours(l, 1);
            Check(l.w.daysPerYear == (version == 1 ? 360 : 12) && l.w.story03.voices.Count == 20, "legacy world");
        }
        Console.WriteLine("PASS original v1 and v2 fixtures");
        More(mode);
    }
    static partial void More(string mode);
}
