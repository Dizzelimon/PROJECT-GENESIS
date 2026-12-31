using System;

namespace Genesis.Sound
{
    // One observer's transition memory. No reads from an event queue or historical journal.
    public sealed class WorldSignals
    {
        struct Gate
        {
            public Cell at;
            public int sample;
            public bool closed;
        }

        struct Thunder
        {
            public SoundEvent flash;
            public float remaining;
        }

        readonly Gate[] gates = new Gate[64];
        readonly Thunder[] thunder = new Thunder[8];
        float untilScan;
        int sample;
        long serial;

        public void Reset()
        {
            Array.Clear(gates,0,gates.Length);
            Array.Clear(thunder,0,thunder.Length);
            sample = 0;
            untilScan = 0;
        }

        // Accept an actual flash only, never infer lightning from a weather label.
        public bool Flash(SoundStage stage, in SoundEvent e)
        {
            var ear = stage.Listener;
            if (e.cue!=Cue.Thunder || e.action==0 || e.source==0 || e.minute!=ear.minute || ear.speed==0 ||
                ear.Distance(e.at)>Catalog.Rule(Cue.Thunder).range) return false;
            int free = -1;
            for (int i=0; i<thunder.Length; i++)
            {
                ref Thunder t=ref thunder[i];
                if (t.flash.action==0) free=i;
                else if (t.flash.action==e.action && t.flash.source==e.source) return false;
            }
            if (free<0) return false;
            thunder[free]=new Thunder {flash=e,remaining=ear.Distance(e.at)/343f};
            return true;
        }

        public void Read(World w, SoundStage stage, float dt, StreamGrid<LandMesh> grid=null)
        {
            var ear=stage.Listener;
            for (int i=0; i<thunder.Length; i++)
            {
                ref Thunder t=ref thunder[i];
                if (t.flash.action==0) continue;
                var e=t.flash;
                if (ear.speed==0 || (grid!=null && !grid.Contains(Atlas.Chunk(e.at)))) { t=default; continue; }
                if ((t.remaining-=dt)>0) continue;
                t=default;
                stage.Submit(new SoundEvent(Cue.Thunder,e.source,e.at,ear.minute,e.action,power:e.power),Trigger.Environment);
            }
            untilScan-=dt;
            if (untilScan>0) return;
            untilScan=.2f;
            sample++;
            var wall=w.village041.wall;
            for (int i=0; i<Math.Min(wall.Count,gates.Length); i++)
            {
                var g=wall[i];
                if (!g.gate || g.condition<=0 || ear.Distance(g.at)>41 ||
                    (grid!=null && !grid.Contains(Atlas.Chunk(g.at)))) continue;
                ref Gate prev=ref gates[i];
                if (sample>1 && prev.sample==sample-1 && prev.at.Equals(g.at) && prev.closed!=g.closed)
                {
                    long source=((long)g.at.x<<32) | (uint)g.at.z;
                    stage.Submit(new SoundEvent(Cue.Gate,source==0 ? -1 : source,g.at,w.minute,++serial,
                        g.stone ? Surface.Stone : Surface.Timber),Trigger.Environment);
                }
                prev=new Gate { at=g.at, sample=sample, closed=g.closed };
            }
            var nature=w.nature04;
            // Last 32 records cover local active fronts without scanning an unbounded archive.
            for (int i=nature.hazards.Count-1; i>=Math.Max(0,nature.hazards.Count-32); i--)
            {
                var h=nature.hazards[i];
                if (h.end!=0 || h.phase!="active" || h.strength<=0 || ear.Distance(h.at)>84 ||
                    (h.kind!="fire" && h.kind!="flood")) continue;
                bool fire=h.kind=="fire";
                float nearest=float.MaxValue;
                Cell point=default;
                for (int j=nature.land.Count-1; j>=Math.Max(0,nature.land.Count-512); j--)
                {
                    var g=nature.land[j];
                    if ((fire ? g.burn : g.water)<=0 || (!g.at.Equals(h.at) && !h.reached.Contains(g.at))) continue;
                    float d=ear.Distance(g.at);
                    if (d>=nearest || (grid!=null && !grid.Contains(Atlas.Chunk(g.at)))) continue;
                    point=g.at;
                    nearest=d;
                }
                if (nearest==float.MaxValue) continue;
                var cue=fire ? (h.strength>=500 ? Cue.Blaze : Cue.BrushFire) : Cue.Flood;
                stage.Submit(new SoundEvent(cue,-1000000L-h.id,point,w.minute,0,
                    power:Math.Min(1,.24f+h.strength/1100f)),Trigger.Bed);
            }
        }
    }
}
