using System;

namespace Genesis.Sound
{
    // Five samples/s at most, bounded even if a future region contains thousands of records.
    static class SettlementSound
    {
        public static void Read(World world, SoundStage stage, float rain)
        {
            var ear = stage.Listener;
            if (ear.Distance(world.center) > 160) return;
            int workers = 0, voices = 0, playing = 0, herd = 0;
            Cell chat = default, game = default, activity = default, flock = default;
            int count = Math.Min(128,world.people.Count);
            for (int i=0; i<count; i++)
            {
                var p = world.people[i];
                if (!Busy(p,world) || ear.Distance(p.at)>56) continue;
                switch (p.goal)
                {
                    case ActionKind.Chat:
                    case ActionKind.Visit:
                        if (voices==0 || p.at.Distance(chat)<=5) { chat=p.at; voices++; }
                        break;
                    case ActionKind.Play:
                        if (playing==0 || p.at.Distance(game)<=6) { game=p.at; playing++; }
                        break;
                    case ActionKind.Build: case ActionKind.Repair: case ActionKind.Mill:
                    case ActionKind.Mine: case ActionKind.Chop: case ActionKind.Forge:
                    case ActionKind.Plant: case ActionKind.Harvest: case ActionKind.Bake:
                        if (workers==0 || p.at.Distance(activity)<=14) { activity=p.at; workers++; }
                        break;
                }
            }
            if (voices>=2) Bed(stage,Cue.Chat,-11,chat,Math.Min(1,voices*.24f));
            if (playing>=2) Bed(stage,Cue.Play,-12,game,Math.Min(1,playing*.3f));
            if (workers>=3)
                Bed(stage,Cue.Workers,-13,activity,Math.Min(1,workers*.12f)*Math.Min(1,ear.height/25));
            for (int i=0; i<Math.Min(64,world.animals.Count); i++)
            {
                var a = world.animals[i];
                if (a.species!=Species.Sheep || ear.Distance(a.at)>45 || (herd>0 && flock.Distance(a.at)>8)) continue;
                herd++;
                flock=a.at;
            }
            if (herd>=3) Bed(stage,Cue.Herd,-14,flock,Math.Min(1,herd*.15f));
            for (int i=0; i<Math.Min(128,world.houses.Count); i++)
            {
                var h = world.houses[i];
                if (h.integrity041<=0 || ear.Distance(h.at)>42) continue;
                switch (h.kind)
                {
                    case Structure.Hearth:
                        Bed(stage,Cue.Hearth,h.id,h.at,1);
                        continue;
                    case Structure.Field:
                        if (h.cells041>0 && h.growth>0)
                            Bed(stage,Cue.Crop,h.id,h.at,Math.Min(1,h.growth/300f)*Math.Max(0,1-h.cut041/(float)h.cells041));
                        continue;
                    case Structure.Site:
                    case Structure.Well:
                        continue;
                    case Structure.MillHouse: case Structure.Bakery: case Structure.Workshop:
                        var job = h.kind==Structure.MillHouse ? ActionKind.Mill :
                            h.kind==Structure.Bakery ? ActionKind.Bake : ActionKind.Forge;
                        var cue = job==ActionKind.Mill ? Cue.Mill : job==ActionKind.Bake ? Cue.Oven : Cue.Bellows;
                        for (int n=0; n<count; n++)
                        {
                            var p=world.people[n];
                            if (p.goal!=job || !p.at.Equals(h.Door) || !Busy(p,world)) continue;
                            Bed(stage,cue,h.id,h.at,1);
                            break;
                        }
                        break;
                }
                if (rain>0) Bed(stage,Cue.RainRoof,h.id,h.at,rain);
            }
        }

        static bool Busy(Person p, World w) => !p.dead && p.path.Count==0 && p.remaining>0 &&
            p.at.Equals(p.target) && p.waitingUntil<=w.minute;

        static void Bed(SoundStage stage, Cue cue, long source, Cell at, float power) =>
            stage.Submit(new SoundEvent(cue,source,at,stage.Listener.minute,0,power:power), Trigger.Bed);
    }
}
