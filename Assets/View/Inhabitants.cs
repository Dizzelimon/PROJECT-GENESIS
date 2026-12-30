using UnityEngine;
using System.Collections.Generic;
namespace Genesis
{
    public sealed class Inhabitants : System.IDisposable
    {
        readonly Life simulation;
        readonly WorldView view;
        readonly World w;
        GameObject town;
        sealed class Lot
        {
            public (Structure, int, int, int) key;
            public GameObject facade, goods;
            public (int, int, int) stock;
        }
        readonly Dictionary<int, Lot> lots = new Dictionary<int, Lot>();
        void VillageFrame()
        {
            if (!town) town = new GameObject("Village");
            town.transform.position = view.Local(w.center.x, w.center.z, 0);
            foreach (var h in w.houses)
            {
                if (!lots.TryGetValue(h.id, out var lot))
                    lots[h.id] = lot = new Lot();
                var key = (h.kind, h.style, Models.Growth(h), h.progress);
                var pos = Position(h.at) - town.transform.position;
                if (!lot.facade || lot.key != key)
                {
                    WorldView.Release(lot.facade);
                    WorldView.Release(lot.goods);
                    lot.goods = null;
                    lot.stock = default;
                    var m = new Voxels();
                    Models.Building(m, h, 0, 0, 0, w.seed);
                    lot.facade = view.Draw("Building", m, view.solid, pos, town.transform);
                    lot.key = key;
                }
                if (h.kind != Structure.Depot) continue;
                var stock = (Models.Stock(w.food, 32), Models.Stock(w.wood, 8), Models.Stock(w.stone, 6));
                if (lot.stock == stock) continue;
                WorldView.Release(lot.goods);
                var goods = new Voxels();
                Models.Stores(goods, w.food, w.wood, w.stone);
                lot.goods = goods.points.Count == 0 ? null : view.Draw("Stores", goods, view.solid, pos, town.transform);
                lot.stock = stock;
            }
        }
        sealed class Batch
        {
            public Mesh mesh;
            public Matrix4x4[] poses = new Matrix4x4[128];
            public int count;
        }
        readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>();
        readonly Dictionary<int, Vector3> positions = new Dictionary<int, Vector3>();
        Cell lastOrigin;
        float Y(Cell p) => simulation.atlas.Read(p, simulation.edits).y * Atlas.Rise;
        public Vector3 Position(Cell p) => view.Local(p.x + .5, p.z + .5, Y(p));
        public Inhabitants(Life life, WorldView view)
        {
            simulation = life;
            this.view = view;
            w = life.w;
            life.TerrainChanged = p =>
            {
                var id = Atlas.Chunk(p);
                view.grid.Invalidate(id);
            };
        }
        void Place(int id, Cell at, int style, bool moving, Cell next, float dt, Species? species = null)
        {
            int step = moving ? (w.minute % 2 == 0 ? 1 : -1) : 0;
            int k = species.HasValue ? 100 + (int)species.Value : style * 3 + step + 1;
            if (!batches.TryGetValue(k, out Batch b))
            {
                b = new Batch { mesh = Geometry.Upload(Models.Actor(style, step, species)) };
                batches.Add(k, b);
            }
            Vector3 to = Position(at);
            to.x += (id % 5 - 2) * .14f;
            to.z += (id % 7 - 3) * .094f;
            if (positions.TryGetValue(id, out var old) && (to - old).sqrMagnitude < 8)
                to = Vector3.Lerp(old, to, 1 - Mathf.Exp(-dt * 22));
            positions[id] = to;
            var rotation = moving ? Quaternion.LookRotation(new Vector3(next.x - at.x, 0, next.z - at.z)) : Quaternion.Euler(0, id * 47 % 360, 0);
            float scale = species == Species.Hare ? .56f : 1;
            if (b.count == b.poses.Length)
                System.Array.Resize(ref b.poses, b.count * 2);
            b.poses[b.count++] = Matrix4x4.TRS(to, rotation, Vector3.one * scale);
        }
        public Animal wildSelection;
        readonly List<Animal> locals = new List<Animal>();
        Vector3 Grazing(Animal a)
        {
            float t = (a.id + w.minute) % 96 / 48f;
            return Vector3.Lerp(Position(a.at), Position(a.range), 1 - Mathf.Abs(1 - t));
        }
        public void Frame(float dt, int radius)
        {
            bool near = (Position(w.center) - view.eye.transform.position).sqrMagnitude < Mathf.Pow(radius * 24 + 110, 2);
            if (town)
                town.SetActive(near);
            locals.Clear();
            foreach (var flock in view.fauna.Values)
                foreach (var a in flock)
                {
                    if (a.at.Distance(w.center) < 45)
                        continue;
                    locals.Add(a);
                    int k = 100 + (int)a.species;
                    if (!batches.TryGetValue(k, out Batch b))
                    {
                        b = new Batch { mesh = Geometry.Upload(Models.Actor(0, 0, a.species)) };
                        batches.Add(k, b);
                    }
                    if (b.count == b.poses.Length)
                        System.Array.Resize(ref b.poses, b.count * 2);
                    b.poses[b.count++] = Matrix4x4.TRS(Grazing(a), Quaternion.Euler(0, (a.id + w.minute) % 96 < 48 ? 90 : -90, 0), Vector3.one * (a.species == Species.Hare ? .56f : 1));
                }
            if (near)
            {
                if (!lastOrigin.Equals(view.origin))
                {
                    positions.Clear();
                    lastOrigin = view.origin;
                }
                VillageFrame();
                foreach (var p in w.people)
                    if (!p.dead)
                    {
                        bool moving = p.path.Count > 0;
                        Place(p.id, p.at, p.look % 12, moving, moving ? p.path[p.path.Count - 1] : p.at, dt);
                    }
                foreach (var a in w.animals)
                    Place(a.id, a.at, 0, false, a.at, dt, a.species);
            }
            else
                positions.Clear();
            foreach (var b in batches.Values)
            {
                if (b.count > 0)
                    Graphics.DrawMeshInstanced(b.mesh, 0, view.solid, b.poses, b.count);
                b.count = 0;
            }
        }
        public int Pick(Vector3 mouse)
        {
            var ray = view.eye.ScreenPointToRay(mouse);
            float best = float.MaxValue;
            int hit = 0;
            void Test(int id, Vector3 point, float height, float width)
            {
                var bounds = new Bounds(point + Vector3.up * (height * .5f), new Vector3(width, height, width));
                if (bounds.IntersectRay(ray, out float d) && d < best)
                {
                    hit = id;
                    best = d;
                }
            }
            foreach (var p in w.people)
                if (!p.dead && positions.TryGetValue(p.id, out var pos))
                    Test(p.id, pos, 1.55f, .94f);
            foreach (var a in w.animals)
                if (positions.TryGetValue(a.id, out var at))
                    Test(a.id, at, 1, 1);
            foreach (var h in w.houses)
                Test(h.id, Position(h.at), h.kind == Structure.Field ? .6f : h.kind == Structure.Hearth ? 1 : 3.3f, 3.55f);
            wildSelection = null;
            foreach (var a in locals)
            {
                float old = best;
                Test(-1, Grazing(a), 1, 1);
                if (best < old)
                    wildSelection = a;
            }
            return hit;
        }
        public void Dispose()
        {
            simulation.TerrainChanged = null;
            WorldView.Release(town);
            foreach (var b in batches.Values)
                Object.Destroy(b.mesh);
        }
    }
}
