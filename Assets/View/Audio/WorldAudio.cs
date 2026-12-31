using System;
#if GENESIS_AUDIO
using UnityEngine;
using Object = UnityEngine.Object;
#endif

namespace Genesis.Sound
{
    // One output for the title screen or the current world, never both.
    public sealed class WorldAudio : IDisposable
    {
        public readonly Levels Settings = new Levels();
#if GENESIS_AUDIO
        UnityOutput device;
        SoundStage stage;
        LandscapeSound environment;
        PoseContacts poses;
        WorldSignals signals;
        MenuSound ui;
        WorldView view;
        bool inFrame;
        int diagnostics;
        public bool Running => stage != null;
        public int Loaded => device?.Loaded ?? 0;
        public int Started => stage?.Started ?? 0;
        public int Active => stage?.Active ?? 0;
        public int Dropped => stage?.Dropped ?? 0;
        public int Missing => stage?.Missing ?? 0;

        public bool Open(WorldView observer, bool allowFirstListener = false)
        {
            return Connect(observer,observer?.eye,allowFirstListener);
        }

        public bool OpenMenu(Camera camera) => Connect(null,camera,true);

        bool Connect(WorldView observer,Camera camera,bool allowFirstListener)
        {
            if (Running && view == observer && device.Available) return true;
            Close();
            if (!camera || AudioSettings.outputSampleRate <= 0) return false;
            try
            {
                view = observer;
                device = new UnityOutput();
                if (!device.Open(observer, camera, allowFirstListener))
                {
                    Close();
                    return false;
                }
                stage = new SoundStage(device, Settings);
                environment = new LandscapeSound();
                poses = new PoseContacts();
                signals = new WorldSignals();
                ui = new MenuSound();
                return true;
            }
            catch (Exception ex) { Fail(ex); return false; }
        }

        // The title scene has no simulated inhabitants. Only play its ambient beds and mixer tests.
        public void MenuFrame(float dt)
        {
            if(!Running || view!=null)return;
            try
            {
                if(!device.Available || Settings.Mute){Relocate();return;}
                device.Poll();
                stage.Begin(new Ear(0,0,0,1,0,0,1,0,Application.isFocused),dt);
                ui.Apply(stage);
                stage.Submit(new SoundEvent(Cue.Wind,-6,default,0,0,power:.63f),Trigger.Bed);
                stage.Submit(new SoundEvent(Cue.Leaves,-1,default,0,0,power:.7f),Trigger.Bed);
                stage.Commit();
            }
            catch(Exception ex){Fail(ex);}
        }

        // Called after WorldView.Frame, before the animation contacts from Inhabitants.Frame.
        public void Begin(Life sim, PresentationFrame frame, bool preview, bool paused, int speed, float dt)
        {
            inFrame = false;
            if (!Running) return;
            try
            {
                if (!device.Available || Settings.Mute)
                {
                    Relocate();
                    return;
                }
                device.Poll();
                var w = sim.w;
                var lens = w.camera;
                Vector3 right = view.eye.transform.right;
                var point = Flight04.Position(lens);
                var tile = sim.atlas.Read(point, sim.edits);
                float above = view.eye.transform.position.y - Math.Max(tile.water,tile.y) * Atlas.Rise;
                var ear = new Ear(lens.x,lens.z,above,right.x,right.z,w.minute,paused ? 0 : speed,
                    frame.selectedId,Application.isFocused);
                bool reset = stage.Begin(ear,dt);
                if (reset) { environment.Reset(w.seed); signals.Reset(); }
                poses.Begin(reset);
                ui.Apply(stage);
                signals.Read(w,stage,dt,view.grid);
                // F8 changes the view snapshot, never the physical weather.
                bool live = !preview && frame.season == w.Season && frame.intensity == w.weather.Intensity;
                environment.Read(sim,stage,dt,live ? frame.season : w.Season, w.weather.kind,
                    live ? frame.intensity : w.weather.Intensity,view.grid);
                inFrame = true;
            }
            catch (Exception ex) { Fail(ex); }
        }

        public bool Observe(int id, double x, double z, bool walking, bool working, ActionKind goal,
            float stride, float tool, Surface surface) =>
            inFrame && poses.Observe(stage,id,x,z,walking,working,goal,stride,tool,surface);

        public bool Contact(in SoundEvent e, bool advanced) =>
            inFrame && stage.Submit(e, Trigger.Contact, advanced);
        public bool Accept(Cue cue, long acceptedId) =>
            Running && !Settings.Mute && ui.Accept(cue,acceptedId);
        public void Test(Channel group)
        {
            device?.Poll();
            ui?.Test(group);
        }
        public bool Flash(in SoundEvent e) => inFrame && signals.Flash(stage,e);
        public bool Result(in SoundEvent e) => inFrame && stage.Submit(e, Trigger.Result);

        public void End(World w)
        {
            if (!inFrame) return;
            inFrame = false;
            try { stage.Commit(w, view.grid); }
            catch (Exception ex) { Fail(ex); }
        }

        public void Relocate()
        {
            inFrame = false;
            ui?.Clear();
            stage?.Close();
        }

        void Fail(Exception ex)
        {
            if (diagnostics++ < 2) Debug.LogWarning("Genesis audio stopped: " + ex.Message);
            Close();
        }

