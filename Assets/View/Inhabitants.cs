using UnityEngine;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class Inhabitants : System.IDisposable
    {
        internal Sound.WorldAudio sound041;
        public int Visible { get; private set; }
        readonly Plane[] planes = new Plane[6];
        readonly Life simulation;
        readonly WorldView view;
        readonly World w;
        GameObject town;

        sealed class Lot
        {
            public (Structure, int, int, int, int) key;
            public GameObject facade, goods;
            public MeshRenderer facadeRenderer, goodsRenderer;
            public MeshFilter facadeFilter;
            public readonly List<Bounds> solids = new List<Bounds>();
            public void Collect(Voxels m)
            {
                solids.Clear();
                for (int i = 0; i < m.points.Count; i += 4)
                {
                    var v0 = m.points[i];
                    var b = new Bounds(new Vector3(v0.x, v0.y, v0.z), Vector3.zero);
                    for (int k = 1; k < 4; k++)
                    {
                        var vk = m.points[i + k];
                        b.Encapsulate(new Vector3(vk.x, vk.y, vk.z));
                    }
                    b.Expand(.002f);
                    solids.Add(b);
                }
            }
            public (int, int, int) stock;
        }

        readonly Dictionary<int, Lot> lots = new Dictionary<int, Lot>();
        readonly List<int> staleLotIds = new List<int>();

        void VillageFrame()
        {
            if (!town) town = new GameObject("Village");
            town.transform.position = view.Local(w.center.x, w.center.z, 0);
            if (lots.Count > w.houses.Count)
            {
                staleLotIds.Clear();
                foreach (var id in lots.Keys)
                    if (w.HouseById(id) == null) staleLotIds.Add(id);
                for (int i = 0; i < staleLotIds.Count; i++)
                {
                    int id = staleLotIds[i];
                    WorldView.Release(lots[id].facade);
                    WorldView.Release(lots[id].goods);
                    lots.Remove(id);
                }
            }
            foreach (var h in w.houses)
            {
                if (!lots.TryGetValue(h.id, out var lot))
                    lots[h.id] = lot = new Lot();
                int integrityBand = h.integrity041 <= 0 ? 0 : h.integrity041 < 55 ? 1 : h.integrity041 < 100 ? 2 : 3;
                int fieldState = Models.Growth(h) | (h.fallow041 > 0 ? 4 : 0) | (Mathf.Clamp(h.soil041 / 15, 0, 7) << 3) | (h.FieldFrame041 << 6);
                var key = (h.kind, h.style, fieldState, h.progress, integrityBand);
                var pos = Position(h.at) - town.transform.position;
                if (!lot.facade || lot.key != key)
                {
                    WorldView.Release(lot.facade);
                    WorldView.Release(lot.goods);
                    lot.goods = null;
                    lot.goodsRenderer = null;
                    lot.stock = default;
                    var m = new Voxels();
                    Models.Building(m, h, 0, 0, 0, w.seed);
                    lot.Collect(m);
                    lot.facade = view.Draw("Building", m, view.solid, pos, town.transform);
                    lot.facadeRenderer = lot.facade ? lot.facade.GetComponent<MeshRenderer>() : null;
                    lot.facadeFilter = lot.facade ? lot.facade.GetComponent<MeshFilter>() : null;
                    lot.key = key;
                }
                if (h.kind != Structure.Depot) continue;
                var stock = (Models.Stock(w.food, 32), Models.Stock(w.wood, 8), Models.Stock(w.stone, 6));
                if (lot.stock == stock) continue;
                WorldView.Release(lot.goods);
                var goods = new Voxels();
                Models.Stores(goods, w.food, w.wood, w.stone);
                lot.goods = goods.points.Count == 0 ? null : view.Draw("Stores", goods, view.solid, pos, town.transform);
                lot.goodsRenderer = lot.goods ? lot.goods.GetComponent<MeshRenderer>() : null;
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
        Batch elderRegaliaBatch;
        readonly Dictionary<int, Vector3> positions = new Dictionary<int, Vector3>();
        readonly Dictionary<int, float> stridePhase = new Dictionary<int, float>();
        readonly Dictionary<int, bool> lodFar = new Dictionary<int, bool>();
        readonly Dictionary<int, ActionKind> lastGoal = new Dictionary<int, ActionKind>();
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
        Vector3 eyePos;
        int activeMayorId;

        // Hysteresis LOD bands (enter far > 46u, exit far < 38u) to guarantee zero LOD flickering.
        const float LodEnterSqr = 46f * 46f;
        const float LodExitSqr = 38f * 38f;

        bool IsFarLod(int id, Vector3 worldPos)
        {
            float d2 = (worldPos - eyePos).sqrMagnitude;
            bool wasFar = lodFar.TryGetValue(id, out bool prev) && prev;
            bool nowFar = wasFar ? d2 > LodExitSqr : d2 > LodEnterSqr;
            lodFar[id] = nowFar;
            return nowFar;
        }

        static Matrix4x4 Joint(float x, float y, float z, float pitch = 0, float roll = 0) =>
            Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, 0, roll), Vector3.one);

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

        void InstanceElderRegalia(Matrix4x4 pose)
        {
            var location = pose.GetColumn(3);
            foreach (var plane in planes)
                if (plane.GetDistanceToPoint(location) < -1.6f) return;
            Visible++;
            if (elderRegaliaBatch == null)
                elderRegaliaBatch = new Batch { mesh = Geometry.Upload(Models.ElderRegalia()) };
            if (elderRegaliaBatch.count == elderRegaliaBatch.poses.Length)
                System.Array.Resize(ref elderRegaliaBatch.poses, System.Math.Min(1023, elderRegaliaBatch.count * 2));
            elderRegaliaBatch.poses[elderRegaliaBatch.count++] = pose;
        }

        Matrix4x4 Pose(int id, Cell at, Cell next, float dt, Vector3 size, out bool moving, out float moveSpeed)
        {
            Vector3 to = Position(at);
            // Remain in the current cell. Never interpolate a shortcut across corners.
            if (crowd.TryGetValue(at, out int cnt) && cnt > 1)
            {
                float a = id * 2.4f;
                to += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .245f;
            }
            Vector3 dir = new Vector3(next.x - at.x, 0, next.z - at.z);
            moving = false;
            moveSpeed = 0f;

            if (positions.TryGetValue(id, out var old))
            {
                var delta = to - old;
                Vector2 flat = new Vector2(delta.x, delta.z);
                float flatSqr = flat.sqrMagnitude;
                bool straight = Mathf.Abs(delta.x) < .35f || Mathf.Abs(delta.z) < .35f;

                if (dt == 0)
                {
                    to = old;
                    moving = walkingLast.Contains(id);
                    moveSpeed = moving ? 2.4f : 0f;
                }
                else if (fast)
                {
                    // Smooth fast exponential interpolation on x20 (eliminates harsh teleport jitter!).
                    if (flatSqr > .006f)
                    {
                        moving = true;
                        if (dir == Vector3.zero) dir = new Vector3(delta.x, 0, delta.z);
                    }
                    if (flatSqr < 5.5f)
                    {
                        float kFast = 1 - Mathf.Exp(-dt * 28f);
                        Vector3 nextPos = Vector3.Lerp(old, to, kFast);
                        moveSpeed = Vector2.Distance(new Vector2(old.x, old.z), new Vector2(nextPos.x, nextPos.z)) / Mathf.Max(.0001f, dt);
                        to = nextPos;
                    }
                    else
                    {
                        moveSpeed = 3.6f;
                    }
                }
                else if (straight && flatSqr < 2.25f)
                {
                    if (dir == Vector3.zero && flatSqr > .04f)
                        dir = new Vector3(delta.x, 0, delta.z);
                    moving = flatSqr > .006f;
                    float lerpH = 1 - Mathf.Exp(-dt * 18f);
                    float lerpY = 1 - Mathf.Exp(-dt * 24f);
                    Vector3 nextPos = new Vector3(
                        Mathf.Lerp(old.x, to.x, lerpH),
                        Mathf.Lerp(old.y, to.y, lerpY),
                        Mathf.Lerp(old.z, to.z, lerpH));
                    moveSpeed = Vector2.Distance(new Vector2(old.x, old.z), new Vector2(nextPos.x, nextPos.z)) / Mathf.Max(.0001f, dt);
                    to = nextPos;
                }
                else if (dt > 0 && flatSqr > .01f)
                {
                    moving = true;
                    moveSpeed = 3.2f;
                }
            }
            if (moving) walkingLast.Add(id);
            else walkingLast.Remove(id);

            // Smooth ground foot-contact elevation sample for interpolated sub-cell steps.
            Cell groundCell = view.origin.Offset(Mathf.FloorToInt(to.x), Mathf.FloorToInt(to.z));
            float stepY = Y(groundCell);
            if (Mathf.Abs(to.y - stepY) > Atlas.Rise * 1.15f)
                to.y = stepY;

            positions[id] = to;
            var target = dir.sqrMagnitude > .001f ? Quaternion.LookRotation(dir) : Quaternion.Euler(0, id * 47 % 360, 0);
            if (facing.TryGetValue(id, out var prev))
                target = Quaternion.Slerp(prev, target, 1 - Mathf.Exp(-dt * (fast ? 22f : 16f)));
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

            // Clean task-switch reset: stop any stale animation immediately when goal changes!
            if (lastGoal.TryGetValue(p.id, out var prevGoal) && prevGoal != goal)
                stridePhase[p.id] = p.id * 1.37f;
            lastGoal[p.id] = goal;

            if (!walking && (goal == ActionKind.Harvest || goal == ActionKind.Plant || goal == ActionKind.Build ||
                goal == ActionKind.Deliver || goal == ActionKind.Drink || goal == ActionKind.Eat ||
                goal == ActionKind.Mill || goal == ActionKind.Bake || goal == ActionKind.Forge ||
                goal == ActionKind.Repair))
                next = p.at.Offset(0, 1);

            var size = stage == 0 ? new Vector3(.73f, .67f, .73f) : stage == 2 ? new Vector3(.98f, .94f, .98f) : Vector3.one;
            var root = Pose(p.id, p.at, next, dt, size, out bool moving, out float moveSpeed);
            walking |= moving;

            // Speed-synced smooth stride phase integration (never ice-skates, works on x1 & x20, freezes when paused!).
            if (!stridePhase.TryGetValue(p.id, out float phase))
                phase = p.id * 1.37f;
            if (dt > 0f)
                phase += walking ? Mathf.Clamp(moveSpeed * 3.8f, fast ? 11f : 6.5f, 16.5f) * dt : 5.2f * dt;
            stridePhase[p.id] = phase;
            if(!fast && dt>0 && sound041!=null)
            {
                var pos=root.GetColumn(3);
                double x=view.origin.x+(double)pos.x, z=view.origin.z+(double)pos.z;
                var foot=new Cell((int)System.Math.Floor(x),(int)System.Math.Floor(z));
                var surface=Sound.WorkSounds041.Material(simulation,p,foot,walking);
                sound041.Observe(p.id,x,z,walking,!walking && p.remaining>0 && p.at.Equals(p.target),
                    goal,phase,animationTime*6.2f+p.id,surface);
            }

            float strideWave = Mathf.Sin(phase);
            float workWave = fast ? Mathf.Sin(animationTime * 9f + p.id) * .5f : Mathf.Sin(animationTime * 6.2f + p.id);
            float stride = walking ? strideWave * (fast ? 22f : 30f) : 0f;
            float bob = walking ? Mathf.Abs(Mathf.Cos(phase)) * (fast ? .026f : .038f) : 0f;

            float lean = stage == 2 ? 7f : (walking ? 3f : 0f);
            float rightArm = 0f, leftArm = 0f, sit = 0f;
            float rightRoll = 0f, leftRoll = 0f;
            Job tool = p.job;
            bool showTool = false;

            if (!walking)
            {
                switch (goal)
                {
                    case ActionKind.Decide:
                        // Calm neutral standing pose — stops any prior sit/work animation cleanly!
                        break;
                    case ActionKind.Rest:
                    case ActionKind.Sleep:
                        sit = .28f;
                        lean = goal == ActionKind.Sleep ? 30f : -7f;
                        rightArm = 18f;
                        leftArm = 18f;
                        break;
                    case ActionKind.Chop:
                    case ActionKind.Mine:
                    case ActionKind.Forge:
                    case ActionKind.Repair:
                    case ActionKind.Build:
                        tool = goal == ActionKind.Chop ? Job.Woodcutter : goal == ActionKind.Mine ? Job.Mason : Job.Builder;
                        rightArm = 80f + workWave * 54f;
                        leftArm = 36f + workWave * 22f;
                        lean += 11f - workWave * 8f;
                        showTool = true;
                        break;
                    case ActionKind.Plant:
                    case ActionKind.Harvest:
                        tool = Job.Farmer;
                        lean = 32f + workWave * 10f;
                        rightArm = 70f - workWave * 26f;
                        leftArm = 46f + workWave * 12f;
                        rightRoll = -10f;
                        leftRoll = 10f;
                        showTool = true;
                        break;
                    case ActionKind.Tend:
                        tool = Job.Shepherd;
                        lean = 12f;
                        rightArm = 56f + workWave * 14f;
                        leftArm = 26f;
                        showTool = true;
                        break;
                    case ActionKind.Guard:
                        // Alert upright sentry watch stance holding upright guard crook/staff!
                        tool = Job.Shepherd;
                        lean = -2f;
                        rightArm = 46f + workWave * 5f;
                        leftArm = 8f;
                        showTool = true;
                        break;
                    case ActionKind.Play:
                        // Joyful child play hop & lively waving arms (zero tools!).
                        bob += Mathf.Abs(Mathf.Sin(animationTime * 8.5f + p.id)) * .11f;
                        rightArm = 96f + workWave * 40f;
                        leftArm = 96f - workWave * 40f;
                        rightRoll = 14f;
                        leftRoll = -14f;
                        break;
                    case ActionKind.Mill:
                    case ActionKind.Bake:
                        lean = 18f;
                        rightArm = 58f + workWave * 18f;
                        leftArm = 58f - workWave * 14f;
                        rightRoll = -10f;
                        leftRoll = 10f;
                        break;
                    case ActionKind.Care:
                    case ActionKind.Learn:
                    case ActionKind.Visit:
                    case ActionKind.Chat:
                    case ActionKind.Help:
                        rightArm = 46f + workWave * 20f;
                        leftArm = 24f - workWave * 18f;
                        rightRoll = -8f;
                        leftRoll = 8f;
                        break;
                    case ActionKind.Eat:
                    case ActionKind.Drink:
                        rightArm = 112f + workWave * 14f;
                        rightRoll = -12f;
                        break;
                }
            }
            else if (!cargo.HasValue && p.job != Job.Child && p.hasTool)
            {
                showTool = true;
            }

            Vector3 worldPos = root.GetColumn(3);
            bool far = IsFarLod(p.id, worldPos);

            var body = root * Joint(0, .42f - sit + bob, 0, lean) * Joint(0, -.42f, 0);
            Instance(Part.Body, body, k, p.job, stage);

            // Render Golden Elder Crown & Chain-of-Office Regalia on the active settlement Elder (transfers automatically!).
            if (p.id == activeMayorId)
                InstanceElderRegalia(body);

            if (cargo.HasValue)
            {
                float drop = !walking && goal == ActionKind.Deliver ? Mathf.Clamp01(1f - p.remaining / 6f) : 0f;
                rightArm = 60f - 30f * drop;
                leftArm = 56f - 30f * drop;
                rightRoll = -12f;
                leftRoll = 12f;
                float sheafTilt = cargo.Value == Part.Bundle ? -18f : 0f;
                Instance(cargo.Value, body * Joint(0, .68f - .22f * drop, .37f, 8f, sheafTilt));
                showTool = false;
            }

            if (far)
                return;

            for (int i = -1; i <= 1; i += 2)
            {
                Instance(Part.Boot, root * Joint(i * .10f, .42f - sit, 0, sit > 0 ? -78f : i * stride), k);
                // Shoulders placed cleanly at x = ±0.25f with zero arm self-intersection!
                float lift = walking && !cargo.HasValue ? i * stride * .72f : (i > 0 ? rightArm : leftArm);
                float roll = walking && !cargo.HasValue ? 0f : (i > 0 ? rightRoll : leftRoll);
                var hand = body * Joint(i * .25f, .81f, 0, -lift, roll);
                Instance(Part.Sleeve, hand, k, p.job);
                if (i > 0 && showTool && sit == 0)
                    Instance(Part.Tool, hand, 0, tool);
            }
        }

        void Beast(Animal a, Matrix4x4 root, bool walking)
        {
            Models.AnimalLayout(a.species, out float hy, out float hz, out float lx, out float ly, out float lz, out _);
            Vector3 worldPos = root.GetColumn(3);
            bool far = IsFarLod(a.id + 500000, worldPos);

            float speedFreq = a.species == Species.Hare ? 16f : a.species == Species.Fox ? 14f : 11f;
            float wave = fast ? 0f : Mathf.Sin(animationTime * (walking ? speedFreq : 1.8f) + a.id);

            Matrix4x4 bodyRoot = root;
            if (walking && a.species == Species.Hare && !fast)
                bodyRoot = root * Joint(0, Mathf.Max(0f, wave) * .16f, 0, -wave * 10f);

            Instance(Part.Fur, bodyRoot, animal: a.species);
            float headPitch = walking ? wave * 5f : (a.species == Species.Sheep || a.species == Species.Deer ? 20f + wave * 24f : 6f + wave * 10f);
            Instance(Part.Muzzle, bodyRoot * Joint(0, hy, hz, headPitch), animal: a.species);

            if (far)
                return;

            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    float legAngle = !walking ? 0f
                        : a.species == Species.Hare ? j * wave * 34f
                        : i * j * wave * 28f;
                    Instance(Part.Hoof, bodyRoot * Joint(i * lx, ly, j * lz, legAngle), animal: a.species);
                }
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
            RegionalFrame041(radius);
            Visible = 0;
            eyePos = view.eye.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view.eye, planes);
            animationTime += dt;
            fast = speed >= 20;
            activeMayorId = w.Mayor041("c/1")?.elder ?? 0;

            bool near = (Position(w.center) - eyePos).sqrMagnitude < Mathf.Pow(radius * 24 + 110, 2);
            if (town)
                town.SetActive(near);

            locals.Clear();
            foreach (var flock in view.fauna.Values)
                foreach (var a in flock)
                {
                    if (a.at.Distance(w.center) < 45)
                        continue;
                    locals.Add(a);
                    Models.AnimalLayout(a.species, out _, out _, out _, out _, out _, out float scale);
                    var root = Matrix4x4.TRS(Grazing(a), Quaternion.Euler(0, (a.id + w.minute) % 96 < 48 ? 90 : -90, 0),
                        Vector3.one * scale);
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
                    if (lot.facadeRenderer && lot.facadeRenderer.isVisible) Visible++;
                    if (lot.goodsRenderer && lot.goodsRenderer.isVisible) Visible++;
                }
                crowd.Clear();
                void Count(Cell cell) { crowd.TryGetValue(cell, out int n); crowd[cell] = n + 1; }
                foreach (var p in w.people)
                {
                    if (p.dead)
                    {
                        if (positions.Remove(p.id))
                        {
                            facing.Remove(p.id);
                            walkingLast.Remove(p.id);
                            stridePhase.Remove(p.id);
                            lodFar.Remove(p.id);
                            lastGoal.Remove(p.id);
                        }
                        continue;
                    }
                    Count(p.at);
                }
                foreach (var a in w.animals) Count(a.at);

                foreach (var p in w.people)
                    if (!p.dead)
                        Villager(p, dt, frame.ageYears.TryGetValue(p.id, out int age) ? age : p.Age(w.Day));

                foreach (var a in w.animals)
                {
                    Models.AnimalLayout(a.species, out _, out _, out _, out _, out _, out float scale);
                    var root = Pose(a.id, a.at, a.at, dt, Vector3.one * scale, out var moving, out _);
                    Beast(a, root, moving);
                }
            }
            else
            {
                positions.Clear();
                facing.Clear();
                walkingLast.Clear();
                stridePhase.Clear();
                lodFar.Clear();
                lastGoal.Clear();
            }

            foreach (var b in batches.Values)
            {
                if (b.count > 0)
                    Graphics.DrawMeshInstanced(b.mesh, 0, view.solid, b.poses, b.count);
                b.count = 0;
            }
            if (elderRegaliaBatch != null && elderRegaliaBatch.count > 0)
            {
                Graphics.DrawMeshInstanced(elderRegaliaBatch.mesh, 0, view.solid, elderRegaliaBatch.poses, elderRegaliaBatch.count);
                elderRegaliaBatch.count = 0;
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
                    Test(p.id, pos, 1.56f, .96f);
            foreach (var a in w.animals)
                if (positions.TryGetValue(a.id, out var at))
                    Test(a.id, at, 1.05f, 1.05f);

            if (town && town.activeSelf)
                foreach (var h in w.houses)
                {
                    if (!lots.TryGetValue(h.id, out var lot) || !lot.facade || !lot.facadeFilter) continue;
                    var local = new Ray(ray.origin - lot.facade.transform.position, ray.direction);
                    if (!lot.facadeFilter.sharedMesh.bounds.IntersectRay(local)) continue;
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
                Test(-1, Grazing(a), 1.05f, 1.05f);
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
            DisposeRegion041();
            WorldView.Release(town);
            foreach (var b in batches.Values)
                Object.Destroy(b.mesh);
            batches.Clear();
            if (elderRegaliaBatch != null)
            {
                Object.Destroy(elderRegaliaBatch.mesh);
                elderRegaliaBatch = null;
            }
            positions.Clear();
            facing.Clear();
            walkingLast.Clear();
            stridePhase.Clear();
            lodFar.Clear();
            lastGoal.Clear();
        }
    }
}
