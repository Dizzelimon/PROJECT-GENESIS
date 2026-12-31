namespace Genesis.Sound
{
    // One observer's cursor; a second view can read the same minute independently.
    public sealed class WorkSounds041
    {
        int seen;
        public WorkSounds041(Life sim) { seen=sim.w.minute; }
        public bool Begin(Life sim)
        {
            if(seen==sim.w.minute)return false;
            seen=sim.w.minute;
            return true;
        }

        public static bool Result(in WorkResult041 fact,out SoundEvent note)
        {
            note=default;
            if(fact.actor<=0 || fact.action==0 || fact.amount<=0)return false;
            Cue cue;
            var surface=Surface.None;
            switch(fact.kind)
            {
                case ActionKind.Harvest: cue=Cue.Sheaf;surface=Surface.Straw;break;
                case ActionKind.Deliver: cue=Cue.Unload;break;
                case ActionKind.Mine: cue=Cue.Gravel;surface=Surface.Stone;break;
                case ActionKind.Build: cue=Cue.Section;break;
                // The completion of chopping alone does not determine the instant a tree falls.
                default: return false;
            }
            if(Catalog.Rule(cue).variants==0)return false;
            note=new SoundEvent(cue,fact.actor,fact.at,fact.minute,fact.action,surface);
            return true;
        }

        public static Surface Material(Life sim,Person p,Cell at,bool walking)
        {
            if(walking)
            {
                var t=sim.atlas.Read(at,sim.edits);
                if(t.Wet)return Surface.Shallows;
                if(t.cover==Cover.Road || t.cover==Cover.Rock || t.cover==Cover.Ore)return Surface.Stone;
                if(t.cover==Cover.Grass || t.cover==Cover.Flower || t.cover==Cover.Shrub)return Surface.Grass;
                return Surface.Soil;
            }
            if(p.goal==ActionKind.Harvest)return Surface.Straw;
            if(p.goal==ActionKind.Build)
            {
                var h=sim.w.HouseById(p.subject);
                if(h?.kind==Structure.Site)return h.progress==0?Surface.Stone:Surface.Timber;
            }
            return p.goal==ActionKind.Chop?Surface.Timber:p.goal==ActionKind.Mine?Surface.Stone:Surface.None;
        }
    }
}
