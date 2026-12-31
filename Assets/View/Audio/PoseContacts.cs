using System;

namespace Genesis.Sound
{
    // One slot per nearby actor hash. A collision loses a contact instead of keeping a stale pose.
    // Called from the existing visible-pose pass. Positions must be absolute, including the origin.
    public sealed class PoseContacts
    {
        struct Pose
        {
            public int id;
            public uint frame;
            public double x, z;
            public float stride, tool;
            public ActionKind goal;
            public bool walking;
        }
        readonly Pose[] poses = new Pose[256];
        uint frame;
        long serial;

        public void Begin(bool discontinuity)
        {
            if (discontinuity) Array.Clear(poses,0,poses.Length);
            frame++;
        }

        static bool Cross(float a, float b, double first, double spacing)
        {
            return b > a && b-a < spacing &&
                Math.Floor((a-first)/spacing) < Math.Floor((b-first)/spacing);
        }

        public bool Observe(SoundStage stage, int id, double x, double z, bool walking, bool working,
                            ActionKind goal, float stride, float tool, Surface surface)
        {
            var ear = stage.Listener;
            if (id <= 0 || ear.speed <= 0 || ear.speed >= 20 || Math.Abs(ear.x-x)>35 || Math.Abs(ear.z-z)>35)
                return false;
            var at = new Cell((int)Math.Floor(x), (int)Math.Floor(z));
            int index = id & 255;
            var old = poses[index];
            poses[index] = new Pose { id=id, x=x, z=z, walking=walking, stride=stride, tool=tool, goal=goal, frame=frame };
            if (old.id != id || old.frame+1 != frame || old.walking != walking) return false;
            if (walking)
            {
                double d2 = (old.x-x)*(old.x-x)+(old.z-z)*(old.z-z);
                if (d2 < .000001 || d2 > 2.25 || !Cross(old.stride,stride,Math.PI*.5,Math.PI)) return false;
                Cue foot = surface switch
                {
                    Surface.Grass => Cue.Grass,
                    Surface.Soil => Cue.Soil,
                    Surface.Timber => Cue.Board,
                    Surface.Stone => Cue.Stone,
                    Surface.Mud => Cue.Mud,
                    Surface.Snow => Cue.Snow,
                    Surface.Shallows => Cue.Wade,
                    _ => Cue.Count
                };
                return foot != Cue.Count && stage.Submit(new SoundEvent(foot,id,at,ear.minute,++serial,surface), Trigger.Contact,true);
            }
            if (!working || goal != old.goal) return false;
            Cue impact = goal switch
            {
                ActionKind.Chop when surface == Surface.Timber => Cue.Axe,
                ActionKind.Mine when surface == Surface.Stone => Cue.Pick,
                ActionKind.Forge when surface == Surface.Metal => Cue.Anvil,
                ActionKind.Repair when surface == Surface.Stone => Cue.Masonry,
                ActionKind.Build when surface == Surface.Stone => Cue.Masonry,
                ActionKind.Plant => Cue.Sow,
                ActionKind.Bake => Cue.Dough,
                ActionKind.Eat => Cue.Bite,
                ActionKind.Drink => Cue.Sip,
                ActionKind.Harvest when surface == Surface.Straw => Cue.Reap,
                ActionKind.Build when surface == Surface.Timber => Cue.Mallet,
                ActionKind.Repair when surface == Surface.Timber => Cue.Mallet,
                _ => Cue.Count
            };
            // Work wave in Villager is sin(animationTime * 6.2 + id). Arms oppose one another.
            if (impact == Cue.Count || !Cross(old.tool, tool, goal == ActionKind.Harvest ? Math.PI*.5 : Math.PI*1.5, 2*Math.PI))
                return false;
            return stage.Submit(new SoundEvent(impact,id,at,ear.minute,++serial,surface), Trigger.Contact);
        }
    }
}
