using Genesis;
using Genesis.Sound;
using System;
using System.IO;
using System.Linq;

static partial class Program
{
    static void MenuChecks()
    {
        var levels=new Levels();
        string dir=Directory.CreateTempSubdirectory("GenesisSound-").FullName;
        string file=Path.Combine(dir,SoundProfile.FileName);
        try
        {
            levels[Channel.Nature]=.71f;
            levels.Night=true;
            Check(SoundProfile.Store(dir,levels),"store");
            levels.Mute=true;
            Check(SoundProfile.Store(dir,levels),"replace");
            var read=new Levels();
            Check(SoundProfile.Load(dir,read) && read.Mute && read.Night && read[Channel.Nature]==.71f,"profile");
            File.WriteAllBytes(file,new byte[] {1,2});
            Check(!SoundProfile.Load(dir,read) && read.Mute,"truncation");
        }
        finally
        {
            File.Delete(file);
            Directory.Delete(dir);
        }

        var meter=new Meter {pending=true};
        var stage=new SoundStage(meter,new Levels());
        var ui=new MenuSound();
        var ear=new Ear(0,0,3,1,0,4,0);
        stage.Begin(ear,.1f);
        Check(ui.Accept(Cue.Page,34) && !ui.Accept(Cue.Page,34) && !ui.Accept(Cue.Bow,35),"one accepted UI command");
        ui.Apply(stage);
        stage.Commit();
        Check(stage.Active==1 && meter.used[0] != meter.used[1],"pause UI");
        stage.Close();
        meter.pending=false;
        float Preview(bool night, bool focused)
        {
            stage.Close();
            stage.levels.Night=night;
            stage.Begin(new Ear(0,0,3,1,0,4,0,0,focused),.1f);
            ui.Test(Channel.Craft);
            ui.Apply(stage);
            stage.Commit();
            return meter.gain;
        }
        float daytime=Preview(false,true);
        Check(daytime>0 && Preview(true,true)<daytime && Preview(false,false)<daytime/4,"night and blur");
        stage.Close();
        meter.pending=true;
        var full=new Ear(0,0,4,1,0,4,1);
        stage.Begin(full,.016f);
        foreach (Cue cue in Enum.GetValues(typeof(Cue)))
        {
            var rule=Catalog.Rule(cue);
            if (cue==Cue.Count || rule.group==Channel.Danger || rule.group==Channel.UI) continue;
            stage.Submit(new SoundEvent(cue,10+(int)cue,default,4,12,rule.material),rule.trigger,true);
        }
        stage.Commit();
        Check(stage.Active==26 && !meter.used.Take(6).Any(x=>x),"physical slots");
        stage.Begin(full,.016f);
        foreach (var cue in new[]{Cue.Bow,Cue.Breach,Cue.WallHit,Cue.Collapse})
            stage.Submit(new SoundEvent(cue,72,default,4,42),Trigger.Result);
        ui.Accept(Cue.Speed,77);
        ui.Accept(Cue.Pause,78);
        ui.Apply(stage);
        stage.Commit();
        Check(stage.Active==32 && meter.used.All(x=>x),"32 slots");
        stage.Close();
        Console.WriteLine("PASS 26 world + 4 danger + 2 UI (meter), profile, level check, night, blur");
    }
}
