using System;
using System.IO;
using System.Linq;
using Genesis;
using Genesis.Sound;

static partial class Program
{
    sealed class Meter : ISoundOutput
    {
        public readonly bool[] used = new bool[32];
        public int starts;
        public float pan, gain, filter;
        public bool offline;
        public Cue removed = Cue.Count;
        public int variant;
        public Cue latest;
        readonly Cue[] ids=new Cue[32];
        public bool Has(Cue cue) => Array.IndexOf(ids,cue)>=0 && Enumerable.Range(0,32).Any(i=>used[i] && ids[i]==cue);
        public bool pending;
        public int Variants(Cue cue) => pending ? Math.Max(1,Catalog.Rule(cue).variants) : Catalog.Rule(cue).variants;
        public float Start(int slot, Cue cue, int take, float pitch, float offset)
        {
            if (offline || cue == removed) return 0;
            Check(!used[slot] && Math.Abs(pitch-1)<.01 && take>0 && take<=Variants(cue),"slot or pitch");
            latest = ids[slot] = cue;
            starts++;
            used[slot] = true;
            variant = take;
            return 1f;
        }
        public void Set(int slot, Cell at, float volume, float balance, float cutoff)
        {
            Check(used[slot] && Math.Abs(balance)<=1 && volume>=0 && volume<=1,"gain");
            pan = balance;
            gain = volume;
            filter = cutoff;
        }
        public void Stop(int slot)
        {
            Check(used[slot],"double stop");
            used[slot] = false;
        }
    }

