using System;
using System.Linq;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class Life
    {
        partial void CheckRegionalSite042(Cell center, ref bool taken);
        bool OutsideDistrict042(Cell center)
        {
            bool taken=false;
            CheckRegionalSite042(center,ref taken);
            return taken;
        }
        void PlanSite(int homes)
        {
            int n=w.Alive;
            if(n<2) return;
            if(w.village041.initialized && w.food==0)w.village041.obstacle="Не хватает еды для строителей";
            var civic=w.village041;
            var council=w.Mayor041();
            civic.applicants.RemoveAll(id=>w.Citizen(id)?.dead!=false);
            foreach(var vacant in w.houses.Where(h=>h.kind==Structure.Home && h.integrity041>=50 &&
                !w.people.Exists(p=>!p.dead && p.home==h.id)))
            {
                if(civic.applicants.Count==0)break;
                var tenant=w.Citizen(civic.applicants[0]);
                SettleFamily041(tenant,vacant);
            }
            int sites=w.houses.Count(h=>h.kind==Structure.Site);
            int limit=Math.Min(3,Math.Max(1,w.people.Count(p=>!p.dead && p.job==Job.Builder)));
            if(sites>=limit) return;
            int fields=seedFloor/2;
            int applicant=civic.applicants.FirstOrDefault(id=>!w.houses.Exists(h=>h.kind==Structure.Site && h.buyer041==id));
            var elder=w.Citizen(council?.elder??0);
            bool Has(Structure k)=>w.houses.Exists(h=>h.kind==k || h.kind==Structure.Site && h.planned==k);
            bool risk=civic.alarmUntil>w.minute;
            var plans=new List<(Structure kind,string reason,int priority)>();
            if(risk && !Has(Structure.Watchtower)) plans.Add((Structure.Watchtower,"Охрана торговой дороги",160));
            bool settled=w.Day>=w.daysPerYear && n>=24;
            if(fields*(settled?7:10)<n || fields*7<n && w.food<3*n)
                plans.Add((Structure.Field,"Не хватает хлеба до следующего урожая",155));
            if(applicant!=0 || homes*(settled?3:4)<=n+1)
                plans.Add((Structure.Home,applicant==0?"Нужен новый жилой квартал":"Семье нужен отдельный двор",140));
            if(capacity<n*13 || w.food+w.grain+w.flour>capacity*9/10)
                plans.Add((Structure.Depot,"Длинная доставка и нехватка мест",128));
            if(w.houses.Count(h=>h.kind==Structure.Well)*30<n)plans.Add((Structure.Well,"Очередь за водой",115));
            if(w.ledger.harvested>0 && !Has(Structure.MillHouse))plans.Add((Structure.MillHouse,"Зерно ждёт помола",95));
            if(w.ledger.ground>0 && !Has(Structure.Bakery))plans.Add((Structure.Bakery,"Семьям нужна печь",90));
            if(w.ledger.wear>8 && !Has(Structure.Workshop))plans.Add((Structure.Workshop,"Износ инструмента",85));
            if(w.grain>2*n && !Has(Structure.Granary))plans.Add((Structure.Granary,"Сохранить урожай",80));
            if(n>=15 && w.ledger.baked>=3 && !Has(Structure.Market))plans.Add((Structure.Market,"Обмен с соседями",70));
            if(settled && w.houses.Count(h=>h.kind==Structure.Market)*45<n)
                plans.Add((Structure.Market,"Торговый двор нового квартала",73));
            if(settled && w.houses.Count(h=>h.kind==Structure.Bakery)*38<n)
                plans.Add((Structure.Bakery,"Печь для дальних улиц",76));
            if(n>=18 && w.unions>0 && !Has(Structure.Hall))plans.Add((Structure.Hall,"Собрания семей",65));
            foreach(var order in plans.OrderByDescending(x=>x.priority+
                (elder?.trait==Trait.Gentle && x.kind==Structure.Home?32:0)+
                (elder?.trait==Trait.Diligent && x.kind==Structure.MillHouse?28:0)))
            {
                if(sites>=limit)break;
                if(w.houses.Exists(h=>h.kind==Structure.Site && h.planned==order.kind))continue;
                if(council!=null)council.motive=order.reason;
                civic.obstacle=Wood<4 || Stone<2?"Для этапа нужно 4 дерева и 2 камня":"Ищем доступный участок";
                if(council!=null)council.obstacle=civic.obstacle;
                if(Wood<4 || Stone<2)return;
                bool placed=false;
                foreach(var center in Plots041(order.kind))
                {
                    if(w.houses.Exists(h=>Math.Abs(h.at.x-center.x)<5 && Math.Abs(h.at.z-center.z)<5) ||
                        civic.wall.Exists(b=>Math.Abs(b.at.x-center.x)<3 && Math.Abs(b.at.z-center.z)<3) ||
                        OutsideDistrict042(center) ||
                        !TrySite(center,order.kind))continue;
                    var site=w.houses.Last();
                    site.reason041=order.reason;site.ordered041=w.minute;site.priority041=order.priority;
                    site.sponsor041=elder?.id??0;
                    if(order.kind==Structure.Home)site.buyer041=applicant;
                    if(council!=null){council.current=site.id;council.obstacle="";}
                    if(elder!=null)
                    {
                        w.Record(text,"Commission041",elder,null,text[order.kind]+" · "+order.reason);
                        w.events.Last().place=site.at;
                    }
                    civic.obstacle="";sites++;placed=true;break;
                }
                if(!placed)break;
            }
        }

        IEnumerable<Cell> Plots041(Structure kind)
        {
            if(kind==Structure.Field)
                foreach(var h in w.houses.Where(q=>q.kind==Structure.Field).ToArray())
                    foreach(int d in new[]{5,-5}) yield return h.at.Offset(d,0);
            for(int ring=kind==Structure.Field?3:1;ring<=10;ring++)
                for(int i=-ring;i<=ring;i++)
                    for(int j=-ring;j<=ring;j++)
                        if(Math.Max(Math.Abs(i),Math.Abs(j))==ring)
                            yield return w.center.Offset(i*6,j*6);
        }

        public bool CancelSite041(int id)
        {
            var h=w.HouseById(id);
            if(h==null || h.kind!=Structure.Site)return false;
            foreach(var p in w.people) if(p.subject==id && p.goal==ActionKind.Build)Release(p);
            // Only undelivered materials can be released. Built stages have already been spent.
            w.houses.Remove(h);
            nav=new Navigation(w,atlas,edits);
            revision++;
            return true;
        }

        void SettleFamily041(Person tenant,House h)
        {
            if(tenant==null || tenant.dead)return;
            h.buyer041=tenant.id;
            w.village041.applicants.Remove(tenant.id);
            MoveIn(tenant,h.id,text["Crowded"]);
            var mate=w.Citizen(tenant.partnerId);
            if(mate!=null && !mate.dead)MoveIn(mate,h.id,text["Together"]);
            foreach(var p in w.people)
                if(!p.dead && (p.guardianId==tenant.id || mate!=null && p.guardianId==mate.id))
                    MoveIn(p,h.id,text["Together"]);
        }

        bool TrySite(Cell center, Structure kind)
        {
            var changed = new Dictionary<Cell, Edit>();
            int grade = atlas.Read(center, edits).y;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    var cell = center.Offset(i, j);
                    var tile = atlas.Read(cell, edits);
                    if (tile.Wet || Math.Abs(tile.y - grade) > 2 || busy.Contains(cell))
                        return false;
                    changed[cell] = new Edit { at = cell, height = grade, cover = j == -2 ? Cover.Road : Cover.Bare };
                }
            foreach (var p in w.people)
                if (!p.dead && (changed.ContainsKey(p.at) || changed.ContainsKey(p.target) || p.path.Exists(changed.ContainsKey)))
                    return false;
            foreach (var a in w.animals)
                if (changed.ContainsKey(a.at))
                    return false;
            var trial = new Dictionary<Cell, Edit>(edits);
            foreach (var e in changed)
                trial[e.Key] = e.Value;
            var h = new House { id = w.nextId, kind = Structure.Site, planned = kind, at = center };
            w.houses.Add(h);
            var proposed = new Navigation(w, atlas, trial);
            bool valid = w.houses.TrueForAll(b => proposed.Reachable(b.Door)) &&
                w.people.TrueForAll(p => p.dead || proposed.Reachable(p.at) && (p.goal == ActionKind.Decide || proposed.Valid(p)));
            if (!valid)
            {
                w.houses.RemoveAt(w.houses.Count - 1);
                return false;
            }
            w.nextId++;
            h.style = w.Roll(1000);
            w.changes.RemoveAll(e => changed.ContainsKey(e.at));
            foreach (var pair in changed)
            {
                edits[pair.Key] = pair.Value;
                w.changes.Add(pair.Value);
                TerrainChanged?.Invoke(pair.Key);
                // Neighbouring chunks also depend on this column through their halo.
                foreach (var d in new[] { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) })
                {
                    var q = pair.Key.Offset(d.x, d.z);
                    if (!Atlas.Chunk(q).Equals(Atlas.Chunk(pair.Key)))
                        TerrainChanged?.Invoke(q);
                }
            }
            nav = proposed;
            revision++;
            w.ledger.newSites++;
            return true;
        }

        void OpenBuilding(House h, Person builder)
        {
            h.kind = h.planned;
            w.ledger.completed++;
            w.Record(text, "Opened", builder, null, text[h.kind]);
            if (h.kind == Structure.Home)
            {
                // Relocate a household together, leaving the builder's address alone.
                Person tenant = null;
                int crowd = 0;
                foreach (var p in w.people)
                {
                    if (p.dead || !p.Adult(w.Day))
                        continue;
                    int count = 0;
                    foreach (var q in w.people)
                        if (!q.dead && q.home == p.home)
                            count++;
                    if (count > crowd)
                    {
                        crowd = count;
                        tenant = p;
                    }
                }
                var requester=w.Citizen(h.buyer041);
                if(requester!=null && !requester.dead)SettleFamily041(requester,h);
                else if(tenant!=null && crowd>1)SettleFamily041(tenant,h);
            }
            h.opened041=w.minute;
            w.Note042("build","c/1",text[h.kind]+" · "+h.reason041+" ("+h.at+")");
            if(h.kind==Structure.Field)
            {
                h.parcel041=w.houses.FirstOrDefault(q=>q.kind==Structure.Field && q!=h && q.at.Distance(h.at)<=6)?.parcel041??h.id;
                if(h.parcel041==0)h.parcel041=h.id;
                h.quality041=atlas.Read(h.at).Fertile?108:82;
            }
            var council=w.Mayor041();
            if(council!=null)
            {
                council.outcome=text[h.kind]+" · сдано на минуте "+w.minute;
                council.trust=Math.Min(100,council.trust+4);
                if(council.current==h.id)council.current=0;
            }
            var road=new Person{at=h.Door};
            if(nav.Route(road,depot.Door))
                foreach(var cell in road.path)
                {
                    if(!edits.TryGetValue(cell,out var edit))
                    {
                        var ground=atlas.Read(cell);
                        if(ground.Wet || ground.Tree || ground.cover==Cover.Rock || ground.cover==Cover.Ore)continue;
                        edit=new Edit{at=cell,height=ground.y,cover=ground.cover};
                    }
                    if(edit.cover==Cover.Road || busy.Contains(cell) ||
                       w.houses.Any(b=>b.kind==Structure.Field && Math.Abs(b.at.x-cell.x)<=2 && Math.Abs(b.at.z-cell.z)<2))continue;
                    edit.cover=Cover.Road;
                    edit.restore=0;
                    edits[cell]=edit;
                    int index=w.changes.FindIndex(q=>q.at.Equals(cell));
                    if(index<0)w.changes.Add(edit);else w.changes[index]=edit;
                    w.village041.roads++;
                    TerrainChanged?.Invoke(cell);
                }
            Inventory();
            nav = new Navigation(w, atlas, edits);
        }
    }
}
