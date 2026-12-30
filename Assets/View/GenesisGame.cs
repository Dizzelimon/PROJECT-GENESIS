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
            ru = new Words(Resources.Load<TextAsset>("Russian").text + "\n" + Resources.Load<TextAsset>("Presentation/Observer").text);
            names = new Names(Resources.Load<TextAsset>("Cultures").text, ru);
            radius = Mathf.Clamp(PlayerPrefs.GetInt("radius", 4), 3, 6);
            uiScale = PlayerPrefs.GetFloat("uiScale", 1);
            quality = Mathf.Clamp(PlayerPrefs.GetInt("detail", 2), 0, 2);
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
            ResetObserver();
            confirm = null;
            roster = typing = false;
            page = 0;
            query = "";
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
            Select(0);
            Focus(W.center, 46);
            W.camera.pitch = 48;
        }
        void Select(int id)
        {
            page = 0;
            roster = typing = false;
            selected = id;
            RefreshPresentation();
            journal = false;
            scroll = Vector2.zero;
            if (W.camera.follow != id)
                W.camera.follow = 0;
        }
        void Focus(Cell at, float range = 9)
        {
            Remember();
            W.camera.follow = 0;
            destination = at;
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
            Focus(p.at, 6);
            W.camera.follow = id;
        }
        float uiScale = 1;
        float Scale => Mathf.Min(Screen.width / 1250f, Screen.height / 728f) * Mathf.Clamp(uiScale, .85f, 1.12f);
        void Update()
        {
            if (sim == null)
                return;
            float dt = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirm != null) confirm = null;
                else if (typing) Select(0);
                else if (hidden) ToggleOverlay();
                else if (options)
                    options = false;
                else
                    menu = !menu;
            }
            if (!menu)
            {
                if (!typing)
                {
                    if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.F9))
                        ToggleOverlay(Input.GetKeyDown(KeyCode.F9));
                    if (Input.GetKeyDown(KeyCode.Backspace)) ReturnToMark();
                    if (!photo && Input.GetKeyDown(KeyCode.Space))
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
                }
                var m = Input.mousePosition;
                bool blocked = OverUI(m);
                if (view.Fly(dt, sensitivity, blocked || typing))
                    destination = null;
                if (Input.GetMouseButtonDown(0) && !blocked)
                    Select(population.Pick(m));
                ticks += clock.Advance(dt, paused ? 0 : speed, sim.Tick);
                Travel(dt);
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
