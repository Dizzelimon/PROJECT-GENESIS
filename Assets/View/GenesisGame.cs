using System;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using System.Collections;
namespace Genesis
{
    public sealed partial class GenesisGame : MonoBehaviour
    {
        Life sim;
        World W => sim.w;
        WorldView view;
        Inhabitants population;
        Camera backdrop;
        Clock clock;
        Words ru;
        Names names;
        bool menu = true, options, journal, metrics, paused;
        int quality = 2;
        int speed = 1, selected, radius = 4;
        float sensitivity = 1, saveAt, toastUntil, fps, tps, elapsed;
        int frames, ticks;
        string seed = "7841", toast = "";
        string FileAt(string slot) => Path.Combine(Application.persistentDataPath, slot + ".genesis");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("Project Genesis").AddComponent<GenesisGame>();
        }
        void Awake()
        {
            Application.targetFrameRate = 90;
            QualitySettings.vSyncCount = 0;
            backdrop = gameObject.AddComponent<Camera>();
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = new Color(.043f, .088f, .10f);
            ru = new Words(Resources.Load<TextAsset>("Russian").text);
            names = new Names(Resources.Load<TextAsset>("Cultures").text, ru);
            radius = Mathf.Clamp(PlayerPrefs.GetInt("radius", 4), 3, 6);
            sensitivity = PlayerPrefs.GetFloat("sensitivity", 1);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-genesisSmoke") >= 0)
                StartCoroutine(Smoke());
        }
        void Notify(string key)
        {
            toast = ru[key];
            toastUntil = Time.realtimeSinceStartup + 3;
        }
        void Open(World world)
        {
            var next = new Life(world, ru, names);
            DisposeWorld();
            backdrop.enabled = false;
            clock = new Clock();
            sim = next;
            view = new WorldView(W, sim.edits);
            population = new Inhabitants(sim, view);
            selected = W.camera.follow;
            menu = options = journal = paused = false;
            speed = 1;
            saveAt = Time.realtimeSinceStartup + 120;
            seed = W.seed.ToString();
            preview = -1;
            RefreshPresentation(true);
        }
        void Store(string slot)
        {
            try
            {
                Save.Write(FileAt(slot), W);
                Notify("saved");
            }
            catch (Exception e) { Debug.LogException(e); Notify("badSave"); }
        }
        void Load(string slot)
        {
            if (!File.Exists(FileAt(slot)) && !File.Exists(FileAt(slot) + ".bak"))
            {
                Notify("empty");
                return;
            }
            try
            {
                Open(Save.Load(FileAt(slot)));
            }
            catch (Exception e) { Debug.LogException(e); Notify("badSave"); }
        }
        void DisposeWorld()
        {
            population?.Dispose();
            view?.Dispose();
            population = null;
            view = null;
            sim = null;
        }
        void OnDestroy()
        {
            DisposeWorld();
            if (face) Destroy(face);
        }
        void Home()
        {
            W.camera.follow = 0;
            W.camera.x = W.center.x + .5;
            W.camera.z = W.center.z + .5;
            W.camera.pitch = 48;
            W.camera.zoom = 46;
            selected = 0;
            journal = false;
        }
        void Select(int id)
        {
            selected = id;
            RefreshPresentation();
            journal = false;
            scroll = Vector2.zero;
            if (W.camera.follow != id)
                W.camera.follow = 0;
        }
        void Focus(Cell at, float range = 9)
        {
            W.camera.x = at.x + .5;
            W.camera.z = at.z + .5;
            W.camera.zoom = range;
        }
        void Follow(int id)
        {
            if (W.camera.follow == id)
            {
                W.camera.follow = 0;
                return;
            }
            var p = W.Citizen(id);
            if (p == null || p.dead)
                return;
            W.camera.follow = id;
            Focus(p.at, 7);
        }
        float Scale => Mathf.Min(Screen.width / 1250f, Screen.height / 728f);
        void Update()
        {
            if (sim == null)
                return;
            float dt = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (options)
                    options = false;
                else
                    menu = !menu;
            }
            if (!menu)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                    paused = !paused;
                if (Input.GetKeyDown(KeyCode.F3))
                    metrics = !metrics;
                if (metrics && Input.GetKeyDown(KeyCode.F8))
                {
                    preview = preview == weather.Length - 1 ? -1 : preview + 1;
                    RefreshPresentation(true);
                }
                if (!metrics && preview >= 0)
                {
                    preview = -1;
                    RefreshPresentation(true);
                }
                if (Input.GetKeyDown(KeyCode.F5))
                    Store("manual");
                if (Input.GetKeyDown(KeyCode.H))
                    Home();
                if (Input.GetKeyDown(KeyCode.F))
                    Follow(selected);
                var m = Input.mousePosition;
                bool blocked = m.y > Screen.height - 66 * Scale || m.y < 69 * Scale ||
                    ((journal || selected != 0) && m.x > Screen.width - 361 * Scale);
                view.Fly(dt, sensitivity, blocked);
                if (Input.GetMouseButtonDown(0) && !blocked)
                    Select(population.Pick(m));
                ticks += clock.Advance(dt, paused ? 0 : speed, sim.Tick);
                var track = W.camera.follow > 0 ? W.Citizen(W.camera.follow) : null;
                if (track != null && !track.dead)
                {
                    double blend = 1 - Math.Exp(-dt * 12);
                    W.camera.x += (track.at.x + .5 - W.camera.x) * blend;
                    W.camera.z += (track.at.z + .5 - W.camera.z) * blend;
                }
                if (Time.realtimeSinceStartup >= saveAt)
                {
                    Store("auto");
                    saveAt = Time.realtimeSinceStartup + 120;
                }
            }
            RefreshPresentation();
            view.Frame(W.minute, radius, dt, frame, menu || paused ? 0 : dt, quality);
            population.Frame(menu || paused ? 0 : dt, radius, frame, speed);
            elapsed += dt;
            frames++;
            if (elapsed >= .6f)
            {
                fps = frames / elapsed;
                tps = ticks / elapsed;
                elapsed = 0;
                frames = ticks = 0;
            }
        }
        // Runs only when the packaged player is invoked by the Windows smoke harness.
        static void Capture(string path)
        {
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Destroy(image);
        }
        IEnumerator Smoke()
        {
            Application.runInBackground = true;
            string dest = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Proof"));
            Directory.CreateDirectory(dest);
            Open(Village.Found(7841));
            speed = 5;
            float until = Time.realtimeSinceStartup + 75;
            while ((view.grid.Count < 25 || W.minute < 490) && Time.realtimeSinceStartup < until)
                yield return null;
            if (view.grid.Count < 25 || W.minute < 490)
            {
                Application.Quit(3);
                yield break;
            }
            paused = true;
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(dest, "Village.png"));
            yield return new WaitForSecondsRealtime(1);
            string file = Path.Combine(dest, "smoke.genesis");
            int minute = W.minute, id = W.people[0].id;
            Save.Write(file, W);
            Open(Save.Load(file));
            if (W.minute != minute || W.people[0].id != id)
            {
                Application.Quit(4);
                yield break;
            }
            Select(id);
            Follow(id);
            yield return new WaitForSecondsRealtime(3);
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(dest, "Citizen.png"));
            yield return new WaitForSecondsRealtime(2);
            File.WriteAllText(Path.Combine(dest, "result.txt"), $"PASS seed={W.seed} minute={W.minute} id={id} chunks={view.grid.Count} FPS={fps:F1} memory={Profiler.GetTotalAllocatedMemoryLong()}");
            Application.Quit(0);
        }
    }
}
