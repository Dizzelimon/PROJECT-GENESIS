using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    public sealed partial class Inhabitants
    {
        GameObject region041, regionWater041;
        Cell origin041, chunk041;
        int hour041 = -1, radius041, wall041 = -1, gate041 = -1, natureRev041 = -1, faithSig041 = -1;
        View03 cachedView03;
        View04 cachedView04;
        readonly HashSet<Cell> wallLookup041 = new HashSet<Cell>();
        readonly HashSet<Cell> campCells041 = new HashSet<Cell>();

        void DisposeRegion041()
        {
            WorldView.Release(region041);
            WorldView.Release(regionWater041);
            region041 = null;
            regionWater041 = null;
            cachedView03 = null;
            cachedView04 = null;
            hour041 = -1;
            natureRev041 = -1;
            faithSig041 = -1;
        }

        int ComputeFaithSignature041()
        {
            if (w.beliefs04 == null || w.beliefs04.faiths == null) return 0;
            int sig = w.beliefs04.faiths.Count * 31;
            for (int i = 0; i < w.beliefs04.faiths.Count; i++)
            {
                var f = w.beliefs04.faiths[i];
                if (f == null) continue;
                int stage = f.faded ? 0 : f.authority >= 75 ? 3 : f.authority >= 45 ? 2 : 1;
                sig = sig * 17 + stage + (i + 1) * 7;
            }
            return sig;
        }

        Cell PickShrineCell041(Cell center, bool isHome)
        {
            int d = isHome ? 13 : 7;
            Cell[] candidates =
            {
                center.Offset(-d, d),
                center.Offset(d, -d),
                center.Offset(d, d),
                center.Offset(-d, -d)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                var c = candidates[i];
                if (simulation.atlas.Read(c, simulation.edits).Wet) continue;
                bool blocked = wallLookup041.Contains(c);
                if (!blocked && isHome)
                {
                    for (int h = 0; h < w.houses.Count; h++)
                        if (w.houses[h].at.Distance(c) < 5) { blocked = true; break; }
                }
                if (!blocked) return c;
            }
            return candidates[0];
        }

        void RegionalFrame041(int radius)
        {
            var point = Flight04.Position(w.camera);
            var chunk = Atlas.Chunk(point);
            int hour = w.minute / 60;
            int wall = w.village041.wall.Count;
            int gate = w.village041.gateRevision;
            int natureRev = w.nature04.revision;
            int faithSig = ComputeFaithSignature041();

            if (origin041.Equals(view.origin) && chunk041.Equals(chunk) && hour041 == hour &&
                radius041 == radius && wall041 == wall && gate041 == gate &&
                natureRev041 == natureRev && faithSig041 == faithSig)
                return;

            gate041 = gate;
            hour041 = hour;
            radius041 = radius;
            wall041 = wall;
            natureRev041 = natureRev;
            faithSig041 = faithSig;
            chunk041 = chunk;
            origin041 = view.origin;

            int reach = (radius + 1) * Atlas.Size;
            var min = point.Offset(-reach, -reach);
            var max = point.Offset(reach, reach);

            var solid = new Voxels();
            var floodWater = new Voxels();

            // 1. Auto-joined Fortification Walls, Corner Watch-Bastions & Open/Closed Gatehouses!
            if (wall > 0)
            {
                wallLookup041.Clear();
                for (int i = 0; i < w.village041.wall.Count; i++)
                {
                    var seg = w.village041.wall[i];
                    if (seg.condition > 0)
                        wallLookup041.Add(seg.at);
                }
                for (int i = 0; i < w.village041.wall.Count; i++)
                {
                    var s = w.village041.wall[i];
                    if (s.condition <= 0 || s.at.Distance(point) > reach * 2) continue;
                    int mask =
                        (wallLookup041.Contains(s.at.Offset(1, 0)) ? 1 : 0) |
                        (wallLookup041.Contains(s.at.Offset(-1, 0)) ? 2 : 0) |
                        (wallLookup041.Contains(s.at.Offset(0, 1)) ? 4 : 0) |
                        (wallLookup041.Contains(s.at.Offset(0, -1)) ? 8 : 0);
                    bool fallbackVertical = Mathf.Abs(s.at.x - w.center.x) == 16;
                    var p = Position(s.at);
                    Art04Models.WallSegment(solid, s, p.x, p.y, p.z, mask, fallbackVertical);
                }
            }

            // 2. Frontier03 Remote Cultural Settlements, Caravans, Family Migration Wagons & Armies!
            cachedView03 = simulation.FrontierView03(min, max, cachedView03);
            for (int i = 0; i < cachedView03.marks.Count; i++)
            {
                var q = cachedView03.marks[i];
                if (q.kind == "building" && q.id.StartsWith("c/"))
                {
                    string cityId = Art04Models.ExtractCityId(q.id);
                    int culture = Art04Models.CultureOfCity(cityId);
                    var p = Position(q.at);
                    int hash = (int)Dice.Hash(w.seed, q.at.x, q.at.z);
                    var owner=w.frontier03.cities.Find(t=>t.id==cityId);
                    if(owner==null)continue;
                    if(owner.population==0)
                        Art04Models.RuinOrRepair(solid,q.key,"abandoned",0,p.x,p.y,p.z,hash);
                    else if(q.amount>0)
                        Art04Models.RuinOrRepair(solid,q.key,"repair",q.amount,p.x,p.y,p.z,hash);
                    else Art04Models.CulturalBuilding(solid, culture, q.key, p.x, p.y, p.z, hash);
                }
                else if (q.kind == "cart" || q.kind == "army" || q.kind == "move")
                {
                    var p = Position(q.at);
                    Art04Models.Traveler(solid, q.kind, q.key, q.amount, p.x, p.y, p.z);
                }
            }

            // 3. Active Cultural Shrines & Sanctuaries from Beliefs04 (3 tiers + 3 distinct geometric symbols)!
            if (w.beliefs04 != null && w.beliefs04.faiths != null && w.beliefs04.faiths.Count > 0)
            {
                for (int i = 0; i < w.beliefs04.faiths.Count; i++)
                {
                    var f = w.beliefs04.faiths[i];
                    if (f == null || f.faded) continue;
                    var city = w.frontier03.cities.Find(c => c.id == f.city);
                    if (city == null || city.population==0) continue;
                    int culture = Art04Models.CultureOfCity(f.city);
                    int stage = f.authority >= 75 ? 2 : f.authority >= 45 ? 1 : 0;
                    int symbolKind = f.symbol == "Серебряная капля" ? 1 : f.symbol == "Два кольца" ? 2 : 0;
                    Cell shrineAt = PickShrineCell041(city.at, f.city == "c/1");
                    if (shrineAt.x < min.x || shrineAt.z < min.z || shrineAt.x > max.x || shrineAt.z > max.z)
                        continue;
                    var p = Position(shrineAt);
                    Art04Models.Shrine(solid, culture, stage, symbolKind, p.x, p.y, p.z);
                }
            }

            // 4. Nature04 Hazards, Translucent Flood Pools, Ruins, Repair Scaffolding, Evacuation Camps & Wild Herds!
            cachedView04 = simulation.NatureView04(min, max, cachedView04);
            campCells041.Clear();
            for (int i = 0; i < cachedView04.marks.Count; i++)
            {
                var q = cachedView04.marks[i];
                int hash = (int)Dice.Hash(w.seed + 91, q.at.x, q.at.z);
                if (q.kind == "ruin")
                {
                    var p = Position(q.at);
                    Art04Models.RuinOrRepair(solid, q.key, q.phase, q.amount, p.x, p.y, p.z, hash);
                }
                else if (q.kind == "evacuation")
                {
                    // Deduplicate tents per shelter cell so displaced families form clean camp clusters!
                    if (campCells041.Add(q.target))
                    {
                        var p = Position(q.target);
                        Art04Models.EvacuationTent(solid, p.x + .95f, p.y, p.z + .95f, hash);
                    }
                }
                else if (q.kind == "herd")
                {
                    var p = Position(q.at);
                    Art04Models.WildHerd(solid, q.amount, p.x, p.y, p.z, hash);
                }
                else if (q.kind == "land")
                {
                    var p = Position(q.at);
                    Art04Models.HazardLand(solid, floodWater, q.at, q.water, q.ash, q.snow, q.burn, p.x, p.y, p.z);
                }
                else if (q.kind == "front" && (q.key == "fire" || q.key == "eruption"))
                {
                    var p = Position(q.at);
                    solid.surface = Voxels.Flame;
                    solid.mat = Voxels.MatDefault;
                    solid.Box(p.x, p.y + .05f, p.z, .54f, .52f, .50f, 0xe84b14, Voxels.FaceNoBottom);
                    solid.Box(p.x + .08f, p.y + .18f, p.z - .06f, .32f, .64f, .32f, 0xffb838);
                    solid.Reset();
                }
            }

            WorldView.Release(region041);
            WorldView.Release(regionWater041);
            region041 = solid.points.Count == 0 ? null : view.Draw("Region", solid, view.solid, Vector3.zero);
            regionWater041 = floodWater.points.Count == 0 ? null : view.Draw("RegionWater", floodWater, view.water, Vector3.zero);
        }
    }
}
