using UnityEngine;
using System.Collections.Generic;
namespace Genesis
{
    public sealed class Inhabitants : System.IDisposable
    {
        public int Visible { get; private set; }
        readonly Plane[] planes = new Plane[6];
        readonly Life simulation;
        readonly WorldView view;
        readonly World w;
        GameObject town;
        sealed class Lot
        {
            public (Structure, int, int, int) key;
            public GameObject facade, goods;
            public readonly List<Bounds> solids = new List<Bounds>();
            public void Collect(Voxels m)
            {
                solids.Clear();
                // Facades use axis-aligned quads. Retain only their bounds for ray picking.
                for (int i = 0; i < m.points.Count; i += 4)
                {
                    var v = m.points[i];
                    var b = new Bounds(new Vector3(v.x, v.y, v.z), Vector3.zero);
                    var end = m.points[i + 2];
                    b.Encapsulate(new Vector3(end.x, end.y, end.z));
                    b.Expand(.002f);
                    solids.Add(b);
                }
            }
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
                    lot.Collect(m);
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
        readonly Dictionary<(Part, int, Job, int, Species), Batch> batches =
            new Dictionary<(Part, int, Job, int, Species), Batch>();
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
        readonly HashSet<int> walkingLast = new HashSet<int>();
        readonly Dictionary<int, Quaternion> facing = new Dictionary<int, Quaternion>();
        readonly Dictionary<Cell, int> crowd = new Dictionary<Cell, int>();
        float animationTime;
        bool fast;
        static Matrix4x4 Joint(float x, float y, float z, float pitch = 0) =>
            Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, 0, 0), Vector3.one);

        void Instance(Part part, Matrix4x4 pose, int k = 0, Job job = 0, int stage = 1, Species animal = 0)
        {
            var location = pose.GetColumn(3);
            foreach (var plane in planes)
                if (plane.GetDistanceToPoint(location) < -1.6f) return;
            Visible++;
            var key = (part, k, job, stage, animal);
            if (!batches.TryGetValue(key, out var b))
                batches[key] = b = new Batch { mesh = Geometry.Upload(Models.Piece(part, k, job, animal, stage)) };
            if (b.count == 1023)
            {
                Graphics.DrawMeshInstanced(b.mesh, 0, view.solid, b.poses, b.count);
                b.count = 0;
            }
            if (b.count == b.poses.Length)
                System.Array.Resize(ref b.poses, System.Math.Min(1023, b.count * 2));
            b.poses[b.count++] = pose;
        }

        Matrix4x4 Pose(int id, Cell at, Cell next, float dt, Vector3 size, out bool moving)
        {
            Vector3 to = Position(at);
            // Remain in the current cell. Never interpolate a shortcut across corners.
            if (crowd[at] > 1)
            {
                float a = id * 2.4f;
                to += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .245f;
            }
            Vector3 dir = new Vector3(next.x - at.x, 0, next.z - at.z);
            moving = false;
            if (positions.TryGetValue(id, out var old))
            {
                var delta = to - old;
                bool straight = Mathf.Abs(delta.x) < .3f || Mathf.Abs(delta.z) < .3f;
                if (dt == 0)
                {
                    to = old;
                    moving = walkingLast.Contains(id);
                }
                else if (straight && delta.sqrMagnitude < 2.1f && !fast)
                {
                    if (dir == Vector3.zero && delta.sqrMagnitude > .09f)
                        dir = new Vector3(delta.x, 0, delta.z);
                    moving = delta.sqrMagnitude > .01f;
                    to = Vector3.Lerp(old, to, 1 - Mathf.Exp(-dt * 22));
                }
            }
            if (moving) walkingLast.Add(id);
            else walkingLast.Remove(id);
            positions[id] = to;
            var target = dir.sqrMagnitude > .001f ? Quaternion.LookRotation(dir) : Quaternion.Euler(0, id * 47 % 360, 0);
            if (facing.TryGetValue(id, out var prev))
                target = Quaternion.Slerp(prev, target, 1 - Mathf.Exp(-dt * 19));
            facing[id] = target;
            return Matrix4x4.TRS(to, target, size);
        }

