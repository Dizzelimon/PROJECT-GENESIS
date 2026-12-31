using System;

namespace Genesis.Sound
{
    // One observer, no retained World, Life, frame, inhabitants or terrain references.
    public sealed class LandscapeSound
    {
        float nextRead, bird, splash;
        uint state;
        long serial;
        readonly Cell[] water = new Cell[49];
        readonly Habitat[] type = new Habitat[49];
        readonly Cell[] trees = new Cell[49];

        public void Reset(int seed)
        {
            nextRead = 0;
            bird = .9f;
            splash = .7f;
            state = (uint)seed ^ 0x8162AB45u;
        }

        float Next()
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (state >> 8) / 16777216f;
        }

        public void Read(Life sim, SoundStage stage, float dt, int season, WeatherKind weather, float intensity,
                         StreamGrid<LandMesh> grid = null)
        {
            Ear ear = stage.Listener;
            nextRead -= dt;
            bird -= dt;
            splash -= dt;
            if (nextRead > 0) return;
            nextRead = .2f;
            int waters = 0, leaves = 0;
            float canopy = 0, sum = 0;
            for (int z = -3; z <= 3; z++)
                for (int x = -3; x <= 3; x++)
                {
                    var p = ear.Center.Offset(x*5, z*5);
                    if (grid != null && !grid.Contains(Atlas.Chunk(p))) continue;
                    Tile t = sim.atlas.Read(p, sim.edits);
                    float weight = 1f / (2 + x*x + z*z);
                    sum += weight;
                    if (t.Tree)
                    {
                        trees[leaves++] = p;
                        canopy += weight;
                    }
                    if (t.Wet)
                    {
                        type[waters] = t.biome;
                        water[waters++] = p;
                    }
                }
            if (sum == 0) return;
            Bed(stage, Cue.Wind, -6, ear.Center, Math.Min(1, .32f + ear.height / 79 + (weather == WeatherKind.Storm ? .4f * intensity : 0)));
            if (leaves > 0)
            {
                float strength = Math.Min(1, canopy * 4 / sum) * (season == 3 ? .24f : 1);
                Bed(stage, Cue.Leaves, -1, ear.Center, strength);
                if (bird <= 0 && season != 3 && weather != WeatherKind.Storm && sim.w.Hour >= 5 && sim.w.Hour < 11)
                {
                    var point = trees[(int)(Next()*leaves)];
                    stage.Submit(new SoundEvent(Cue.Bird, -2, point, ear.minute, ++serial, power: .65f + .35f*Next()),
                        Trigger.Environment);
                    bird = 3.8f + Next()*8;
                }
            }
            int near = Closest(ear, waters, -1);
            if (near >= 0)
            {
                int far = Closest(ear, waters, near);
                Water(stage, near, -3, .92f);
                if (far >= 0) Water(stage, far, -4, .58f);
                if (splash <= 0 && ear.Distance(water[near]) < 8 && waters < 48)
                {
                    var p = water[near];
                    if (Shore(sim, p))
                    {
                        stage.Submit(new SoundEvent(Cue.Splash, -5, p, ear.minute, ++serial), Trigger.Environment);
                        splash = 3.7f + Next()*5;
                    }
                }
            }
            foreach (var h in sim.w.houses)
                if (h.integrity041 > 0 && h.kind == Structure.Hearth && ear.Distance(h.at) < 20)
                    Bed(stage, Cue.Hearth, h.id, h.at, 1);
        }

        static bool Shore(Life sim, Cell p)
        {
            return !sim.atlas.Read(p.Offset(-1, 0), sim.edits).Wet || !sim.atlas.Read(p.Offset(1, 0), sim.edits).Wet ||
                   !sim.atlas.Read(p.Offset(0, -1), sim.edits).Wet || !sim.atlas.Read(p.Offset(0, 1), sim.edits).Wet;
        }

        static void Bed(SoundStage stage, Cue cue, long source, Cell at, float power)
        {
            stage.Submit(new SoundEvent(cue, source, at, stage.Listener.minute, 0, power: power), Trigger.Bed);
        }

        int Closest(Ear ear, int count, int first)
        {
            float best = float.MaxValue;
            int result = -1;
            for (int i = 0; i < count; i++)
            {
                if (first >= 0 && water[i].Distance(water[first]) < 10) continue;
                float d = ear.Distance(water[i]);
                if (d < best) { best = d; result = i; }
            }
            return result;
        }

        void Water(SoundStage stage, int i, int source, float power)
        {
            if (type[i] == Habitat.River) Bed(stage, Cue.River, source, water[i], power);
        }
    }
}
