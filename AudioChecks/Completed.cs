using System;
using System.Linq;
using Genesis;
using Genesis.Sound;

static partial class Program
{
    static void CompletedWork()
    {
        var sim=Load(Village.Found(7841,40));
        var control=Load(Save.Decode(Save.Encode(sim.w)));
        var cursor=new WorkSounds041(sim);
        var initial=sim.w.ledger.harvested;
        int harvest=0,loads=0;
        long last=0;
        for(int tick=0;tick<1500;tick++)
        {
            sim.AdvanceAge04();
            control.AdvanceAge04();
            Check(cursor.Begin(sim) && !cursor.Begin(sim),"duplicate work poll");
            Check(!new WorkSounds041(sim).Begin(sim),"catch-up after enabling");
            for(int i=0;i<sim.WorkResultCount041;i++)
            {
                var fact=sim.WorkResultAt041(i);
                Check(fact.minute==sim.w.minute && fact.action>last && fact.actor>0 && fact.amount>0,"invalid work");
                last=fact.action;
                bool audible=WorkSounds041.Result(fact,out var note);
                if(fact.kind==ActionKind.Harvest){harvest+=fact.amount;Check(audible,"sheaf cue");}
                if(fact.kind==ActionKind.Deliver){loads++;Check(audible,"delivery cue");}
            }
            if(tick==749)
            {
                sim=Load(Save.Decode(Save.Encode(sim.w)));
                control=Load(Save.Decode(Save.Encode(control.w)));
                cursor=new WorkSounds041(sim);
                Check(sim.WorkResultCount041==0 && !cursor.Begin(sim),"replayed on restore");
            }
        }
        Check(harvest>0 && loads>0 && harvest==sim.w.ledger.harvested-initial,"work ledger");
        Check(Save.Encode(control.w).SequenceEqual(Save.Encode(sim.w)),"work changed save");
        Console.WriteLine($"PASS 1500 ticks harvest={harvest} deliveries={loads} reload and save equality");
    }
}
