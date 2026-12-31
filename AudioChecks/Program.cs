using System;
using System.IO;
using System.Linq;
using Genesis;
using Genesis.Sound;

static partial class Program
{
    static Life Load(World w)
    {
        var words = new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
        var sim = new Life(w, words, new Names(File.ReadAllText("Assets/Resources/Cultures.txt"), words));
        sim.Stories03.Configure(new StoryRules03(File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt")));
        sim.Beliefs04.Configure(File.ReadAllText("Assets/Resources/Beliefs04/Traditions.txt"), sim.Person03);
        return sim;
    }

    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
    }

    static void Route(string path)
    {
        // A test fixture, NOT recorded gameplay. Real terrain and buildings, scripted contacts.
        var sim = Load(Village.Found(7841,40));
        var w = sim.w;
        Cell square = w.Find(Structure.Hearth).at, field = w.Find(Structure.Field).Door, depot = w.Find(Structure.Depot).Door;
        Cell forest = default, bank = default;
        int trees = -1, distance = int.MaxValue;
        for (int x = -56; x <= 56; x++)
            for (int z = -56; z <= 56; z++)
            {
                var point = square.Offset(x,z);
                var tile = sim.atlas.Read(point, sim.edits);
                if (tile.Wet && tile.biome == Habitat.River && !sim.atlas.Read(point.Offset(1,0),sim.edits).Wet &&
                    point.Distance(square) < distance)
                {
                    distance = point.Distance(square);
                    bank = point;
                }
                if (!tile.Tree || tile.cover==Cover.Fir || point.Distance(square)<30 || tile.biome!=Habitat.Grove) continue;
                var origin = new Cell(Atlas.Floor(point.x+2,5)*5,Atlas.Floor(point.z+2,5)*5);
                int weight = 0;
                for (int a=-3; a<=3; a++) for (int b=-3; b<=3; b++)
                    {
                    var sample=sim.atlas.Read(origin.Offset(a*5,b*5),sim.edits);
                    if (sample.Tree && sample.cover!=Cover.Fir) weight+=20-a*a-b*b;
                }
                if (trees < weight) { trees = weight; forest = point; }
            }
        Check(trees>0 && distance<int.MaxValue,"real route anchors");
        var output = new Offline(60);
        var stage = new SoundStage(output, new Levels());
        var scene = new LandscapeSound();
        Console.WriteLine($"fixture seed={w.seed} min={w.minute} forest={forest} bank={bank} field={field} depot={depot} hearth={square}");
        for (int frame = 0; frame < 3600; frame++)
        {
            float t = frame/60f;
            Cell from = t<10 ? forest : t<20 ? bank : t<35 ? field : t<56 ? square : t<58 ? new Cell(545,555) : square;
            Cell to = t<10 ? bank : t<20 ? field : t<35 ? depot : from;
            float u = Math.Clamp(t<10 ? (t-6)/4 : t<20 ? (t-17)/3 : (t-24)/9, 0, 1);
            double x = from.x+.5 + (to.x-from.x)*u, z = from.z+.5 + (to.z-from.z)*u;
            float angle = t<10 ? 0 : t<18 ? (t-10)*.4f : 3.2f;
            float height = t<10 ? 25-20*u : t<45 || t>=56 ? 4 : Math.Min(73,4+(t-45)*12);
            var ear = new Ear(x,z,height,MathF.Cos(angle),MathF.Sin(angle),w.minute,t>=45 && t<55 ? 20 : 1,37);
            if (stage.Begin(ear,1f/60)) scene.Reset(w.seed);
            scene.Read(sim,stage,1f/60,w.Season,w.weather.kind,w.weather.Intensity);
            var p = ear.Center;
            if (t>=20 && t<24 && frame%63==7)
                stage.Submit(new SoundEvent(Cue.Reap,37,field,w.minute,frame,Surface.Straw),Trigger.Contact);
            if (frame==1430) stage.Submit(new SoundEvent(Cue.Sheaf,37,field,w.minute,frame,Surface.Straw),Trigger.Result);
            if (t>=24 && t<33 && frame%26==2)
                stage.Submit(new SoundEvent(t<26 ? Cue.Grass : t<30 ? Cue.Soil : Cue.Board,37,p,w.minute,frame,
                    t<26 ? Surface.Grass : t<30 ? Surface.Soil : Surface.Timber),Trigger.Contact,true);
            if (frame==2010) stage.Submit(new SoundEvent(Cue.Unload,37,depot,w.minute,frame),Trigger.Result);
            if (t>=36 && t<53 && frame%(t<45 ? 54 : 3)==0)
                stage.Submit(new SoundEvent(Cue.Mallet,99,square.Offset(4,3),w.minute,frame,Surface.Timber),Trigger.Contact);
            stage.Commit(w);
            output.Render(800);
        }
        foreach (Cue id in new[] { Cue.Wind, Cue.Grass, Cue.Leaves, Cue.Bird, Cue.River, Cue.Splash, Cue.Soil, Cue.Board, Cue.Reap, Cue.Sheaf, Cue.Unload, Cue.Mallet, Cue.Hearth })
        {
            Console.Write($"{id}={output.plays[(int)id]} ");
            Check(output.plays[(int)id] > 0,id.ToString());
        }
        float peak = output.mix.Max(x=>Math.Abs(x));
        Console.WriteLine($"peak={20*Math.Log10(peak):F1} dBFS voices={stage.Peak} dropped={stage.Dropped} missing={stage.Missing}");
        Check(peak < .89f && stage.Missing == 0,"route");
        output.Write(path);
        stage.Close();
        Check(output.Remove(Cue.Hearth,1),"remove actual in-memory clip");
        stage.Begin(new Ear(square.x,square.z,3,1,0,w.minute,1),.1f);
        stage.Submit(new SoundEvent(Cue.Hearth,1,square,w.minute,0),Trigger.Bed);
        stage.Submit(new SoundEvent(Cue.Unload,2,square,w.minute,1),Trigger.Result);
        stage.Commit(w);
        Check(stage.Missing==1 && stage.Active==1,"missing clip must not silence its neighbour");
        stage.Close();
        Console.WriteLine("PASS one decoded asset removed, neighbouring voice started");
    }
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0]=="bench") { LongRuns(); return; }
        if (args.Length == 2 && args[0]=="route") { Route(args[1]); return; }
        CompletedWork();
        Stress();
        Motion();
        EnvironmentChecks();
        SignalChecks();
        MenuChecks();
        Construction();
        foreach (int seed in new[] {7841,3559}) foreach (int n in new[] {20,40,100}) Replay(seed,n);
        Console.WriteLine("Use route <fresh output.wav> for the offline 60 s reference.");
    }
}
