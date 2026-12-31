using System;

namespace Genesis.Sound
{
    public readonly struct Ear
    {
        public readonly double x, z;
        public readonly float rightX, rightZ, height;
        public readonly int minute, speed, selected;
        public readonly bool focused;
        public Ear(double x, double z, float height, float rightX, float rightZ,
                   int minute, int speed, int selected = 0, bool focused = true)
        {
            this.x = x;
            this.z = z;
            this.height = Math.Max(0, height);
            this.rightX = rightX;
            this.rightZ = rightZ;
            this.minute = minute;
            this.speed = speed;
            this.selected = selected;
            this.focused = focused;
        }
        public Cell Center => new Cell((int)Math.Floor(x), (int)Math.Floor(z));
        public float Distance(Cell at)
        {
            double a = at.x + .5 - x, b = at.z + .5 - z;
            return (float)Math.Sqrt(a*a + b*b);
        }
    }

    // Main-thread sink. No engine references or game object handles in the scheduler.
    public interface ISoundOutput
    {
        int Variants(Cue cue);
        float Start(int slot, Cue cue, int variant, float pitch, float offset);
        void Set(int slot, Cell at, float gain, float pan, float cutoff);
        void Stop(int slot);
    }

    public sealed class SoundStage
    {
        public const int Slots = 32, Capacity = 128;
        const int UiEnd = 2, DangerEnd = 6;
        struct Voice
        {
            public bool active, blocked;
            public Channel? preview;
            public SoundEvent note;
            public float remaining, gain, filter, lease, level, pan;
        }
        struct History
        {
            public long source, action;
            public Cue cue;
            public Cell area;
            public double time;
        }
        readonly Voice[] voices = new Voice[Slots];
        readonly SoundEvent[] pending = new SoundEvent[Capacity];
        readonly History[] recent = new History[256];
        readonly int[] last = new int[(int)Cue.Count];
        readonly ISoundOutput output;
        public readonly Levels levels;
        int count, written, probe, revision = -1;
        float dt, untilProbe, headroom = 1;
        double now;
        Ear ear;
        uint rng;
        bool open;
        public int Dropped { get; private set; }
        public int Started { get; private set; }
        public int Missing { get; private set; }
        public int Queued => count;
        public int Active { get; private set; }
        public int Peak { get; private set; }
        public Ear Listener => ear;

        public SoundStage(ISoundOutput output, Levels levels, uint seed = 93751)
        {
            this.output = output;
            this.levels = levels;
            rng = seed | 1;
        }

        public void Close()
        {
            for (int i = 0; i < Slots; i++)
                Stop(i);
            count = written = probe = 0;
            headroom = 1;
            untilProbe = 0;
            open = false;
            Array.Clear(recent, 0, recent.Length);
        }

        void Stop(int i)
        {
            if (!voices[i].active) return;
            voices[i] = default;
            Active--;
            output.Stop(i);
        }

        // True invalidates the environment sampling cache, including on load and map jumps.
        public bool Begin(Ear listener, float realSeconds)
        {
            bool reset = !open || listener.minute < ear.minute || listener.Distance(ear.Center) > 48;
            if (reset) Close();
            count = 0;
            ear = listener;
            dt = Math.Max(0, Math.Min(realSeconds, 1));
            now += Math.Max(0, realSeconds);
            open = true;
            if (levels.Mute)
            {
                Close();
                return true;
            }
            for (int i = 0; i < Slots; i++)
            {
                ref Voice v = ref voices[i];
                if (!v.active) continue;
                v.lease -= dt;
                if (!Catalog.Rule(v.note.cue).Loop && (v.remaining -= realSeconds) <= 0) Stop(i);
            }
            return reset;
        }

        public bool Submit(in SoundEvent e, Trigger via, bool advanced = false)
        {
            SoundRule rule = Catalog.Rule(e.cue);
            if (!open || levels.Mute || (uint)e.cue >= (uint)Cue.Count || e.cue==Cue.LevelCheck || output.Variants(e.cue) == 0 || rule.trigger != via ||
                e.minute != ear.minute || !(e.power > 0) || e.power > 1 ||
                (rule.material != Surface.None && rule.material != e.material) ||
                (rule.Spatial && (e.source == 0 || Gain(e) < .001f)) ||
                (via != Trigger.Bed && e.action == 0) ||
                (via == Trigger.Contact && IsFoot(e.cue) && !advanced) ||
                (ear.speed == 0 && !OnPause(rule)))
                return false;
            if (rule.Loop)
            {
                for (int i = 0; i < Slots; i++)
                {
                    ref Voice v = ref voices[i];
                    if (v.active && v.note.cue == e.cue && v.note.source == e.source)
                    {
                        v.lease = .55f;
                        v.note = e;
                        return true;
                    }
                }
            }
            if (count < Capacity)
            {
                pending[count++] = e;
                return true;
            }
            Dropped++;
            if (e.source != ear.selected && rule.group != Channel.UI && rule.group != Channel.Danger)
                return false;
            int replace = -1;
            float best = Priority(e);
            for (int i = 0; i < count; i++)
            {
                float p = Priority(pending[i]);
                if (p < best) { best = p; replace = i; }
            }
            if (replace < 0) return false;
            pending[replace] = e;
            return true;
        }

