using UnityEngine;
using UnityEngine.Profiling;
using System.IO;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        static readonly Color Ink = new Color(.046f, .092f, .105f, .96f), Mint = new Color(.55f, .89f, .72f),
            Light = new Color(.97f, .945f, .84f), Muted = new Color(.69f, .78f, .77f), Gold = new Color(1, .77f, .41f);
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
            face = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 18);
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
        string Date(int day) => ru["year"] + " " + (100 + Mathf.FloorToInt(day / 360f)) + "   " + ru["day"] + " " + ((day % 360 + 360) % 360 + 1);
        void OnGUI()
        {
            if (ru == null)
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
            else if (sim != null && !hidden)
                Hud();
            if (!hidden && Time.realtimeSinceStartup < toastUntil)
            {
                Panel(width * .5f - 246, height - 119, 492, 40, Ink);
                Text(width * .5f - 240, height - 119, 480, 40, toast, button, Gold);
            }
        }
        void Menu()
        {
            Panel(0, 0, width, height, new Color(.02f, .06f, .075f, .77f));
            float x = width * .5f - 207, y = height * .5f - 306;
            Panel(x - 32, y - 23, 478, 659, Ink);
            Panel(x - 32, y - 23, 478, 4, Mint);
            Text(x, y, 414, 52, "PROJECT GENESIS", title);
            Text(x, y + 47, 414, 29, Application.version, small, Mint);
            if (options)
            {
                Text(x, y + 110, 414, 30, ru["range"] + "   " + radius);
                radius = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x, y + 153, 410, 28), radius, 3, 6));
                Text(x, y + 196, 410, 30, ru["sense"] + "   " + sensitivity.ToString("F1"));
                sensitivity = GUI.HorizontalSlider(new Rect(x, y + 243, 410, 28), sensitivity, .3f, 2.7f);
                Text(x, y + 272, 400, 104, ru["controls"] + "    " + ru["hint"], label, Muted);
                if (Tap(x, y + 465, 414, 47, ru["close"], true))
                {
                    PlayerPrefs.SetInt("radius", radius);
                    PlayerPrefs.SetFloat("sensitivity", sensitivity);
                    PlayerPrefs.Save();
                    options = false;
                }
                return;
            }
            if (sim != null)
            {
                if (Tap(x, y + 98, 201, 43, ru["resume"], true))
                    menu = false;
                if (Tap(x + 213, y + 98, 201, 43, ru["save"]))
                    Store("manual");
            }
            Text(x, y + 158, 158, 40, ru["seed"], label, Muted);
            seed = GUI.TextField(new Rect(x + 145, y + 158, 214, 40), seed, 11, field);
            if (Tap(x + 367, y + 158, 47, 40, "↻"))
                seed = System.Guid.NewGuid().GetHashCode().ToString();
            if (Tap(x, y + 214, 414, 50, ru["new"], true))
            {
                if (int.TryParse(seed, out int n))
                    Open(Village.Found(n));
                else
                    Notify("badSeed");
            }
            if (Tap(x, y + 284, 414, 43, ru["load"]))
                Load("manual");
            if (Tap(x, y + 337, 414, 43, ru["auto"]))
                Load("auto");
            if (Tap(x, y + 405, 414, 43, ru["settings"]))
                options = true;
            if (Tap(x, y + 457, 414, 43, ru["quit"]))
                Application.Quit();
            Text(x, y + 518, 414, 83, ru["controls"], small, Muted);
        }
        void Hud()
        {
            Panel(0, 0, width, 62, Ink);
            Text(18, 3, 223, 31, W.name, header, Mint);
            Text(18, 31, 223, 25, Date(W.Day), small, Muted);
            Text(245, 10, 88, 40, $"{W.Hour:00}:{W.minute % 60:00}", header);
            if (Tap(329, 13, 48, 36, paused ? "▶" : "II", paused))
                paused = !paused;
            for (int i = 0; i < rates.Length; i++)
            {
                int r = rates[i];
                if (Tap(382 + i * 47, 13, 43, 36, "×" + r, speed == r && !paused))
                {
                    paused = false;
                    speed = r;
                }
            }
            Text(632, 9, 472, 43, $"{ru["people"]}  {W.Alive}     {ru["food"]}  {W.food}     {ru["wood"]}  {W.wood}     {ru["stone"]}  {W.stone}");
            if (Tap(width - 122, 13, 103, 36, ru["menu"]))
                menu = true;
            Panel(0, height - 61, width, 61, Ink);
            if (Tap(16, height - 49, 139, 37, ru["town"]))
                Home();
            if (Tap(165, height - 49, 122, 37, ru["journal"], journal))
            {
                journal = !journal;
                scroll = Vector2.zero;
            }
            Text(309, height - 59, width - 320, 28, ru["controls"], small, Muted);
            Text(309, height - 32, width - 320, 28, ru["hint"], small, Mint);
            if (metrics)
            {
                Panel(14, 79, 717, 39, Ink);
                Text(24, 79, 690, 39, $"{fps:F0} FPS   |   {view.grid.Count} " + string.Format(ru["debug"], view.grid.LastMs, Profiler.GetTotalAllocatedMemoryLong() / 1048576, tps), small, Mint);
            }
            if (view.grid.Count < 9)
                Text(width * .5f - 135, height * .5f, 270, 45, ru["loadChunks"], button);
            MiniMap();
            if (!journal && selected == 0)
                return;
            if (selected > 0 && !journal)
            {
                var person = W.Citizen(selected);
                var house = W.HouseById(selected);
                var animal = W.animals.Find(a => a.id == selected);
                if (person != null || house != null || animal != null)
                {
                    Cell cell = person?.at ?? house?.at ?? animal.at;
                    Vector3 pin = view.eye.WorldToScreenPoint(population.Position(cell) + Vector3.up * (house != null ? 4.7f : 1.75f));
                    if (pin.z > 0)
                        Marker(pin.x / Scale, height - pin.y / Scale);
                }
            }
            float h = height - 158;
            GUI.BeginGroup(new Rect(width - 356, 79, 341, h));
            Panel(0, 0, 341, h, Ink);
            Panel(0, 0, 3, h, Mint);
            if (Tap(294, 13, 35, 32, "×"))
            {
                journal = false;
                selected = 0;
                W.camera.follow = 0;
            }
            if (journal)
            {
                Text(18, 14, 266, 33, ru["journal"], header, Mint);
                Entries(W.events, 58, h - 71);
            }
            else
            {
                var p = W.Citizen(selected);
                if (p != null)
                    Profile(p, h);
                else
                    Inspect();
            }
            GUI.EndGroup();
        }
        void Entries(List<Entry> book, float y, float h)
        {
            if (h < 12)
                return;
            scroll = GUI.BeginScrollView(new Rect(13, y, 319, h), scroll, new Rect(0, 0, 293, book.Count * 76));
            int from = Mathf.FloorToInt(scroll.y / 76);
            for (int i = from; i < book.Count && i <= from + h / 76 + 1; i++)
            {
                var e = book[book.Count - 1 - i];
                int top = i * 76;
                Text(4, top, 244, 23, Date(Mathf.FloorToInt(e.when / 1440f)), small, Mint);
                Text(4, top + 21, 244, 50, e.description, small);
                if (Tap(252, top + 13, 36, 37, "→"))
                {
                    var who = W.Citizen(e.a);
                    if (who != null)
                    {
                        Select(who.id);
                        Focus(who.at);
                    }
                }
            }
            GUI.EndScrollView();
        }
        void Portrait(Person p)
        {
            Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            int k = Models.Look(p);
            Panel(15, 17, 60, 67, new Color(.18f, .3f, .32f));
            Panel(23, 65, 44, 19, C(Models.Coat(k)));
            Panel(28, 32, 34, 32, C(Models.Skin(k)));
            Panel(25, 26, 40, 12, C(Models.Locks(k, Models.Stage(frame.ageYears[p.id]))));
            if (Models.Cap(p.job))
            {
                Panel(19, 26, 52, 5, C(Models.Hat(p.job)));
                Panel(28, 19, 34, 8, C(Models.Hat(p.job)));
            }
            Panel(34, 46, 5, 5, Ink);
            Panel(52, 46, 5, 5, Ink);
        }
        void Profile(Person p, float h)
        {
            Portrait(p);
            Text(85, 10, 200, 76, p.Name, header, Light);
            Text(17, 90, 313, 25, $"{p.Age(W.Day)}  •  {ru[p.job]}  •  {ru[p.trait]}", label, Mint);
            Text(17, 115, 311, 23, p.origin + "  /  " + Date(p.birth), small, Muted);
            Text(17, 143, 313, 33, p.dead ? ru["lost"] : ru[p.goal], header, Gold);
            void Bar(int row, string key, float value, Color color)
            {
                float y = 182 + row * 23;
                Text(17, y, 111, 21, ru[key], small);
                Panel(128, y + 7, 187, 8, new Color(.19f, .25f, .25f));
                Panel(128, y + 7, 187 * Mathf.Clamp01(value), 8, color);
            }
            Bar(0, "health", p.health / 100f, Mint);
            Bar(1, "hunger", p.hunger / 800f, Gold);
            Bar(2, "thirst", p.thirst / 970f, Gold);
            Bar(3, "energy", 1 - p.fatigue / 1300f, Mint);
            Bar(4, "mood", p.mood / 100f, Mint);
            Text(17, 301, 311, 23, $"{ru["home"]} {p.home}    {ru["family"]} {p.family.Count}    {ru["rel"]} {p.bonds.Count}", small);
            Text(17, 324, 311, 24, $"{ru["food"]} {p.food}    {ru["wood"]} {p.wood}    {ru["stone"]} {p.stone}", small, Muted);
            if (Tap(16, 358, 146, 34, ru["focus"]))
                Focus(p.at);
            if (Tap(171, 358, 153, 34, ru[W.camera.follow == p.id ? "unlock" : "follow"], W.camera.follow == p.id))
                Follow(p.id);
            var friend = p.bonds.Count > 0 ? p.bonds[0] : null;
            foreach (var q in p.bonds)
                if (q.affinity > friend.affinity)
                    friend = q;
            if (friend != null && Tap(16, 399, 308, 33, W.Citizen(friend.id).Name + "  +" + friend.affinity))
                Select(friend.id);
            Text(17, 437, 306, 26, ru["bio"], label, Mint);
            Entries(p.memories, 467, h - 475);
        }
        void Inspect()
        {
            var house = W.HouseById(selected);
            var animal = selected < 0 ? population.wildSelection : W.animals.Find(a => a.id == selected);
            if (house == null && animal == null)
                return;
            Cell at = house?.at ?? animal.at;
            Text(18, 16, 270, 32, house != null ? ru[house.kind] : ru[animal.species], header, Mint);
            Text(18, 54, 300, 32, (selected < 0 ? "" : "#" + selected + "     ") + at, small, Muted);
            if (Tap(17, 98, 306, 37, ru["focus"]))
                Focus(at, 12);
            if (house == null)
                return;
            string detail = house.kind == Structure.Field ? ru["growth"] + "  " + house.growth / 3 + "%" :
                house.kind == Structure.Site ? ru["progress"] + "  " + house.progress * 25 + "%" :
                house.kind == Structure.Depot ? $"{ru["food"]} {W.food}   {ru["wood"]} {W.wood}   {ru["stone"]} {W.stone}" :
                house.kind == Structure.Home ? ru["occupants"] : "";
            Text(17, 154, 307, 31, detail);
            int y = 201;
            foreach (var p in W.people)
                if (p.home == house.id)
                {
                    if (Tap(17, y, 304, 33, p.Name))
                        Select(p.id);
                    y += 39;
                }
        }
    }
}