        public void Close()
        {
            inFrame = false;
            try { stage?.Close(); }
            finally
            {
                stage = null;
                view = null;
                environment = null;
                poses = null;
                signals = null;
                ui = null;
                device?.Dispose();
                device = null;
            }
        }
#else
        public bool Running => false;
        public int Active => 0;
        public int Dropped => 0;
        public int Missing => 0;
        public bool Open(WorldView observer, bool allowFirstListener = false) => false;
        public void Begin(Life sim, PresentationFrame frame, bool preview, bool paused, int speed, float dt) { }
        public bool Observe(int id, double x, double z, bool walking, bool working, ActionKind goal,
            float stride, float tool, Surface surface) => false;
        public bool Contact(in SoundEvent e, bool advanced) => false;
        public bool Accept(Cue cue, long acceptedId) => false;
        public void Test(Channel group) { }
        public bool Flash(in SoundEvent e) => false;
        public bool Result(in SoundEvent e) => false;
        public void End(World w) { }
        public void Relocate() { }
        public void Close() { }
#endif
        public void Dispose() => Close();
    }

#if GENESIS_AUDIO
    sealed class UnityOutput : ISoundOutput, IDisposable
    {
        struct Item
        {
            public ResourceRequest request;
            public AudioClip clip;
        }
        readonly Item[][] bank = new Item[(int)Cue.Count][];
        readonly AudioSource[] sources = new AudioSource[SoundStage.Slots];
        readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[SoundStage.Slots];
        AudioListener listener;
        bool owned;
        GameObject root;
        WorldView view;
        int pending, warnings;
        public int Loaded
        {
            get
            {
                int n=0;
                foreach(var group in bank)foreach(var entry in group)
                    if(entry.clip && entry.clip.loadState==AudioDataLoadState.Loaded)n++;
                return n;
            }
        }
        public bool Available => listener && listener.isActiveAndEnabled && root &&
            AudioSettings.outputSampleRate > 0;

        public bool Open(WorldView observer, Camera camera, bool allowFirstListener)
        {
            var found = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            if (found.Length > 1 || (found.Length == 0 && !allowFirstListener)) return false;
            view = observer;
            root = new GameObject("Genesis sound");
            root.transform.SetParent(camera.transform, false);
            if (found.Length == 0)
            {
                listener = root.AddComponent<AudioListener>();
                owned = true;
            }
            else listener = found[0];
            if (!Available) return false;
            for (int i = 0; i < sources.Length; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(root.transform, false);
                var src = sources[i] = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0; // screen-right pan and ground distance are computed exactly once in SoundStage
                src.dopplerLevel = 0;
                src.volume = 0;
                src.priority = i < 6 ? 16 : 128;
                var filter = filters[i] = go.AddComponent<AudioLowPassFilter>();
                filter.lowpassResonanceQ = 1;
                filter.enabled = false;
            }
            for (int i = 0; i < bank.Length; i++)
            {
                var cue = (Cue)i;
                var items = bank[i] = new Item[Catalog.Rule(cue).variants];
                for (int j = 0; j < items.Length; j++)
                {
                    items[j].request = Resources.LoadAsync<AudioClip>("GenesisAudio/" + cue + "_" + (j+1));
                    pending++;
                }
            }
            return true;
        }

        public void Poll()
        {
            if (pending == 0) return;
            for (int i = 0; i < bank.Length; i++)
                for (int j = 0; j < bank[i].Length; j++)
                {
                    ref Item item = ref bank[i][j];
                    if (item.request == null || !item.request.isDone) continue;
                    pending--;
                    item.clip = item.request.asset as AudioClip;
                    item.request = null;
                    if (item.clip && item.clip.loadState == AudioDataLoadState.Unloaded)
                        item.clip.LoadAudioData();
                    if ((!item.clip || item.clip.loadState == AudioDataLoadState.Failed) && warnings++ < 3)
                        Debug.LogWarning("Genesis audio: cannot load " + (Cue)i + "_" + (j+1));
                }
        }

        public int Variants(Cue cue) => Catalog.Rule(cue).variants;
        public float Start(int slot, Cue cue, int variant, float pitch, float offset)
        {
            var items = bank[(int)cue];
            for (int n = 0; n < items.Length; n++)
            {
                var clip = items[(variant - 1 + n) % items.Length].clip;
                if (!clip || clip.loadState != AudioDataLoadState.Loaded || clip.length <= 0) continue;
                AudioSource source = sources[slot];
                source.volume = 0;
                source.loop = Catalog.Rule(cue).Loop;
                source.clip = clip;
                source.pitch = pitch;
                source.timeSamples = (int)(offset * (clip.samples - 1));
                source.Play();
                return clip.length;
            }
            return 0;
        }

        public void Set(int slot, Cell at, float gain, float pan, float cutoff)
        {
            var source = sources[slot];
            if(view!=null)source.transform.position = view.Local(at.x+.5, at.z+.5, 0);
            source.panStereo = pan;
            source.volume = gain;
            var filter = filters[slot];
            bool enable = cutoff < 21000;
            if (filter.enabled != enable) filter.enabled = enable;
            if (enable) filter.cutoffFrequency = cutoff;
        }

        public void Stop(int slot)
        {
            var source = sources[slot];
            if (!source) return;
            source.Stop();
            source.clip = null;
        }

        public void Dispose()
        {
            if (owned && listener) listener.enabled = false;
            if (root)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            // Only our GameObjects are owned. Resource requests may still be completing,
            // so drop their handles without unloading a clip held by another observer.
            Array.Clear(bank, 0, bank.Length);
            view = null;
            root = null;
            listener = null;
        }
    }
#endif
}
