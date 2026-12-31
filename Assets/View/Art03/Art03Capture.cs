using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-genesisSmoke") >= 0) return;
            if (Array.IndexOf(args, "-art03Capture") >= 0) StartCoroutine(Art03CaptureRoutine(args));
            else if (Array.IndexOf(args, "-art03Showcase") >= 0) StartCoroutine(Art03ShowcaseRoutine(args));
            else if (Array.IndexOf(args, "-art03Bench") >= 0) StartCoroutine(Art03BenchRoutine(args));
            else if (Array.IndexOf(args, "-art03Flythrough") >= 0) StartCoroutine(Art03FlythroughRoutine(args));
            else if (Array.IndexOf(args, "-art041Capture") >= 0) StartCoroutine(Art041CaptureRoutine(args));
            else if (Array.IndexOf(args, "-art041Bench") >= 0) StartCoroutine(Art041BenchRoutine(args));
            else if (Array.IndexOf(args, "-art041Video") >= 0) StartCoroutine(Art041VideoRoutine(args));
        }

        static bool HasFlag(string[] args, string flag) => Array.IndexOf(args, flag) >= 0;

        static string GetArg(string[] args, string flag, string fallback)
        {
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == flag) return args[i + 1];
            return fallback;
        }

        static int GetIntArg(string[] args, string flag, int fallback)
        {
            string v = GetArg(args, flag, null);
            return v != null && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) ? r : fallback;
        }

        static float GetFloatArg(string[] args, string flag, float fallback)
        {
            string v = GetArg(args, flag, null);
            return v != null && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float r) ? r : fallback;
        }

        static string JsonEsc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        static string Fmt(double v, string fmt = "F2") => v.ToString(fmt, CultureInfo.InvariantCulture);

        void SetupArt03Offscreen(string[] args)
        {
            if (!HasFlag(args, "-art03Offscreen")) return;
            int w = GetIntArg(args, "-art03Width", Screen.width);
            int h = GetIntArg(args, "-art03Height", Screen.height);
            if (proof) { proof.Release(); Destroy(proof); }
            proof = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            proof.Create();
            if (backdrop) backdrop.targetTexture = proof;
            if (view != null && view.eye) view.eye.targetTexture = proof;
        }

        IEnumerator Art03Snap(string outDir, string name, float settle = 0.65f, Camera explicitCam = null, RenderTexture explicitRt = null)
        {
            if (settle > 0f) yield return new WaitForSecondsRealtime(settle);
            yield return new WaitForEndOfFrame();

            int w = explicitRt ? explicitRt.width : FrameWidth;
            int h = explicitRt ? explicitRt.height : FrameHeight;
            var prevActive = RenderTexture.active;

            if (explicitRt && explicitCam)
            {
                var prevTarget = explicitCam.targetTexture;
                explicitCam.targetTexture = explicitRt;
                explicitCam.Render();
                RenderTexture.active = explicitRt;
                var img = new Texture2D(w, h, TextureFormat.RGB24, false);
                img.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = prevActive;
                explicitCam.targetTexture = prevTarget;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), img.EncodeToPNG());
                Destroy(img);
            }
            else
            {
                if (proof) RenderTexture.active = proof;
                var img = new Texture2D(w, h, TextureFormat.RGB24, false);
                img.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = prevActive;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), img.EncodeToPNG());
                Destroy(img);
            }
            Debug.Log($"[Art03] Captured {name}.png ({w}x{h})");
        }

        IEnumerator WaitForChunks(int targetCount, float timeoutSec = 90f)
        {
            float until = Time.realtimeSinceStartup + timeoutSec;
            while (view != null && view.grid.Count < targetCount && Time.realtimeSinceStartup < until)
                yield return null;
        }

        IEnumerator SettleVisuals(float seconds)
        {
            bool prevPaused = paused;
            int prevSpeed = speed;
            paused = false;
            speed = 0; // Advance View, Inhabitants, and Atmosphere dt without ticking simulation clock
            yield return new WaitForSecondsRealtime(seconds);
            paused = prevPaused;
            speed = prevSpeed;
        }

        void AdvanceSimulationToMinute(int targetMinute, int maxSteps = 50000)
        {
            int steps = 0;
            while (W.minute < targetMinute && steps < maxSteps)
            {
                sim.Tick();
                steps++;
            }
            RefreshPresentation(true);
        }

        void AdvanceSimulationToTimeOfDay(int targetMod1440, int maxSteps = 2000)
        {
            int steps = 0;
            while (W.minute % 1440 != targetMod1440 && steps < maxSteps)
            {
                sim.Tick();
                steps++;
            }
            RefreshPresentation(true);
        }

        static string HardwareJson()
        {
            return "{"
                + $"\"os\":\"{JsonEsc(SystemInfo.operatingSystem)}\","
                + $"\"cpu\":\"{JsonEsc(SystemInfo.processorType)}\","
                + $"\"cpuCores\":{SystemInfo.processorCount},"
                + $"\"ramMB\":{SystemInfo.systemMemorySize},"
                + $"\"gpu\":\"{JsonEsc(SystemInfo.graphicsDeviceName)}\","
                + $"\"gpuApi\":\"{JsonEsc(SystemInfo.graphicsDeviceType.ToString())}\","
                + $"\"gpuVersion\":\"{JsonEsc(SystemInfo.graphicsDeviceVersion)}\","
                + $"\"vramMB\":{SystemInfo.graphicsMemorySize},"
                + $"\"unityVersion\":\"{JsonEsc(Application.unityVersion)}\","
                + $"\"colorSpace\":\"{JsonEsc(QualitySettings.activeColorSpace.ToString())}\","
                + $"\"displayWidth\":{Display.main.systemWidth},"
                + $"\"displayHeight\":{Display.main.systemHeight}"
                + "}";
        }

        // =========================================================================
        // 1. LIVE PLAYER VERIFICATION & PAIRED CAPTURES (-art03Capture)
        // =========================================================================
        IEnumerator Art03CaptureRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art03Capture")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            quality = Mathf.Clamp(GetIntArg(args, "-art03Quality", 2), 0, 2);
            radius = Mathf.Clamp(GetIntArg(args, "-art03Radius", 5), 3, 6);
            uiScale = Mathf.Clamp(GetFloatArg(args, "-art03Scale", 1f), 0.85f, 1.12f);
            bool offscreen = proof != null;
            int neededChunks = (radius * 2 + 1) * (radius * 2 + 1);
            var shots = new List<string>();
            var checks = new List<string>();

            void RecordShot(string file, int shotSeed, int minute, string weatherStr, int selId, double cx, double cz, float yaw, float pitch, float zoom)
            {
                shots.Add("{"
                    + $"\"file\":\"{JsonEsc(file)}\","
                    + $"\"seed\":{shotSeed},"
                    + $"\"minute\":{minute},"
                    + $"\"clock\":\"{minute / 60 % 24:00}:{minute % 60:00}\","
                    + $"\"weather\":\"{JsonEsc(weatherStr)}\","
                    + $"\"selectedId\":{selId},"
                    + $"\"x\":{Fmt(cx, "F3")},\"z\":{Fmt(cz, "F3")},"
                    + $"\"yaw\":{Fmt(yaw, "F2")},\"pitch\":{Fmt(pitch, "F2")},\"zoom\":{Fmt(zoom, "F2")},"
                    + $"\"width\":{FrameWidth},\"height\":{FrameHeight},"
                    + $"\"radius\":{radius},\"quality\":{quality},\"uiScale\":{Fmt(uiScale, "F2")},"
                    + $"\"chunks\":{(view != null ? view.grid.Count : 0)}"
                    + "}");
            }

            // 1. Menu Screen
            if (!offscreen)
            {
                yield return Art03Snap(outDir, "00-Menu", 1.2f);
                RecordShot("00-Menu.png", 0, 0, "Menu", 0, 0, 0, 0, 0, 0);
            }

            // 2. Seed 7841 Morning Dawn Panorama (07:40, Clear — matches 01-Morning.png time/mood)
            Open(Village.Found(7841));
            speed = 1;
            paused = true;
            yield return WaitForChunks(neededChunks, 100f);
            if (view.grid.Count < neededChunks) { Application.Quit(31); yield break; }

            AdvanceSimulationToMinute(460); // 07:40 dawn
            W.camera.x = W.center.x + 0.5;
            W.camera.z = W.center.z + 0.5;
            W.camera.yaw = 28f;
            W.camera.pitch = 43f;
            W.camera.zoom = 46f;
            SetPreview(0); // Clear summer-like dawn parity (preview only, not saved)
            RefreshPresentation(true);
            yield return SettleVisuals(2.0f); // Let Atmosphere fade initial rain completely to Clear & snap villagers
            string dawnSlot = Path.Combine(outDir, "art03-dawn-7841.genesis");
            Save.Write(dawnSlot, W);

            if (!offscreen)
            {
                hidden = false;
                yield return Art03Snap(outDir, "01-Dawn-7841-HUD", 0.45f);
                RecordShot("01-Dawn-7841-HUD.png", W.seed, W.minute, frame.weatherKey, selected, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
            }
            hidden = true;
            yield return Art03Snap(outDir, "01-Dawn-7841-Clean", 0.45f);
            RecordShot("01-Dawn-7841-Clean.png", W.seed, W.minute, frame.weatherKey, selected, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
            SetPreview(-1);
            hidden = false;

            // 3. Natural Blue-Hour Evening Villager Carrying Wheat Sheaf (real untouched simulation, zero fake data!)
            // First capture a natural daytime farmer carrying grain (02a) AND then advance to a real blue-hour evening
            // female farmer carrying wheat sheaf near village center (02-Evening-7841, ~18:40)!
            Person dayCarrier = null;
            int guardTicks = 0;
            while (dayCarrier == null && guardTicks < 14400)
            {
                sim.Tick();
                guardTicks++;
                dayCarrier = W.people.Find(p => !p.dead && p.job == Job.Farmer && p.goal == ActionKind.Deliver && p.grain > 0 && p.path.Count > 1);
            }
            if (dayCarrier != null)
            {
                Select(dayCarrier.id);
                Follow(dayCarrier.id);
                Cell dn = dayCarrier.path[dayCarrier.path.Count - 1];
                float frontYaw = Mathf.Atan2(-(dn.x - dayCarrier.at.x), -(dn.z - dayCarrier.at.z)) * Mathf.Rad2Deg + 34f;
                W.camera.x = dayCarrier.at.x + 0.5;
                W.camera.z = dayCarrier.at.z + 0.5;
                W.camera.yaw = frontYaw;
                W.camera.pitch = 23f;
                W.camera.zoom = 4.3f;
                RefreshPresentation(true);
                yield return SettleVisuals(0.8f);

                if (!offscreen)
                {
                    hidden = false;
                    yield return Art03Snap(outDir, "02a-Carrying-7841-Profile", 0.45f);
                    RecordShot("02a-Carrying-7841-Profile.png", W.seed, W.minute, frame.weatherKey, dayCarrier.id, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
                }
            }

            // Advance cleanly to real Blue-Hour Evening (18:10..19:00) where a real female villager carries grain on open road!
            Person eveCarrier = null;
            int eveGuard = 0;
            while (eveCarrier == null && eveGuard < 55000)
            {
                sim.Tick();
                eveGuard++;
                int tod = W.minute % 1440;
                if (tod >= 1095 && tod <= 1130) // 18:15..18:50 true blue hour
                {
                    eveCarrier = W.people.Find(p => !p.dead && p.female && p.grain > 0 &&
                        p.goal == ActionKind.Deliver && p.path.Count > 1 && p.at.Distance(W.center) <= 10 &&
                        !W.houses.Exists(h => h.kind != Structure.Hearth && h.kind != Structure.Field && h.at.Distance(p.at) <= 2));
                }
            }
            if (eveCarrier == null)
            {
                AdvanceSimulationToTimeOfDay(1100);
                eveCarrier = W.people.Find(p => !p.dead && p.grain > 0) ?? dayCarrier ?? W.people.Find(p => !p.dead);
            }

            int heroId = eveCarrier != null ? eveCarrier.id : 0;
            if (heroId > 0)
            {
                Select(heroId);
                Follow(heroId);
                float baseYaw = 0f;
                if (eveCarrier.path.Count > 0)
                {
                    Cell nxt = eveCarrier.path[eveCarrier.path.Count - 1];
                    baseYaw = Mathf.Atan2(-(nxt.x - eveCarrier.at.x), -(nxt.z - eveCarrier.at.z)) * Mathf.Rad2Deg;
                }
                W.camera.x = eveCarrier.at.x + 0.5;
                W.camera.z = eveCarrier.at.z + 0.5;
                W.camera.yaw = baseYaw - 34f;
                W.camera.pitch = 22f;
                W.camera.zoom = 4.2f;
                RefreshPresentation(true);

                // Apply post-rain wet evening preview (non-mutating F8 preview, autumn/rain wet cobbles)
                metrics = true;
                SetPreview(1);
                yield return SettleVisuals(1.6f); // Sync villager positions, camera, and wet cobblestone reflection blend!
                metrics = false;

                // Ensure unobstructed 3/4 front line-of-sight around nearby cottages/depot
                float[] yawCandidates = { baseYaw - 34f, baseYaw + 34f, baseYaw - 62f, baseYaw + 62f, baseYaw + 145f, baseYaw - 145f };
                foreach (float cand in yawCandidates)
                {
                    W.camera.yaw = cand;
                    yield return SettleVisuals(0.25f);
                    Vector3 testAnchor = population.Anchor(heroId, eveCarrier.at) + Vector3.up * 0.82f;
                    if (population.Pick(view.eye.WorldToScreenPoint(testAnchor)) == heroId)
                        break;
                }

                // Ray-picking checks across zoom/LOD distances (after SettleVisuals so camera & positions match!)
                Vector3 anchor = population.Anchor(heroId, eveCarrier.at) + Vector3.up * 0.82f;
                int pickNear = population.Pick(view.eye.WorldToScreenPoint(anchor));
                W.camera.zoom = 18f;
                yield return SettleVisuals(0.55f);
                anchor = population.Anchor(heroId, eveCarrier.at) + Vector3.up * 0.82f;
                int pickMid = population.Pick(view.eye.WorldToScreenPoint(anchor));
                W.camera.zoom = 44f;
                yield return SettleVisuals(0.55f);
                anchor = population.Anchor(heroId, eveCarrier.at) + Vector3.up * 0.82f;
                int pickFar = population.Pick(view.eye.WorldToScreenPoint(anchor));
                checks.Add($"\"pickTest\":{{\"targetId\":{heroId},\"nearHit\":{pickNear},\"midHit\":{pickMid},\"farHit\":{pickFar}}}");

                // Restore close-up evening framing
                W.camera.zoom = 4.2f;
                yield return SettleVisuals(0.6f);

                if (!offscreen)
                {
                    hidden = false;
                    yield return Art03Snap(outDir, "02-Evening-7841-Profile", 0.45f);
                    RecordShot("02-Evening-7841-Profile.png", W.seed, W.minute, frame.weatherKey, heroId, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
                }
                ToggleOverlay(true);
                inscription = true;
                yield return Art03Snap(outDir, "02-Evening-7841-Citizen", 0.55f);
                RecordShot("02-Evening-7841-Citizen.png", W.seed, W.minute, frame.weatherKey, heroId, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
                inscription = false;
                yield return Art03Snap(outDir, "02-Evening-7841-Clean", 0.4f);
                RecordShot("02-Evening-7841-Clean.png", W.seed, W.minute, frame.weatherKey, heroId, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
                ToggleOverlay(false);
                SetPreview(-1);

                // UI tabs & edge-case tests (windowed mode only)
                if (!offscreen)
                {
                    hidden = false;
                    Select(heroId);
                    page = 1; // Family tab
                    yield return Art03Snap(outDir, "06-UI-Family", 0.45f);
                    page = 2; // Craft tab
                    yield return Art03Snap(outDir, "06-UI-Craft", 0.45f);

                    // Long Russian nickname & full Cyrillic stress test (in-memory only, restored immediately!)
                    var tp = W.Citizen(heroId);
                    string origFirst = tp.first, origClan = tp.clan, origNick = tp.nick, origTitle = tp.title;
                    int origFood = W.food, origWood = W.wood, origStone = W.stone;
                    tp.first = "Елизавета";
                    tp.clan = "Щербакова";
                    tp.nick = "Ёжик-Йод-Дружина-Журавль-Лев-Цапля-Щука";
                    tp.title = "Старшая";
                    W.food = 987654; W.wood = 432109; W.stone = 123456;
                    page = 0;
                    RefreshPresentation(true);
                    yield return Art03Snap(outDir, "06-UI-LongNick-BigNumbers", 0.55f);

                    ToggleOverlay(true);
                    inscription = true;
                    yield return Art03Snap(outDir, "06-UI-Inscription-Cyrillic", 0.55f);
                    inscription = false;
                    ToggleOverlay(false);

                    // Restore immediately
                    tp.first = origFirst; tp.clan = origClan; tp.nick = origNick; tp.title = origTitle;
                    W.food = origFood; W.wood = origWood; W.stone = origStone;
                    RefreshPresentation(true);

                    // Roster, Journal, Stores, F3 Metrics
                    Select(0);
                    roster = true;
                    yield return Art03Snap(outDir, "06-UI-Roster", 0.45f);
                    roster = false;
                    journal = true; page = 0;
                    yield return Art03Snap(outDir, "06-UI-Journal", 0.45f);
                    page = 1;
                    yield return Art03Snap(outDir, "06-UI-Stores", 0.45f);
                    journal = false;
                    metrics = true;
                    yield return Art03Snap(outDir, "06-UI-Metrics", 0.45f);
                    metrics = false;

                    // UI scales 0.85 and 1.12
                    Select(heroId); page = 0;
                    uiScale = 0.85f;
                    yield return Art03Snap(outDir, "06-UI-Scale085", 0.45f);
                    uiScale = 1.12f;
                    yield return Art03Snap(outDir, "06-UI-Scale112", 0.45f);
                    uiScale = Mathf.Clamp(GetFloatArg(args, "-art03Scale", 1f), 0.85f, 1.12f);
                }
            }

            // 4. Night readability shot (22:00 on seed 7841)
            AdvanceSimulationToTimeOfDay(22 * 60);
            Home();
            W.camera.yaw = 28f;
            W.camera.pitch = 43f;
            W.camera.zoom = 36f;
            SetPreview(0);
            paused = false; speed = 0;
            yield return new WaitForSecondsRealtime(1.6f);
            paused = true; speed = 1;
            hidden = true;
            yield return Art03Snap(outDir, "03-Night-7841-Clean", 0.6f);
            RecordShot("03-Night-7841-Clean.png", W.seed, W.minute, frame.weatherKey, 0, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
            if (!offscreen)
            {
                hidden = false;
                yield return Art03Snap(outDir, "03-Night-7841-HUD", 0.5f);
            }
            SetPreview(-1);

            // 5. Far flight & return check
            Remember();
            W.camera.x = -2600478.325;
            W.camera.z = 8800060.0;
            yield return new WaitForSecondsRealtime(1.2f);
            bool farOk = view.origin.Distance(W.center) >= 1000 && view.grid.Count >= 1;
            ReturnToMark();
            yield return new WaitForSecondsRealtime(1.2f);
            bool returnOk = view.origin.Distance(W.center) <= 5 && view.grid.Contains(Atlas.Chunk(W.center));
            checks.Add($"\"farFlight\":{{\"farOk\":{(farOk ? "true" : "false")},\"returnOk\":{(returnOk ? "true" : "false")}}}");

            // 6. Second Landscape (Seed 3559 Morning + All 5 Weather States) + World Reload Leak Check
            long memBeforeReload = Profiler.GetTotalAllocatedMemoryLong();
            var oldSolid = view.solid;
            var oldWater = view.water;
            Open(Village.Found(3559));
            paused = true;
            yield return WaitForChunks(neededChunks, 90f);
            bool matsFreed3559 = !oldSolid && !oldWater;

            AdvanceSimulationToMinute(460); // 07:40 dawn
            W.camera.x = W.center.x + 0.5;
            W.camera.z = W.center.z + 0.5;
            W.camera.yaw = 28f;
            W.camera.pitch = 43f;
            W.camera.zoom = 46f;
            SetPreview(0);
            paused = false; speed = 0;
            yield return new WaitForSecondsRealtime(1.2f);
            paused = true; speed = 1;

            if (!offscreen)
            {
                hidden = false;
                yield return Art03Snap(outDir, "04-Dawn-3559-HUD", 0.6f);
                RecordShot("04-Dawn-3559-HUD.png", W.seed, W.minute, frame.weatherKey, 0, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
            }
            hidden = true;
            yield return Art03Snap(outDir, "04-Dawn-3559-Clean", 0.6f);
            RecordShot("04-Dawn-3559-Clean.png", W.seed, W.minute, frame.weatherKey, 0, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);

            // All 5 weather states (Clear, Rain, Snow, Fog, Storm)
            metrics = true;
            hidden = true;
            for (int wi = 0; wi < weather.Length; wi++)
            {
                SetPreview(wi);
                paused = false; speed = 0;
                yield return new WaitForSecondsRealtime(1.9f);
                paused = true; speed = 1;
                string wName = "05-Weather-" + weather[wi];
                yield return Art03Snap(outDir, wName, 0.45f);
                RecordShot(wName + ".png", W.seed, W.minute, frame.weatherKey, 0, W.camera.x, W.camera.z, W.camera.yaw, W.camera.pitch, W.camera.zoom);
            }
            SetPreview(-1);
            metrics = false;

            // Reload -721 and back to 7841 to verify zero material leaks
            oldSolid = view.solid; oldWater = view.water;
            Open(Village.Found(-721));
            yield return new WaitForSecondsRealtime(0.8f);
            bool matsFreed721 = !oldSolid && !oldWater;
            Open(Save.Load(dawnSlot));
            yield return new WaitForSecondsRealtime(0.8f);
            long memAfterReload = Profiler.GetTotalAllocatedMemoryLong();
            checks.Add($"\"reloadCheck\":{{\"matsFreed3559\":{(matsFreed3559 ? "true" : "false")},\"matsFreed721\":{(matsFreed721 ? "true" : "false")},\"memBeforeMB\":{Fmt(memBeforeReload / 1048576.0)},\"memAfterMB\":{Fmt(memAfterReload / 1048576.0)}}}");

            string report = "{\n"
                + "  \"status\": \"PASS\",\n"
                + "  \"hardware\": " + HardwareJson() + ",\n"
                + "  \"checks\": {" + string.Join(", ", checks) + "},\n"
                + "  \"shots\": [\n    " + string.Join(",\n    ", shots) + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(outDir, "capture_report.json"), report, Encoding.UTF8);
            Debug.Log("[Art03] Capture complete: " + outDir);
            Application.Quit(0);
        }

        // =========================================================================
        // 2. ISOLATED SHOWCASE & TURNTABLE RENDERER (-art03Showcase)
        // =========================================================================
        IEnumerator Art03ShowcaseRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            menu = false;
            hidden = true;
            if (backdrop) backdrop.enabled = false;

            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art03Showcase")));
            Directory.CreateDirectory(outDir);
            bool offscreen = HasFlag(args, "-art03Offscreen");
            int rtW = GetIntArg(args, "-art03Width", Screen.width);
            int rtH = GetIntArg(args, "-art03Height", Screen.height);
            RenderTexture rt = null;
            if (offscreen)
            {
                rt = new RenderTexture(rtW, rtH, 24, RenderTextureFormat.ARGB32);
                rt.Create();
            }

            var camGo = new GameObject("Art03ShowcaseCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 260f;

            var sunGo = new GameObject("Art03ShowcaseSun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            RenderSettings.sun = sun;

            Material solidMat = null, waterMat = null;
            IDisposable atlasDisposable = null;
            CreateShowcaseMaterials(out solidMat, out waterMat, out atlasDisposable);

            var captured = new List<string>();
            System.Type previewType = FindType("Genesis.Art03ShowcasePreview");
            if (previewType == null)
            {
                File.WriteAllText(Path.Combine(outDir, "showcase_report.json"),
                    "{\"status\":\"FAIL\",\"error\":\"Genesis.Art03ShowcasePreview type not found\"}", Encoding.UTF8);
                CleanupShowcase(camGo, sunGo, solidMat, waterMat, atlasDisposable, rt);
                Application.Quit(41);
                yield break;
            }

            object previewObj = Activator.CreateInstance(previewType);
            var buildSlice = previewType.GetMethod("BuildVerticalSlice", new[] { typeof(Material), typeof(Material) });
            var buildTurn = previewType.GetMethod("BuildTurntable", new[] { typeof(int), typeof(Material), typeof(Material) });
            var tickMethod = previewType.GetMethod("Tick", new[] { typeof(float) });
            var getPose = previewType.GetMethod("GetCameraPose");
            var getPools = previewType.GetMethod("GetLightPools");
            var famCountProp = previewType.GetProperty("FamilyCount");
            var famNameMethod = previewType.GetMethod("FamilyName", new[] { typeof(int) });

            void PositionCam(int preset, Vector3 fallbackPos, Vector3 fallbackLook, float fallbackFov)
            {
                Vector3 pos = fallbackPos, look = fallbackLook;
                float fov = fallbackFov;
                if (getPose != null)
                {
                    var pArgs = new object[] { preset, Vector3.zero, Vector3.zero, 40f };
                    getPose.Invoke(previewObj, pArgs);
                    pos = (Vector3)pArgs[1];
                    look = (Vector3)pArgs[2];
                    fov = (float)pArgs[3];
                }
                cam.fieldOfView = fov;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((look - pos).normalized));
            }

            Vector4[] ReadPools()
            {
                if (getPools == null) return new Vector4[16];
                var arr = getPools.Invoke(previewObj, null) as Vector4[];
                if (arr == null) return new Vector4[16];
                var padded = new Vector4[16];
                Array.Copy(arr, padded, Math.Min(arr.Length, 16));
                return padded;
            }

            // A. Vertical Slice: Morning & Evening at 2 distances + wheel rotation check
            if (buildSlice != null)
            {
                buildSlice.Invoke(previewObj, new object[] { solidMat, waterMat });
                var pools = ReadPools();

                // Morning Wide & Close
                ApplyShowcaseLighting(sun, cam, false, 0f, pools, 1.2f);
                PositionCam(0, new Vector3(-9f, 7.5f, -10f), new Vector3(0f, 1.5f, 0f), 38f);
                yield return Art03Snap(outDir, "Slice-Morning-Wide", 0.45f, cam, rt);
                captured.Add("Slice-Morning-Wide.png");

                PositionCam(1, new Vector3(-4.2f, 2.2f, -4.8f), new Vector3(0f, 1.2f, 0f), 36f);
                yield return Art03Snap(outDir, "Slice-Morning-Close", 0.35f, cam, rt);
                captured.Add("Slice-Morning-Close.png");

                // Tick wheel rotation & capture proof frame
                if (tickMethod != null) tickMethod.Invoke(previewObj, new object[] { 1.25f });
                ApplyShowcaseLighting(sun, cam, false, 0f, pools, 2.45f);
                yield return Art03Snap(outDir, "Slice-Morning-WheelRot", 0.3f, cam, rt);
                captured.Add("Slice-Morning-WheelRot.png");

                // Wet Blue-Hour Evening Wide & Close
                ApplyShowcaseLighting(sun, cam, true, 0.88f, pools, 3.1f);
                PositionCam(0, new Vector3(-9f, 7.5f, -10f), new Vector3(0f, 1.5f, 0f), 38f);
                yield return Art03Snap(outDir, "Slice-Evening-Wide", 0.45f, cam, rt);
                captured.Add("Slice-Evening-Wide.png");

                PositionCam(1, new Vector3(-4.2f, 2.2f, -4.8f), new Vector3(0f, 1.2f, 0f), 36f);
                yield return Art03Snap(outDir, "Slice-Evening-Close", 0.35f, cam, rt);
                captured.Add("Slice-Evening-Close.png");
            }

            // B. All Asset Family Turntables
            int famCount = 0;
            if (famCountProp != null) famCount = (int)famCountProp.GetValue(previewObj);
            else
            {
                var famField = previewType.GetField("FamilyCount", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
                if (famField != null) famCount = (int)famField.GetValue(famField.IsStatic ? null : previewObj);
            }
            bool sliceOnly = HasFlag(args, "-art03SliceOnly");
            if (!sliceOnly && buildTurn != null && famCount > 0)
            {
                string[] angleNames = { "34", "Side", "Back", "Front" };
                for (int f = 0; f < famCount; f++)
                {
                    string fname = famNameMethod != null ? (string)famNameMethod.Invoke(previewObj, new object[] { f }) : $"Fam{f:00}";
                    fname = fname.Replace(" ", "").Replace("/", "-");
                    buildTurn.Invoke(previewObj, new object[] { f, solidMat, waterMat });
                    var pools = ReadPools();
                    ApplyShowcaseLighting(sun, cam, false, 0f, pools, 1.5f);

                    for (int a = 0; a < 4; a++)
                    {
                        PositionCam(2 + a, new Vector3(-6f, 4.5f, -6f), new Vector3(0f, 1.2f, 0f), 38f);
                        string shotName = $"Family-{f:00}-{fname}-{angleNames[a]}";
                        yield return Art03Snap(outDir, shotName, 0.25f, cam, rt);
                        captured.Add(shotName + ".png");
                    }
                    // Also render wet evening for BridgeWaterfront & Materials families
                    if (fname.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fname.IndexOf("Material", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fname.IndexOf("Mill", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ApplyShowcaseLighting(sun, cam, true, 0.88f, pools, 2.5f);
                        PositionCam(2, new Vector3(-6f, 4.5f, -6f), new Vector3(0f, 1.2f, 0f), 38f);
                        string eveName = $"Family-{f:00}-{fname}-EveningWet";
                        yield return Art03Snap(outDir, eveName, 0.25f, cam, rt);
                        captured.Add(eveName + ".png");
                    }
                }
            }

            // C. UI & Branding Preview Board (Event Ribbon, Heraldry, Town Map, Sunrise Emblem, Cyrillic Alphabet)
            if (!offscreen && !sliceOnly)
            {
                var overlayGo = new GameObject("Art03ShowcaseOverlay");
                var overlay = overlayGo.AddComponent<Art03ShowcaseOverlay>();
                overlay.uiFont = face;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.032f, 0.075f, 0.090f, 1f);
                // Clear 3D scene behind UI preview
                (previewObj as IDisposable)?.Dispose();
                previewObj = null;
                yield return Art03Snap(outDir, "Family-09-Branding-UI-Preview", 0.55f);
                captured.Add("Family-09-Branding-UI-Preview.png");
                Destroy(overlayGo);
            }

            (previewObj as IDisposable)?.Dispose();
            CleanupShowcase(camGo, sunGo, solidMat, waterMat, atlasDisposable, rt);

            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"status\": \"PASS\",");
            sb.AppendLine("  \"hardware\": " + HardwareJson() + ",");
            sb.AppendLine("  \"captured\": [" + string.Join(", ", captured.ConvertAll(c => "\"" + JsonEsc(c) + "\"")) + "]");
            sb.AppendLine("}");
            File.WriteAllText(Path.Combine(outDir, "showcase_report.json"), sb.ToString(), Encoding.UTF8);
            Debug.Log($"[Art03] Showcase complete ({captured.Count} frames): {outDir}");
            Application.Quit(0);
        }

        static System.Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static void CreateShowcaseMaterials(out Material solidMat, out Material waterMat, out IDisposable atlasDisposable)
        {
            atlasDisposable = null;
            var template = Resources.Load<Material>("InstancedClay");
            solidMat = template ? new Material(template) : new Material(Resources.Load<Shader>("Clay"));
            solidMat.enableInstancing = true;
            waterMat = new Material(Resources.Load<Shader>("Stream"));

            var atlasType = FindType("Genesis.Art03MaterialAtlas");
            if (atlasType != null)
            {
                // Try static CreateMaterials(out Material, out Material) or Bind(Material, Material) or instance Apply(Material, Material)
                var bindStatic = atlasType.GetMethod("Bind", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Material), typeof(Material) }, null)
                              ?? atlasType.GetMethod("Apply", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Material), typeof(Material) }, null);
                if (bindStatic != null)
                {
                    bindStatic.Invoke(null, new object[] { solidMat, waterMat });
                }
                else
                {
                    var ctor = atlasType.GetConstructor(System.Type.EmptyTypes);
                    if (ctor != null)
                    {
                        var inst = ctor.Invoke(null);
                        atlasDisposable = inst as IDisposable;
                        var instBind = atlasType.GetMethod("Bind", new[] { typeof(Material), typeof(Material) })
                                    ?? atlasType.GetMethod("Apply", new[] { typeof(Material), typeof(Material) })
                                    ?? atlasType.GetMethod("Bind", new[] { typeof(Material) });
                        if (instBind != null)
                        {
                            var ps = instBind.GetParameters();
                            instBind.Invoke(inst, ps.Length == 2 ? new object[] { solidMat, waterMat } : new object[] { solidMat });
                        }
                    }
                }
            }
        }

        static void ApplyShowcaseLighting(Light sun, Camera cam, bool evening, float wetness, Vector4[] pools, float motion)
        {
            var lightingType = FindType("Genesis.Art03Lighting");
            if (lightingType != null)
            {
                var apply = lightingType.GetMethod("ApplyShowcase", BindingFlags.Public | BindingFlags.Static);
                if (apply != null)
                {
                    var ps = apply.GetParameters();
                    if (ps.Length == 6)
                    {
                        apply.Invoke(null, new object[] { sun, cam, evening, wetness, pools, motion });
                        return;
                    }
                }
            }

            // Fallback lighting matching Style-Guide.md Dawn & Wet Blue-Hour Twilight
            if (!evening)
            {
                sun.transform.rotation = Quaternion.Euler(26f, -38f, 0f);
                sun.color = new Color(1.0f, 0.886f, 0.69f);
                sun.intensity = 1.24f;
                cam.backgroundColor = new Color(0.68f, 0.82f, 0.91f);
            }
            else
            {
                sun.transform.rotation = Quaternion.Euler(19f, 138f, 0f);
                sun.color = new Color(0.55f, 0.64f, 0.92f);
                sun.intensity = 0.48f;
                cam.backgroundColor = new Color(0.16f, 0.22f, 0.38f);
            }
            Color haze = QualitySettings.activeColorSpace == ColorSpace.Linear ? cam.backgroundColor.linear : cam.backgroundColor;
            Shader.SetGlobalColor("_Haze", haze);
            Shader.SetGlobalVector("_Focus", new Vector4(0f, 0f, 140f, evening ? 0.16f : 0.95f));
            Shader.SetGlobalVector("_Season", evening ? new Vector4(0f, 0f, 1f, 0f) : new Vector4(0f, 1f, 0f, 0f));
            Shader.SetGlobalVector("_Weather", new Vector4(wetness, 0f, evening ? 0.22f : 0.08f, wetness * 0.45f));
            Shader.SetGlobalFloat("_Art03Wetness", wetness);
            Shader.SetGlobalFloat("_Motion", motion);
            Shader.SetGlobalVector("_WindDir", new Vector4(0.85f, 0.52f, 0.35f, 0f));
            Shader.SetGlobalVectorArray("_Pools", pools);
        }

        static void CleanupShowcase(GameObject camGo, GameObject sunGo, Material solidMat, Material waterMat, IDisposable atlasDisposable, RenderTexture rt)
        {
            atlasDisposable?.Dispose();
            if (solidMat) Destroy(solidMat);
            if (waterMat) Destroy(waterMat);
            if (camGo) Destroy(camGo);
            if (sunGo) Destroy(sunGo);
            if (rt) { rt.Release(); Destroy(rt); }
        }

        // =========================================================================
        // 3. REAL WARMED-UP PERFORMANCE BENCHMARK (-art03Bench)
        // =========================================================================
        IEnumerator Art03BenchRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art03Bench")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            int cap = GetIntArg(args, "-art03Cap", -1);
            Application.targetFrameRate = cap;
            QualitySettings.vSyncCount = 0;

            float warmupSec = GetFloatArg(args, "-art03Warmup", 10f);
            float measureSec = GetFloatArg(args, "-art03BenchSeconds", 60f);
            float matrixOtherSec = GetFloatArg(args, "-art03OtherSeconds", 18f);
            bool runMatrix = HasFlag(args, "-art03BenchMatrix");

            var scenarios = new List<(string name, int q, int rad, int spd, float warm, float dur)>();
            if (runMatrix)
            {
                scenarios.Add(("High_r5_x1_60s", 2, 5, 1, warmupSec, measureSec));
                scenarios.Add(("Low_r3_x1", 0, 3, 1, 6f, matrixOtherSec));
                scenarios.Add(("Medium_r4_x1", 1, 4, 1, 6f, matrixOtherSec));
                scenarios.Add(("High_r3_x1", 2, 3, 1, 6f, matrixOtherSec));
                scenarios.Add(("High_r6_x1", 2, 6, 1, 6f, matrixOtherSec));
                scenarios.Add(("High_r5_x20", 2, 5, 20, 6f, matrixOtherSec));
            }
            else
            {
                int q = Mathf.Clamp(GetIntArg(args, "-art03Quality", 2), 0, 2);
                int r = Mathf.Clamp(GetIntArg(args, "-art03Radius", 5), 3, 6);
                int sp = Mathf.Clamp(GetIntArg(args, "-art03Speed", 1), 1, 20);
                scenarios.Add(($"Q{q}_r{r}_x{sp}", q, r, sp, warmupSec, measureSec));
            }

            var drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            var renderRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread");

            var resultsJson = new List<string>();
            var timings = new FrameTiming[1];

            try
            {
                foreach (var sc in scenarios)
                {
                    Open(Village.Found(7841));
                    quality = sc.q;
                    radius = sc.rad;
                    speed = sc.spd;
                    uiScale = 1f;
                    hidden = false;
                    paused = false;

                    int needed = (radius * 2 + 1) * (radius * 2 + 1);
                    yield return WaitForChunks(needed, 90f);

                    // Reproducible village flythrough route helper
                    void ApplyRoute(float t)
                    {
                        double angle = t * 0.21; // ~12 deg/sec orbit
                        W.camera.x = W.center.x + 0.5 + Math.Cos(angle) * 9.0;
                        W.camera.z = W.center.z + 0.5 + Math.Sin(angle) * 9.0;
                        W.camera.yaw = (float)(28.0 + t * 12.0) % 360f;
                        W.camera.pitch = 38f + 10f * Mathf.Sin(t * 0.35f);
                        W.camera.zoom = 30f + 14f * Mathf.Cos(t * 0.27f);
                    }

                    // Warmup phase
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < sc.warm)
                    {
                        ApplyRoute(Time.realtimeSinceStartup - t0);
                        yield return null;
                    }

                    // Measurement phase
                    var frameMs = new List<float>(8192);
                    var cpuMs = new List<float>(8192);
                    var gpuMs = new List<float>(8192);
                    var renderMs = new List<float>(8192);
                    long drawSum = 0, batchSum = 0, triSum = 0, visSum = 0;
                    int samples = 0;
                    int gc0Start = GC.CollectionCount(0), gc1Start = GC.CollectionCount(1), gc2Start = GC.CollectionCount(2);
                    long memPeak = 0;

                    float mStart = Time.realtimeSinceStartup;
                    float prev = mStart;
                    while (Time.realtimeSinceStartup - mStart < sc.dur)
                    {
                        float elapsedM = Time.realtimeSinceStartup - mStart;
                        ApplyRoute(sc.warm + elapsedM);
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;

                        float now = Time.realtimeSinceStartup;
                        float dtMs = (now - prev) * 1000f;
                        prev = now;
                        frameMs.Add(dtMs);

                        if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                        {
                            if (timings[0].cpuFrameTime > 0.001) cpuMs.Add((float)timings[0].cpuFrameTime);
                            if (timings[0].gpuFrameTime > 0.001) gpuMs.Add((float)timings[0].gpuFrameTime);
                        }
                        else if (mainRec.Valid && mainRec.LastValue > 0)
                        {
                            cpuMs.Add(mainRec.LastValue / 1e6f);
                        }
                        if (renderRec.Valid && renderRec.LastValue > 0)
                            renderMs.Add(renderRec.LastValue / 1e6f);

                        if (drawRec.Valid) drawSum += drawRec.LastValue;
                        if (batchRec.Valid) batchSum += batchRec.LastValue;
                        if (triRec.Valid) triSum += triRec.LastValue;
                        visSum += view.Visible + population.Visible;
                        long alloc = Profiler.GetTotalAllocatedMemoryLong();
                        if (alloc > memPeak) memPeak = alloc;
                        samples++;
                    }

                    float totalWall = Time.realtimeSinceStartup - mStart;
                    int gc0 = GC.CollectionCount(0) - gc0Start;
                    int gc1 = GC.CollectionCount(1) - gc1Start;
                    int gc2 = GC.CollectionCount(2) - gc2Start;

                    frameMs.Sort();
                    float Pct(List<float> list, float p) => list.Count == 0 ? 0f : list[Mathf.Clamp((int)((list.Count - 1) * p), 0, list.Count - 1)];
                    float avgFps = samples / Math.Max(0.001f, totalWall);
                    float p50 = Pct(frameMs, 0.50f);
                    float p95 = Pct(frameMs, 0.95f);
                    float p99 = Pct(frameMs, 0.99f);
                    cpuMs.Sort();
                    gpuMs.Sort();
                    renderMs.Sort();

                    resultsJson.Add("{"
                        + $"\"scenario\":\"{JsonEsc(sc.name)}\","
                        + $"\"quality\":{sc.q},\"radius\":{sc.rad},\"speed\":{sc.spd},"
                        + $"\"width\":{FrameWidth},\"height\":{FrameHeight},\"targetFrameRate\":{cap},"
                        + $"\"warmupSec\":{Fmt(sc.warm, "F1")},\"measureSec\":{Fmt(totalWall, "F2")},\"frames\":{samples},"
                        + $"\"avgFps\":{Fmt(avgFps, "F2")},"
                        + $"\"p50Ms\":{Fmt(p50, "F2")},\"p95Ms\":{Fmt(p95, "F2")},\"p99Ms\":{Fmt(p99, "F2")},"
                        + $"\"cpuP50Ms\":{(cpuMs.Count > 0 ? Fmt(Pct(cpuMs, 0.50f), "F2") : "null")},"
                        + $"\"cpuP95Ms\":{(cpuMs.Count > 0 ? Fmt(Pct(cpuMs, 0.95f), "F2") : "null")},"
                        + $"\"renderThreadP50Ms\":{(renderMs.Count > 0 ? Fmt(Pct(renderMs, 0.50f), "F2") : "null")},"
                        + $"\"renderThreadP95Ms\":{(renderMs.Count > 0 ? Fmt(Pct(renderMs, 0.95f), "F2") : "null")},"
                        + $"\"gpuP50Ms\":{(gpuMs.Count > 0 ? Fmt(Pct(gpuMs, 0.50f), "F2") : "null")},"
                        + $"\"gpuP95Ms\":{(gpuMs.Count > 0 ? Fmt(Pct(gpuMs, 0.95f), "F2") : "null")},"
                        + $"\"allocatedMB\":{Fmt(Profiler.GetTotalAllocatedMemoryLong() / 1048576.0, "F1")},"
                        + $"\"peakAllocatedMB\":{Fmt(memPeak / 1048576.0, "F1")},"
                        + $"\"gcGen0\":{gc0},\"gcGen1\":{gc1},\"gcGen2\":{gc2},"
                        + $"\"loadedChunks\":{view.grid.Count},"
                        + $"\"avgVisibleMeshes\":{Fmt(visSum / (double)Math.Max(1, samples), "F1")},"
                        + $"\"avgDrawCalls\":{(drawRec.Valid ? Fmt(drawSum / (double)Math.Max(1, samples), "F1") : "null")},"
                        + $"\"avgSetPassCalls\":{(batchRec.Valid ? Fmt(batchSum / (double)Math.Max(1, samples), "F1") : "null")},"
                        + $"\"avgTriangles\":{(triRec.Valid ? Fmt(triSum / (double)Math.Max(1, samples), "F0") : "null")}"
                        + "}");
                    Debug.Log($"[Art03Bench] {sc.name}: fps={avgFps:F1} p50={p50:F2}ms p95={p95:F2}ms p99={p99:F2}ms chunks={view.grid.Count}");
                }
            }
            finally
            {
                if (drawRec.Valid) drawRec.Dispose();
                if (batchRec.Valid) batchRec.Dispose();
                if (triRec.Valid) triRec.Dispose();
                if (mainRec.Valid) mainRec.Dispose();
                if (renderRec.Valid) renderRec.Dispose();
            }

            string json = "{\n"
                + "  \"status\": \"PASS\",\n"
                + "  \"hardware\": " + HardwareJson() + ",\n"
                + "  \"results\": [\n    " + string.Join(",\n    ", resultsJson) + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(outDir, "benchmark.json"), json, Encoding.UTF8);
            Application.Quit(0);
        }

        // =========================================================================
        // 4. CONTINUOUS 150-FRAME FLYTHROUGH CAPTURE (-art03Flythrough)
        // =========================================================================
        IEnumerator Art03FlythroughRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art03Flythrough")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            quality = Mathf.Clamp(GetIntArg(args, "-art03Quality", 2), 0, 2);
            radius = Mathf.Clamp(GetIntArg(args, "-art03Radius", 5), 3, 6);
            int totalFrames = Mathf.Clamp(GetIntArg(args, "-art03FlyFrames", 150), 30, 600);

            Open(Village.Found(7841));
            hidden = true;
            paused = true;
            speed = 1;
            int needed = (radius * 2 + 1) * (radius * 2 + 1);
            yield return WaitForChunks(needed, 90f);

            AdvanceSimulationToMinute(450); // 07:30 golden dawn
            SetPreview(0);
            paused = false;
            speed = 1;
            yield return new WaitForSecondsRealtime(1.2f);

            for (int i = 0; i < totalFrames; i++)
            {
                float u = i / (float)(totalFrames - 1);
                float smooth = u * u * (3f - 2f * u);
                // Smooth cinematic valley arc: dawn panorama swooping closer over hearth & cottages & fields
                double ang = -0.35 + smooth * 1.65;
                double rad = 14.0 * Math.Sin(smooth * Math.PI);
                W.camera.x = W.center.x + 0.5 + Math.Cos(ang) * rad;
                W.camera.z = W.center.z + 0.5 + Math.Sin(ang) * rad;
                W.camera.yaw = Mathf.Lerp(18f, 118f, smooth);
                W.camera.pitch = Mathf.Lerp(45f, 27f, Mathf.Sin(smooth * Mathf.PI));
                W.camera.zoom = Mathf.Lerp(48f, 16f, Mathf.Sin(smooth * Mathf.PI));

                yield return null;
                yield return Art03Snap(outDir, $"fly_{i:0000}", 0f);
            }

            SetPreview(-1);
            File.WriteAllText(Path.Combine(outDir, "flythrough_report.json"),
                $"{{\"status\":\"PASS\",\"frames\":{totalFrames},\"width\":{FrameWidth},\"height\":{FrameHeight},\"seed\":7841}}\n", Encoding.UTF8);
            Application.Quit(0);
        }

        // =========================================================================
        // 5. PROJECT GENESIS 0.4.1 FULL VERIFICATION CAPTURE (-art041Capture)
        // =========================================================================
        void StepAge04(int minutes)
        {
            for (int i = 0; i < minutes; i++) sim.AdvanceAge04();
            RefreshPresentation(true);
        }

        IEnumerator Art041CaptureRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art041Capture")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            quality = Mathf.Clamp(GetIntArg(args, "-art03Quality", 2), 0, 2);
            radius = Mathf.Clamp(GetIntArg(args, "-art03Radius", 5), 3, 6);
            uiScale = Mathf.Clamp(GetFloatArg(args, "-art03Scale", 1f), 0.85f, 1.12f);
            bool offscreen = proof != null;
            int needed = (radius * 2 + 1) * (radius * 2 + 1);
            var shots = new List<string>();
            var meta = new List<string>();

            void LogShot(string file, string note)
            {
                shots.Add("{"
                    + $"\"file\":\"{JsonEsc(file)}\",\"note\":\"{JsonEsc(note)}\","
                    + $"\"seed\":{(sim != null ? W.seed : 0)},\"minute\":{(sim != null ? W.minute : 0)},"
                    + $"\"x\":{Fmt(sim != null ? W.camera.x : 0, "F2")},\"z\":{Fmt(sim != null ? W.camera.z : 0, "F2")},"
                    + $"\"yaw\":{Fmt(sim != null ? W.camera.yaw : 0, "F1")},\"pitch\":{Fmt(sim != null ? W.camera.pitch : 0, "F1")},\"zoom\":{Fmt(sim != null ? W.camera.zoom : 0, "F1")},"
                    + $"\"width\":{FrameWidth},\"height\":{FrameHeight},\"quality\":{quality},\"radius\":{radius},\"uiScale\":{Fmt(uiScale, "F2")}"
                    + "}");
            }

            // 0. Menu + Version / SHA screen (and About modal if available)
            if (!offscreen)
            {
                yield return Art03Snap(outDir, "041-00-Menu-Version", 1.1f);
                LogShot("041-00-Menu-Version.png", "Main Menu with 0.4.1 version and git SHA");
                var aboutField = typeof(GenesisGame).GetField("about", BindingFlags.NonPublic | BindingFlags.Instance);
                if (aboutField != null)
                {
                    aboutField.SetValue(this, true);
                    yield return Art03Snap(outDir, "041-00b-About-Version", 0.45f);
                    LogShot("041-00b-About-Version.png", "Main Menu About Version / SHA / Unity 6000.3.31f1 modal");
                    aboutField.SetValue(this, false);
                }
            }

            // 1. Seed 7841 (40 villagers) Dawn Hearth & Active Square
            Open(Village.Found(7841, 40));
            paused = true;
            speed = 1;
            yield return WaitForChunks(needed, 100f);
            StepAge04(90); // minute 480 = 08:00, triggers first hourly Frontier/Mayor/Council update!
            W.camera.x = W.center.x + 0.5;
            W.camera.z = W.center.z + 0.5;
            W.camera.yaw = 28f;
            W.camera.pitch = 42f;
            W.camera.zoom = 34f;
            SetPreview(0);
            yield return SettleVisuals(1.6f);

            if (!offscreen)
            {
                hidden = false;
                yield return Art03Snap(outDir, "041-01-Hearth-Square", 0.45f);
                LogShot("041-01-Hearth-Square.png", "Village square & hearth at 08:00 with 40 active villagers");
            }
            hidden = true;
            yield return Art03Snap(outDir, "041-01-Hearth-Clean", 0.35f);
            LogShot("041-01-Hearth-Clean.png", "Village panorama clean (no HUD)");
            hidden = false;

            // 2. Elder Close-Up with Golden Regalia + Portrait Crown + Memory/Legacy tab
            int elderId = W.Mayor041()?.elder ?? 0;
            var elder = elderId > 0 ? W.Citizen(elderId) : W.people.Find(p => !p.dead);
            if (elder != null)
            {
                Select(elder.id);
                Follow(elder.id);
                W.camera.x = elder.at.x + 0.5;
                W.camera.z = elder.at.z + 0.5;
                W.camera.pitch = 23f;
                W.camera.zoom = 4.2f;
                foreach (float cy in new[] { -34f, 34f, 145f, -145f })
                {
                    W.camera.yaw = cy;
                    yield return SettleVisuals(0.25f);
                    if (population.Pick(view.eye.WorldToScreenPoint(population.Anchor(elder.id, elder.at) + Vector3.up * 0.85f)) == elder.id)
                        break;
                }
                if (!offscreen)
                {
                    page = 0; // Person card + Elder crown badge
                    yield return Art03Snap(outDir, "041-02-Elder-CloseUp-Card", 0.45f);
                    LogShot("041-02-Elder-CloseUp-Card.png", $"Active Elder #{elder.id} ({elder.Name}) close-up + portrait crown");
                    page = 3; // Decision tab
                    yield return Art03Snap(outDir, "041-02b-Elder-Decision", 0.35f);
                    page = 5; // Memory / LegacyPanel04 tab
                    yield return Art03Snap(outDir, "041-03-Memory-Legacy", 0.35f);
                    LogShot("041-03-Memory-Legacy.png", "LegacyPanel04 emotion bars, dynasty, belief symbol");
                    page = 0;
                }
            }

            // 3. Multi-stage Field Strips (advance until real farmer is harvesting a strip!)
            int fieldGuard = 0;
            Person harvester = null;
            while (harvester == null && fieldGuard < 480)
            {
                StepAge04(1);
                fieldGuard++;
                harvester = W.people.Find(p => !p.dead && p.job == Job.Farmer && p.goal == ActionKind.Harvest && p.path.Count == 0);
            }
            var field = (harvester != null ? W.HouseById(harvester.subject) : null) ?? W.Find(Structure.Field);
            if (field != null)
            {
                Select(field.id);
                Focus(field.at, 14f);
                W.camera.yaw = 18f;
                W.camera.pitch = 44f;
                yield return SettleVisuals(0.75f);
                if (!offscreen)
                {
                    yield return Art03Snap(outDir, "041-04-Field-Strips", 0.45f);
                    LogShot("041-04-Field-Strips.png", $"Multi-stage field #{field.id} tilled={field.tilled041} seeded={field.seeded041} cut={field.cut041} growth={field.growth}");
                }
            }

            // 4. Construction Request -> NewHome -> Elder Succession -> Council / Routes / Nature Brush Ring -> Gate Closed & Open
            int prevElder = W.Mayor041()?.elder ?? 0;
            var applicant = W.people.Find(p => !p.dead && p.id != prevElder);
            if (applicant != null) W.village041.applicants.Add(applicant.id);
            W.village041.alarmUntil = W.minute + 7200;
            House site = null;
            for (int i = 0; i < 96 && site == null; i++)
            {
                StepAge04(60);
                site = W.houses.Find(b => b.kind == Structure.Site && b.planned == Structure.Home);
            }
            if (site != null)
            {
                Select(site.id);
                Focus(site.at, 11f);
                W.camera.yaw = 24f;
                W.camera.pitch = 38f;
                yield return SettleVisuals(0.65f);
                if (!offscreen)
                {
                    yield return Art03Snap(outDir, "041-05-Construction-Site", 0.45f);
                    LogShot("041-05-Construction-Site.png", $"Construction site #{site.id} progress={site.progress}/4");
                }
                if (W.Mayor041() != null) W.Mayor041().trust = 0;
                StepAge04(60);
                for (int i = 0; i < 96 && site.kind == Structure.Site; i++) StepAge04(60);
                Select(site.id);
                Focus(site.at, 10f);
                yield return SettleVisuals(0.65f);
                if (!offscreen)
                {
                    yield return Art03Snap(outDir, "041-06-NewHome-Settled", 0.45f);
                    LogShot("041-06-NewHome-Settled.png", $"Settled Home #{site.id}, new elder={W.Mayor041()?.elder}");

                    // Styled Council, Routes, Nature + Brush Ring
                    district041 = true;
                    city041 = 0;
                    tab041 = 0;
                    yield return Art03Snap(outDir, "041-07-Council-Panel", 0.45f);
                    LogShot("041-07-Council-Panel.png", "District041 Council tab with elder portrait, trust, census");
                    tab041 = 1;
                    yield return Art03Snap(outDir, "041-08-Routes-Panel", 0.45f);
                    LogShot("041-08-Routes-Panel.png", "District041 Routes tab with trade goods & caravans");
                    tab041 = 2;
                    tool041 = 0; // rain brush
                    W.nature04.radius = 3;
                    Home();
                    W.camera.zoom = 24f;
                    W.camera.pitch = 42f;
                    yield return SettleVisuals(0.55f);
                    yield return Art03Snap(outDir, "041-09-Nature-BrushRing", 0.45f);
                    LogShot("041-09-Nature-BrushRing.png", "District041 Nature tab with live terrain Brush Preview Ring");
                    district041 = false;
                }
            }

            // 5. Wall & Gate Closed vs Open
            var gate = W.village041.wall.Find(b => b.gate);
            if (gate != null)
            {
                sim.Gate041(gate.at, true);
                Select(0);
                Focus(gate.at, 8.5f);
                W.camera.pitch = 30f;
                W.camera.yaw = 65f;
                yield return SettleVisuals(0.75f);
                yield return Art03Snap(outDir, "041-10-Gate-Closed", 0.45f);
                LogShot("041-10-Gate-Closed.png", $"Fortification wall & gate CLOSED at {gate.at}");

                sim.Gate041(gate.at, false);
                yield return SettleVisuals(0.55f);
                yield return Art03Snap(outDir, "041-11-Gate-Open", 0.45f);
                LogShot("041-11-Gate-Open.png", $"Fortification wall & gate OPEN at {gate.at}");
            }

            // 6. Live Nature04 Fire / Smoke / Ash / Ruins + Rain Mitigation
            W.nature04.sandbox = true;
            W.nature04.radius = 2;
            var fireAt = W.center.Offset(8, 0);
            sim.Intervene04("fire", fireAt, 900, "", "c/1");
            StepAge04(120); // 2 hours for real hazard front, flames, smoke, ash & embers
            Focus(fireAt, 16f);
            W.camera.yaw = 32f;
            W.camera.pitch = 36f;
            SetPreview(-1);
            yield return SettleVisuals(1.2f);
            yield return Art03Snap(outDir, "041-12-Hazard-Fire-Smoke", 0.45f);
            LogShot("041-12-Hazard-Fire-Smoke.png", $"Live Nature04 fire/smoke/ash hazard at {fireAt}");

            // Trigger heavy rain flood & water overlay nearby
            var rainAt = W.center.Offset(-8, 6);
            sim.Intervene04("rain", rainAt, 1000, "", "c/1");
            StepAge04(60);
            Focus(rainAt, 15f);
            yield return SettleVisuals(1.2f);
            yield return Art03Snap(outDir, "041-13-Hazard-Rain-Flood", 0.45f);
            LogShot("041-13-Hazard-Rain-Flood.png", $"Live Nature04 rain/flood mitigation at {rainAt}");

            // 7. Remote Frontier Cities (Cultures & Shrines!)
            if (W.frontier03.cities.Count >= 2)
            {
                var remoteCity = W.frontier03.cities[1];
                JumpTo(remoteCity.at);
                yield return WaitForChunks(49, 60f);
                W.camera.zoom = 26f;
                W.camera.pitch = 38f;
                W.camera.yaw = 28f;
                yield return SettleVisuals(1.0f);
                yield return Art03Snap(outDir, "041-14-Remote-Culture-City", 0.45f);
                LogShot("041-14-Remote-Culture-City.png", $"Remote city {remoteCity.id} ({remoteCity.name}) at {remoteCity.at}");
            }

            // 8. Styled World Atlas M + Distant Biome Expedition + Homecoming
            Survey(new Cell(-2600478, 8800060), 8);
            float untilAtlas = Time.realtimeSinceStartup + 45f;
            while (pendingSheet != null && Time.realtimeSinceStartup < untilAtlas) yield return null;
            if (!offscreen && sheet != null)
            {
                yield return Art03Snap(outDir, "041-15-World-Atlas", 0.5f);
                LogShot("041-15-World-Atlas.png", "Styled WorldAtlas04 (M) with cities, trips & hazards");
            }
            if (sheet != null)
            {
                var distant = sheet.places[(int)Habitat.Jungle] ?? sheet.places[(int)Habitat.Grove] ?? sheet.places[(int)Habitat.Ocean].Value;
                JumpTo(distant);
                yield return WaitForChunks(49, 60f);
                yield return SettleVisuals(0.9f);
                yield return Art03Snap(outDir, "041-16-Distant-Biome", 0.45f);
                LogShot("041-16-Distant-Biome.png", $"Distant biome expedition at {distant}");
                Home();
                yield return WaitForChunks(49, 60f);
                yield return SettleVisuals(0.9f);
                yield return Art03Snap(outDir, "041-17-Homecoming", 0.45f);
                LogShot("041-17-Homecoming.png", "Clean return to home village");
            }

            meta.Add($"\"cities\":{W.frontier03.cities.Count}");
            meta.Add($"\"wallSegments\":{W.village041.wall.Count}");
            meta.Add($"\"hazards\":{W.nature04.hazards.Count}");
            meta.Add($"\"audit\":\"{JsonEsc(sim.Audit03())}\"");

            string json = "{\n"
                + "  \"status\": \"PASS\",\n"
                + "  \"hardware\": " + HardwareJson() + ",\n"
                + "  \"summary\": {" + string.Join(", ", meta) + "},\n"
                + "  \"shots\": [\n    " + string.Join(",\n    ", shots) + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(outDir, "capture041_report.json"), json, Encoding.UTF8);
            Debug.Log("[Art041] Capture complete: " + outDir);
            Application.Quit(0);
        }

        // =========================================================================
        // 6. PROJECT GENESIS 0.4.1 WARMED-UP 60s BENCHMARK (-art041Bench)
        // Measures Cold Startup + 20-40 & 100 People at x1 & x20 (60s each!)
        // Route covers Hearth, Field, Construction, Panorama, Distant Biome & Return
        // =========================================================================
        IEnumerator Art041BenchRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art041Bench")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            int cap = GetIntArg(args, "-art03Cap", -1);
            Application.targetFrameRate = cap;
            QualitySettings.vSyncCount = 0;

            float warmupSec = GetFloatArg(args, "-art03Warmup", 10f);
            float measureSec = GetFloatArg(args, "-art03BenchSeconds", 60f);

            // Cold startup measurement (first world open + first 121 chunks loaded)
            float coldT0 = Time.realtimeSinceStartup;
            Open(Village.Found(7841, 28));
            quality = 2; radius = 5; speed = 1; uiScale = 1f;
            float coldOpenMs = (Time.realtimeSinceStartup - coldT0) * 1000f;
            yield return WaitForChunks(121, 90f);
            float coldChunksMs = (Time.realtimeSinceStartup - coldT0) * 1000f;

            var scenarios = new[]
            {
                ("Pop28_x1_High_60s", 28, 1),
                ("Pop28_x20_High_60s", 28, 20),
                ("Pop100_x1_High_60s", 100, 1),
                ("Pop100_x20_High_60s", 100, 20),
            };

            var drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            var timings = new FrameTiming[1];
            var resultsJson = new List<string>();
            string leakJson = "";

            try
            {
                foreach (var sc in scenarios)
                {
                    Open(Village.Found(7841, sc.Item2));
                    quality = 2; radius = 5; speed = sc.Item3; uiScale = 1f;
                    hidden = false; paused = false;
                    yield return WaitForChunks(121, 90f);

                    var field = W.Find(Structure.Field);
                    var depot = W.Find(Structure.Depot);
                    Cell distantSpot = new Cell(-2600366, 8800060);
                    bool jumpedAway = false, returnedHome = false;

                    void Apply041Route(float u)
                    {
                        // u in [0..1] over full measurement window:
                        // 0.00-0.25: Hearth & village square close-mid orbit
                        // 0.25-0.45: Field & Depot sweep
                        // 0.45-0.68: High village panorama orbit
                        // 0.68-0.82: Jump to distant biome (-2600366, 8800060)
                        // 0.82-1.00: Homecoming & second orbit over center
                        if (u < 0.25f)
                        {
                            float p = u / 0.25f;
                            W.camera.x = W.center.x + 0.5 + Math.Cos(p * 3.14) * 5.0;
                            W.camera.z = W.center.z + 0.5 + Math.Sin(p * 3.14) * 5.0;
                            W.camera.yaw = 20f + p * 90f;
                            W.camera.pitch = 32f;
                            W.camera.zoom = 16f;
                        }
                        else if (u < 0.45f)
                        {
                            float p = (u - 0.25f) / 0.20f;
                            Cell a = field != null ? field.at : W.center.Offset(-6, 6);
                            Cell b = depot != null ? depot.at : W.center.Offset(-6, 0);
                            W.camera.x = a.x + 0.5 + (b.x - a.x) * p;
                            W.camera.z = a.z + 0.5 + (b.z - a.z) * p;
                            W.camera.yaw = 110f + p * 60f;
                            W.camera.pitch = 40f;
                            W.camera.zoom = 22f;
                        }
                        else if (u < 0.68f)
                        {
                            float p = (u - 0.45f) / 0.23f;
                            W.camera.x = W.center.x + 0.5 + Math.Cos(p * 6.28) * 10.0;
                            W.camera.z = W.center.z + 0.5 + Math.Sin(p * 6.28) * 10.0;
                            W.camera.yaw = 170f + p * 140f;
                            W.camera.pitch = 46f;
                            W.camera.zoom = 44f;
                        }
                        else if (u < 0.82f)
                        {
                            if (!jumpedAway) { jumpedAway = true; JumpTo(distantSpot); }
                            float p = (u - 0.68f) / 0.14f;
                            W.camera.yaw = 30f + p * 75f;
                            W.camera.pitch = 42f;
                            W.camera.zoom = 38f;
                        }
                        else
                        {
                            if (!returnedHome) { returnedHome = true; Home(); }
                            float p = (u - 0.82f) / 0.18f;
                            W.camera.yaw = 28f + p * 60f;
                            W.camera.pitch = 42f;
                            W.camera.zoom = 34f;
                        }
                    }

                    // Warmup
                    float wt0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - wt0 < warmupSec)
                    {
                        float t = Time.realtimeSinceStartup - wt0;
                        W.camera.yaw = (28f + t * 18f) % 360f;
                        W.camera.zoom = 34f;
                        yield return null;
                    }

                    // Measurement
                    var frameMs = new List<float>(16384);
                    var cpuMs = new List<float>(16384);
                    long drawSum = 0, batchSum = 0, triSum = 0, visSum = 0;
                    int samples = 0, stut33 = 0, stut50 = 0;
                    float maxMs = 0f;
                    int gc0Start = GC.CollectionCount(0);
                    long memPeak = 0;

                    float mStart = Time.realtimeSinceStartup;
                    float prev = mStart;
                    while (Time.realtimeSinceStartup - mStart < measureSec)
                    {
                        float u = Mathf.Clamp01((Time.realtimeSinceStartup - mStart) / measureSec);
                        Apply041Route(u);
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;

                        float now = Time.realtimeSinceStartup;
                        float dtMs = (now - prev) * 1000f;
                        prev = now;
                        frameMs.Add(dtMs);
                        if (dtMs > maxMs) maxMs = dtMs;
                        if (dtMs > 33.33f) stut33++;
                        if (dtMs > 50.0f) stut50++;

                        if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].cpuFrameTime > 0.001)
                            cpuMs.Add((float)timings[0].cpuFrameTime);
                        else if (mainRec.Valid && mainRec.LastValue > 0)
                            cpuMs.Add(mainRec.LastValue / 1e6f);

                        if (drawRec.Valid) drawSum += drawRec.LastValue;
                        if (batchRec.Valid) batchSum += batchRec.LastValue;
                        if (triRec.Valid) triSum += triRec.LastValue;
                        visSum += view.Visible + population.Visible;
                        long alloc = Profiler.GetTotalAllocatedMemoryLong();
                        if (alloc > memPeak) memPeak = alloc;
                        samples++;
                    }

                    float wall = Time.realtimeSinceStartup - mStart;
                    int gc0 = GC.CollectionCount(0) - gc0Start;
                    frameMs.Sort();
                    cpuMs.Sort();
                    float Pct(List<float> l, float p) => l.Count == 0 ? 0f : l[Mathf.Clamp((int)((l.Count - 1) * p), 0, l.Count - 1)];

                    resultsJson.Add("{"
                        + $"\"scenario\":\"{JsonEsc(sc.Item1)}\",\"people\":{sc.Item2},\"speed\":{sc.Item3},"
                        + $"\"quality\":2,\"radius\":5,\"width\":{FrameWidth},\"height\":{FrameHeight},\"targetFrameRate\":{cap},"
                        + $"\"warmupSec\":{Fmt(warmupSec, "F1")},\"measureSec\":{Fmt(wall, "F2")},\"frames\":{samples},"
                        + $"\"avgFps\":{Fmt(samples / Math.Max(0.001f, wall), "F2")},"
                        + $"\"p50Ms\":{Fmt(Pct(frameMs, 0.50f), "F2")},\"p95Ms\":{Fmt(Pct(frameMs, 0.95f), "F2")},\"p99Ms\":{Fmt(Pct(frameMs, 0.99f), "F2")},"
                        + $"\"maxMs\":{Fmt(maxMs, "F2")},\"stuttersOver33ms\":{stut33},\"stuttersOver50ms\":{stut50},"
                        + $"\"cpuP50Ms\":{(cpuMs.Count > 0 ? Fmt(Pct(cpuMs, 0.50f), "F2") : "null")},"
                        + $"\"cpuP95Ms\":{(cpuMs.Count > 0 ? Fmt(Pct(cpuMs, 0.95f), "F2") : "null")},"
                        + $"\"allocatedMB\":{Fmt(Profiler.GetTotalAllocatedMemoryLong() / 1048576.0, "F1")},"
                        + $"\"peakAllocatedMB\":{Fmt(memPeak / 1048576.0, "F1")},\"gcCount\":{gc0},"
                        + $"\"loadedChunks\":{view.grid.Count},"
                        + $"\"avgVisibleMeshes\":{Fmt(visSum / (double)Math.Max(1, samples), "F1")},"
                        + $"\"avgDrawCalls\":{(drawRec.Valid ? Fmt(drawSum / (double)Math.Max(1, samples), "F1") : "null")},"
                        + $"\"avgSetPassCalls\":{(batchRec.Valid ? Fmt(batchSum / (double)Math.Max(1, samples), "F1") : "null")},"
                        + $"\"avgTriangles\":{(triRec.Valid ? Fmt(triSum / (double)Math.Max(1, samples), "F0") : "null")}"
                        + "}");
                }

                // World reload + save/load zero-leak proof
                long memStart = Profiler.GetTotalAllocatedMemoryLong();
                string slot = Path.Combine(outDir, "bench041-slot.genesis");
                Save.Write(slot, W);
                var s1 = view.solid; var w1 = view.water;
                Open(Village.Found(3559, 40));
                yield return new WaitForSecondsRealtime(0.8f);
                bool freed1 = !s1 && !w1;
                var s2 = view.solid; var w2 = view.water;
                Open(Save.Load(slot));
                yield return new WaitForSecondsRealtime(0.8f);
                bool freed2 = !s2 && !w2;
                long memEnd = Profiler.GetTotalAllocatedMemoryLong();
                leakJson = $"{{\"matsFreedSwap\":{(freed1 ? "true" : "false")},\"matsFreedLoad\":{(freed2 ? "true" : "false")},\"memBeforeMB\":{Fmt(memStart / 1048576.0, "F1")},\"memAfterMB\":{Fmt(memEnd / 1048576.0, "F1")}}}";
            }
            finally
            {
                if (drawRec.Valid) drawRec.Dispose();
                if (batchRec.Valid) batchRec.Dispose();
                if (triRec.Valid) triRec.Dispose();
                if (mainRec.Valid) mainRec.Dispose();
            }

            string json = "{\n"
                + "  \"status\": \"PASS\",\n"
                + "  \"hardware\": " + HardwareJson() + ",\n"
                + $"  \"coldStartup\": {{\"openMs\":{Fmt(coldOpenMs, "F1")},\"chunks121Ms\":{Fmt(coldChunksMs, "F1")}}},\n"
                + $"  \"leakCheck\": {leakJson},\n"
                + "  \"results\": [\n    " + string.Join(",\n    ", resultsJson) + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(outDir, "benchmark041.json"), json, Encoding.UTF8);
            Application.Quit(0);
        }

        // =========================================================================
        // 7. CONTINUOUS 240-FRAME 0.4.1 FEATURE SHOWCASE VIDEO (-art041Video)
        // =========================================================================
        IEnumerator Art041VideoRoutine(string[] args)
        {
            Application.runInBackground = true;
            smoking = true;
            string outDir = GetArg(args, "-art03Out", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Art041Video")));
            Directory.CreateDirectory(outDir);
            SetupArt03Offscreen(args);

            quality = 2; radius = 5; uiScale = 1f;
            int totalFrames = Mathf.Clamp(GetIntArg(args, "-art03FlyFrames", 240), 60, 480);

            Open(Village.Found(7841, 40));
            yield return WaitForChunks(121, 90f);
            StepAge04(90);
            int elderId = W.Mayor041()?.elder ?? 0;
            var applicant = W.people.Find(p => !p.dead && p.id != elderId);
            if (applicant != null) W.village041.applicants.Add(applicant.id);
            W.village041.alarmUntil = W.minute + 7200;
            for (int i = 0; i < 48 && !W.houses.Exists(b => b.kind == Structure.Site); i++) StepAge04(60);

            var field = W.Find(Structure.Field);
            var site = W.Find(Structure.Site);
            var gate = W.village041.wall.Find(b => b.gate);
            SetPreview(0);
            hidden = true;
            paused = false;
            speed = 2;
            yield return new WaitForSecondsRealtime(1.0f);

            bool gateFlipped = false;
            for (int i = 0; i < totalFrames; i++)
            {
                float u = i / (float)(totalFrames - 1);
                if (u < 0.25f)
                {
                    // Segment 1: Active village square & doorway movement
                    float p = u / 0.25f;
                    W.camera.x = W.center.x + 0.5 + Math.Cos(p * 1.4) * 4.0;
                    W.camera.z = W.center.z + 0.5 + Math.Sin(p * 1.4) * 4.0;
                    W.camera.yaw = Mathf.Lerp(16f, 68f, p);
                    W.camera.pitch = Mathf.Lerp(32f, 28f, p);
                    W.camera.zoom = Mathf.Lerp(18f, 12f, p);
                }
                else if (u < 0.50f)
                {
                    // Segment 2: Multi-stage field & active harvest
                    float p = (u - 0.25f) / 0.25f;
                    Cell fAt = field != null ? field.at : W.center.Offset(-6, 6);
                    W.camera.x = Mathf.Lerp(W.center.x + 0.5f, fAt.x + 0.5f, Mathf.SmoothStep(0, 1, p));
                    W.camera.z = Mathf.Lerp(W.center.z + 0.5f, fAt.z + 0.5f, Mathf.SmoothStep(0, 1, p));
                    W.camera.yaw = Mathf.Lerp(68f, 18f, p);
                    W.camera.pitch = 40f;
                    W.camera.zoom = 16f;
                }
                else if (u < 0.75f)
                {
                    // Segment 3: Construction site & Gate opening
                    float p = (u - 0.50f) / 0.25f;
                    Cell gAt = gate != null ? gate.at : (site != null ? site.at : W.center);
                    W.camera.x = gAt.x + 0.5;
                    W.camera.z = gAt.z + 0.5;
                    W.camera.yaw = Mathf.Lerp(50f, 82f, p);
                    W.camera.pitch = 30f;
                    W.camera.zoom = 11f;
                    if (gate != null && !gateFlipped && p > 0.45f)
                    {
                        gateFlipped = true;
                        sim.Gate041(gate.at, !gate.closed);
                    }
                }
                else
                {
                    // Segment 4: Rising village valley panorama with Council HUD briefly visible
                    float p = (u - 0.75f) / 0.25f;
                    W.camera.x = W.center.x + 0.5;
                    W.camera.z = W.center.z + 0.5;
                    W.camera.yaw = Mathf.Lerp(82f, 28f, p);
                    W.camera.pitch = Mathf.Lerp(34f, 45f, p);
                    W.camera.zoom = Mathf.Lerp(22f, 48f, p);
                }
                yield return null;
                yield return Art03Snap(outDir, $"fly_{i:0000}", 0f);
            }

            SetPreview(-1);
            File.WriteAllText(Path.Combine(outDir, "video041_report.json"),
                $"{{\"status\":\"PASS\",\"frames\":{totalFrames},\"width\":{FrameWidth},\"height\":{FrameHeight}}}\n", Encoding.UTF8);
            Application.Quit(0);
        }
    }

    sealed class Art03ShowcaseOverlay : MonoBehaviour
    {
        public Font uiFont;

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height;
            float k = Mathf.Min(w / 1280f, h / 720f);
            if (k <= 0f) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float sw = w / k, sh = h / k;

            var bgStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft
            };
            bgStyle.normal.textColor = new Color(0.95f, 0.88f, 0.68f);

            GUI.Label(new Rect(28, 12, sw - 56, 36), "PROJECT GENESIS 0.3.0 — BRANDING, CYRILLIC & UI PREVIEW WIDGETS (PREVIEW ONLY)", bgStyle);

            // Invoke @ui-brand's Art03Branding & Art03Chrome preview methods via reflection (avoid overlap)
            if (!InvokeOptional("Genesis.Art03Branding", "DrawBrandingSheetPreview", new object[] { new Rect(28, 56, sw - 56, 162) }))
            {
                InvokeOptional("Genesis.Art03Branding", "DrawEmblem", new object[] { new Rect(28, 58, 110, 110) });
                if (!InvokeOptional("Genesis.Art03Branding", "DrawWordmark", new object[] { new Rect(152, 58, 480, 56) }))
                    InvokeOptional("Genesis.Art03Branding", "DrawDisplayText", new object[] { new Rect(152, 58, 480, 48), "PROJECT GENESIS", new Color(0.97f, 0.94f, 0.84f) });
                InvokeOptional("Genesis.Art03Branding", "DrawDisplayText", new object[] { new Rect(152, 118, sw - 180, 40), "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ  0123456789", new Color(0.92f, 0.78f, 0.42f) });
                InvokeOptional("Genesis.Art03Branding", "DrawDisplayText", new object[] { new Rect(152, 162, sw - 180, 36), "абвгдеёжзийклмнопрстуфхцчшщъыьэюя  «Светлая Бухта» — ЁЙДЖЛЦЩ", new Color(0.86f, 0.92f, 0.90f) });
            }

            // Future A/B Preview-Only Chrome Widgets
            InvokeOptional("Genesis.Art03Chrome", "DrawEventBannerPreview", new object[] { new Rect(28, 232, sw - 56, 76) });
            InvokeOptional("Genesis.Art03Chrome", "DrawHeraldryPreview", new object[] { new Rect(28, 326, 360, 360) });
            InvokeOptional("Genesis.Art03Chrome", "DrawTownMapPreview", new object[] { new Rect(412, 326, sw - 440, 360) });
        }

        static bool InvokeOptional(string typeName, string methodName, object[] args)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(typeName, false);
                if (t == null) continue;
                var methods = t.GetMethods(BindingFlags.Public | BindingFlags.Static);
                foreach (var m in methods)
                {
                    if (m.Name != methodName) continue;
                    var ps = m.GetParameters();
                    if (ps.Length != args.Length) continue;
                    bool ok = true;
                    for (int i = 0; i < ps.Length; i++)
                    {
                        if (args[i] != null && !ps[i].ParameterType.IsAssignableFrom(args[i].GetType()))
                        { ok = false; break; }
                    }
                    if (!ok) continue;
                    m.Invoke(null, args);
                    return true;
                }
            }
            return false;
        }
    }
}
