using UnityEngine;
using Genesis.Sound;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        WorldAudio sound041;
        WorkSounds041 workSounds041;
        Levels levels041;
        bool audioPage041;
        string notice041="";
        void CloseSound041()
        {
            if(population!=null)population.sound041=null;
            sound041?.Dispose();
            sound041=null;workSounds041=null;
        }
        Levels Mixer041()
        {
            if(levels041==null)
            {
                levels041=new Levels();
                if(!smoking)SoundProfile.Load(Application.persistentDataPath,levels041);
            }
            return levels041;
        }
        void ApplySound041()
        {
            if(sound041==null)return;
            var src=Mixer041();var dst=sound041.Settings;
            for(int i=0;i<=(int)Channel.UI;i++)dst[(Channel)i]=src[(Channel)i];
            if(src.Mute&&!dst.Mute)sound041.Relocate();
            dst.Mute=src.Mute;dst.Night=src.Night;dst.DuckOnBlur=src.DuckOnBlur;
        }

        void OpenSound041()
        {
            CloseSound041();
#if GENESIS_AUDIO
            if(smoking && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-genesisAudioCheck")<0)return;
            sound041=new WorldAudio();
            ApplySound041();
            if(!(view==null ? sound041.OpenMenu(backdrop) : sound041.Open(view,allowFirstListener:true)))
            {
                CloseSound041();
                notice041="Вывод звука недоступен";
                return;
            }
            if(sim!=null)
            {
                workSounds041=new WorkSounds041(sim);
                population.sound041=sound041;
            }
#endif
        }
        void SubmitWork041()
        {
            if(workSounds041==null || !workSounds041.Begin(sim) || menu || paused)return;
            for(int i=0;i<sim.WorkResultCount041;i++)
                if(WorkSounds041.Result(sim.WorkResultAt041(i),out var note))sound041.Result(note);
        }
        void AudioSettings041(float x,float y,float width)
        {
            var levels=Mixer041();
            Text(x,y,width-160,35,"Звук",header,Art03Chrome.BrassBright);
            if(Tap(x+width-159,y,159,35,levels.Mute?"Включить":"Выключить",!levels.Mute))
            {
                levels.Mute=!levels.Mute;notice041="";
                if(!levels.Mute && sound041?.Running!=true)OpenSound041();
            }
            Art03Chrome.DrawDivider(x,y+45,width);
            for(int i=0;i<=(int)Channel.UI;i++)
            {
                var channel=(Channel)i;
                float top=y+54+i*46;
                Text(x,top,width-96,21,Levels.Label(channel),small,Light);
                Text(x+width-103,top,48,21,Mathf.RoundToInt(levels[channel]*100)+"%",small,Gold);
                levels[channel]=GUI.HorizontalSlider(new Rect(x,top+23,width-68,18),levels[channel],0,1);
                if(Tap(x+width-54,top+5,54,30,"Тест"))
                {
                    if(levels.Mute)notice041="Звук выключен";
                    else if(levels[Channel.Master]==0 || levels[channel]==0)notice041="Увеличьте громкость выше нуля";
                    else
                    {
                        if(sound041?.Running!=true)OpenSound041();
                        if(sound041?.Running==true){sound041.Test(channel);notice041="";}
                    }
                }
            }
            float half=(width-8)*.5f;
            if(Tap(x,y+382,half,31,"Сбросить"))
            {
                levels=levels041=new Levels();
                notice041="";
                if(sound041?.Running!=true)OpenSound041();
            }
            if(Tap(x+half+8,y+382,half,31,"Ночной режим",levels.Night))levels.Night=!levels.Night;
            if(Tap(x,y+421,width,30,"Приглушать в фоне",levels.DuckOnBlur))levels.DuckOnBlur=!levels.DuckOnBlur;
            ApplySound041();
            Text(x,y+454,width,36,notice041!=""?notice041:levels.Mute?"Звук выключен":
                sound041?.Running==true?"Звук включён":"Вывод звука недоступен",small,Mint);
            if(Tap(x,y+494,half,39,"Назад")){audioPage041=false;notice041="";}
            if(Tap(x+half+8,y+494,half,39,"Сохранить"))
            {
                notice041=SoundProfile.Store(smoking?folder:Application.persistentDataPath,levels)?
                    "Уровни сохранены":"Не удалось записать уровни";
            }
        }
    }
}
