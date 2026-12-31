using System;

namespace Genesis.Sound
{
    public enum Channel { Master, Nature, People, Animals, Craft, Danger, UI }
    public enum Trigger { Bed, Environment, Contact, Result, Interface }
    public enum Surface { None, Soil, Timber, Straw, Grass, Stone, Mud, Snow, Shallows, Metal }
    public enum Cue
    {
        Wind, Grass, Leaves, River, Hearth, Bird, Splash, Soil, Board, Mallet, Reap, Sheaf, Unload,
        Count
    }

    public readonly struct SoundEvent
    {
        public readonly Cue cue;
        public readonly long source, action;
        public readonly Cell at;
        public readonly int minute;
        public readonly Surface material;
        public readonly float power;
        public SoundEvent(Cue cue, long source, Cell at, int minute, long action, Surface material = Surface.None, float power = 1)
        {
            this.cue = cue;
            this.source = source;
            this.at = at;
            this.minute = minute;
            this.action = action;
            this.material = material;
            this.power = power;
        }
    }

    public readonly struct SoundRule
    {
        public readonly Channel group;
        public readonly Trigger trigger;
        public readonly Surface material;
        public readonly int variants, limit;
        public readonly float range, gain, gap;
        public bool Loop => trigger == Trigger.Bed;
        public bool Spatial => range > 0;
        public SoundRule(Channel group, Trigger trigger, int variants, float range, float gain, float gap, int limit,
                         Surface material = Surface.None)
        {
            this.group = group;
            this.trigger = trigger;
            this.variants = variants;
            this.range = range;
            this.gain = gain;
            this.gap = gap;
            this.limit = limit;
            this.material = material;
        }
    }

    public static class Catalog
    {
        // Paths are resolved once when the bank opens. Range in world cells, gap in real seconds.
        public static SoundRule Rule(Cue id)
        {
            switch (id)
            {
                case Cue.Wind: return new SoundRule(Channel.Nature, Trigger.Bed, 1, 0, .185f, 0, 1);
                case Cue.Grass: return new SoundRule(Channel.People, Trigger.Contact, 5, 12, .195f, .16f, 4, Surface.Grass);
                case Cue.Leaves: return new SoundRule(Channel.Nature, Trigger.Bed, 1, 0, .118f, 0, 1);
                case Cue.River: return new SoundRule(Channel.Nature, Trigger.Bed, 1, 38, .32f, 0, 2);
                case Cue.Hearth: return new SoundRule(Channel.Craft, Trigger.Bed, 1, 19, .45f, 0, 2);
                case Cue.Bird: return new SoundRule(Channel.Nature, Trigger.Environment, 3, 57, .15f, 2.4f, 2);
                case Cue.Splash: return new SoundRule(Channel.Nature, Trigger.Environment, 2, 14, .18f, 3, 1);
                case Cue.Soil: return new SoundRule(Channel.People, Trigger.Contact, 8, 12, .23f, .16f, 4, Surface.Soil);
                case Cue.Board: return new SoundRule(Channel.People, Trigger.Contact, 7, 14, .19f, .16f, 4, Surface.Timber);
                case Cue.Mallet: return new SoundRule(Channel.Craft, Trigger.Contact, 6, 33, .36f, .32f, 4, Surface.Timber);
                case Cue.Reap: return new SoundRule(Channel.Craft, Trigger.Contact, 5, 19, .235f, .36f, 3, Surface.Straw);
                case Cue.Sheaf: return new SoundRule(Channel.Craft, Trigger.Result, 3, 14, .18f, .45f, 2, Surface.Straw);
                case Cue.Unload: return new SoundRule(Channel.Craft, Trigger.Result, 2, 18, .38f, .38f, 2);
                default: return default;
            }
        }
    }

    public sealed class Levels
    {
        readonly float[] gain = { .8f, .84f, .85f, .8f, .86f, .92f, .7f };
        public bool Mute, Night, DuckOnBlur = true;
        public float this[Channel channel]
        {
            get => gain[(int)channel];
            set => gain[(int)channel] = float.IsNaN(value) ? 0 : Math.Max(0, Math.Min(1, value));
        }
        public static string Label(Channel channel)
        {
            switch (channel)
            {
                case Channel.Master: return "Общая громкость";
                case Channel.Nature: return "Природа и погода";
                case Channel.People: return "Жители";
                case Channel.Animals: return "Животные";
                case Channel.Craft: return "Ремёсла и строительство";
                case Channel.Danger: return "Опасности";
                default: return "Интерфейс";
            }
        }
    }
}
