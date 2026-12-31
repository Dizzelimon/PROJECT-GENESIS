using UnityEngine;
using UnityEngine.Profiling;
using System;
using System.IO;
using System.Collections;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        readonly float[] times = new float[240], sorted = new float[240];
        int sample, used;
        float median, slow;
        void Sample(float dt)
        {
            times[sample] = dt * 1000;
            sample = (sample + 1) % times.Length;
            used = Math.Min(used + 1, times.Length);
            if (elapsed + dt < .6f) return;
            Array.Copy(times, sorted, used);
            Array.Sort(sorted, 0, used);
            median = sorted[used / 2];
            slow = sorted[(used - 1) * 95 / 100];
        }
        string FrameStats() => string.Format(ru["framing"], median, slow, view.Visible + population.Visible);

        // Render the live URP camera even when Windows hides the unattended player.
        bool smoking;
        RenderTexture proof;
        string folder;
        void LateUpdate()
        {
            if (proof) (view?.eye ?? backdrop).Render();
        }
        IEnumerator Capture(string name, float settle = .65f)
        {
            yield return new WaitForSecondsRealtime(settle);
            yield return new WaitForEndOfFrame();
            Debug.Log($"Capture {name} rendered={Time.renderedFrameCount} frame={Time.frameCount}");
            var active = RenderTexture.active;
            if (proof) RenderTexture.active = proof;
            var image = new Texture2D(FrameWidth, FrameHeight, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            RenderTexture.active = active;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }
#if UNITY_EDITOR
        public string CheckPlay041()
        {
            Open(Village.Found(7841,20));
            paused=true;
            for(int i=0;i<720;i++)sim.AdvanceAge04();
            if(sim.Audit03()!="" || (W.Mayor041()?.elder??0)<=0 || W.frontier03.cities.Count<2 ||
                sim.Beliefs04.Profile(W.people[0].id)==null)throw new Exception("Incomplete region");
            return $"minute={W.minute} cities={W.frontier03.cities.Count} mayor={W.Mayor041().elder} alive={W.Alive}";
        }
#endif
#if GENESIS_AUDIO
        // Sample only this player's mixer. Never read a microphone or change system volume.
        float outputDb041;
        IEnumerator MeasureOutput041(float seconds)
        {
            var samples=new float[1024];
            double energy=0;
            int count=0;
            float until=Time.realtimeSinceStartup+seconds;
            do
            {
                yield return null;
                AudioListener.GetOutputData(samples,0);
                foreach(float sample in samples)energy+=sample*sample;
                count+=samples.Length;
            }while(Time.realtimeSinceStartup<until);
            outputDb041=10*Mathf.Log10(Mathf.Max(1e-12f,(float)(energy/count)));
        }
#endif
        IEnumerator Smoke()
        {
            Application.runInBackground = true;
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Proof"));
            Directory.CreateDirectory(folder);
            smoking = true;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-genesisOffscreen") >= 0)
            {
                bool qhd = Array.IndexOf(Environment.GetCommandLineArgs(), "-genesisQHD") >= 0;
                proof = new RenderTexture(qhd ? 2560 : Screen.width, qhd ? 1440 : Screen.height, 24, RenderTextureFormat.ARGB32);
                proof.Create();
                backdrop.targetTexture = proof;
            }
            quality = 2;
            radius = 5;
            uiScale = 1;
#if GENESIS_AUDIO
            bool checkAudio=Array.IndexOf(Environment.GetCommandLineArgs(), "-genesisAudioCheck")>=0;
            string meter="";
            if(checkAudio)
            {
                OpenSound041();
                if(sound041?.Running!=true)
                { Debug.LogError("Menu sound unavailable");Application.Quit(40);yield break; }
                float deadline=Time.realtimeSinceStartup+15;
                while(sound041.Loaded<45 && Time.realtimeSinceStartup<deadline)yield return null;
                yield return new WaitForSecondsRealtime(.8f);
                yield return MeasureOutput041(1f);
                float title=outputDb041;
                Mixer041().Mute=true;ApplySound041();
                yield return new WaitForSecondsRealtime(.35f);
                yield return MeasureOutput041(.35f);
                float muted=outputDb041;
                Mixer041().Mute=false;Mixer041()[Sound.Channel.Nature]=0;ApplySound041();
                sound041.Test(Sound.Channel.Master);
                yield return MeasureOutput041(.5f);
                float test=outputDb041;
                Mixer041()[Sound.Channel.Nature]=new Sound.Levels()[Sound.Channel.Nature];ApplySound041();
                meter=$" menuDB={title:F1} mutedDB={muted:F1} testDB={test:F1}";
                Debug.Log(meter);
                if(!(title > -68 && muted < -85 && test > -68))
                { Debug.LogError("Menu mixer failed");Application.Quit(45);yield break; }
            }
#endif
            if (!proof) yield return Capture("Menu", 1.4f);
            Open(Village.Found(7841));
#if GENESIS_AUDIO
            if(checkAudio && sound041?.Running!=true)
            { Debug.LogError("Sound unavailable");Application.Quit(41);yield break; }
#endif
            float until = Time.realtimeSinceStartup + 100;
            speed = 1;
            while (view.grid.Count < 121 && Time.realtimeSinceStartup < until) yield return null;
            if (view.grid.Count < 121) { Application.Quit(3); yield break; }
            yield return Capture("Village", 4);
            var report = $"GPU={SystemInfo.graphicsDeviceName} {FrameWidth}x{FrameHeight} high x1 fps={fps:F1} p50={median:F2} p95={slow:F2}";
#if GENESIS_AUDIO
            if(checkAudio)
            {
                yield return MeasureOutput041(1f);
                report+=meter+$" worldDB={outputDb041:F1}";
                var voices=view.eye.GetComponentsInChildren<AudioSource>();
                int playing=Array.FindAll(voices,s=>s.clip && s.isPlaying && !s.mute && s.volume>0).Length;
                report+=$" clips={sound041.Loaded} started={sound041.Started} playing={playing}";
                if(!(outputDb041 > -68) || sound041.Loaded!=45 || playing==0 || sound041.Started==0 ||
                    UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length!=1)
                { Debug.LogError(report); Application.Quit(42);yield break; }
                menu=options=audioPage041=true;
                if(!proof)yield return Capture("AudioSettings",.5f);
                menu=options=audioPage041=false;
            }
#endif
            // The same atlas and jump as the player, with the original settlement fully unloaded.
            paused = true;
            int departure = W.minute;
            var village = Atlas.Chunk(W.center);
            Survey(new Cell(-2600478,8800060),8);
            while (pendingSheet != null && Time.realtimeSinceStartup < until) yield return null;
            if (sheet == null || !sheet.places[(int)Habitat.Ocean].HasValue)
            { Application.Quit(18); yield break; }
            if (!proof) yield return Capture("Atlas");
            var remote = sheet.places[(int)Habitat.Jungle] ?? sheet.places[(int)Habitat.Grove] ??
                sheet.places[(int)Habitat.Ocean].Value;
            JumpTo(remote);
            var distant = Atlas.Chunk(remote);
            while ((!view.grid.Contains(distant) || view.grid.Count < 49) && Time.realtimeSinceStartup < until)
                yield return null;
            if (!view.grid.Contains(distant) || view.grid.Contains(village) || !Flight04.Position(W.camera).Equals(remote))
            { Application.Quit(19); yield break; }
            yield return Capture("Expedition",1);
            report += $" remote={remote} biome={sim.atlas.Read(remote).biome} fpsAway={fps:F1}";
            Home();
            while ((!view.grid.Contains(village) || view.grid.Count < 49) && Time.realtimeSinceStartup < until)
                yield return null;
            if (W.minute != departure || !view.grid.Contains(village) || view.grid.Contains(distant) ||
                !Flight04.Position(W.camera).Equals(W.center))
            { Application.Quit(20); yield break; }
            yield return Capture("Homecoming",1);
            paused = false;
            speed = 20;
            Person farmer = null;
            while (farmer == null && Time.realtimeSinceStartup < until)
            {
                farmer = W.people.Find(p => p.job == Job.Farmer && p.goal == ActionKind.Harvest && p.path.Count == 0);
                yield return null;
            }
            if (farmer == null) { Application.Quit(5); yield break; }
            paused = true;
            speed = 1;
            int id = farmer.id;
            Select(id);
            Follow(id);
            W.camera.pitch = 29;
            W.camera.yaw = -78;
            W.camera.zoom = 4;
            int minute = W.minute;
            if (!proof) yield return Capture("Profile", 1.1f);
            ToggleOverlay(true);
            inscription = true;
            yield return Capture("Citizen", proof ? 1.2f : .45f);
            var at = population.Anchor(id, farmer.at) + Vector3.up * .86f;
            int picked = population.Pick(view.eye.WorldToScreenPoint(at));
            Debug.Log($"Selection #{id} ray hit #{picked}");
            if (picked != id) { Application.Quit(11); yield break; }
            inscription = false;
            yield return Capture("Farmer");
            if (minute != W.minute || W.camera.follow != id || farmer.goal != ActionKind.Harvest ||
                sim.Beliefs04.Profile(id) == null || W.story03.lastHour < 0)
            { Application.Quit(6); yield break; }
            if(!proof)
            {
                hidden=false;
                Select(farmer.subject);W.camera.yaw=12;W.camera.pitch=49;Focus(W.HouseById(farmer.subject).at,23);
                yield return Capture("Strips",1);
                district041=true;tab041=1;
                yield return Capture("Region");
                district041=false;Select(id);Follow(id);
            }
            var file = Path.Combine(folder, "smoke.genesis");
            Save.Write(file, W);
            Open(Save.Load(file));
            paused = true;
            if (W.minute != minute || W.Citizen(id) == null || W.camera.follow != id)
            { Application.Quit(4); yield break; }
            farmer = W.Citizen(id);
            paused = false;
            while (!(farmer.goal == ActionKind.Deliver && farmer.path.Count > 0 && farmer.grain > 0) && Time.realtimeSinceStartup < until)
                yield return null;
            if (farmer.grain <= 0) { Application.Quit(12); yield break; }
            W.camera.yaw = 135;
            W.camera.zoom = 5;
            hidden = true;
            yield return Capture("Carrying", .48f);
            while (farmer.goal == ActionKind.Deliver && farmer.path.Count > 0 && Time.realtimeSinceStartup < until)
                yield return null;
            if (!W.houses.Exists(b=>b.kind==Structure.Depot && farmer.at.Equals(b.Door))) { Application.Quit(13); yield break; }
            W.camera.yaw = -45;
            yield return Capture("Depot", .36f);
            while (farmer.grain > 0 && Time.realtimeSinceStartup < until) yield return null;
            if (farmer.grain > 0) { Application.Quit(14); yield break; }
            var home = W.HouseById(farmer.home);
            Select(home.id);
            Focus(home.at);
            yield return new WaitForSecondsRealtime(.6f);
            hidden = false;
            Visit(farmer.id, true);
            if (!proof)
            {
                yield return Capture("Family");
                Select(0);
                journal = true;
                yield return Capture("Journal");
                journal = false;
                roster = true;
                yield return Capture("Roster");
            }
            var entry = W.events[W.events.Count - 1];
            Visit(entry.a);
            Focus(entry.place);
            yield return new WaitForSecondsRealtime(.7f);
            if (Math.Abs(W.camera.x - entry.place.x - .5) > 1 || Math.Abs(W.camera.z - entry.place.z - .5) > 1)
            { Application.Quit(15); yield break; }
            hidden = false;
            Home();
            W.camera.yaw = 28;
            W.camera.zoom = 36;
            speed = 20;
            paused = false;
            while (W.Hour < 21 && Time.realtimeSinceStartup < until) yield return null;
            report += $" x20 fps={fps:F1} p50={median:F2} p95={slow:F2}";
            paused = true;
            hidden = true;
            if (W.Hour < 21) { Application.Quit(7); yield break; }
            yield return Capture("Night");
            var c = W.camera;
            Remember();
            c.x = -2600478.325;
            c.z = 8800060;
            yield return new WaitForSecondsRealtime(1.5f);
            if (view.origin.Distance(W.center) < 1000 || view.grid.Count < 1)
            { Application.Quit(8); yield break; }
            ReturnToMark();
            yield return new WaitForSecondsRealtime(1.5f);
            if (view.origin.Distance(W.center) > 5 || !view.grid.Contains(Atlas.Chunk(W.center)))
            { Application.Quit(9); yield break; }
            // Isolated UI exercise. Only the application, alarm and vote are injected.
            if(!proof)
            {
                Open(Village.Found(7841,40));paused=true;hidden=false;
                void Steps(int count){for(int i=0;i<count;i++)sim.AdvanceAge04();}
                Steps(90);
                int elder=W.Mayor041().elder;
                var applicant=W.people.Find(p=>p.id!=elder);
                int previous=applicant.home;
                W.village041.applicants.Add(applicant.id);
                W.village041.alarmUntil=W.minute+7200;
                House site=null;
                for(int i=0;i<96 && site==null;i++)
                {
                    Steps(60);site=W.houses.Find(b=>b.kind==Structure.Site && b.planned==Structure.Home);
                }
                if(site==null){Application.Quit(31);yield break;}
                Select(site.id);Focus(site.at,13);
                yield return Capture("Request",1);
                W.Mayor041().trust=0;
                Steps(60);
                for(int i=0;i<96 && site.kind==Structure.Site;i++)Steps(60);
                if(site.kind!=Structure.Home || applicant.home!=site.id || W.Mayor041().elder==elder)
                {Application.Quit(32);yield break;}
                Select(site.id);Focus(site.at,11);
                yield return Capture("NewHome");
                district041=true;tab041=0;
                yield return Capture("Council");
                var gate=W.village041.wall.Find(b=>b.gate);
                if(gate==null || !sim.Gate041(gate.at,true)){Application.Quit(33);yield break;}
                Focus(gate.at,8);W.camera.pitch=30;W.camera.yaw=75;
                yield return Capture("GateClosed",1);
                if(!sim.Gate041(gate.at,false)){Application.Quit(34);yield break;}
                yield return Capture("GateOpen");
                tab041=2;
                yield return Capture("Nature");
                report+=$" fixture p/{applicant.id} home {previous}->{site.id}@{site.at} order={site.ordered041} opened={site.opened041} mayor={elder}->{W.Mayor041().elder} gate={gate.at} time={W.minute}";
                Debug.Log(report);
            }
            foreach (int seed in new[] { 3559, -721 })
            {
                var oldSolid = view.solid;
                var oldWater = view.water;
                Open(Village.Found(seed));
                string path = Path.Combine(folder, seed + ".genesis");
                Save.Write(path, W);
                Open(Save.Load(path));
                yield return new WaitForSecondsRealtime(.8f);
                if (W.seed != seed || view.grid.Count < 1 || oldSolid || oldWater)
                { Application.Quit(10); yield break; }
                if (seed == 3559)
                {
                    int before = view.grid.Count;
                    var map = view.Chart(radius, out _, out int extent);
                    if (view.grid.Count != before || map.width != extent) { Application.Quit(16); yield break; }
                    metrics = true;
                    foreach (int i in new[] { 1, 2, 3, 4 })
                    {
                        SetPreview(i);
                        yield return Capture("Preview-" + weather[i], 1.8f);
                    }
                    SetPreview(-1);
                    metrics = false;
                    if (preview != -1) { Application.Quit(17); yield break; }
                }
            }
#if GENESIS_AUDIO
            if(checkAudio)
            {
                if(sound041?.Running!=true || UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length!=1)
                { Debug.LogError("Listener after reload");Application.Quit(43);yield break; }
                yield return MeasureOutput041(.7f);
                report+=$" reloadDB={outputDb041:F1}";
                if(!(outputDb041 > -68))
                { Debug.LogError(report); Application.Quit(46); yield break; }
                CloseSound041();
                if(view.eye.GetComponentInChildren<AudioListener>())
                { Debug.LogError("Listener after shutdown");Application.Quit(44);yield break; }
                report+=" audioReload=OK";
            }
#endif
            var args042=Environment.GetCommandLineArgs();
            int idx042=Array.IndexOf(args042,"-genesisEraCheck");
            if(idx042>=0 && idx042+1<args042.Length && !proof)
            {
                Open(Save.Load(args042[idx042+1]));
                paused=true;hidden=false;metrics=false;
                int start=W.minute;
                int end=checked(start+14400*W.daysPerYear);
                int initial=W.Alive;
                Home();W.camera.zoom=62;
                yield return Capture("BeforeDecade",2);
                EnterEra042();
                yield return Capture("Era");
                StartYears042(10);
                float began=Time.realtimeSinceStartup;
                while(future042!=null)yield return null;
                if(W.minute!=end || !paused || undo042==null || sim.Audit03()!="")
                {Debug.LogError("Era replay "+issue042);Application.Quit(50);yield break;}
                report+=$" era={start}->{W.minute} population={initial}->{W.Alive} towns={Towns042(W)} wars={W.wars042} battles={W.battles042} seconds={Time.realtimeSinceStartup-began:F1}";
                Debug.Log(report);
                yield return Capture("Decade",1);
                section042=2;
                yield return Capture("Dynasties");
                era042=false;Home();W.camera.zoom=62;
                yield return Capture("AfterDecade",2);
                var neighbor=W.frontier03.cities.Find(c=>c.id!="c/1" && c.population>0);
                if(neighbor!=null)JumpTo(neighbor.at);
                yield return Capture("Neighbor",2);
                RestoreEra042();
                if(W.minute!=start || W.Alive!=initial){Application.Quit(51);yield break;}
                report+=" undo=OK";
            }
            File.WriteAllText(Path.Combine(folder, "result.txt"),
                $"PASS seed=7841 minute={minute} id={id} chunks={view.grid.Count} memory={Profiler.GetTotalAllocatedMemoryLong()} " + report);
            Application.Quit(0);
        }
    }
}
