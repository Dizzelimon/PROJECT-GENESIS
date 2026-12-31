using UnityEngine;
using UnityEngine.Profiling;
using System.IO;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        static readonly Color Ink = new Color(.053f, .107f, .115f, .945f), Mint = new Color(.56f, .83f, .71f),
            Light = new Color(.97f, .945f, .84f), Muted = new Color(.69f, .78f, .77f), Gold = new Color(1, .78f, .46f);
        Vector2 scroll;
        Font face;
        GUIStyle label, button, header, small, title, field;
        float width, height;
        static readonly int[] rates = { 1, 2, 5, 10, 20 };
        GUIStyle Type(int size, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label) { font = face, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = Color.white;
            return style;
        }
        void Styles()
        {
            label = Type(16);
            small = Type(14);
            header = Type(21, true);
            title = Type(36, true);
            button = Type(15, true);
            button.alignment = TextAnchor.MiddleCenter;
            field = new GUIStyle(GUI.skin.textField) { font = face, fontSize = 19, alignment = TextAnchor.MiddleCenter };
        }
        void Panel(float x, float y, float a, float b, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, a, b), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Text(float x, float y, float a, float b, string s, GUIStyle style = null, Color? c = null)
        {
            GUI.contentColor = c ?? Light;
            GUI.Label(new Rect(x, y, a, b), s, style ?? label);
            GUI.contentColor = Color.white;
        }
        bool Tap(float x, float y, float a, float b, string s, bool active = false)
        {
            var rect = new Rect(x, y, a, b);
            var hover = rect.Contains(Event.current.mousePosition);
            Panel(x, y, a, b, active ? Mint : hover ? new Color(.23f, .39f, .39f) : new Color(.115f, .205f, .215f));
            Text(x, y, a, b, s, button, active ? Ink : Light);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
        string Date(int day)
        {
            int length = Mathf.Max(frame.daysPerYear, 1);
            int days = frame.dayOfYear - 1 + day - W.Day;
            int years = Mathf.FloorToInt(days / (float)length);
            return $"{ru["year"]} {frame.year + years}   {ru["day"]} {days - years * length + 1}";
        }
        string Caption(object key) => ru[key] == key.ToString() ? ru["unknown"] : ru[key];
        string Goods(int food, int wood, int stone) => $"{ru["food"]}  {food}     {ru["wood"]}  {wood}     {ru["stone"]}  {stone}";
        string query = "";
        int page, filter;
        bool roster, typing, departed;
        System.Action confirm;
        string warning;
        void Request(System.Action action, bool newWorld = false)
        {
            if (sim == null && !(newWorld && Slot("auto") != null)) { action(); return; }
            confirm = action;
            warning = ru[sim == null ? "replace" : "warning"];
        }
        string Slot(string slot)
        {
            if (smoking) return null;
            string path = ReadSlot(slot);
            if (!File.Exists(path)) path += ".bak";
            return File.Exists(path) ? File.GetLastWriteTime(path).ToString("dd.MM.yyyy   HH:mm") : null;
        }

        void OnGUI()
        {
            if (ru == null || proof)
                return;
            if (smoking && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
                return;
            if (label == null)
                Styles();
            float k = Scale;
            if (k <= 0)
                return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            width = Screen.width / k;
            height = Screen.height / k;
            if (menu)
                Menu();
            else if (sim != null && surveying)
                AtlasPanel();
            else if (sim != null && !hidden)
                Hud();
            if (!hidden && !surveying && Time.realtimeSinceStartup < toastUntil)
            {
                Panel(width * .5f - 246, height - 119, 492, 40, Ink);
                Text(width * .5f - 240, height - 119, 480, 40, toast, button, Gold);
            }
        }
        void Menu()
        {
            Panel(0, 0, width, height, new Color(.028f, .071f, .085f, sim == null ? 1 : .73f));
            float x = width / 2 + 76, y = height / 2 - 282, left = width / 2 - 475;
            Panel(x - 30, y - 25, 452, 615, Ink);
            Panel(x - 30, y - 25, 452, 3, Gold);
            Text(left, y + 71, 440, 26, ru["folio"] + "     /     " + Application.version, small, Gold);
            Text(left, y + 108, 475, 65, ru["brand"], title);
            Text(left, y + 173, 460, 32, ru["edition"], label, Mint);
            Landscape(left, y + 244);
            Text(left, y + 424, 462, 69, ru["controls"], small, Muted);
            Text(left, y + 492, 462, 34, ru["observer"], small, Mint);
            if (confirm != null)
            {
                Text(x, y + 149, 392, 100, warning, header);
                if (Tap(x, y + 284, 392, 46, ru["accept"], true))
                {
                    var action = confirm;
                    confirm = null;
                    action();
                }
                if (Tap(x, y + 344, 392, 45, ru["cancel"])) confirm = null;
                return;
            }
            if (options)
            {
                Text(x, y, 392, 47, ru["settings"], header, Gold);
                Text(x, y + 61, 392, 28, ru["profile"], label, Mint);
                for (int i = 0; i < 3; i++)
                    if (Tap(x + i * 133, y + 98, 125, 38, ru["Q" + i], quality == i))
                    {
                        quality = i;
                        radius = 3 + i;
                    }
                float Slider(int row, string key, float value, float min, float max)
                {
                    float top = y + 165 + row * 95;
                    Text(x, top, 392, 33, ru[key] + "    " + value.ToString("F2"));
                    return GUI.HorizontalSlider(new Rect(x, top + 44, 392, 28), value, min, max);
                }
                radius = Mathf.RoundToInt(Slider(0, "range", radius, 3, 6));
                sensitivity = Slider(1, "sense", sensitivity, .3f, 2.7f);
                uiScale = Slider(2, "scale", uiScale, .85f, 1.12f);
                if (Tap(x, y + 499, 392, 45, ru["close"], true))
                {
                    PlayerPrefs.SetInt("radius", radius);
                    PlayerPrefs.SetFloat("sensitivity", sensitivity);
                    PlayerPrefs.SetInt("detail", quality);
                    PlayerPrefs.SetFloat("uiScale", uiScale);
                    PlayerPrefs.Save();
                    options = false;
                }
                return;
            }
            if (sim != null)
            {
                if (Tap(x, y + 4, 192, 41, ru["resume"], true)) menu = false;
                if (Tap(x + 200, y + 4, 192, 41, ru["save"])) Store("manual");
            }
            else Text(x, y, 392, 47, ru["new"], header, Gold);
            Text(x, y + 63, 392, 28, ru["seed"], small, Mint);
            seed = GUI.TextField(new Rect(x, y + 98, 247, 41), seed, 11, field);
            if (Tap(x + 255, y + 98, 137, 41, ru["random"])) seed = System.Guid.NewGuid().GetHashCode().ToString();
            if (Tap(x, y + 154, 392, 50, ru["new"], true))
            {
                if (int.TryParse(seed, out int n)) Request(() => Open(Village.Found(n)), true);
                else Notify("badSeed");
            }
            Panel(x, y + 232, 392, 1, Muted);
            Text(x, y + 247, 392, 34, ru["fromSlot"], label, Gold);
            void ShowSlot(string slot, string key, float at)
            {
                var stamp = Slot(slot);
                if (stamp == null) Text(x, at, 392, 42, ru[key] + "    /    " + ru["empty"], small, Muted);
                else if (Tap(x, at, 392, 42, ru[key] + "    /    " + stamp)) Request(() => Load(slot));
            }
            ShowSlot("manual", "manual", y + 291);
            ShowSlot("auto", "automatic", y + 344);
            if (Tap(x, y + 447, 392, 44, ru["settings"])) options = true;
            if (Tap(x, y + 504, 392, 44, ru["quit"])) Request(() => Application.Quit());
        }

        void Landscape(float x, float y)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = -7; i <= 7; i++)
            {
                float half = Mathf.Round(Mathf.Sqrt(57 - i * i)) * 6;
                Panel(x + 311 - half, y + 60 + i * 6, half * 2, 6, Gold);
            }
            for (int i = 0; i < 75; i++)
            {
                float h = Mathf.Round(7 + 4 * Mathf.Sin(i * .123f) + 2 * Mathf.Cos(i * .22f)) * 6;
                Panel(x + i * 6, y + 126 - h, 6, h, new Color(.18f, .35f, .35f));
            }
            for (int i = 0; i < 10; i++)
            {
                float a = x + (i < 6 ? 14 + i * 26 : 163 + i * 28);
                for (int j = 0; j < 5; j++)
                    Panel(a - 4 * j, y + 36 + j * 12 + i % 3 * 9, 8 + 8 * j, 20, Ink);
            }
            Panel(x + 182, y + 79, 91, 47, new Color(.64f, .34f, .21f));
            Panel(x + 243, y + 40, 13, 36, Gold);
            for (int i = 0; i < 6; i++) Panel(x + 216 - i * 9, y + 44 + i * 7, 24 + i * 18, 7, Ink);
            Panel(x + 196, y + 96, 14, 14, Gold);
            Panel(x + 240, y + 96, 14, 14, Gold);
            Panel(x, y + 126, 450, 3, Mint);
            Panel(x + 78, y + 136, 303, 2, Muted);
        }

        void Hud()
        {
            Panel(0, 0, width, 64, Ink);
            Panel(0, 63, width, 1, Mint);
            Text(16, 3, 205, 30, W.name, header, Gold);
            Text(16, 31, 205, 25, Date(W.Day), small, Muted);
            Text(218, 3, 135, 30, $"{W.Hour:00}:{W.minute % 60:00}", header);
            Text(218, 31, 150, 25, ru["S" + frame.season] + " / " + Caption(frame.weatherKey), small, Mint);
            if (Tap(366, 13, 62, 36, ru[paused ? "play" : "pause"], paused)) paused = !paused;
            for (int i = 0; i < rates.Length; i++)
            {
                int r = rates[i];
                if (Tap(434 + i * 43, 13, 40, 36, "×" + r, speed == r && !paused))
                {
                    paused = false;
                    speed = r;
                }
            }
            Text(662, 5, width - 774, 54, $"{ru["people"]}  {W.Alive}     " + Goods(W.food, W.wood, W.stone), small);
            if (Tap(width - 103, 13, 87, 36, ru["menu"])) menu = true;
            Panel(0, height - 61, width, 61, Ink);
            float bottom = height - 49;
            if (Tap(16, bottom, 111, 37, ru["town"])) Home();
            if (Tap(134, bottom, 96, 37, ru["people"], roster))
            {
                bool open = !roster;
                Select(0);
                roster = open;
            }
            if (Tap(237, bottom, 111, 37, ru["journal"], journal))
            {
                bool open = !journal;
                Select(0);
                journal = open;
            }
            if (W.returnPoint04 != null && Tap(355, bottom, 82, 37, ru["back"])) ReturnToMark();
            if (Tap(444, bottom, 84, 37, ru["photo"])) ToggleOverlay(true);
            Text(548, height - 58, width - 554, 27, ru["shortcuts"], small, Muted);
            Text(548, height - 32, width - 554, 27, ru["observer"], small, Mint);
            if (metrics)
            {
                Panel(14, 76, 721, 62, Ink);
                Text(24, 76, 702, 29, $"{fps:F0} FPS   |   {view.grid.Count} " + string.Format(ru["debug"], view.grid.LastMs, Profiler.GetTotalAllocatedMemoryLong() / 1048576, tps), small, Mint);
                Text(24, 104, 702, 29, FrameStats() + (preview >= 0 ? "   /   " + ru["preview"] : ""), small, Gold);
            }
            if (view.grid.Count < 9) Text(width * .5f - 135, height * .5f, 270, 45, ru["loadChunks"], button);
            MiniMap();
            ExplorationBadge();
            if (!journal && !roster && selected == 0) return;
            var person = W.Citizen(selected);
            var house = W.HouseById(selected);
            var animal = selected < 0 ? population.wildSelection : W.animals.Find(a => a.id == selected);
            if (person != null && !person.dead || house != null || animal != null)
            {
                Cell cell = person?.at ?? house?.at ?? animal.at;
                Vector3 pin = view.eye.WorldToScreenPoint(population.Anchor(selected, cell) + Vector3.up * (house != null ? 4.7f : 1.75f));
                if (pin.z > 0) Marker(pin.x / Scale, height - pin.y / Scale);
            }
            float h = height - 158;
            GUI.BeginGroup(new Rect(width - 356, 79, 341, h));
            Panel(0, 0, 341, h, Ink);
            Panel(0, 0, 3, h, Gold);
            if (Tap(294, 13, 35, 32, "×")) Select(0);
            else if (roster) DirectoryPanel(h);
            else if (journal)
            {
                Text(18, 12, 266, 33, ru["journal"], header, Gold);
                Tab(15, 58, 97, 0, "villageTab");
                Tab(117, 58, 97, 1, "stores");
                Tab(219, 58, 105, 2, "chronicle04");
                if (page == 0) Entries(W.events, 101, h - 112, frame.villageSummary);
                else if (page == 1) StockPanel(h);
                else ChroniclesPanel(h);
            }
            else if (person != null) Profile(person, h);
            else Inspect(house, animal, h);
            GUI.EndGroup();
        }


        void Portrait(Person p)
        {
            Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            int k = Models.Look(p);
            Panel(15, 17, 60, 67, new Color(.18f, .3f, .32f));
            Panel(23, 65, 44, 19, C(Models.Coat(k)));
            Panel(28, 32, 34, 32, C(Models.Skin(k)));
            Panel(25, 26, 40, 12, C(Models.Locks(k, Models.Stage(frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day)))));
            if (Models.Cap(p.job))
            {
                Panel(19, 26, 52, 5, C(Models.Hat(p.job)));
                Panel(28, 19, 34, 8, C(Models.Hat(p.job)));
            }
            Panel(34, 46, 5, 5, Ink);
            Panel(52, 46, 5, 5, Ink);
        }
    }
}
