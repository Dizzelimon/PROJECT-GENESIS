using System;
using System.Collections.Generic;

namespace Genesis
{
    [Serializable]
    public sealed class TurningPoint042
    {
        public int minute;
        public string kind, city, line;
    }

    public partial class World
    {
        public List<TurningPoint042> history042=new List<TurningPoint042>();
        public int wars042, battles042, crowns042, resettled042;

        public void Note042(string kind,string city,string line)
        {
            if(kind=="war")wars042++;
            if(kind=="battle")battles042++;
            if(kind=="reform" && line.Contains("королевство"))crowns042++;
            if(kind=="move")resettled042++;
            history042.Add(new TurningPoint042{minute=minute,city=city,kind=kind,line=line});
            if(history042.Count>512)history042.RemoveRange(0,64);
        }
    }

    // Use the ordinary minute scheduler on an isolated copy. No Unity objects on the worker.
    public sealed partial class Life
    {
        public void AdvanceYears042(int years, Func<bool> cancelled=null, Action<int> progress=null)
        {
            if(years<1 || years>100)throw new ArgumentOutOfRangeException(nameof(years));
            int span=checked(years*w.daysPerYear*1440);
            int start=w.minute;
            int end=checked(start+span);
            int next=start;
            while(w.minute<end)
            {
                if(w.minute>=next)
                {
                    if(cancelled?.Invoke()==true)throw new OperationCanceledException();
                    progress?.Invoke((int)((long)(w.minute-start)*1000/span));
                    next=w.minute+360;
                }
                AdvanceAge04();
            }
            progress?.Invoke(1000);
        }
    }
}