        static bool IsFoot(Cue id) => id == Cue.Grass || id == Cue.Soil || id == Cue.Board ||
            id == Cue.Mud || id == Cue.Stone || id == Cue.Snow || id == Cue.Wade || id == Cue.Hoof || id == Cue.Paw;

        static bool OnPause(SoundRule rule) => rule.group == Channel.Nature || rule.group == Channel.UI;
        float Gain(in SoundEvent e)
        {
            var rule = Catalog.Rule(e.cue);
            float level = rule.gain * e.power;
            if (!rule.Spatial) return level;
            float d = ear.Distance(e.at);
            // The default camera looks down from well above the worker. Keep the centre audible.
            float high = rule.group == Channel.Nature || rule.group == Channel.Danger ? .16f : .24f;
            float u = Math.Min(1, (d + high * Math.Max(0, ear.height - 4)) / rule.range);
            return level * (1 - u*u*(3 - 2*u));
        }

        float Priority(in SoundEvent e)
        {
            var rule = Catalog.Rule(e.cue);
            return Gain(e) + (e.source > 0 && e.source == ear.selected ? 2 : 0) +
                (rule.group == Channel.UI || rule.group == Channel.Danger ? 4 : 0) +
                (rule.Loop ? .3f : 0);
        }

        bool Throttle(in SoundEvent e, SoundRule rule)
        {
            if (rule.Loop) return false;
            bool thin = rule.group != Channel.Danger && rule.group != Channel.UI && rule.group != Channel.Nature;
            int speed = thin ? ear.speed : 1;
            var area = new Cell(Atlas.Floor(e.at.x, 10), Atlas.Floor(e.at.z, 10));
            float interval = rule.gap * (speed >= 20 ? 4 : speed >= 10 ? 3 : speed >= 5 ? 2 : speed >= 2 ? 1.5f : 1);
            for (int i = 0; i < recent.Length; i++)
            {
                ref History h = ref recent[i];
                if (h.action == 0 || h.cue != e.cue) continue;
                bool same = h.source == e.source;
                if (same && h.action == e.action) return true;
                if (now - h.time < interval && (same || (speed >= 10 && area.Equals(h.area)))) return true;
            }
            recent[written++ & 255] = new History { source = e.source, action = e.action, cue = e.cue, area = area, time = now };
            return false;
        }

        int Slot(in SoundEvent e, SoundRule rule)
        {
            int from = rule.group == Channel.UI ? 0 : rule.group == Channel.Danger ? UiEnd : DangerEnd;
            int to = rule.group == Channel.UI ? UiEnd : rule.group == Channel.Danger ? DangerEnd : Slots;
            int free = -1, weakest = -1, copies = 0, clone = -1;
            float weak = float.MaxValue, similar = float.MaxValue;
            for (int i = from; i < to; i++)
            {
                ref Voice v = ref voices[i];
                if (!v.active) { free = i; continue; }
                float p = Priority(v.note);
                if (weak > p) { weak = p; weakest = i; }
                if (v.note.cue != e.cue) continue;
                if (rule.Loop && v.note.source == e.source) return -1;
                copies++;
                if (p < similar) { similar = p; clone = i; }
            }
            if (copies >= rule.limit) return Priority(e) > similar + .015f ? clone : -1;
            if (free >= 0) return free;
            return Priority(e) > weak + .015f || rule.group == Channel.UI ? weakest : -1;
        }

        // The level button reuses a single dry wooden tap. It is not a new bank entry.
        internal void Preview(Channel group)
        {
            if (!open || levels.Mute || output.Variants(Cue.Mallet)==0) return;
            int slot = voices[0].active ? 1 : 0;
            Stop(slot);
            float duration = output.Start(slot,Cue.Mallet,1,1,0);
            if (!(duration>0)) { Missing++; return; }
            voices[slot] = new Voice {active=true, preview=group, remaining=duration, filter=22000,
                note=new SoundEvent(Cue.LevelCheck,-41,default,ear.minute,1)};
            Started++;
            Peak = Math.Max(Peak, ++Active);
        }

        float Random01()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }

