using Genesis;
using Genesis.Sound;
using System;
using System.Diagnostics;
using System.Linq;

static partial class Program
{
    // Fixed virtual cadence, no rendering or decoding. Do not compare these numbers with player frame time.
    static byte[] Bench(int speed, bool audio)
    {
        const int frames=60*600;
        var sim=Load(Village.Found(7841,100));
        var world=sim.w;
        var meter=new Meter();
        var stage=new SoundStage(meter,new Levels());
        var scene=new LandscapeSound();
        var signals=new WorldSignals();
        var whole=new long[frames];
        var sound=new long[frames];
        int ticks=0;
        long allocated=0;
        for (int i=0; i<frames; i++)
        {
            long start=Stopwatch.GetTimestamp();
            int goal=(i+1)*8*speed/60;
            while (ticks<goal) { sim.AdvanceAge04(); ticks++; }
            double a=i*(Math.PI/1800);
            var ear=new Ear(world.center.x+24+24*Math.Cos(a),world.center.z+14*Math.Sin(a),
                5+(float)(19*(1+Math.Sin(a))),(float)Math.Cos(a),(float)Math.Sin(a),world.minute,speed);
            long begin=Stopwatch.GetTimestamp();
            if (audio)
            {
                long before=GC.GetAllocatedBytesForCurrentThread();
                if (stage.Begin(ear,1f/60)) { scene.Reset(world.seed); signals.Reset(); }
                scene.Read(sim,stage,1f/60,world.Season,world.weather.kind,world.weather.Intensity);
                signals.Read(world,stage,1f/60);
                stage.Commit(world);
                allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
            }
            long stop=Stopwatch.GetTimestamp();
            whole[i]=stop-start;
            sound[i]=stop-begin;
        }
        stage.Close();
        string Stats(long[] samples)
        {
            Array.Sort(samples);
            double At(int q) => samples[frames*q/100]*1e6/Stopwatch.Frequency;
            return FormattableString.Invariant($"{At(50):F2}/{At(95):F2}/{At(99):F2}");
        }
        Check(!meter.used.Any(x=>x),"benchmark release");
        Console.WriteLine($"x{speed} audio={audio} ticks={ticks} whole-us={Stats(whole)} stage-us={Stats(sound)} allocations={allocated} peak={stage.Peak} started={stage.Started} dropped={stage.Dropped} missing={stage.Missing}");
        return Save.Encode(world);
    }

    static void LongRuns()
    {
        foreach (int speed in new[] {1,20})
            Check(Bench(speed,false).SequenceEqual(Bench(speed,true)),"long save");
        Console.WriteLine("PASS 600 s virtual at x1 and 600 s virtual at x20, 100 original residents, identical saves");
    }
}
