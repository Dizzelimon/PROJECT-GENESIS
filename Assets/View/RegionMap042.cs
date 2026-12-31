using System;
using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    public sealed partial class WorldView
    {
        World regionWorld042;
        int streetHour042=-1, signature042=-1;
        readonly Dictionary<Cell,List<Edit>> streets042=new Dictionary<Cell,List<Edit>>();

        // Visual footprint of the regional simulation. Keep timber, ownership and
        // actual player terrain edits in the authoritative world untouched.
        void UpdateStreets042(int minute)
        {
            if(streetHour042==minute/60)return;
            streetHour042=minute/60;
            int signature=0;
            foreach(var c in regionWorld042.frontier03.cities)
                signature=unchecked(signature*397+c.buildings.Count*4+c.queue.Count*2+(c.population>0?1:0));
            if(signature==signature042)return;
            signature042=signature;
            var changed=new HashSet<Cell>(streets042.Keys);
            streets042.Clear();
            var cells=new Dictionary<Cell,Cover>();
            foreach(var c in regionWorld042.frontier03.cities)
            {
                if(c.id=="c/1")continue;
                foreach(var b in c.buildings)
                {
                    if(c.population>0)
                    {
                        var p=b.at.Offset(0,-1);
                        while(p.x!=c.at.x)
                        {
                            cells[p]=Cover.Road;
                            p=p.Offset(Math.Sign(c.at.x-p.x),0);
                        }
                        while(p.z!=c.at.z)
                        {
                            cells[p]=Cover.Road;
                            p=p.Offset(0,Math.Sign(c.at.z-p.z));
                        }
                    }
                    cells[b.at]=Cover.Bare;
                    if(c.population==0)continue;
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    {
                        var at=b.at.Offset(i,j);
                        if(!cells.ContainsKey(at))cells.Add(at,Cover.Bare);
                    }
                }
            }
            foreach(var item in cells)
            {
                var cell=item.Key;
                var tile=map.Read(cell);
                if(tile.Wet)continue;
                var edit=new Edit{at=cell,height=tile.y,cover=item.Value};
                // Include one column of halo for a consistent seam at chunk edges.
                var lo=Atlas.Chunk(cell.Offset(-1,-1)); var hi=Atlas.Chunk(cell.Offset(1,1));
                for(int i=lo.x;i<=hi.x;i++)for(int j=lo.z;j<=hi.z;j++)
                {
                    var key=new Cell(i,j);
                    if(!streets042.TryGetValue(key,out var list))streets042.Add(key,list=new List<Edit>());
                    list.Add(edit);
                    changed.Add(key);
                }
            }
            foreach(var key in changed)if(grid.Contains(key))grid.Invalidate(key);
        }
    }

    public sealed partial class GenesisGame
    {
        readonly List<Rect> labels042=new List<Rect>();
        bool OverRegion042(float x,float y)
        {
            if(metrics||district041||journal||roster||selected!=0)return false;
            foreach(var rect in labels042)if(rect.Contains(new Vector2(x,y)))return true;
            return false;
        }

        bool PickCity042(Vector3 mouse)
        {
            var ray=view.eye.ScreenPointToRay(mouse);
            float best=float.MaxValue;
            int city=-1;
            var cities=W.frontier03.cities;
            for(int i=1;i<cities.Count;i++)
            {
                var c=cities[i];
                if(c.at.Distance(Flight04.Position(W.camera))>160)continue;
                foreach(var b in c.buildings)
                {
                    if(!view.grid.Contains(Atlas.Chunk(b.at)))continue;
                    var bounds=new Bounds(population.Position(b.at)+Vector3.up,new Vector3(2.6f,2.7f,2.6f));
                    if(bounds.IntersectRay(ray,out float d) && d<best){best=d;city=i;}
                }
            }
            if(city<0)return false;
            EnterEra042(city);
            return true;
        }

        void RegionLabels042()
        {
            labels042.Clear();
            var cities=W.frontier03.cities;
            var observer=Flight04.Position(W.camera);
            for(int i=1;i<cities.Count;i++)
            {
                var c=cities[i];
                if(observer.Distance(c.at)>180 || !view.grid.Contains(Atlas.Chunk(c.at)))continue;
                var screen=view.eye.WorldToScreenPoint(population.Position(c.at)+Vector3.up*3.4f);
                if(screen.z<=0)continue;
                var rect=new Rect(screen.x/Scale-102,height-screen.y/Scale-35,204,44);
                if(rect.x<9 || rect.xMax>width-9 || rect.y<65 || rect.yMax>height-76 ||
                   rect.x<184&&rect.yMax>height-330 || labels042.Exists(q=>q.Overlaps(rect)))continue;
                labels042.Add(rect);
                Art03Chrome.DrawPill(rect,.96f);
                Text(rect.x,rect.y+2,rect.width,21,c.name,button,c.population>0?Gold:Muted);
                string info=c.population==0?"Заброшено":c.population+" чел.  ·  "+CityLaw042(c);
                Text(rect.x,rect.y+21,rect.width,19,info,centerSmall,c.population==0?danger042:Mint);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))EnterEra042(i);
            }
            // Keep a visible entry to regional events, including old saves without the new log.
            var bounds=new Rect(12,65,262,46);
            labels042.Add(bounds);
            Art03Chrome.DrawPill(bounds,.95f);
            string law=cities.Count>0?CityLaw042(cities[0]):"Поселение";
            Text(24,68,240,20,law+"   ·   "+Towns042(W)+" поселений",statStyle,Gold);
            int wars=0;foreach(var d in W.story03.relations)if(d.treaty=="war")wars++;
            Text(24,88,240,19,wars>0?"Сейчас войн в регионе · "+wars+"   ›":
                "Здания "+W.houses.Count+"   ·   Рождения "+W.births+"   ·   Смерти "+W.deaths,small,wars>0?danger042:Mint);
            if(GUI.Button(bounds,GUIContent.none,GUIStyle.none))EnterEra042();
        }
    }
}
