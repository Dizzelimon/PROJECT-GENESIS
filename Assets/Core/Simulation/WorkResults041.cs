using System.Collections.Generic;

namespace Genesis
{
    // A snapshot of completed work for presentation. No subscription, playback or history in World.
    public readonly struct WorkResult041
    {
        public readonly int actor, minute, amount;
        public readonly long action;
        public readonly Cell at;
        public readonly ActionKind kind;

        internal WorkResult041(Person p, int time, int ordinal, int amount)
        {
            actor=p.id; minute=time; at=p.at; kind=p.goal; this.amount=amount;
            action=((long)(uint)time<<32) | (uint)ordinal;
        }
    }

    public sealed partial class Life
    {
        readonly List<WorkResult041> finished041=new List<WorkResult041>(16);
        public int WorkResultCount041 => finished041.Count;
        public WorkResult041 WorkResultAt041(int i)=>finished041[i];
        void Completed041(Person p,int amount)
        {
            if(amount>0)finished041.Add(new WorkResult041(p,w.minute,finished041.Count+1,amount));
        }
    }
}
