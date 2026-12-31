using Genesis;
using Genesis.Sound;
using System;
using System.Linq;

static partial class Program
{
    static void Motion()
    {
        var meter = new Meter();
        var stage = new SoundStage(meter,new Levels());
        var poses = new PoseContacts();
        void Pose(int x, double sub, float phase, bool walking=true, ActionKind goal=ActionKind.Deliver,
                  Surface material=Surface.Soil, int speed=1)
        {
            var ear=new Ear(x,1,3,1,0,500,speed);
            poses.Begin(stage.Begin(ear,.1f));
            poses.Observe(stage,11,x+sub,1,walking,true,goal,phase,phase,material);
            stage.Commit();
        }
        Pose(239,.7,1);
        Pose(239,.7,2);
        Check(meter.starts==0,"feet waving in place");
        Pose(240,.9,4);
        Pose(241,.1,5);
        Check(meter.starts==1,"walking across 240");
        Pose(241,.1,6,false,ActionKind.Build,Surface.Timber);
        Pose(241,.1,10.8f,false,ActionKind.Build,Surface.Timber);
        Pose(241,.1,11.1f,false,ActionKind.Build,Surface.Timber);
        Check(meter.starts==2,"work crossing");
        Pose(241,.1,13.8f,false,ActionKind.Harvest,Surface.Straw);
        Pose(241,.1,14.4f,false,ActionKind.Harvest,Surface.Straw);
        Check(meter.starts==3,"harvest crossing");
        Pose(241,.1,20.55f,false,ActionKind.Harvest,Surface.Straw,0);
        Pose(241,.1,21f,false,ActionKind.Harvest,Surface.Straw);
        Pose(901,.1,27.8f,false,ActionKind.Harvest,Surface.Straw);
        Check(meter.starts==3,"no stale contact");
        stage.Close();
        Console.WriteLine("PASS stationary, origin crossing, work and harvest, pause, map jump");
    }

    static void Construction()
    {
        var life=Load(Village.Found(7841,40));
        int left=1440*8;
        while (--left>0 && !life.w.people.Any(p=>p.goal==ActionKind.Build && p.remaining>0 && p.path.Count==0))
            life.AdvanceAge04();
        Check(left>0,"active build");
        byte[] checkpoint=Save.Encode(life.w);
        var meter=new Meter();
        var stage=new SoundStage(meter,new Levels());
        var scene=new LandscapeSound();
        for (int i=0;i<5;i++)
        {
            var sim=Load(Save.Decode(checkpoint));
            var w=sim.w;
            var person=w.people.First(p=>p.goal==ActionKind.Build && p.remaining>0 && p.path.Count==0);
            stage.Close();
            var ear=new Ear(person.at.x,person.at.z,4,1,0,w.minute,1);
            if (stage.Begin(ear,.1f)) scene.Reset(w.seed);
            scene.Read(sim,stage,.1f,w.Season,w.weather.kind,w.weather.Intensity);
            stage.Commit(w);
            Check(stage.Queued==0 && stage.Active>0 && meter.used.Count(x=>x)==stage.Active,"restored loops");
            Check(!stage.Submit(new SoundEvent(Cue.Unload,person.id,person.at,w.minute-1,638),Trigger.Result),"late delivery");
            stage.Close();
            Check(!meter.used.Any(x=>x),"reopen");
        }
        Console.WriteLine($"PASS 5 construction reopens at minute {life.w.minute}, no historical results");
    }
}