    static void Stress()
    {
        var meter = new Meter();
        var levels = new Levels();
        var stage = new SoundStage(meter,levels);
        var p = new Cell(1,1);
        var ear = new Ear(0,0,3,1,0,100,1,999);
        var step = new SoundEvent(Cue.Soil,999,p,100,18,Surface.Soil);
        var bed = new SoundEvent(Cue.Hearth,200,new Cell(5,0),100,0);
        for (int i=0;i<12;i++)
        {
            stage.Begin(ear,.1f);
            Check(!stage.Submit(step,Trigger.Contact) && !stage.Submit(step,Trigger.Result,true),"stationary / wrong producer");
            Check(!stage.Submit(new SoundEvent(Cue.Unload,1,p,99,5),Trigger.Result),"old result");
            Check(stage.Submit(step,Trigger.Contact,true) && stage.Submit(step,Trigger.Contact,true),"step queued");
            stage.Commit();
            Check(stage.Active==1,"one contact only");
            levels.Mute = true;
            stage.Begin(ear,.1f);
            Check(!stage.Submit(step,Trigger.Contact,true),"muted");
            stage.Commit();
            levels.Mute = false;
            stage.Close(); stage.Close();
            Check(!meter.used.Any(x=>x),"leak");
        }
        meter.removed = Cue.Hearth;
        stage.Begin(ear,.05f);
        stage.Submit(bed,Trigger.Bed); stage.Commit();
        Check(stage.Missing==1 && stage.Active==0,"missing");
        meter.offline = true;
        stage.Begin(ear,.05f);
        stage.Submit(step,Trigger.Contact,true); stage.Commit();
        Check(stage.Missing==2 && stage.Active==0,"no output");
        meter.removed = Cue.Count;
        meter.offline = false;
        stage.Close();
        stage.Begin(ear,.05f);
        for (int i=1;i<=6000;i++)
            stage.Submit(new SoundEvent(Cue.Soil,i,p,100,i,Surface.Soil),Trigger.Contact,true);
        Check(stage.Queued==128,"queue bound");
        stage.Commit();
        Check(stage.Active==4 && stage.Dropped>5800,"copy cap");
        stage.Begin(new Ear(0,0,3,1,0,100,0),.1f);
        Check(!stage.Submit(step,Trigger.Contact,true),"pause");
        stage.Commit();
        Check(stage.Active==0,"pause tail");
        stage.Begin(ear,.1f);
        stage.Submit(bed,Trigger.Bed);
        stage.Commit();
        Check(meter.pan>0,"screen right");
        stage.Begin(new Ear(0,0,3,-1,0,100,1),.1f);
        stage.Submit(bed,Trigger.Bed);
        stage.Commit();
        Check(meter.pan<0 && stage.Active==1,"pan after yaw");
        var w = Village.Found(7841,20);
        w.village041.wall.Add(new Barrier041 {at=new Cell(2,0),gate=true,closed=true});
        w.village041.gateRevision++;
        stage.Begin(ear,.1f); stage.Submit(bed,Trigger.Bed); stage.Commit(w);
        Check(meter.filter<4000,"closed gate");
        w.village041.wall.Last().closed=false;
        w.village041.gateRevision++;
        stage.Begin(ear,.1f); stage.Submit(bed,Trigger.Bed); stage.Commit(w);
        Check(meter.filter>21000,"open gate");
        stage.Begin(ear,.1f);
        stage.Submit(step,Trigger.Contact,true);
        stage.Commit(w,new StreamGrid<LandMesh>());
        Check(stage.Active==0 && stage.Queued==0,"chunk released");
        stage.Begin(ear,.1f);
        stage.Submit(bed,Trigger.Bed); stage.Commit();
        stage.Begin(new Ear(870000000,-780000000,5,0,1,100,1),.1f);
        stage.Commit();
        Check(stage.Active==0,"atlas");
        var beyond = new SoundEvent(Cue.Hearth,4,new Cell(870000000,-780000002),100,0);
        stage.Submit(beyond,Trigger.Bed); stage.Commit();
        Check(meter.pan<0,"large coordinates");
        stage.Close();
        int before = stage.Started;
        for (int i=0;i<100;i++)
        {
            stage.Begin(new Ear(0,0,3,1,0,100+i,20),.01f);
            for (int j=1;j<=30;j++)
                stage.Submit(new SoundEvent(Cue.Mallet,j,p,100+i,i+1,Surface.Timber),Trigger.Contact);
            stage.Commit();
        }
        Check(stage.Started==before+1,"one patch x20");
        stage.Close();
        stage.Begin(ear,.05f); stage.Submit(bed,Trigger.Bed); stage.Commit();
        for (int j=0;j<90;j++) { stage.Begin(ear,.05f); stage.Commit(); }
        Check(stage.Active==0,"stale loop");
        long alloc=GC.GetAllocatedBytesForCurrentThread();
        for (int j=0;j<10000;j++)
        {
            stage.Begin(ear,.016f); stage.Submit(bed,Trigger.Bed); stage.Commit();
        }
        alloc = GC.GetAllocatedBytesForCurrentThread()-alloc;
        stage.Close();
        Check(!meter.used.Any(x=>x),"final release");
        Console.WriteLine($"PASS stress 6000, cap=128, mute/reload, silent output, missing, pause, gates, unload, atlas, x20, hot loop allocations={alloc} B");
    }

    static void Replay(int seed, int n)
    {
        var control=Load(Village.Found(seed,n));
        var active=Load(Village.Found(seed,n));
        var meter=new Meter();
        var stage=new SoundStage(meter,new Levels());
        var scene=new LandscapeSound();
        int total=0;
        foreach (int speed in new[] {1,2,5,0,10,20})
        {
            for (int f=0;f<120;f++)
            {
                for (int k=0;k<speed;k++) { control.AdvanceAge04(); active.AdvanceAge04(); total++; }
                var w=active.w;
                var point=f<60 ? w.center : new Cell(220+f-60, -252);
                var ear=new Ear(point.x,point.z,5,1,0,w.minute,speed);
                if (stage.Begin(ear,.125f)) scene.Reset(seed);
                scene.Read(active,stage,.125f,w.Season,w.weather.kind,w.weather.Intensity);
                stage.Commit(w);
            }
            Check(Save.Encode(control.w).SequenceEqual(Save.Encode(active.w)),"state mismatch "+seed+"/"+speed);
        }
        stage.Close();
        Check(meter.starts>0 && !meter.used.Any(x=>x),"play and release");
        Console.WriteLine($"PASS seed={seed} people={n} ticks={total} six byte-identical checkpoints, starts={meter.starts}");
    }
}
