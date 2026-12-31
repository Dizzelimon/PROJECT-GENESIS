using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public partial class House
    {
        public int integrity041=100;
        public int parcel041, quality041=90, cells041=20, tilled041, seeded041, cut041, soil041=100, fallow041;
        public int buyer041, builder041, opened041, ordered041, priority041, sponsor041;
        public string reason041="";
        public int FieldFrame041 => 32*cut041+seeded041+tilled041*1024;
    }

    public partial class World
    {
        public int lostGrain041;
    }

    public static partial class Farmland041
    {
        // The small original garden remains valid when a strip cannot be reached.
        public static void LayOut(World w, Atlas atlas,Dictionary<Cell,Edit> grade)
        {
            var fields=w.houses.Where(h=>h.kind==Structure.Field).ToArray();
            int placed=0;
            var routes=new Navigation(w,atlas,grade);
            foreach(int z in new[]{18,-18,23,-23})
            {
                int group=0;
                foreach(int dx in new[]{0,5,-5,10,-10,15,-15,20,-20})
                {
                    if(placed>=fields.Length)return;
                    Cell center=w.center.Offset(dx,z);
                    if(!routes.Reachable(center.Offset(0,-2)))continue;
                    int y=atlas.Read(center,grade).y;
                    var patch=new List<Edit>();
                    int good=0;
                    for(int i=-2;i<=2;i++)
                    for(int j=-2;j<=2;j++)
                    {
                        var at=center.Offset(i,j);
                        var t=atlas.Read(at,grade);
                        if(t.Wet || Math.Abs(t.y-y)>2 || t.cover==Cover.Road && j!=-2)continue;
                        if(t.Fertile)good++;
                        patch.Add(new Edit{at=at,height=y,cover=j==-2?Cover.Road:Cover.Bare});
                    }
                    if(patch.Count!=25)continue;
                    var h=fields[placed];
                    var old=h.at;
                    h.at=center;
                    var trial=new Dictionary<Cell,Edit>(grade);
                    foreach(var edit in patch)trial[edit.at]=edit;
                    var nav=new Navigation(w,atlas,trial);
                    if(!w.houses.TrueForAll(b=>nav.Reachable(b.Door)))
                    { h.at=old; continue; }
                    routes=nav;
                    foreach(var edit in patch)grade[edit.at]=edit;
                    if(group==0)group=h.id;
                    h.parcel041=group;
                    h.quality041=82+good;
                    h.seeded041=h.tilled041=h.cells041;
                    placed++;
                }
            }
        }
    }

    public sealed partial class Life
    {
        void WorkPlot041(Person p)
        {
            var h=w.HouseById(p.subject);
            int progress=Math.Max(0,100-100*p.remaining/Math.Max(1,p.duration041));
            int frame=h.FieldFrame041;
            if(p.goal==ActionKind.Plant)
            {
                h.tilled041=Math.Min(h.cells041,progress*h.cells041/50);
                h.seeded041=Math.Max(0,(progress-50)*h.cells041/50);
            }
            else h.cut041=progress*h.cells041/100;
            if(frame!=h.FieldFrame041)revision++;
        }

        int Reap041(House h,Person p)
        {
            int amount=w.weather.Yield(p.farming);
            int area=h.parcel041==0?h.cells041:h.seeded041;
            int potential=amount*area*h.quality041/2000;
            int grain=potential*h.soil041*h.integrity041/10000;
            w.lostGrain041+=Math.Max(0,potential-grain);
            h.cut041=h.cells041;
            h.tilled041=h.seeded041=0;
            h.soil041=Math.Max(60,h.soil041-4);
            h.fallow041=w.minute+120;
            return grain;
        }
    }
}
