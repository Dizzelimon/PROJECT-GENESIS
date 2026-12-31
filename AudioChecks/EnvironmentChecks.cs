using Genesis;
using Genesis.Sound;
using System;
using System.Linq;

static partial class Program
{
    static void EnvironmentChecks()
    {
        foreach (Habitat h in Enum.GetValues(typeof(Habitat)))
            for (int season=0; season<4; season++)
            {
                LandscapeSound.Profile(h,season,out Cue accent,out float wind);
                Check(wind>0 && wind<=1 && (accent==Cue.Count || Catalog.Rule(accent).Loop),"habitat");
            }
        var sim=Load(Village.Found(7841,40));
        var w=sim.w;
        var meter=new Meter { pending=true };
        var stage=new SoundStage(meter,new Levels());
        var scene=new LandscapeSound();
        var ear=new Ear(w.center.x,w.center.z,5,1,0,w.minute,1);
        var resident=w.people[0];
        var mill=new House { id=6000, kind=Structure.MillHouse, at=w.center.Offset(2,1) };
        w.houses.Add(mill);
        resident.goal=ActionKind.Mill;
        resident.target=resident.at=mill.Door;
        resident.path.Clear();
        resident.remaining=10;

        void Read(WeatherKind kind, int season, float intensity)
        {
            if (stage.Begin(ear,.21f)) scene.Reset(7841);
            scene.Read(sim,stage,.21f,season,kind,intensity);
            stage.Commit(w);
        }
        Read(WeatherKind.Rain,1,.9f);
        Check(meter.Has(Cue.Mill) && meter.Has(Cue.RainRoof) && meter.Has(Cue.RainHeavy),"mill and roof");
        resident.remaining=0;
        for (int i=0;i<8;i++) Read(WeatherKind.Fog,3,0);
        Check(!meter.Has(Cue.Mill) && !meter.Has(Cue.RainRoof) && !meter.Has(Cue.Rain) &&
              !meter.Has(Cue.RainHeavy) && !meter.Has(Cue.Bird),"no workers, preview, birds or rain");
        stage.Close();
        meter.pending=false;
        Read(WeatherKind.Rain,1,.9f);
        Check(!meter.Has(Cue.Rain) && meter.Has(Cue.Hearth) && meter.Has(Cue.Wind),"only real assets");
        stage.Close();
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<500;i++) Read(WeatherKind.Rain,1,.9f);
        bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Console.WriteLine($"PASS 16 biomes × 4 seasons, rain, roof, mill stop, unavailable cues, landscape allocations={bytes} B");
    }
}
