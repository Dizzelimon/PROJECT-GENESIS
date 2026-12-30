using UnityEngine;
using UnityEngine.Rendering;

namespace Genesis
{
    sealed class Atmosphere : System.IDisposable
    {
        readonly World world;
        readonly WorldView view;
        readonly Mesh mist, sparks, drops;
        readonly Matrix4x4[] poses = new Matrix4x4[512];
        readonly Vector4[] pools = new Vector4[4];
        Vector4 season, sky;
        bool initialized;
        float time;
        public float Cloud => sky.w;

        public Atmosphere(World w, WorldView view)
        {
            world = w;
            this.view = view;
            Mesh Cube(int tint, byte surface)
            {
                var m = new Voxels { surface = surface };
                m.Box(0, 0, 0, 1, 1, 1, tint);
                return Geometry.Upload(m);
            }
            mist = Cube(0xb3b4ba, 0);
            sparks = Cube(0xff9a26, Voxels.Flame);
            drops = Cube(0xd0e8fa, 0);
        }

        void Draw(Mesh mesh, int count)
        {
            if (count > 0) Graphics.DrawMeshInstanced(mesh, 0, view.solid, poses, count, null, ShadowCastingMode.Off, false);
        }

        public void Frame(PresentationFrame frame, Tile tile, Vector3 focus, float dt, int quality)
        {
            time += dt;
            float f = initialized ? 1 - Mathf.Exp(-dt * 1.7f) : 1;
            initialized = true;
            Vector4 next = Vector4.zero;
            next[Mathf.Clamp(frame.season, 0, 3)] = 1;
            season = Vector4.Lerp(season, next, f);
            float a = Mathf.Clamp01(frame.intensity);
            bool dry = tile.biome == Habitat.Dune || tile.biome == Habitat.Savannah;
            bool storm = frame.weatherKey == "Storm";
            bool snow = frame.weatherKey == "Snow" || storm && (tile.biome == Habitat.Snow || frame.season == 3);
            float rain = !snow && (storm || frame.weatherKey == "Rain") ? a * (dry ? .45f : 1) : 0;
            sky = Vector4.Lerp(sky, new Vector4(rain, snow ? a : 0, frame.weatherKey == "Fog" ? a : storm ? a * .72f : a * .21f, a), f);
            Shader.SetGlobalVector("_Season", season);
            Shader.SetGlobalVector("_Weather", sky);
            Shader.SetGlobalFloat("_Motion", time);

            int lights = 0, smoke = 0;
            System.Array.Clear(pools, 0, pools.Length);
            var center = view.Local(world.center.x, world.center.z, 0);
            if ((center - focus).sqrMagnitude < 150 * 150)
            {
                foreach (var h in world.houses)
                {
                    bool fire = h.kind == Structure.Hearth;
                    if (!fire && h.kind != Structure.Home && h.kind != Structure.Depot) continue;
                    var point = view.Local(h.at.x + .5, h.at.z + .5, view.Height(h.at));
                    if (lights < 2 + quality)
                    {
                        var lamp = point + (fire ? Vector3.up : new Vector3(-.53f, 1.4f, -1.84f));
                        pools[lights++] = new Vector4(lamp.x, lamp.y, lamp.z, fire ? 5 : 2.8f);
                    }
                    if (h.kind == Structure.Depot || quality == 0 && !fire) continue;
                    var chimney = point + (fire ? Vector3.up : new Vector3(.83f, Models.Eaves(h, world.seed) + 1.72f, .52f));
                    for (int j = 0; j < 5 && smoke < poses.Length; j++)
                    {
                        float t = Mathf.Repeat(time * .31f + j * .2f + h.id * .37f, 1);
                        var p = chimney + new Vector3(.76f * t * t, 2.3f * t, Mathf.Sin(time + h.id + t * 5) * .12f);
                        poses[smoke++] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * (.05f + .22f * Mathf.Sin(t * Mathf.PI)));
                    }
                }
            }
            Shader.SetGlobalVectorArray("_Pools", pools);
            Draw(mist, smoke);
            if (lights > 0 && pools[0].w == 5)
            {
                for (int i = 0; i < 12; i++)
                {
                    float t = Mathf.Repeat(time * .75f + i / 12f, 1);
                    Vector3 p = (Vector3)pools[0] + new Vector3(.3f * Mathf.Cos(i * 5), t * 1.45f, .32f * Mathf.Sin(i * 5));
                    poses[i] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * (.05f * (1 - t)));
                }
                Draw(sparks, 12);
            }
            var eye = view.eye;
            int count = 0;
            for (int type = 0; type < 2; type++)
            {
                bool flake = type == 1;
                int n = (int)(sky[type] * (128 + quality * 180));
                for (int i = 0; i < n && count < poses.Length; i++)
                {
                    float dx = Mathf.Repeat(i * 17.12f + time * .64f, 32) - 16;
                    float dz = Mathf.Repeat(i * 7.119f, 32) - 16;
                    float dy = Mathf.Repeat(i * 3.17f - time * (flake ? 1.6f : 12), 22) - 11;
                    var pos = eye.transform.position + eye.transform.forward * 12 + new Vector3(dx, dy, dz);
                    poses[count++] = Matrix4x4.TRS(pos, Quaternion.identity, flake ? Vector3.one * .047f : new Vector3(.014f, .31f, .014f));
                }
            }
            Draw(drops, count);
        }
        public void Dispose()
        {
            Object.Destroy(mist);
            Object.Destroy(sparks);
            Object.Destroy(drops);
        }
    }
}
