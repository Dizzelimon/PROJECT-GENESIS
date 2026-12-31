using Genesis;
using Genesis.Sound;
using System;

static partial class Program
{
    static void SignalChecks()
    {
        var meter=new Meter { pending=true };
        var stage=new SoundStage(meter,new Levels());
        var signals=new WorldSignals();
        var w=Village.Found(7841,40);
        var p=w.center;
        var gate=new Barrier041 {at=p.Offset(2,1),gate=true};
        w.village041.wall.Add(gate);
        var fire=new Threat04 {id=31,at=p,kind="fire",strength=800};
        w.nature04.hazards.Add(fire);
        var ground=new Ground04 { at=p,burn=15 };
        w.nature04.land.Add(ground);
        void Begin(float dt)
        {
            var ear=new Ear(p.x+.5,p.z+.5,4,1,0,w.minute,1);
            if (stage.Begin(ear,dt)) signals.Reset();
            signals.Read(w,stage,dt);
            stage.Commit(w);
        }
        Begin(.25f);
        Check(stage.Active==0,"no historical gate or warning");
        gate.closed=true;
        w.village041.gateRevision++;
        fire.phase="active";
        Begin(.25f);
        Check(meter.Has(Cue.Gate) && meter.Has(Cue.Blaze),"front and gate");
        fire.phase="recovery";
        for (int i=0;i<9;i++) Begin(.2f);
        Check(stage.Active==0,"fire stopped");
        fire.kind="flood";
        fire.phase="active";
        Begin(.25f);
        Check(stage.Active==0,"dry flood");
        ground.water=1;
        Begin(.25f);
        Check(meter.Has(Cue.Flood),"wet flood");
        stage.Close();
        Begin(.1f);
        Check(!meter.Has(Cue.Gate) && meter.Has(Cue.Flood),"load during flood");
        fire.phase="safe";
        var flash=new SoundEvent(Cue.Thunder,88,p.Offset(172,0),w.minute,73);
        Check(signals.Flash(stage,flash) && !signals.Flash(stage,flash),"flash once");
        Begin(.4f);
        Check(!meter.Has(Cue.Thunder),"delay");
        Begin(.12f);
        Check(meter.Has(Cue.Thunder),"audible thunder");
        Check(!stage.Submit(new SoundEvent(Cue.Bow,2,p.Offset(1000,1000),w.minute,4),Trigger.Result),"remote war");
        stage.Close();
        Begin(.1f);
        Check(signals.Flash(stage,flash),"new lightning");
        stage.Close();
        Begin(1);
        Check(stage.Active==0,"no old thunder");
        Console.WriteLine("PASS signals (meter only) gate, fire, flood, lightning delay, atlas, distant battle");
    }
}
