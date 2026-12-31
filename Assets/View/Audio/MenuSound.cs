using System;
using System.IO;

namespace Genesis.Sound
{
    // Commands accepted by the UI can arrive between End and Begin. Never hold a GUI event.
    public sealed class MenuSound
    {
        readonly Cue[] cues = new Cue[8];
        readonly long[] ids = new long[8];
        int count;
        Channel? test;

        public bool Accept(Cue action, long acceptedId)
        {
            if (count==ids.Length || acceptedId==0 || action==Cue.LevelCheck ||
                Catalog.Rule(action).trigger!=Trigger.Interface) return false;
            for (int i=0; i<count; i++)
                if (ids[i]==acceptedId) return false;
            cues[count]=action;
            ids[count++]=acceptedId;
            return true;
        }

        public void Test(Channel group)
        {
            if ((uint)group<=(uint)Channel.UI) test=group;
        }

        public void Apply(SoundStage stage)
        {
            for (int i=0; i<count; i++)
                stage.Submit(new SoundEvent(cues[i],-40,default,stage.Listener.minute,ids[i]),Trigger.Interface);
            if (test.HasValue) stage.Preview(test.Value);
            Clear();
        }

        public void Clear()
        {
            count=0;
            test=null;
        }
    }

    // Only the explicit Apply/Load commands touch a separate profile file. Nothing uses Save or PlayerPrefs.
    public static class SoundProfile
    {
        const int Version = 1;
        public const string FileName = "genesis-audio-v1.bin";

        public static bool Store(string profileDirectory, Levels levels)
        {
            string target=Path.Combine(profileDirectory,FileName);
            string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using (var file=new BinaryWriter(new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)))
                {
                    file.Write(Version);
                    for (int i=0; i<= (int)Channel.UI; i++) file.Write(levels[(Channel)i]);
                    file.Write(levels.Mute);
                    file.Write(levels.Night);
                    file.Write(levels.DuckOnBlur);
                }
                if (File.Exists(target)) File.Replace(temp,target,null);
                else File.Move(temp,target);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static bool Load(string profileDirectory, Levels levels)
        {
            try
            {
                using var file=new BinaryReader(File.OpenRead(Path.Combine(profileDirectory,FileName)));
                if (file.BaseStream.Length!=35 || file.ReadInt32()!=Version) return false;
                var copy=new Levels();
                for (int i=0; i<=(int)Channel.UI; i++)
                {
                    float gain=file.ReadSingle();
                    if (!(gain>=0 && gain<=1)) return false;
                    copy[(Channel)i]=gain;
                }
                byte mute=file.ReadByte(), night=file.ReadByte(), blur=file.ReadByte();
                if (mute>1 || night>1 || blur>1) return false;
                for (int i=0; i<=(int)Channel.UI; i++) levels[(Channel)i]=copy[(Channel)i];
                levels.Mute=mute==1;
                levels.Night=night==1;
                levels.DuckOnBlur=blur==1;
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
