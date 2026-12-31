using Genesis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

partial class Program
{
    static void Explore()
    {
        var c = new Lens { follow=123, zoom=4, yaw=90 };
        Check(!Flight04.Move(c,0,0,.1,true,false) && c.follow==123,"idle follow");
        Check(Flight04.Move(c,0,1,.1,false,false) && Math.Abs(c.x-1.8)<.001 && Math.Abs(c.z)<.001 && c.follow==0,"break follow");
        c.yaw=0;
        for (int i=0;i<600;i++) Flight04.Move(c,-1,1,1.0/60,true,false);
        Check(c.z>678 && c.z<680 && c.x< -675,"diagonal boost");
        c.follow=41;
        Check(Flight04.Pan(c,2,0) && c.follow==0,"mouse pan unlock");
        foreach (int seed in new[]{7841,3559,-313,-721,2027})
        {
            var l = Start(seed,28);
            var w = l.w;
            var terrain = l.atlas;
            byte[] baseline = Save.Encode(w);
            var watch = Stopwatch.StartNew();
            var sheet = Task.Run(() => new Survey04(terrain,w.center,8)).GetAwaiter().GetResult();
            long ms = watch.ElapsedMilliseconds;
            var repeat = new Survey04(terrain,w.center,8);
            Check(repeat.pixels.SequenceEqual(sheet.pixels) && repeat.places.SequenceEqual(sheet.places),"survey deterministic");
            Check(sheet.FromPointer(0,0).Equals(sheet.At(0,223)) && sheet.FromPointer(.99999,.99999).Equals(sheet.At(223,0)),"pointer");
            var zoom = new Survey04(terrain,sheet.Recenter(.23,.77,4),4);
            Check(zoom.FromPointer(.23,.77).Equals(sheet.FromPointer(.23,.77)),"zoom anchor");
            Check(baseline.SequenceEqual(Save.Encode(w)),"map changed save");
            int count=0;
            foreach (Habitat h in Enum.GetValues(typeof(Habitat)))
            {
                if (!(sheet.places[(int)h] is Cell target)) continue;
                count++;
                Check(terrain.Read(target).biome==h,"wrong biome "+h);
                Flight04.Jump(w,target,42);
                Check(Flight04.Position(w.camera).Equals(target),"inaccurate jump");
                Check(Flight04.Back(w) && Flight04.Position(w.camera).Equals(w.center),"return");
            }
            Console.WriteLine($"PASS seed {seed} survey {ms} ms, destinations {count}/16, missing "+string.Join(",",Enum.GetValues(typeof(Habitat)).Cast<Habitat>().Where(h=>!sheet.places[(int)h].HasValue)));
            Check(count>=12 && sheet.places[(int)Habitat.Ocean].HasValue,"insufficient destinations");
        }
        var remote = new Cell(-899999995,899999995);
        var far = new Survey04(new Atlas(7841),remote,64);
        Check(far.At(0,0).x >= -Flight04.Limit && far.At(223,223).z < Flight04.Limit,"world edge");
        try { new Survey04(new Atlas(7841),remote,8,new CancellationToken(true)); throw new Exception("cancel"); }
        catch (OperationCanceledException) { }
        Expedition();
    }

    static void Expedition()
    {
        var rules = new StoryRules03(File.ReadAllText("Assets/Resources/Stories03/Chronicles.txt"));
        string customs = File.ReadAllText("Assets/Resources/Beliefs04/Traditions.txt");
        Life Attach(World w)
        {
            var life = new Life(w,text,names);
            life.Stories03.Configure(rules);
            life.Beliefs04.Configure(customs);
            return life;
        }
        var actual = Attach(Village.Found(7841,28));
        for (int i=0;i<1440;i++) actual.AdvanceAge04();
        var control = Attach(Save.Decode(Save.Encode(actual.w)));
        var grid = new StreamGrid<LandMesh>();
        var loaded = new HashSet<Cell>();
        var timeout = Stopwatch.StartNew();
        void Load()
        {
            var center = Atlas.Chunk(Flight04.Position(actual.w.camera));
            var map = actual.atlas;
            var edits = new Dictionary<Cell,Edit>(actual.edits);
            do
            {
                grid.Pump(center,3,(id,lod)=>()=>new LandMesh(new Patch(map,id,edits),lod),
                    (id,m)=>{ Check(m.ground.points.Count>0,"empty"); loaded.Add(id); },id=>loaded.Remove(id));
                Check(grid.Running<=4 && loaded.Count<=49 && timeout.Elapsed.TotalSeconds<90,"stream overflow");
                Thread.Yield();
            } while (grid.Count<49 || grid.Running!=0);
            Check(loaded.Contains(center),"missing focus chunk");
        }
        Load();
        var home = actual.w.center;
        var town = Atlas.Chunk(home);
        var far = new Cell(-2600478,8800060);
        Flight04.Jump(actual.w,far,42);
        Load();
        Check(!loaded.Contains(town),"village still loaded");
        for (int i=0;i<2880;i++) { actual.AdvanceAge04(); control.AdvanceAge04(); }
        actual = Attach(Save.Decode(Save.Encode(actual.w)));
        Check(Flight04.Position(actual.w.camera).Equals(far) && Flight04.Back(actual.w),"resume abroad");
        Load();
        Check(loaded.Contains(town) && !loaded.Contains(Atlas.Chunk(far)),"return loading");
        actual.w.returnPoint04=null;
        Check(Save.Encode(actual.w).SequenceEqual(Save.Encode(control.w)),"observer changed simulation");
        Check(actual.w.beliefs04.profiles.Count>0 && actual.w.story03.lastHour>0,"inactive 0.4");
        Console.WriteLine($"PASS home {home} -> {far} -> home, 48 h away, slot roundtrip, simulated world byte-identical");
    }
}
