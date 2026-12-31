using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    public static class Geometry
    {
        // Reusable main-thread scratch buffers avoid per-chunk / per-building GC allocations during fast flight.
        static readonly List<Vector3> sVerts = new List<Vector3>(16384);
        static readonly List<Color32> sColors = new List<Color32>(16384);
        static readonly List<Vector4> sUvs = new List<Vector4>(16384);
        static readonly List<int> sTris = new List<int>(24576);

        public static Mesh Upload(Voxels m)
        {
            int n = m.points.Count;
            var mesh = new Mesh { indexFormat = n < 65535 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            sVerts.Clear();
            sColors.Clear();
            sUvs.Clear();
            sTris.Clear();
            if (sVerts.Capacity < n) sVerts.Capacity = n;
            if (sColors.Capacity < n) sColors.Capacity = n;
            if (sUvs.Capacity < n) sUvs.Capacity = n;
            int triCount = n / 4 * 6;
            if (sTris.Capacity < triCount) sTris.Capacity = triCount;

            var pts = m.points;
            for (int i = 0; i < n; i++)
            {
                var p = pts[i];
                sVerts.Add(new Vector3(p.x, p.y, p.z));
                sColors.Add(new Color32((byte)(p.rgb >> 16), (byte)(p.rgb >> 8), (byte)p.rgb, p.surface));
                float ao = p.ao == 0 ? 1f : p.ao / 255f;
                float fx = p.flow == 0 ? 0f : ((p.flow & 15) - 8) / 7f;
                float fz = p.flow == 0 ? 0f : (((p.flow >> 4) & 15) - 8) / 7f;
                sUvs.Add(new Vector4(ao, p.mat, fx, fz));
            }
            for (int i = 0; i < n; i += 4)
            {
                // Flip quad diagonal when opposing AO sum favors 1-3 to eliminate voxel AO diagonal creases.
                if (sUvs[i].x + sUvs[i + 2].x < sUvs[i + 1].x + sUvs[i + 3].x)
                {
                    sTris.Add(i + 1);
                    sTris.Add(i + 2);
                    sTris.Add(i + 3);
                    sTris.Add(i + 1);
                    sTris.Add(i + 3);
                    sTris.Add(i);
                }
                else
                {
                    sTris.Add(i);
                    sTris.Add(i + 1);
                    sTris.Add(i + 2);
                    sTris.Add(i);
                    sTris.Add(i + 2);
                    sTris.Add(i + 3);
                }
            }
            mesh.SetVertices(sVerts);
            mesh.SetColors(sColors);
            mesh.SetUVs(0, sUvs);
            mesh.SetTriangles(sTris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    public sealed partial class WorldView : IDisposable
    {
        struct ChunkEntry
        {
            public GameObject go;
            public MeshRenderer land;
            public MeshRenderer water;
        }

        public int Visible
        {
            get
            {
                int n = 0;
                foreach (var entry in chunks.Values)
                {
                    if (entry.land && entry.land.isVisible) n++;
                    if (entry.water && entry.water.isVisible) n++;
                }
                return n;
            }
        }
        readonly Dictionary<Cell, ChunkEntry> chunks = new Dictionary<Cell, ChunkEntry>();
        public readonly Dictionary<Cell, List<Animal>> fauna = new Dictionary<Cell, List<Animal>>();
        public readonly StreamGrid<LandMesh> grid = new StreamGrid<LandMesh>();
        public readonly Material solid, water;
        public readonly Camera eye;
        readonly Light sun;
        readonly Atmosphere air;
        readonly Art03MaterialAtlas materialAtlas;
        readonly Art03Lighting lighting;
        readonly Atlas map;
        readonly Lens lens;
        readonly Dictionary<Cell, Edit> edits;
        public Cell origin;
        float elevation, range;
        double lastX, lastZ;

        public WorldView(World w, Dictionary<Cell, Edit> edits)
        {
            map = new Atlas(w.seed);
            regionWorld042=w;
            lens = w.camera;
            this.edits = edits;
            materialAtlas = new Art03MaterialAtlas();
            lighting = new Art03Lighting();
            solid = Art03MaterialAtlas.CreateSolidMaterial(materialAtlas);
            water = Art03MaterialAtlas.CreateWaterMaterial();
            eye = new GameObject("Observer").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.fieldOfView = 44;
            eye.nearClipPlane = .1f;
            eye.farClipPlane = 460;
            sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .78f;
            RenderSettings.sun = sun;
            air = new Atmosphere(w, this);
            range = lens.zoom;
            elevation = map.Read(new Cell((int)lens.x, (int)lens.z), edits).y * Atlas.Rise;
        }

        public float Height(Cell at) => map.Read(at, edits).y * Atlas.Rise;

        public float SurfaceHeight(Cell at)
        {
            var t = map.Read(at, edits);
            return Math.Max(t.y, t.water) * Atlas.Rise;
        }

        public void SetBrushPreview041(Cell center, int radius, string brushKey, bool active)
        {
            air.SetBrushPreview041(center, radius, brushKey, active);
        }

        public Vector3 Local(double x, double z, float y) => new Vector3((float)(x - origin.x), y, (float)(z - origin.z));
        Vector3 previousMouse;
        bool dragging, rotating;
        public bool Fly(float dt, float sensitivity, bool pointerBlocked, bool keysBlocked)
        {
            Vector3 movement = Input.mousePosition - previousMouse;
            previousMouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(2)) dragging = !pointerBlocked;
            if (Input.GetMouseButtonDown(1)) rotating = !pointerBlocked;
            dragging &= Input.GetMouseButton(2);
            rotating &= Input.GetMouseButton(1);
            bool moved = false;
            if (!keysBlocked)
            {
                int Axis(KeyCode plus, KeyCode altPlus, KeyCode minus, KeyCode altMinus) =>
                    (Input.GetKey(plus) || Input.GetKey(altPlus) ? 1 : 0) -
                    (Input.GetKey(minus) || Input.GetKey(altMinus) ? 1 : 0);
                moved = Flight04.Move(lens,
                    Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                    Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow), dt,
                    Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                    Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            }
            if (pointerBlocked) return moved;
            if (dragging && !Input.GetMouseButtonDown(2))
            {
                double pixel = 2 * range * Math.Tan(eye.fieldOfView * Math.PI / 360) / Math.Max(1, eye.pixelHeight);
                moved |= Flight04.Pan(lens, -movement.x * pixel,
                    -movement.y * pixel / Math.Max(.3, Math.Sin(lens.pitch * Math.PI / 180)));
            }
            if (rotating && !Input.GetMouseButtonDown(1))
            {
                lens.yaw += movement.x * sensitivity * .25f;
                lens.pitch = Mathf.Clamp(lens.pitch - movement.y * sensitivity * .25f, 19, 86);
            }
            float before = lens.zoom;
            lens.zoom = Mathf.Clamp(before * Mathf.Exp(-Input.mouseScrollDelta.y * .15f), 3.3f, 98);
            if (lens.zoom != before && lens.follow == 0)
            {
                Vector3 point = GroundPoint(Input.mousePosition);
                lens.x += (point.x + (double)origin.x - lens.x) * (1 - lens.zoom / before);
                lens.z += (point.z + (double)origin.z - lens.z) * (1 - lens.zoom / before);
            }
            return moved || lens.zoom != before;
        }

        public void Frame(int minute, int radius, float dt, PresentationFrame frame, float motion, int quality)
        {
            Flight04.Bound(lens);
            var pos = Flight04.Position(lens);
            var center = Atlas.Chunk(pos);
            if (Math.Abs(pos.x - origin.x) > 240 || Math.Abs(pos.z - origin.z) > 240)
            {
                origin = pos;
                foreach (var kv in chunks)
                    kv.Value.go.transform.position = Corner(kv.Key);
            }
            UpdateStreets042(minute);
            grid.Pump(center, radius, Prepare, Show, Unload);
            float f = Math.Abs(lens.x - lastX) > 48 || Math.Abs(lens.z - lastZ) > 48 ? 1 : 1 - Mathf.Exp(-dt * 12);
            lastX = lens.x;
            lastZ = lens.z;
            var t = map.Read(pos, edits);
            elevation = Mathf.Lerp(elevation, Math.Max(t.y, t.water) * Atlas.Rise + .72f, f);
            var rotation = Quaternion.Euler(lens.pitch, lens.yaw, 0);
            var target = Local(lens.x, lens.z, elevation);
            range = Mathf.Lerp(range, lens.zoom, f);

            var cp = target - rotation * Vector3.forward * range;
            var floor = map.Read(new Cell(origin.x + Mathf.FloorToInt(cp.x), origin.z + Mathf.FloorToInt(cp.z)), edits);
            cp.y = Mathf.Max(cp.y, Math.Max(floor.water, floor.y) * Atlas.Rise + 1);
            // Lift the whole sight line over intervening slopes, including at a low pitch.
            float step = range > 36f ? 2f : 1f;
            for (float d = 1; d < range; d += step)
            {
                float u = d / range;
                var q = Vector3.Lerp(target, cp, u);
                var tile = map.Read(new Cell(origin.x + Mathf.FloorToInt(q.x), origin.z + Mathf.FloorToInt(q.z)), edits);
                float rise = Mathf.Max(tile.water, tile.y) * Atlas.Rise + .25f - q.y;
                if (rise > 0) cp.y += rise / u;
            }
            eye.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(target - cp));

            // Re-bind material atlas only if reset (e.g. after isolated preview), avoiding redundant per-frame dirtying.
            if (!materialAtlas.IsBound)
                materialAtlas.Apply(solid);
            air.Frame(frame, t, target, motion, quality);
            lighting.Frame(sun, eye, minute, radius, range, target, elevation, frame, air, quality, origin);
        }

        Func<LandMesh> Prepare(Cell id, bool far)
        {
            Dictionary<Cell, Edit> snapshot = null;
            foreach (var pair in edits)
            {
                int dx = pair.Key.x - id.x * Atlas.Size, dz = pair.Key.z - id.z * Atlas.Size;
                if (dx < -1 || dz < -1 || dx > Atlas.Size || dz > Atlas.Size)
                    continue;
                if (snapshot == null)
                    snapshot = new Dictionary<Cell, Edit>();
                snapshot.Add(pair.Key, pair.Value);
            }
            if(streets042.TryGetValue(id,out var surfaces))
            {
                snapshot??=new Dictionary<Cell,Edit>();
                foreach(var entry in surfaces)
                    if(!snapshot.ContainsKey(entry.at))snapshot.Add(entry.at,entry);
            }
            var generator = map;
            return () => new LandMesh(new Patch(generator, id, snapshot), far);
        }

        Vector3 Corner(Cell key) => Local(key.x * Atlas.Size, key.z * Atlas.Size, 0);

        public GameObject Draw(string name, Voxels m, Material material, Vector3 position, Transform parent = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = Geometry.Upload(m);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        void Show(Cell key, LandMesh data)
        {
            Unload(key);
            var go = Draw("Land", data.ground, solid, Corner(key));
            MeshRenderer waterRenderer = null;
            if (data.water.points.Count > 0)
                waterRenderer = Draw("Water", data.water, water, Vector3.zero, go.transform).GetComponent<MeshRenderer>();
            chunks[key] = new ChunkEntry
            {
                go = go,
                land = go.GetComponent<MeshRenderer>(),
                water = waterRenderer
            };
            fauna[key] = data.wildlife;
            swatches[key] = data.chart;
            mapDirty = true;
        }

        public static void Release(GameObject go)
        {
            if (!go)
                return;
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                UnityEngine.Object.Destroy(filter.sharedMesh);
            UnityEngine.Object.Destroy(go);
        }

        void Unload(Cell key)
        {
            fauna.Remove(key);
            swatches.Remove(key);
            mapDirty = true;
            if (chunks.TryGetValue(key, out var entry))
            {
                Release(entry.go);
                chunks.Remove(key);
            }
        }

        public void Dispose()
        {
            foreach (var entry in chunks.Values)
                Release(entry.go);
            chunks.Clear();
            air.Dispose();
            materialAtlas.Dispose();
            if (chart) UnityEngine.Object.Destroy(chart);
            if (eye) UnityEngine.Object.Destroy(eye.gameObject);
            if (sun) UnityEngine.Object.Destroy(sun.gameObject);
            UnityEngine.Object.Destroy(solid);
            UnityEngine.Object.Destroy(water);
        }
    }
}