        void Villager(Person p, float dt, int age)
        {
            int k = Models.Look(p), stage = Models.Stage(age);
            var cargo = Models.Cargo(p);
            bool walking = p.path.Count > 0;
            Cell next = walking ? p.path[p.path.Count - 1] : p.at;
            var goal = p.goal;
            if (!walking && (goal == ActionKind.Harvest || goal == ActionKind.Plant || goal == ActionKind.Build ||
                goal == ActionKind.Deliver || goal == ActionKind.Drink || goal == ActionKind.Eat))
                next = p.at.Offset(0, 1);
            var size = stage == 0 ? new Vector3(.73f, .66f, .73f) : stage == 2 ? new Vector3(1, .92f, 1) : Vector3.one;
            var root = Pose(p.id, p.at, next, dt, size, out bool moving);
            walking |= moving;
            float wave = fast ? 0 : Mathf.Sin(animationTime * (walking ? 14 : 6) + p.id);
            float stride = walking ? (fast ? 18 : wave * 32) : 0;
            float lean = stage == 2 ? 10 : 0, arm = 0, left = 0, sit = 0;
            Job tool = p.job;
            if (!walking)
            {
                switch (goal)
                {
                    case ActionKind.Rest:
                    case ActionKind.Sleep: sit = .29f; lean = goal == ActionKind.Sleep ? 34 : -9; break;
                    case ActionKind.Chop:
                    case ActionKind.Mine:
                    case ActionKind.Forge:
                    case ActionKind.Build:
                        tool = goal == ActionKind.Chop ? Job.Woodcutter : goal == ActionKind.Mine ? Job.Mason : Job.Builder;
                        arm = 77 + wave * 62; left = 39 + wave * 27; lean += 12 - wave * 10; break;
                    case ActionKind.Plant:
                    case ActionKind.Harvest: tool = Job.Farmer; lean = 36 + wave * 12; arm = 72 - wave * 24; left = 48; break;
                    case ActionKind.Tend: tool = Job.Shepherd; lean = 22; arm = 61 + wave * 17; left = 43; break;
                    case ActionKind.Mill:
                    case ActionKind.Bake: lean = 22; arm = 59 + wave * 18; left = 59 + wave * 18; break;
                    case ActionKind.Care:
                    case ActionKind.Learn:
                    case ActionKind.Chat:
                    case ActionKind.Help: arm = 57 + wave * 22; left = 28 - wave * 22; break;
                    case ActionKind.Eat:
                    case ActionKind.Drink: arm = 123 + wave * 16; break;
                }
            }
            var body = root * Joint(0, .42f - sit, 0, lean) * Joint(0, -.42f, 0);
            Instance(Part.Body, body, k, p.job, stage);
            if (cargo.HasValue)
            {
                float drop = !walking && goal == ActionKind.Deliver ? Mathf.Clamp01(1 - p.remaining / 6f) : 0;
                arm = left = 67 - 34 * drop;
                Instance(cargo.Value, body * Joint(0, .67f - .22f * drop, .37f));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                Instance(Part.Boot, root * Joint(i * .1f, .42f - sit, 0, sit > 0 ? -77 : i * stride));
                float lift = walking && !cargo.HasValue ? i * stride * .78f : i > 0 ? arm : left;
                var hand = body * Joint(i * .26f, .79f, 0, -lift);
                Instance(Part.Sleeve, hand, k);
                if (i > 0 && !cargo.HasValue && sit == 0 && (walking || arm > 0 && goal != ActionKind.Chat &&
                    goal != ActionKind.Care && goal != ActionKind.Learn && goal != ActionKind.Mill &&
                    goal != ActionKind.Bake && goal != ActionKind.Help && goal != ActionKind.Eat && goal != ActionKind.Drink))
                    Instance(Part.Tool, hand, 0, tool);
            }
        }

