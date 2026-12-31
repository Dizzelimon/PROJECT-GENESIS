using System;

namespace Genesis.Sound
{
    public enum Channel { Master, Nature, People, Animals, Craft, Danger, UI }
    public enum Trigger { Bed, Environment, Contact, Result, Interface }
    public enum Surface { None, Soil, Timber, Straw, Grass, Stone, Mud, Snow, Shallows, Metal }
    public enum Cue
    {
        Wind, Grass, Leaves, River, Hearth, Bird, Splash, Soil, Board, Mallet, Reap, Sheaf, Unload,
        Needles, DryGrass, RockWind, Sand, Insects, Marsh, Jungle,
        Tundra, Powder, Lake, Surf, Stream, Rapids, Rain,
        RainLeaves, RainWater, RainRoof, RainHeavy, Gust, Mud, Stone,
        Snow, Wade, Cloth, Breath, Bite, Sip, Chat,
        Reaction, Laugh, Play, Workers, Sheep, Deer, Boar,
        Hare, Fox, Hoof, Paw, Graze, Herd, Plough,
        Sow, Crop, Grain, Mill, Dough, Oven, Axe,
        Branch, TreeFall, Pick, Gravel, Saw, Anvil, Bellows,
        Masonry, Section, Winch, Bucket, Door, Shutter, Bridge,
        Market, Cart, Harness,
        Thunder, Gate, Bolt, Formation, Bow, Shield, Armor,
        WallHit, Breach, Echo, Alarm, BrushFire, Blaze, Flood,
        Crack, Collapse, Rockfall, Quench,
        Select, Deselect, Atlas, Page, Setting, Pause, Speed,
        Error, Confirm, LevelCheck,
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
                // No variants until the corresponding isolated takes pass audition.
                case Cue.Needles: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .11f, 0, 1);
                case Cue.DryGrass: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .12f, 0, 1);
                case Cue.RockWind: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .14f, 0, 1);
                case Cue.Sand: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .11f, 0, 1);
                case Cue.Insects: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .09f, 0, 1);
                case Cue.Marsh: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .115f, 0, 1);
                case Cue.Jungle: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .115f, 0, 1);
                case Cue.Tundra: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .09f, 0, 1);
                case Cue.Powder: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .08f, 0, 1);
                case Cue.Lake: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 28, .25f, 0, 2);
                case Cue.Surf: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 55, .3f, 0, 2);
                case Cue.Stream: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 23, .23f, 0, 2);
                case Cue.Rapids: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 42, .31f, 0, 2);
                case Cue.Rain: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .21f, 0, 1);
                case Cue.RainLeaves: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .14f, 0, 1);
                case Cue.RainWater: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .13f, 0, 1);
                case Cue.RainRoof: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 23, .18f, 0, 2);
                case Cue.RainHeavy: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 0, .2f, 0, 1);
                case Cue.Gust: return new SoundRule(Channel.Nature, Trigger.Environment, 0, 0, .2f, 4, 1);
                case Cue.Mud: return new SoundRule(Channel.People, Trigger.Contact, 0, 11, .17f, .16f, 3, Surface.Mud);
                case Cue.Stone: return new SoundRule(Channel.People, Trigger.Contact, 0, 15, .2f, .16f, 4, Surface.Stone);
                case Cue.Snow: return new SoundRule(Channel.People, Trigger.Contact, 0, 10, .16f, .16f, 3, Surface.Snow);
                case Cue.Wade: return new SoundRule(Channel.People, Trigger.Contact, 0, 14, .19f, .16f, 3, Surface.Shallows);
                case Cue.Cloth: return new SoundRule(Channel.People, Trigger.Contact, 0, 7, .11f, .5f, 2);
                case Cue.Breath: return new SoundRule(Channel.People, Trigger.Contact, 0, 5, .08f, 1.8f, 2);
                case Cue.Bite: return new SoundRule(Channel.People, Trigger.Contact, 0, 8, .1f, .8f, 2);
                case Cue.Sip: return new SoundRule(Channel.People, Trigger.Contact, 0, 8, .12f, .9f, 2);
                case Cue.Chat: return new SoundRule(Channel.People, Trigger.Bed, 0, 16, .13f, 0, 2);
                case Cue.Reaction: return new SoundRule(Channel.People, Trigger.Result, 0, 12, .13f, 1.5f, 2);
                case Cue.Laugh: return new SoundRule(Channel.People, Trigger.Result, 0, 19, .18f, 3, 2);
                case Cue.Play: return new SoundRule(Channel.People, Trigger.Bed, 0, 26, .15f, 0, 2);
                case Cue.Workers: return new SoundRule(Channel.Craft, Trigger.Bed, 0, 62, .16f, 0, 2);
                case Cue.Sheep: return new SoundRule(Channel.Animals, Trigger.Result, 0, 32, .22f, 1.2f, 2);
                case Cue.Deer: return new SoundRule(Channel.Animals, Trigger.Result, 0, 46, .25f, 2, 2);
                case Cue.Boar: return new SoundRule(Channel.Animals, Trigger.Result, 0, 33, .22f, 1.6f, 2);
                case Cue.Hare: return new SoundRule(Channel.Animals, Trigger.Result, 0, 12, .12f, 2, 1);
                case Cue.Fox: return new SoundRule(Channel.Animals, Trigger.Result, 0, 45, .21f, 2, 2);
                case Cue.Hoof: return new SoundRule(Channel.Animals, Trigger.Contact, 0, 20, .2f, .18f, 3);
                case Cue.Paw: return new SoundRule(Channel.Animals, Trigger.Contact, 0, 9, .11f, .2f, 2);
                case Cue.Graze: return new SoundRule(Channel.Animals, Trigger.Contact, 0, 9, .09f, .9f, 2);
                case Cue.Herd: return new SoundRule(Channel.Animals, Trigger.Bed, 0, 48, .14f, 0, 2);
                case Cue.Plough: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 20, .19f, .5f, 3, Surface.Soil);
                case Cue.Sow: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 11, .13f, .6f, 2);
                case Cue.Crop: return new SoundRule(Channel.Nature, Trigger.Bed, 0, 20, .12f, 0, 2);
                case Cue.Grain: return new SoundRule(Channel.Craft, Trigger.Result, 0, 16, .17f, .5f, 2);
                case Cue.Mill: return new SoundRule(Channel.Craft, Trigger.Bed, 0, 33, .23f, 0, 2);
                case Cue.Dough: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 10, .12f, .4f, 3);
                case Cue.Oven: return new SoundRule(Channel.Craft, Trigger.Bed, 0, 16, .16f, 0, 2);
                case Cue.Axe: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 38, .33f, .35f, 4, Surface.Timber);
                case Cue.Branch: return new SoundRule(Channel.Craft, Trigger.Result, 0, 24, .23f, 1, 2);
                case Cue.TreeFall: return new SoundRule(Channel.Craft, Trigger.Result, 0, 68, .4f, 1.2f, 2, Surface.Timber);
                case Cue.Pick: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 35, .26f, .38f, 3, Surface.Stone);
                case Cue.Gravel: return new SoundRule(Channel.Craft, Trigger.Result, 0, 19, .18f, .4f, 2, Surface.Stone);
                case Cue.Saw: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 22, .21f, .4f, 2, Surface.Timber);
                case Cue.Anvil: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 34, .29f, .38f, 3, Surface.Metal);
                case Cue.Bellows: return new SoundRule(Channel.Craft, Trigger.Bed, 0, 21, .16f, 0, 2);
                case Cue.Masonry: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 24, .24f, .42f, 3, Surface.Stone);
                case Cue.Section: return new SoundRule(Channel.Craft, Trigger.Result, 0, 34, .24f, .6f, 2);
                case Cue.Winch: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 18, .16f, .8f, 2);
                case Cue.Bucket: return new SoundRule(Channel.Craft, Trigger.Result, 0, 16, .16f, .6f, 2);
                case Cue.Door: return new SoundRule(Channel.Craft, Trigger.Result, 0, 16, .13f, .4f, 2);
                case Cue.Shutter: return new SoundRule(Channel.Craft, Trigger.Result, 0, 15, .12f, .6f, 2);
                case Cue.Bridge: return new SoundRule(Channel.Craft, Trigger.Contact, 0, 16, .16f, .6f, 2);
                case Cue.Market: return new SoundRule(Channel.People, Trigger.Bed, 0, 45, .14f, 0, 1);
                case Cue.Cart: return new SoundRule(Channel.Craft, Trigger.Bed, 0, 30, .22f, 0, 2);
                case Cue.Harness: return new SoundRule(Channel.Animals, Trigger.Contact, 0, 19, .14f, .42f, 2);
                // No variants until the corresponding isolated takes pass audition.
                case Cue.Thunder: return new SoundRule(Channel.Danger, Trigger.Environment, 0, 310, .44f, 1.6f, 2);
                case Cue.Gate: return new SoundRule(Channel.Danger, Trigger.Environment, 0, 41, .3f, .6f, 2);
                case Cue.Bolt: return new SoundRule(Channel.Danger, Trigger.Result, 0, 22, .24f, .45f, 2);
                case Cue.Formation: return new SoundRule(Channel.Danger, Trigger.Bed, 0, 48, .19f, 0, 1);
                case Cue.Bow: return new SoundRule(Channel.Danger, Trigger.Result, 0, 39, .29f, .38f, 3);
                case Cue.Shield: return new SoundRule(Channel.Danger, Trigger.Result, 0, 32, .28f, .32f, 3);
                case Cue.Armor: return new SoundRule(Channel.Danger, Trigger.Contact, 0, 15, .13f, .4f, 3);
                case Cue.WallHit: return new SoundRule(Channel.Danger, Trigger.Result, 0, 48, .33f, .45f, 3);
                case Cue.Breach: return new SoundRule(Channel.Danger, Trigger.Result, 0, 90, .44f, 1, 2);
                case Cue.Echo: return new SoundRule(Channel.Danger, Trigger.Result, 0, 105, .15f, 1, 1);
                case Cue.Alarm: return new SoundRule(Channel.Danger, Trigger.Result, 0, 78, .3f, 2.5f, 1);
                case Cue.BrushFire: return new SoundRule(Channel.Danger, Trigger.Bed, 0, 32, .27f, 0, 2);
                case Cue.Blaze: return new SoundRule(Channel.Danger, Trigger.Bed, 0, 70, .36f, 0, 2);
                case Cue.Flood: return new SoundRule(Channel.Danger, Trigger.Bed, 0, 52, .34f, 0, 2);
                case Cue.Crack: return new SoundRule(Channel.Danger, Trigger.Result, 0, 34, .29f, .5f, 2);
                case Cue.Collapse: return new SoundRule(Channel.Danger, Trigger.Result, 0, 85, .44f, 1, 2);
                case Cue.Rockfall: return new SoundRule(Channel.Danger, Trigger.Result, 0, 66, .38f, .8f, 2);
                case Cue.Quench: return new SoundRule(Channel.Danger, Trigger.Result, 0, 28, .25f, .6f, 2);
                // No variants until the corresponding isolated takes pass audition.
                case Cue.Select: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .11f, .06f, 1);
                case Cue.Deselect: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .09f, .06f, 1);
                case Cue.Atlas: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .12f, .09f, 1);
                case Cue.Page: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .10f, .09f, 1);
                case Cue.Setting: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .09f, .06f, 1);
                case Cue.Pause: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .11f, .09f, 1);
                case Cue.Speed: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .09f, .07f, 1);
                case Cue.Error: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .14f, .16f, 1);
                case Cue.Confirm: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .11f, .12f, 1);
                case Cue.LevelCheck: return new SoundRule(Channel.UI, Trigger.Interface, 0, 0, .21f, .15f, 1);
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
