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
            var indices = new int[n / 4 * 6];
            for (int i = 0; i < n; i++)
            {
                var p = m.points[i];
                v[i] = new Vector3(p.x, p.y, p.z);
                c[i] = new Color32((byte)(p.rgb >> 16), (byte)(p.rgb >> 8), (byte)p.rgb, p.surface);
            }
            for (int i = 0, j = 0; i < n; i += 4)
            {
                indices[j++] = i;
                indices[j++] = i + 1;
                indices[j++] = i + 2;
                indices[j++] = i;
                indices[j++] = i + 2;
                indices[j++] = i + 3;
            }
            mesh.vertices = v;
            mesh.colors32 = c;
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
        readonly Atlas map;
        readonly Lens lens;
        readonly Dictionary<Cell, Edit> edits;
        public Cell origin;
        float elevation, range;
        public WorldView(World w, Dictionary<Cell, Edit> edits)
        {
            map = new Atlas(w.seed);
            lens = w.camera;
            this.edits = edits;
            var template = Resources.Load<Material>("InstancedClay");
            solid = template ? new Material(template) : new Material(Resources.Load<Shader>("Clay"));
            solid.enableInstancing = true;
            water = new Material(Resources.Load<Shader>("Stream"));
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
        public bool Fly(float dt, float sensitivity, bool blocked)
        {
            Vector3 movement = Input.mousePosition - previousMouse;
            previousMouse = Input.mousePosition;
            if (blocked)
                return false;
            if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                lens.yaw += movement.x * sensitivity * .25f;
                lens.pitch = Mathf.Clamp(lens.pitch - movement.y * sensitivity * .25f, 19, 86);
            }
            float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            float z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            if (x != 0 || z != 0)
            {
                lens.follow = 0;
                var dir = Quaternion.Euler(0, lens.yaw, 0) * new Vector3(x, 0, z).normalized;
                double speed = (Input.GetKey(KeyCode.LeftShift) ? 3 : 1) * dt * lens.zoom * .85;
                lens.x += dir.x * speed;
                lens.z += dir.z * speed;
            }
            float before = lens.zoom;
            lens.zoom = Mathf.Clamp(before * Mathf.Exp(-Input.mouseScrollDelta.y * .15f), 3.3f, 98);
            if (lens.zoom != before && lens.follow == 0)
            {
                Vector3 point = GroundPoint(Input.mousePosition);
                lens.x += (point.x + (double)origin.x - lens.x) * (1 - lens.zoom / before);
                lens.z += (point.z + (double)origin.z - lens.z) * (1 - lens.zoom / before);
            }
            return x != 0 || z != 0 || lens.zoom != before;
        }
        public void Frame(int minute, int radius, float dt, PresentationFrame frame, float motion, int quality)
        {
            lens.x = Math.Max(-900000000, Math.Min(900000000, lens.x));
            lens.z = Math.Max(-900000000, Math.Min(900000000, lens.z));
            var pos = new Cell((int)Math.Floor(lens.x), (int)Math.Floor(lens.z));
            var center = Atlas.Chunk(pos);
            if (pos.Distance(origin) > 240)
            {
                origin = pos;
                foreach (var kv in chunks)
                    kv.Value.transform.position = Corner(kv.Key);
            }
            grid.Pump(center, radius, Prepare, Show, Unload);
            sun.shadows = quality == 0 ? LightShadows.None : quality == 1 ? LightShadows.Hard : LightShadows.Soft;
            float f = 1 - Mathf.Exp(-dt * 12);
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
            float phase = (minute % 1440 - 360) * Mathf.PI / 720;
            float day = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Sin(phase) + .16f) * 2.1f));
            sun.transform.rotation = Quaternion.Euler(16 + Mathf.Abs(Mathf.Sin(phase)) * 48, phase * Mathf.Rad2Deg - 52, 0);
            air.Frame(frame, t, target, motion, quality);
            float twilight = Mathf.Pow(1 - Mathf.Abs(Mathf.Sin(phase)), 5);
            sun.intensity = (.44f + day * .82f) * (1 - .41f * air.Cloud);
            sun.color = Color.Lerp(new Color(.49f, .65f, 1), new Color(1, .79f + .18f * day, .6f + .28f * day), day);
            eye.backgroundColor = Color.Lerp(new Color(.105f, .16f, .26f), new Color(.75f, .86f, .91f), day);
            sun.color = Color.Lerp(sun.color, new Color(1, .53f, .29f), twilight);
            eye.backgroundColor = Color.Lerp(eye.backgroundColor, new Color(.97f, .58f, .39f), twilight);
            eye.backgroundColor = Color.Lerp(eye.backgroundColor, new Color(.51f, .59f, .67f) * (.36f + day * .64f), air.Cloud);
            Shader.SetGlobalColor("_Haze", QualitySettings.activeColorSpace == ColorSpace.Linear ? eye.backgroundColor.linear : eye.backgroundColor);
            Shader.SetGlobalVector("_Focus", new Vector4(target.x, target.z, radius * Atlas.Size, day));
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
            if (chart) UnityEngine.Object.Destroy(chart);
            if (eye) UnityEngine.Object.Destroy(eye.gameObject);
            if (sun) UnityEngine.Object.Destroy(sun.gameObject);
            UnityEngine.Object.Destroy(solid);
            UnityEngine.Object.Destroy(water);
        }
    }
}