        void Beast(Animal a, Matrix4x4 root, bool walking)
        {
            float wave = fast ? 0 : Mathf.Sin(animationTime * (walking ? 13 : 1.7f) + a.id);
            Instance(Part.Fur, root, animal: a.species);
            Instance(Part.Muzzle, root * Joint(0, .56f, .34f, walking ? wave * 6 : 22 + wave * 27), animal: a.species);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Instance(Part.Hoof, root * Joint(i * .17f, .3f, j * .27f, walking ? i * j * wave * 28 : 0));
        }

        public Animal wildSelection;
        readonly List<Animal> locals = new List<Animal>();
        Vector3 Grazing(Animal a)
        {
            float t = (a.id + w.minute) % 96 / 48f;
            return Vector3.Lerp(Position(a.at), Position(a.range), 1 - Mathf.Abs(1 - t));
        }
        public void Frame(float dt, int radius, PresentationFrame frame, int speed)
        {
            Visible = 0;
            GeometryUtility.CalculateFrustumPlanes(view.eye, planes);
            animationTime += dt;
            fast = speed >= 20;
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
                    var root = Matrix4x4.TRS(Grazing(a), Quaternion.Euler(0, (a.id + w.minute) % 96 < 48 ? 90 : -90, 0),
                        Vector3.one * (a.species == Species.Hare ? .56f : 1));
                    Beast(a, root, !a.at.Equals(a.range));
                }
            if (near)
            {
                if (!lastOrigin.Equals(view.origin))
                {
                    positions.Clear();
                    lastOrigin = view.origin;
                }
                VillageFrame();
                foreach (var lot in lots.Values)
                {
                    if (lot.facade.GetComponent<MeshRenderer>().isVisible) Visible++;
                    if (lot.goods && lot.goods.GetComponent<MeshRenderer>().isVisible) Visible++;
                }
                crowd.Clear();
                void Count(Cell cell) { crowd.TryGetValue(cell, out int n); crowd[cell] = n + 1; }
                foreach (var p in w.people) if (!p.dead) Count(p.at);
                foreach (var a in w.animals) Count(a.at);
                foreach (var p in w.people)
                    if (!p.dead)
                        Villager(p, dt, frame.ageYears.TryGetValue(p.id, out int age) ? age : p.Age(w.Day));
                foreach (var a in w.animals)
                {
                    var root = Pose(a.id, a.at, a.at, dt, Vector3.one * (a.species == Species.Hare ? .56f : 1), out var moving);
                    Beast(a, root, moving);
                }
            }
            else
            {
                positions.Clear();
                facing.Clear();
                walkingLast.Clear();
            }
            foreach (var b in batches.Values)
            {
                if (b.count > 0)
                    Graphics.DrawMeshInstanced(b.mesh, 0, view.solid, b.poses, b.count);
                b.count = 0;
            }
        }
        public Vector3 Anchor(int id, Cell at) => id < 0 && wildSelection != null ? Grazing(wildSelection) :
            positions.TryGetValue(id, out var pos) ? pos : Position(at);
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
            if (town && town.activeSelf)
                foreach (var h in w.houses)
                {
                    if (!lots.TryGetValue(h.id, out var lot)) continue;
                    var local = new Ray(ray.origin - lot.facade.transform.position, ray.direction);
                    if (!lot.facade.GetComponent<MeshFilter>().sharedMesh.bounds.IntersectRay(local)) continue;
                    foreach (var wall in lot.solids)
                        if (wall.IntersectRay(local, out float d) && d < best)
                        {
                            best = d;
                            hit = h.id;
                        }
                }
            wildSelection = null;
            foreach (var a in locals)
            {
                float old = best;
                Test(-1, Grazing(a), 1, 1);
                if (best < old)
                    wildSelection = a;
            }
            if (hit != 0)
                for (float d = .2f; d < best - .1f; d += .32f)
                {
                    var q = ray.GetPoint(d);
                    if (q.y < Y(view.origin.Offset(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.z)))) return 0;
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
