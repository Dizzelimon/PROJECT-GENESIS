using System;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class Life
    {
        void PlanSite(int homes)
        {
            if (w.houses.Exists(h => h.kind == Structure.Site))
                return;
            int n = w.Alive;
            int fields = seedFloor / 2;
            Structure next;
            if (fields * 11 < n || fields * 7 < n && w.food < n * 3)
                next = Structure.Field;
            else if (homes * 4 <= n + 1)
                next = Structure.Home;
            else if (capacity < n * 13 || w.food + w.grain + w.flour > capacity * 9 / 10)
                next = Structure.Depot;
            else
                return;
            if (Wood < 4 || Stone < 2)
                return;
            for (int ring = 1; ring <= 8; ring++)
                for (int x = -ring; x <= ring; x++)
                    for (int z = -ring; z <= ring; z++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != ring)
                            continue;
                        Cell center = w.center.Offset(x * 6, z * 6);
                        if (w.houses.Exists(h => h.at.Equals(center)))
                            continue;
                        if (TrySite(center, next))
                            return;
                    }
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
                if (tenant != null && crowd > 1)
                {
                    MoveIn(tenant, h.id, text["Crowded"]);
                    var mate = w.Citizen(tenant.partnerId);
                    if (mate != null)
                        MoveIn(mate, h.id, text["Crowded"]);
                    foreach (var p in w.people)
                        if (!p.dead && (p.guardianId == tenant.id || mate != null && p.guardianId == mate.id))
                            MoveIn(p, h.id, text["Crowded"]);
                }
            }
            Inventory();
            nav = new Navigation(w, atlas, edits);
        }
    }
}
