using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    public static class Geometry
    {
        public static Mesh Upload(Voxels m)
        {
            var mesh = new Mesh { indexFormat = m.points.Count < 65535 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            int n = m.points.Count;
            var v = new Vector3[n];
            var c = new Color32[n];
            var uv0 = new Vector4[n];
            var indices = new int[n / 4 * 6];
            for (int i = 0; i < n; i++)
            {
                var p = m.points[i];
                v[i] = new Vector3(p.x, p.y, p.z);
                c[i] = new Color32((byte)(p.rgb >> 16), (byte)(p.rgb >> 8), (byte)p.rgb, p.surface);
                float ao = p.ao == 0 ? 1f : p.ao / 255f;
                float fx = p.flow == 0 ? 0f : ((p.flow & 15) - 8) / 7f;
                float fz = p.flow == 0 ? 0f : (((p.flow >> 4) & 15) - 8) / 7f;
                uv0[i] = new Vector4(ao, p.mat, fx, fz);
            }
            for (int i = 0, j = 0; i < n; i += 4)
            {
                // Flip quad diagonal when opposing AO sum favors 1-3 to eliminate voxel AO diagonal creases.
                if (uv0[i].x + uv0[i + 2].x < uv0[i + 1].x + uv0[i + 3].x)
                {
                    indices[j++] = i + 1;
                    indices[j++] = i + 2;
                    indices[j++] = i + 3;
                    indices[j++] = i + 1;
                    indices[j++] = i + 3;
                    indices[j++] = i;
                }
                else
                {
                    indices[j++] = i;
                    indices[j++] = i + 1;
                    indices[j++] = i + 2;
                    indices[j++] = i;
                    indices[j++] = i + 2;
                    indices[j++] = i + 3;
                }
            }
            mesh.vertices = v;
            mesh.colors32 = c;
            mesh.SetUVs(0, uv0);
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    public sealed partial class WorldView : IDisposable
    {
        public int Visible
        {
            get
            {
                int n = 0;
                foreach (var go in chunks.Values)
                {
                    if (go.GetComponent<MeshRenderer>().isVisible) n++;
                    if (go.transform.childCount > 0 && go.transform.GetChild(0).GetComponent<MeshRenderer>().isVisible) n++;
                }
                return n;
            }
        }
        readonly Dictionary<Cell, GameObject> chunks = new Dictionary<Cell, GameObject>();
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
                double pixel = 2 * range * Math.Tan(eye.fieldOfView * Math.PI / 360) / Math.Max(1,eye.pixelHeight);
                moved |= Flight04.Pan(lens,-movement.x * pixel,
                    -movement.y * pixel / Math.Max(.3,Math.Sin(lens.pitch * Math.PI / 180)));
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
            if (Math.Abs(pos.x-origin.x) > 240 || Math.Abs(pos.z-origin.z) > 240)
            {
                origin = pos;
                foreach (var kv in chunks)
                    kv.Value.transform.position = Corner(kv.Key);
            }
            grid.Pump(center, radius, Prepare, Show, Unload);
            sun.shadows = quality == 0 ? LightShadows.None : quality == 1 ? LightShadows.Hard : LightShadows.Soft;
            float f = Math.Abs(lens.x-lastX) > 48 || Math.Abs(lens.z-lastZ) > 48 ? 1 : 1 - Mathf.Exp(-dt * 12);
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
            for (float d = 1; d < range; d += 1)
            {
                float u = d / range;
                var q = Vector3.Lerp(target, cp, u);
                var tile = map.Read(new Cell(origin.x + Mathf.FloorToInt(q.x), origin.z + Mathf.FloorToInt(q.z)), edits);
                float rise = Mathf.Max(tile.water, tile.y) * Atlas.Rise + .25f - q.y;
                if (rise > 0) cp.y += rise / u;
            }
            eye.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(target - cp));

            // Keep material atlas bound even after any preview/reload, update atmosphere & 24h lighting cleanly.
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
            chunks[key] = go;
            fauna[key] = data.wildlife;
            swatches[key] = data.chart;
            mapDirty = true;
            if (data.water.points.Count > 0)
                Draw("Water", data.water, water, Vector3.zero, go.transform);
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
            if (chunks.TryGetValue(key, out var go))
            {
                Release(go);
                chunks.Remove(key);
            }
        }

        public void Dispose()
        {
            foreach (var go in chunks.Values)
                Release(go);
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
