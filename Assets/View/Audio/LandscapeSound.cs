using System;

namespace Genesis.Sound
{
    // One observer, no retained World, Life, frame, inhabitants or terrain references.
    public sealed class LandscapeSound
    {
        float nextRead, bird, splash, gust;
        readonly float[] habitats = new float[(int)Habitat.Snow + 1];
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
            gust = 4;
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
            gust -= dt;
            if (nextRead > 0) return;
            nextRead = .2f;
            int waters = 0, leaves = 0;
            float canopy = 0, sum = 0, fir = 0;
            Array.Clear(habitats,0,habitats.Length);
            var anchor = new Cell(Atlas.Floor(ear.Center.x+2,5)*5,Atlas.Floor(ear.Center.z+2,5)*5);
            for (int z = -3; z <= 3; z++)
                for (int x = -3; x <= 3; x++)
                {
                    var p = anchor.Offset(x*5, z*5);
                    if (grid != null && !grid.Contains(Atlas.Chunk(p))) continue;
                    Tile t = sim.atlas.Read(p, sim.edits);
                    float distance = ear.Distance(p);
                    float weight = Math.Max(0, 1-distance/19);
                    weight *= weight;
                    habitats[(int)t.biome] += weight;
                    sum += weight;
                    if (t.Tree)
                    {
                        trees[leaves++] = p;
                        if (t.cover==Cover.Fir) fir+=weight;
                        else canopy += weight;
                    }
                    if (t.Wet)
                    {
                        type[waters] = t.biome;
                        water[waters++] = p;
                    }
                }
            if (sum == 0) return;
            float rain = weather == WeatherKind.Rain || weather == WeatherKind.Storm ?
                Math.Max(0,Math.Min(1,intensity)) : 0;
            float open = 0;
            for (int i=0; i<habitats.Length; i++)
            {
                float amount = habitats[i]/sum;
                if (amount<=0) continue;
                Profile((Habitat)i,season,out Cue accent,out float wind);
                open += wind*amount;
                if (accent!=Cue.Count && accent!=Cue.Needles && accent!=Cue.Leaves)
                    Bed(stage,accent,-80-(int)accent,ear.Center,amount);
            }
            float strengthWind = Math.Min(1,open + ear.height/85 + (weather==WeatherKind.Storm ? .4f*rain : 0));
            Bed(stage,Cue.Wind,-6,ear.Center,strengthWind);
            if (gust<=0 && strengthWind>.68f)
            {
                stage.Submit(new SoundEvent(Cue.Gust,-9,ear.Center,ear.minute,++serial,power:strengthWind),Trigger.Environment);
                gust = 8+Next()*16;
            }
            if (fir>0) Bed(stage,Cue.Needles,-7,ear.Center,Math.Min(1,fir*4/sum));
            if (season!=3 && (sim.w.Hour>=20 || sim.w.Hour<5) && sim.w.weather.degrees>7)
            {
                float bugs = habitats[(int)Habitat.Meadow]+habitats[(int)Habitat.Grove]+
                    habitats[(int)Habitat.Wetland]+habitats[(int)Habitat.Jungle]+habitats[(int)Habitat.Savannah];
                Bed(stage,Cue.Insects,-8,ear.Center,Math.Min(1,bugs/sum)*(1-rain));
            }
            if (rain>0)
            {
                Bed(stage,Cue.Rain,-21,ear.Center,rain);
                Bed(stage,Cue.RainLeaves,-22,ear.Center,rain*Math.Min(1,(canopy+fir)*4/sum));
                Bed(stage,Cue.RainWater,-23,ear.Center,rain*Math.Min(1,waters/15f));
                if (rain>.7f) Bed(stage,Cue.RainHeavy,-24,ear.Center,(rain-.7f)*3.3f);
            }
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
                    if (TryBank(sim,p,out var shore) && (grid==null || grid.Contains(Atlas.Chunk(shore))))
                    {
                        stage.Submit(new SoundEvent(Cue.Splash, -5, shore, ear.minute, ++serial), Trigger.Environment);
                        splash = 3.7f + Next()*5;
                    }
                }
            }
            SettlementSound.Read(sim.w,stage,rain);
        }

        public static void Profile(Habitat biome, int season, out Cue accent, out float wind)
        {
            bool cold = season == 3;
            (accent,wind) = biome switch
            {
                Habitat.Ocean => (Cue.Count,.48f),
                Habitat.Lake => (Cue.Count,.32f),
                Habitat.River => (Cue.Count,.27f),
                Habitat.Beach => (Cue.Sand,.41f),
                Habitat.Wetland => (cold ? Cue.Powder : Cue.Marsh,.22f),
                Habitat.Dune => (Cue.Sand,.5f),
                Habitat.Savannah => (Cue.DryGrass,.35f),
                Habitat.Jungle => (Cue.Jungle,.19f),
                Habitat.Prairie => (Cue.DryGrass,.41f),
                Habitat.Meadow => (cold ? Cue.Count : Cue.DryGrass,.29f),
                Habitat.Grove => (Cue.Leaves,.24f),
                Habitat.Pines => (Cue.Needles,.31f),
                Habitat.Taiga => (Cue.Needles,.38f),
                Habitat.Tundra => (Cue.Tundra,.44f),
                Habitat.Alpine => (Cue.RockWind,.54f),
                Habitat.Snow => (Cue.Powder,.25f),
                _ => (Cue.Count,.2f)
            };
        }

        static bool TryBank(Life sim, Cell at, out Cell result)
        {
            for (int d=0; d<=4; d++)
                for (int dir=0; dir<4; dir++)
                {
                    result = at.Offset(dir==0 ? d : dir==1 ? -d : 0,dir==2 ? d : dir==3 ? -d : 0);
                    if (sim.atlas.Read(result,sim.edits).Wet && Shore(sim,result)) return true;
                }
            result = default;
            return false;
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
            Cue cue = type[i] == Habitat.River ? Cue.River : type[i] == Habitat.Ocean ? Cue.Surf : Cue.Lake;
            Bed(stage,cue,source,water[i],power);
        }
    }
}