        void Play(in SoundEvent e)
        {
            var rule = Catalog.Rule(e.cue);
            if (Throttle(e, rule)) { Dropped++; return; }
            int i = Slot(e, rule);
            if (i < 0) { Dropped++; return; }
            int k = (int)e.cue;
            int variants = output.Variants(e.cue);
            int take = 1 + (int)(Random01() * variants);
            if (take == last[k]) take = take % variants + 1;
            Stop(i);
            float pitch = rule.Loop ? 1 : .991f + Random01() * .018f;
            float duration = output.Start(i, e.cue, take, pitch, rule.Loop ? Random01() : 0);
            if (!(duration > 0)) { Missing++; return; }
            last[k] = take;
            voices[i] = new Voice { active = true, note = e, remaining = duration / pitch, lease = .55f, filter = 22000 };
            Started++;
            Peak = Math.Max(Peak, ++Active);
        }

        public void Commit(World world = null, StreamGrid<LandMesh> grid = null)
        {
            if (!open || levels.Mute) { Close(); return; }
            // Give the observed resident first use of a crowded patch.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < count; i++)
                {
                    ref SoundEvent e = ref pending[i];
                    if ((ear.selected > 0 && e.source == ear.selected) != (pass == 0)) continue;
                    if (grid != null && Catalog.Rule(e.cue).Spatial && !grid.Contains(Atlas.Chunk(e.at))) continue;
                    Play(e);
                }
            count = 0;
            if (world != null) Probe(world);
            float sum = 0;
            float master = levels[Channel.Master] * (!ear.focused && levels.DuckOnBlur ? .18f : 1);
            for (int i = 0; i < Slots; i++)
            {
                ref Voice v = ref voices[i];
                if (!v.active) continue;
                var rule = Catalog.Rule(v.note.cue);
                Cell at = v.note.at;
                if (grid != null && rule.Spatial && !grid.Contains(Atlas.Chunk(at))) { Stop(i); continue; }
                float volume = Gain(v.note);
                if (rule.Loop && v.lease <= 0) volume = 0;
                if (ear.speed == 0 && rule.group != Channel.UI)
                    volume *= OnPause(rule) ? .52f : 0;
                if (v.blocked) volume *= .63f;
                float pan = rule.Spatial ? (float)(((at.x+.5-ear.x)*ear.rightX + (at.z+.5-ear.z)*ear.rightZ) /
                    Math.Max(3 + ear.height * .17, ear.Distance(at))) * .86f : 0;
                float blend = rule.Loop ? Math.Min(1, dt * (rule.Spatial ? (volume > v.gain ? 3 : 6) : volume == 0 ? 3.6f : 1.65f)) : volume > 0 ? 1 : Math.Min(1, dt * 25);
                v.gain += (volume - v.gain) * blend;
                v.filter += ((v.blocked ? 3300 : 22000) - v.filter) * Math.Min(1, dt * 12);
                if (volume == 0 && v.gain <= .0005f) { Stop(i); continue; }
                var bus = v.preview ?? rule.group;
                float final = master * (bus==Channel.Master ? 1 : levels[bus]) * v.gain;
                if (levels.Night) final /= 1 + 4 * final;
                v.level = final;
                v.pan = pan;
                sum += final;
            }
            // Conservative overload protection on this pool only. Measured asset peak < .65.
            // No write to the listener or global mixer. Short release avoids sudden gain jumps.
            float safe = sum > 1.20f ? 1.20f / sum : 1;
            headroom = Math.Min(safe,headroom + dt*1.8f);
            for (int i = 0; i < Slots; i++)
            {
                ref Voice v = ref voices[i];
                if (v.active) output.Set(i, v.note.at, v.level*headroom, v.pan, v.filter);
            }
        }

        void Probe(World world)
        {
            int current = world.village041.gateRevision;
            untilProbe -= dt;
            if (untilProbe > 0 && current == revision) return;
            int budget = current != revision ? Slots : 5;
            revision = current;
            untilProbe = .095f;
            for (int n = 0; n < Slots && budget > 0; n++)
            {
                ref Voice v = ref voices[probe++ & 31];
                if (!v.active || !Catalog.Rule(v.note.cue).Spatial || ear.Distance(v.note.at) > 45) continue;
                budget--;
                v.blocked = ear.height < 13 && Obstructed(world, ear.Center, v.note.at);
            }
        }

        static bool Between(Cell a, Cell b, Cell point, float radius)
        {
            double x = b.x - a.x, z = b.z - a.z, u = point.x - a.x, v = point.z - a.z;
            double dot = u*x + v*z, dist = x*x + z*z;
            if (dot <= 0 || dot >= dist) return false;
            return (u*z - v*x)*(u*z - v*x) <= radius*radius*dist;
        }

        public static bool Obstructed(World w, Cell a, Cell b)
        {
            foreach (var wall in w.village041.wall)
                if (wall.condition > 0 && (!wall.gate || wall.closed) && Between(a, b, wall.at, .64f))
                    return true;
            foreach (var h in w.houses)
                if (h.kind != Structure.Field && h.kind != Structure.Hearth && h.kind != Structure.Well &&
                    h.kind != Structure.Site && Between(a, b, h.at, 1.55f)) return true;
            return false;
        }
    }
}
