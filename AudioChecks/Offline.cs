using Genesis;
using Genesis.Sound;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

// Offline reference sink. No Unity, audio device, profile or world file.
sealed class Offline : ISoundOutput
{
    const int Rate = 48000;
    readonly Dictionary<(Cue, int), float[]> clips = new Dictionary<(Cue, int), float[]>();
    readonly Reader[] slots = new Reader[SoundStage.Slots];
    public readonly int[] plays = new int[(int)Cue.Count];
    public readonly float[] mix;
    int position;
    struct Reader
    {
        public float[] data;
        public bool loop;
        public double phase;
        public float speed, volume, pan, alpha, left, right;
    }

    public Offline(int seconds)
    {
        mix = new float[seconds * Rate * 2];
        foreach (var file in Directory.GetFiles("Assets/Audio/Resources/GenesisAudio"))
        {
            if (file.EndsWith(".meta")) continue;
            var parts = Path.GetFileNameWithoutExtension(file).Split('_');
            var start = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false };
            foreach (var arg in new[] { "-v", "error", "-i", file, "-ar", "48000", "-ac", "2", "-f", "f32le", "-" })
                start.ArgumentList.Add(arg);
            using var process = Process.Start(start);
            using var buffer = new MemoryStream();
            process.StandardOutput.BaseStream.CopyTo(buffer);
            process.WaitForExit();
            if (process.ExitCode != 0) throw new Exception(file);
            var samples = new float[buffer.Length / sizeof(float)];
            Buffer.BlockCopy(buffer.GetBuffer(), 0, samples, 0, (int)buffer.Length);
            clips.Add((Enum.Parse<Cue>(parts[0]), int.Parse(parts[1])), samples);
        }
    }

    public bool Remove(Cue cue, int variant) => clips.Remove((cue,variant));
    public int Variants(Cue cue) => Catalog.Rule(cue).variants;
    public float Start(int slot, Cue cue, int variant, float pitch, float offset)
    {
        if (!clips.TryGetValue((cue,variant), out var data)) return 0;
        slots[slot] = new Reader { data = data, phase = offset * (data.Length/2), speed = pitch, loop = Catalog.Rule(cue).Loop };
        plays[(int)cue]++;
        return data.Length / (2f * Rate);
    }
    public void Set(int i, Cell at, float gain, float pan, float cutoff)
    {
        slots[i].volume = gain;
        slots[i].pan = pan;
        slots[i].alpha = 1 - MathF.Exp(-2 * MathF.PI * cutoff / Rate);
    }
    public void Stop(int i) => slots[i] = default;
    public void Render(int frames)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            ref Reader v = ref slots[i];
            if (v.data == null) continue;
            float l = v.volume * Math.Min(1, 1-v.pan), r = v.volume * Math.Min(1, 1+v.pan);
            for (int k = 0; k < frames; k++)
            {
                int n = (int)v.phase * 2;
                if (n >= v.data.Length)
                {
                    if (!v.loop) break;
                    v.phase -= v.data.Length/2;
                    n -= v.data.Length;
                }
                v.left += (v.data[n] - v.left) * v.alpha;
                v.right += (v.data[n+1] - v.right) * v.alpha;
                mix[position + 2*k] += l * v.left;
                mix[position + 2*k+1] += r * v.right;
                v.phase += v.speed;
            }
        }
        position += frames*2;
    }
    public void Write(string file)
    {
        if (File.Exists(file) || !file.EndsWith(".wav")) throw new Exception("Choose a new .wav file outside the repository");
        using var f = new BinaryWriter(new FileStream(file, FileMode.CreateNew));
        f.Write("RIFF".ToCharArray()); f.Write(mix.Length*2+36); f.Write("WAVEfmt ".ToCharArray());
        f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(Rate); f.Write(Rate*4);
        f.Write((short)4); f.Write((short)16); f.Write("data".ToCharArray()); f.Write(mix.Length*2);
        foreach (float x in mix)
        {
            if (!(Math.Abs(x) < 1)) throw new Exception("peak");
            f.Write((short)(x * 32767));
        }
    }
}
