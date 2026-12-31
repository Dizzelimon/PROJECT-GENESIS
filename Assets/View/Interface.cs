using UnityEngine;
using UnityEngine.Profiling;
using System.IO;

namespace Genesis
{
    // Ensures cached procedural Art 0.3 UI textures are disposed cleanly when GenesisGame is destroyed.
    sealed class Art03UiLifecycle : MonoBehaviour
    {
        void OnDestroy()
        {
            Art03Portraits.Dispose();
            Art03Chrome.Dispose();
            Art03Branding.Dispose();
        }
    }

    public sealed partial class GenesisGame
    {
        // Preserved static color tokens used by read-only Observer.cs (Marker, MiniMap) and UI.
        static readonly Color Ink = new Color(.035f, .105f, .128f, .955f),
            Mint = new Color(.553f, .882f, .769f),
            Light = new Color(.969f, .941f, .863f),
            Muted = new Color(.725f, .863f, .835f),
            Gold = new Color(.847f, .678f, .337f);

        Vector2 scroll;
        Font face;
        GUIStyle label, button, compactButton, buttonLeft, header, small, micro, title, field, tabStyle, statStyle, statSmallStyle, centerSmall, nickStyle;
        Texture2D fieldBgTex;
        float width, height;
        static readonly int[] rates = { 1, 2, 5, 10, 20 };

        GUIStyle Type(int size, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = true)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = face,
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                wordWrap = wrap,
                alignment = align
            };
            style.normal.textColor = Color.white;
            return style;
        }

        void Styles()
        {
            if (!GetComponent<Art03UiLifecycle>())
                gameObject.AddComponent<Art03UiLifecycle>();
            Art03Branding.EnsureLoaded();

            label = Type(15);
            small = Type(13);
            micro = Type(11, false, TextAnchor.MiddleCenter, false);
            centerSmall = Type(12, false, TextAnchor.MiddleCenter, true);
            header = Type(19, true);
            title = Type(34, true);
            button = Type(14, true, TextAnchor.MiddleCenter, false);
            compactButton = Type(12, true, TextAnchor.MiddleCenter, false);
            buttonLeft = Type(14, false, TextAnchor.MiddleLeft, true);
            tabStyle = Type(13, true, TextAnchor.MiddleCenter, false);
            statStyle = Type(14, true, TextAnchor.MiddleLeft, false);
            statSmallStyle = Type(12, true, TextAnchor.MiddleLeft, false);
            nickStyle = new GUIStyle(GUI.skin.label)
            {
                font = face,
                fontSize = 12,
                fontStyle = FontStyle.Italic,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            nickStyle.normal.textColor = Color.white;

            if (!fieldBgTex)
            {
                fieldBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Art03_FieldBg" };
                fieldBgTex.SetPixel(0, 0, new Color(0.035f, 0.098f, 0.118f, 0.96f));
                fieldBgTex.Apply(false, true);
            }
            field = new GUIStyle(GUI.skin.textField)
            {
                font = face,
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 4, 4)
            };
            field.normal.background = fieldBgTex;
            field.focused.background = fieldBgTex;
            field.hover.background = fieldBgTex;
            field.active.background = fieldBgTex;
            field.normal.textColor = Art03Chrome.Cream;
            field.focused.textColor = Art03Chrome.BrassBright;
            field.hover.textColor = Art03Chrome.Cream;
        }

        void Panel(float x, float y, float a, float b, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, a, b), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(float x, float y, float a, float b, string s, GUIStyle style = null, Color? c = null)
        {
            Art03Chrome.DrawTextShadow(new Rect(x, y, a, b), s, style ?? label, c ?? Light);
        }

        bool Tap(float x, float y, float a, float b, string s, bool active = false)
        {
            return Art03Chrome.DrawButton(new Rect(x, y, a, b), s, button, active);
        }

        bool TapIcon(float x, float y, float a, float b, string s, Art03Icon icon, bool active = false, bool emphasize = false, bool compact = false)
        {
            return Art03Chrome.DrawButton(new Rect(x, y, a, b), s, compact ? compactButton : button, active, icon, emphasize);
        }

        string Date(int day)
        {
            int length = Mathf.Max(frame.daysPerYear, 1);
            int days = frame.dayOfYear - 1 + day - W.Day;
            int years = Mathf.FloorToInt(days / (float)length);
            return $"{ru["year"]} {frame.year + years} • {ru["day"]} {days - years * length + 1}";
        }

        string FormatAge(int age)
        {
            int abs = Mathf.Abs(age);
            int mod100 = abs % 100;
            int mod10 = abs % 10;
            string unit = (mod100 >= 11 && mod100 <= 14) ? ru["age5"]
                : mod10 == 1 ? ru["age1"]
                : (mod10 >= 2 && mod10 <= 4) ? ru["age2"]
                : ru["age5"];
            return $"{age} {unit}";
        }

        string Caption(object key) => ru[key] == key.ToString() ? ru["unknown"] : ru[key];
        string Goods(int food, int wood, int stone) => $"{ru["food"]}  {food}   •   {ru["wood"]}  {wood}   •   {ru["stone"]}  {stone}";

        string query = "";
        int page, filter;
        bool roster, typing, departed, about;
        System.Action confirm;
        string warning;
        bool buildInfoLoaded;
        string buildVersion, buildSha, buildBranch, buildUnity, buildUrp;

        void EnsureBuildInfo()
        {
            if (buildInfoLoaded) return;
            buildInfoLoaded = true;
            buildVersion = string.IsNullOrEmpty(Application.version) ? "0.4.1" : Application.version;
            buildSha = "dev";
            buildBranch = "main";
            buildUnity = Application.unityVersion;
            buildUrp = "17.3.0";
            var ta = Resources.Load<TextAsset>("Art03/BuildInfo");
            if (!ta || string.IsNullOrEmpty(ta.text)) return;
            foreach (var raw in ta.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq).Trim();
                string v = raw.Substring(eq + 1).Trim();
                if (k == "version" && v.Length > 0) buildVersion = v;
                else if (k == "sha" && v.Length > 0) buildSha = v;
                else if (k == "branch" && v.Length > 0) buildBranch = v;
                else if (k == "unity" && v.Length > 0) buildUnity = v;
                else if (k == "urp" && v.Length > 0) buildUrp = v;
            }
        }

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
            return File.Exists(path) ? File.GetLastWriteTime(path).ToString("dd.MM.yyyy  HH:mm") : null;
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
            if(era042 && sim!=null)EraPanel042();
            else if (menu)
            {
                if (sim != null) ClearBrushPreview041();
                Menu();
            }
            else if (sim != null && surveying)
            {
                ClearBrushPreview041();
                AtlasPanel();
            }
            else if (sim != null && !hidden)
            {
                about = false;
                Hud();
            }
            else if (sim != null)
            {
                ClearBrushPreview041();
            }
            if (!hidden && !era042 && !surveying && Time.realtimeSinceStartup < toastUntil)
            {
                // Strictly inside OverUI toast zone: Abs(x - width/2) < 251 && y > height - 122
                var tr = new Rect(width * 0.5f - 246f, height - 118f, 492f, 38f);
                Art03Chrome.DrawPill(tr, 0.96f);
                Art03Branding.DrawEmblem(new Rect(tr.x + 12f, tr.y + 8f, 36f, 22f));
                Text(tr.x + 54f, tr.y, tr.width - 68f, tr.height, toast, button, Art03Chrome.BrassBright);
            }
        }

        void Menu()
        {
            EnsureBuildInfo();
            // Deep dawn-slate atmospheric backdrop (translucent when pausing an active world)
            Panel(0, 0, width, height, new Color(0.024f, 0.068f, 0.084f, sim == null ? 1f : 0.78f));

            float cardW = 436f;
            float leftW = 468f;
            float gap = Mathf.Clamp(width - leftW - cardW - 64f, 24f, 64f);
            float totalW = leftW + gap + cardW;
            float left = Mathf.Max(20f, (width - totalW) * 0.5f);
            float cardX = left + leftW + gap;
            float cardH = Mathf.Min(598f, height - 32f);
            float y = Mathf.Max(16f, (height - cardH) * 0.5f);

            // Left Brand Hero Column
            Text(left, y + 8f, leftW, 22f, $"{ru["folio"]}   •   {buildVersion}   •   {buildSha}", centerSmall, Art03Chrome.BrassBright);
            Art03Branding.DrawWordmarkLockup(new Rect(left, y + 32f, leftW, 174f), ru["edition"], true);

            // Framed Layered Voxel Dawn Miniature Diorama
            var dioRect = new Rect(left + 4f, y + 220f, leftW - 8f, 186f);
            Art03Chrome.DrawFramedPanel(dioRect, false, true, 0.96f);
            Landscape(dioRect.x + 6f, dioRect.y + 6f, dioRect.width - 12f, dioRect.height - 12f);

            // Framed Controls & Shortcuts Footer
            var hintRect = new Rect(left + 4f, y + 422f, leftW - 8f, 124f);
            Art03Chrome.DrawFramedPanel(hintRect, false, false, 0.88f);
            Text(hintRect.x + 14f, hintRect.y + 10f, hintRect.width - 28f, 54f, ru["controls"], small, Art03Chrome.Sage);
            Art03Chrome.DrawDivider(hintRect.x + 14f, hintRect.y + 68f, hintRect.width - 28f, 0.45f);
            Text(hintRect.x + 14f, hintRect.y + 73f, hintRect.width - 28f, 42f, ru["observer"], small, Art03Chrome.Mint);

            // Right Action Card (Brass Double-Framed with Golden Wheat Crest)
            var panelRect = new Rect(cardX, y, cardW, cardH);
            Art03Chrome.DrawFramedPanel(panelRect, true, true, 0.97f);
            Art03Chrome.DrawWheatCrest(panelRect.x + panelRect.width * 0.5f, panelRect.y - 6f);

            float x = cardX + 26f;
            float iw = cardW - 52f;
            float top = y + 26f;

            if (confirm != null)
            {
                Text(x, top + 120f, iw, 110f, warning, header, Art03Chrome.Cream);
                if (Art03Chrome.DrawButton(new Rect(x, top + 258f, iw, 46f), ru["accept"], button, true, null, true))
                {
                    var action = confirm;
                    confirm = null;
                    action();
                }
                if (Tap(x, top + 318f, iw, 44f, ru["cancel"])) confirm = null;
                return;
            }

            if (about)
            {
                Art03Branding.DrawDisplayText(new Rect(x, top, iw, 34f), ru["about041"], Art03Chrome.BrassBright, TextAnchor.MiddleLeft, 1.0f, 0.72f);
                Art03Chrome.DrawDivider(x, top + 40f, iw);
                Art03Branding.DrawEmblem(new Rect(x + (iw - 96f) * 0.5f, top + 52f, 96f, 56f));
                Art03Branding.DrawDisplayGradientText(new Rect(x, top + 114f, iw, 34f), $"PROJECT GENESIS {buildVersion}",
                    Art03Chrome.BrassBright, Art03Chrome.Brass, TextAnchor.MiddleCenter, 1.4f, 0.64f, true);

                float ay = top + 162f;
                void AboutRow(string k, string v, Color valCol)
                {
                    var rr = new Rect(x, ay, iw, 36f);
                    Art03Chrome.DrawSolid(rr, new Color(0.045f, 0.125f, 0.152f, 0.90f));
                    Art03Chrome.DrawBorder(rr, 1f, Art03Chrome.BrassHair);
                    Text(rr.x + 12f, rr.y, 134f, 36f, k, small, Art03Chrome.Sage);
                    Text(rr.x + 148f, rr.y, rr.width - 158f, 36f, v, small, valCol);
                    ay += 42f;
                }
                AboutRow("Версия", buildVersion, Art03Chrome.BrassBright);
                AboutRow("Коммит (SHA)", buildSha, Art03Chrome.Cream);
                AboutRow("Движок", $"Unity {buildUnity}", Art03Chrome.Mint);
                AboutRow("Рендер", $"URP {buildUrp} • Linear", Art03Chrome.Sage);
                AboutRow("Платформа", "Windows x64 • офлайн", Art03Chrome.Cream);
                AboutRow("Типографика", "Genesis Display Serif (152 глифа)", Art03Chrome.BrassBright);

                if (Art03Chrome.DrawButton(new Rect(x, panelRect.yMax - 68f, iw, 44f), ru["cancel"], button, true, Art03Icon.Back, true))
                    about = false;
                return;
            }

            if (options)
            {
#if GENESIS_AUDIO
                if(audioPage041){AudioSettings041(x,top,iw);return;}
                if(Tap(x,top+407f,iw,38f,"Звук и громкость"))audioPage041=true;
#endif
                Art03Branding.DrawDisplayText(new Rect(x, top, iw, 34f), ru["settings"], Art03Chrome.BrassBright, TextAnchor.MiddleLeft, 1.0f, 0.72f);
                Art03Chrome.DrawDivider(x, top + 40f, iw);
                Text(x, top + 52f, iw, 26f, ru["profile"], label, Art03Chrome.Mint);
                float qw = (iw - 16f) / 3f;
                for (int i = 0; i < 3; i++)
                    if (Tap(x + i * (qw + 8f), top + 84f, qw, 38f, ru["Q" + i], quality == i))
                    {
                        quality = i;
                        radius = 3 + i;
                    }

                float Slider(int rowIdx, string key, float value, float min, float max, string fmt)
                {
                    float sy = top + 150f + rowIdx * 90f;
                    Text(x, sy, iw - 70f, 28f, ru[key], label, Art03Chrome.Cream);
                    Text(x + iw - 70f, sy, 70f, 28f, value.ToString(fmt), button, Art03Chrome.BrassBright);
                    return GUI.HorizontalSlider(new Rect(x, sy + 36f, iw, 24f), value, min, max);
                }

                radius = Mathf.RoundToInt(Slider(0, "range", radius, 3, 6, "F0"));
                sensitivity = Slider(1, "sense", sensitivity, .3f, 2.7f, "F2");
                uiScale = Slider(2, "scale", uiScale, .85f, 1.12f, "F2");

                if (Art03Chrome.DrawButton(new Rect(x, panelRect.yMax - 68f, iw, 44f), ru["close"], button, true, null, true))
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
                float hw = (iw - 10f) * 0.5f;
                if (Art03Chrome.DrawButton(new Rect(x, top + 2f, hw, 42f), ru["resume"], button, true, Art03Icon.Play, true)) menu = false;
                if (TapIcon(x + hw + 10f, top + 2f, hw, 42f, ru["save"], Art03Icon.Journal)) Store("manual");
            }
            else
            {
                Art03Branding.DrawDisplayText(new Rect(x, top, iw, 36f), ru["new"], Art03Chrome.BrassBright, TextAnchor.MiddleLeft, 1.0f, 0.74f);
            }

            Text(x, top + 58f, iw, 24f, ru["seed"], small, Art03Chrome.Sage);
            var seedRect = new Rect(x, top + 86f, iw - 134f, 40f);
            seed = GUI.TextField(seedRect, seed, 11, field);
            Art03Chrome.DrawBorder(seedRect, 1.2f, Art03Chrome.BrassDim);
            if (Tap(x + iw - 126f, top + 86f, 126f, 40f, ru["random"]))
                seed = System.Guid.NewGuid().GetHashCode().ToString();

            if (Art03Chrome.DrawButton(new Rect(x, top + 140f, iw, 46f), ru["new"], button, false, Art03Icon.Dawn, true))
            {
                if (int.TryParse(seed, out int n)) Request(() => Open(Village.Found(n)), true);
                else Notify("badSeed");
            }

            Art03Chrome.DrawDivider(x, top + 206f, iw);
            Text(x, top + 218f, iw, 28f, ru["fromSlot"], label, Art03Chrome.BrassBright);

            void ShowSlot(string slot, string key, float at)
            {
                var stamp = Slot(slot);
                if (stamp == null)
                {
                    var sr = new Rect(x, at, iw, 40f);
                    Art03Chrome.DrawSolid(sr, new Color(0.03f, 0.085f, 0.105f, 0.75f));
                    Art03Chrome.DrawBorder(sr, 1f, new Color(Art03Chrome.BrassDim.r, Art03Chrome.BrassDim.g, Art03Chrome.BrassDim.b, 0.35f));
                    Text(x + 12f, at, iw - 24f, 40f, ru[key] + "   •   " + ru["empty"], small, Art03Chrome.Muted);
                }
                else if (TapIcon(x, at, iw, 40f, ru[key] + "   •   " + stamp, Art03Icon.Journal))
                {
                    Request(() => Load(slot));
                }
            }

            ShowSlot("manual", "manual", top + 254f);
            ShowSlot("auto", "automatic", top + 304f);

            float botY = panelRect.yMax - 120f;
            Art03Chrome.DrawDivider(x, botY - 14f, iw);
            float halfW = (iw - 10f) * 0.5f;
            if (TapIcon(x, botY, halfW, 42f, ru["settings"], Art03Icon.Tool)) options = true;
            if (TapIcon(x + halfW + 10f, botY, halfW, 42f, ru["about041"], Art03Icon.Scroll)) about = true;
            if (Tap(x, botY + 52f, iw, 42f, ru["quit"])) Request(() => Application.Quit());
        }

        // Layered voxel miniature dawn diorama inspired by 01-Morning.png (zero runtime allocations).
        void Landscape(float x, float y, float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Dawn sky gradient bands
            Color[] sky =
            {
                new Color(0.11f, 0.24f, 0.34f),
                new Color(0.18f, 0.35f, 0.44f),
                new Color(0.32f, 0.47f, 0.52f),
                new Color(0.56f, 0.58f, 0.53f),
                new Color(0.84f, 0.71f, 0.48f),
                new Color(0.95f, 0.80f, 0.52f)
            };
            float bandH = (h * 0.64f) / sky.Length;
            for (int i = 0; i < sky.Length; i++)
                Panel(x, y + i * bandH, w, bandH + 1f, sky[i]);

            // Stepped rising golden sun & glow halo
            float sunX = x + w * 0.68f, sunY = y + h * 0.36f;
            for (int i = -6; i <= 6; i++)
            {
                float half = Mathf.Round(Mathf.Sqrt(40f - i * i)) * 5f;
                Panel(sunX - half, sunY + i * 4f, half * 2f, 4f,
                    Mathf.Abs(i) <= 3 ? new Color(1f, 0.94f, 0.72f) : Art03Chrome.BrassBright);
            }

            // Distant misty snow-capped mountain range (01-Morning.png backdrop)
            int cols = 74;
            float cw = w / cols;
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)cols;
                float mh = Mathf.Round(10f + 9f * Mathf.Sin(u * 9.5f + 0.4f) + 5f * Mathf.Cos(u * 19f)) * 3.5f;
                float topY = y + h * 0.66f - mh;
                Panel(x + i * cw, topY, cw + 0.6f, mh + 6f, new Color(0.27f, 0.41f, 0.51f));
                if (mh > 52f)
                    Panel(x + i * cw, topY, cw + 0.6f, Mathf.Min(10f, mh - 48f), new Color(0.84f, 0.89f, 0.93f));
            }

            // Midground rolling valley hills & stepped terraces
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)cols;
                float hh = Mathf.Round(6f + 3.5f * Mathf.Sin(u * 7.2f + 1.2f) + 2f * Mathf.Cos(u * 14f)) * 4f;
                Panel(x + i * cw, y + h * 0.78f - hh, cw + 0.6f, hh + 12f, new Color(0.18f, 0.35f, 0.30f));
            }

            // Valley meadow & wheat field strip on left, turquoise river on right
            Panel(x, y + h * 0.74f, w, h * 0.26f, new Color(0.24f, 0.43f, 0.29f));
            Panel(x, y + h * 0.81f, w * 0.30f, h * 0.19f, new Color(0.84f, 0.65f, 0.24f));
            for (int s = 0; s < 5; s++)
                Panel(x + 4f + s * 22f, y + h * 0.83f, 14f, h * 0.14f, new Color(0.95f, 0.78f, 0.34f));

            // Winding crystal turquoise river + shoreline foam
            for (int row = 0; row < 12; row++)
            {
                float t = row / 11f;
                float rx = x + w * (0.56f + t * 0.10f) + Mathf.Sin(t * 3.1f) * 14f;
                float rw = 44f + t * 48f;
                float ry = y + h * 0.74f + t * h * 0.25f;
                Panel(rx - 3f, ry, rw + 6f, 5f, new Color(0.46f, 0.78f, 0.75f, 0.7f));
                Panel(rx, ry, rw, 5f, Color.Lerp(new Color(0.17f, 0.49f, 0.54f), new Color(0.24f, 0.66f, 0.64f), t));
            }

            // Layered voxel pines flanking valley
            Color pineDark = new Color(0.10f, 0.23f, 0.21f);
            Color pineMid = new Color(0.17f, 0.36f, 0.27f);
            float[] treeXs = { 0.06f, 0.12f, 0.19f, 0.28f, 0.84f, 0.91f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                float tx = x + w * treeXs[i];
                float ty = y + h * (0.48f + (i % 2) * 0.07f);
                for (int j = 0; j < 4; j++)
                    Panel(tx - 4f - j * 4f, ty + j * 9f, 8f + j * 8f, 10f, j % 2 == 0 ? pineMid : pineDark);
            }

            // Half-timbered watermill / community hall with verdigris copper roof & warm glowing windows!
            float hx = x + w * 0.40f;
            float hy = y + h * 0.55f;
            Panel(hx, hy + 18f, 68f, 34f, new Color(0.88f, 0.80f, 0.67f)); // cream plaster wall
            Panel(hx, hy + 42f, 68f, 10f, new Color(0.49f, 0.47f, 0.44f)); // stone plinth
            // Dark timber beams
            Panel(hx, hy + 18f, 5f, 24f, new Color(0.32f, 0.19f, 0.11f));
            Panel(hx + 63f, hy + 18f, 5f, 24f, new Color(0.32f, 0.19f, 0.11f));
            Panel(hx + 31f, hy + 18f, 5f, 24f, new Color(0.32f, 0.19f, 0.11f));
            Panel(hx, hy + 28f, 68f, 4f, new Color(0.32f, 0.19f, 0.11f));
            // Stepped verdigris patinated copper roof
            for (int r = 0; r < 5; r++)
                Panel(hx - 6f + r * 6f, hy + 14f - r * 5f, 80f - r * 12f, 6f,
                    r % 2 == 0 ? new Color(0.28f, 0.51f, 0.47f) : new Color(0.37f, 0.60f, 0.55f));
            // Glowing amber windows + stone chimney
            Panel(hx + 52f, hy - 8f, 9f, 18f, new Color(0.54f, 0.52f, 0.49f));
            Panel(hx + 12f, hy + 26f, 11f, 11f, Art03Chrome.BrassBright);
            Panel(hx + 44f, hy + 26f, 11f, 11f, Art03Chrome.BrassBright);
            // Wooden waterwheel silhouette beside mill!
            Panel(hx + 68f, hy + 24f, 20f, 24f, new Color(0.45f, 0.28f, 0.16f));
            Panel(hx + 72f, hy + 28f, 12f, 16f, new Color(0.26f, 0.52f, 0.58f));
            Panel(hx + 76f, hy + 24f, 4f, 24f, new Color(0.65f, 0.43f, 0.24f));
            Panel(hx + 68f, hy + 34f, 20f, 4f, new Color(0.65f, 0.43f, 0.24f));
            // Arched bridge silhouette spanning the right river
            Panel(x + w * 0.65f, y + h * 0.80f, 66f, 6f, new Color(0.62f, 0.42f, 0.25f));
            Panel(x + w * 0.67f, y + h * 0.77f, 54f, 4f, new Color(0.78f, 0.56f, 0.34f));
        }

        void Hud()
        {
            if(!metrics && !district041 && !journal && !roster && selected==0)RegionLabels042();
            DrawTopBar();
            DrawBottomDock();

            // F3 Metrics Panel — strictly inside OverUI zone: y < 143 && x < 798
            if (metrics)
            {
                var mr = new Rect(12f, 70f, 748f, 64f);
                Art03Chrome.DrawFramedPanel(mr, false, false, 0.94f);
                Text(mr.x + 12f, mr.y + 4f, mr.width - 24f, 27f,
                    $"{fps:F0} FPS   •   {view.grid.Count} " + string.Format(ru["debug"], view.grid.LastMs, Profiler.GetTotalAllocatedMemoryLong() / 1048576, tps),
                    small, Art03Chrome.Mint);
                string previewSuffix = preview >= 0 ? $"   •   {ru["preview"]}: {Caption(frame.weatherKey)}" : "";
                Text(mr.x + 12f, mr.y + 32f, mr.width - 24f, 27f, FrameStats() + previewSuffix, small, Art03Chrome.BrassBright);
            }

            if (view.grid.Count < 9)
            {
                var lr = new Rect(width * 0.5f - 140f, height * 0.5f - 22f, 280f, 44f);
                Art03Chrome.DrawPill(lr, 0.94f);
                Text(lr.x, lr.y, lr.width, lr.height, ru["loadChunks"], button, Art03Chrome.BrassBright);
            }

            // Ornamental brass bezel behind read-only Observer.MiniMap (Rect(16, height - 239, 162, 162))
            Art03Chrome.DrawFramedPanel(new Rect(12f, height - 243f, 170f, 170f), false, true, 0.95f);
            MiniMap();
            ExplorationBadge();
            if (TapIcon(16f, height - 326f, 162f, 30f, "G · Регион", Art03Icon.Shield, district041, false, true))
                district041 = !district041;
            if (district041)
            {
                District041();
                return;
            }
            ClearBrushPreview041();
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

            // Right Card / Panel — strictly inside OverUI zone: x > width - 363, below top bar (66), above bottom bar (height - 68)
            float cardW = 344f;
            float cardX = width - 356f;
            float cardY = 76f;
            float h = Mathf.Max(320f, height - 150f);
            var cardRect = new Rect(cardX, cardY, cardW, h);

            Art03Chrome.DrawFramedPanel(cardRect, true, true, 0.96f);
            Art03Chrome.DrawWheatCrest(cardRect.x + cardW * 0.5f, cardRect.y - 6f);

            GUI.BeginGroup(cardRect);
            if (Art03Chrome.DrawButton(new Rect(cardW - 38f, 12f, 26f, 26f), "", button, false, Art03Icon.Close))
                Select(0);
            else if (roster)
                DirectoryPanel(h);
            else if (journal)
            {
                Text(16f, 12f, 270f, 30f, ru["journal"], header, Art03Chrome.BrassBright);
                Art03Chrome.DrawDivider(14f, 44f, cardW - 28f);
                Tab(14f, 52f, 99f, 0, "villageTab");
                Tab(118f, 52f, 99f, 1, "stores");
                Tab(222f, 52f, 108f, 2, "chronicle04");
                if (page == 0) Entries(W.events, 94, h - 106f, frame.villageSummary);
                else if (page == 1) StockPanel(h);
                else ChroniclesPanel(h);
            }
            else if (person != null)
                Profile(person, h);
            else
                Inspect(house, animal, h);
            GUI.EndGroup();
        }

        // Compact floating Top Bar strictly within OverUI zone y < 66 (y = 7..57)
        // Responsive across 1366x768, 1920x1080, 2560x1440 and uiScale 0.85..1.12 (width 1116..1522+).
        void DrawTopBar()
        {
            const float topY = 7f;
            const float pillH = 50f;
            bool compact = width < 1210f;

            float leftW = compact ? 236f : 262f;
            float rightW = compact ? 372f : 408f;
            float centerW = compact ? 470f : 504f;

            // 1. Left Settlement Crest Pill (Stepped Sunrise Emblem + Settlement Name + Date)
            var leftRect = new Rect(12f, topY, leftW, pillH);
            Art03Chrome.DrawPill(leftRect, 0.95f);
            Art03Branding.DrawEmblem(new Rect(leftRect.x + 8f, leftRect.y + 10f, 44f, 28f));

            float tx = leftRect.x + 56f;
            float tw = leftRect.width - 64f;
            Art03Branding.DrawDisplayGradientText(
                new Rect(tx, leftRect.y + 4f, tw, 24f),
                W.name,
                Art03Chrome.BrassBright,
                Art03Chrome.Brass,
                TextAnchor.MiddleLeft,
                1.0f,
                0.56f,
                true);
            Text(tx, leftRect.y + 27f, tw, 18f, Date(W.Day), small, Art03Chrome.Sage);

            // 2. Right Resources & Menu Pill (Population, Food, Wood, Stone + Menu button)
            var rightRect = new Rect(width - 12f - rightW, topY, rightW, pillH);
            Art03Chrome.DrawPill(rightRect, 0.95f);

            float menuW = compact ? 74f : 84f;
            float statsW = rightRect.width - menuW - 22f;
            float slotW = statsW * 0.25f;
            bool bigNums = W.Alive >= 10000 || W.food >= 10000 || W.wood >= 10000 || W.stone >= 10000;
            var numStyle = bigNums ? statSmallStyle : statStyle;

            void DrawStat(int idx, Art03Icon icon, int val, Color col)
            {
                float sx = rightRect.x + 10f + idx * slotW;
                Art03Chrome.DrawIcon(new Rect(sx, rightRect.y + 16f, 17f, 17f), icon);
                Text(sx + 20f, rightRect.y + 10f, slotW - 21f, 30f, val.ToString(), numStyle, col);
            }

            DrawStat(0, Art03Icon.People, W.Alive, Art03Chrome.Cream);
            DrawStat(1, Art03Icon.Food, W.food, Art03Chrome.BrassBright);
            DrawStat(2, Art03Icon.Wood, W.wood, Art03Chrome.Cream);
            DrawStat(3, Art03Icon.Stone, W.stone, Art03Chrome.Sage);

            float divX = rightRect.xMax - menuW - 14f;
            Art03Chrome.DrawVerticalDivider(divX, rightRect.y + 11f, pillH - 22f);
            if (TapIcon(divX + 6f, rightRect.y + 9f, menuW, 32f, ru["menu"], Art03Icon.Menu))
                menu = true;

            // 3. Center Time-of-Day, Season/Weather, Clock & Speed Controls Pill
            float availLeft = leftRect.xMax + 10f;
            float availRight = rightRect.x - 10f;
            float cx = availLeft + Mathf.Max(0f, (availRight - availLeft - centerW) * 0.5f);
            centerW = Mathf.Min(centerW, Mathf.Max(360f, availRight - availLeft));
            var centerRect = new Rect(cx, topY, centerW, pillH);
            Art03Chrome.DrawPill(centerRect, 0.95f);

            // Time-of-day icon + tabular HH:MM clock + Season/Weather
            float curX = centerRect.x + 10f;
            Art03Chrome.DrawIcon(new Rect(curX, centerRect.y + 14f, 22f, 22f), Art03Chrome.TimeIcon(W.Hour));
            curX += 26f;

            string clockStr = $"{W.Hour:00}:{W.minute % 60:00}";
            Text(curX, centerRect.y + 4f, 64f, 24f, clockStr, header, Art03Chrome.Cream);
            Art03Chrome.DrawIcon(new Rect(curX, centerRect.y + 28f, 14f, 14f), Art03Chrome.WeatherIcon(frame.weatherKey));

            float weatherW = compact ? 132f : 154f;
            Text(curX + 18f, centerRect.y + 26f, weatherW, 18f, ru["S" + frame.season] + " • " + Caption(frame.weatherKey), small, Art03Chrome.Mint);
            if (preview >= 0)
                Text(curX + 64f, centerRect.y + 6f, weatherW - 44f, 18f, ru["preview"], micro, Art03Chrome.BrassBright);

            // Speed controls anchored to right inside Center Pill
            float rateW = compact ? 33f : 36f;
            float rateGap = 3f;
            float pauseW = 34f;
            float ctrlTotal = pauseW + 5f + rates.Length * rateW + (rates.Length - 1) * rateGap;
            float ctrlX = centerRect.xMax - ctrlTotal - 10f;
            Art03Chrome.DrawVerticalDivider(ctrlX - 7f, centerRect.y + 11f, pillH - 22f);

            if (Art03Chrome.DrawButton(new Rect(ctrlX, centerRect.y + 9f, pauseW, 32f), "", button, paused,
                paused ? Art03Icon.Play : Art03Icon.Pause))
                paused = !paused;

            float rx = ctrlX + pauseW + 5f;
            for (int i = 0; i < rates.Length; i++)
            {
                int r = rates[i];
                if (Tap(rx + i * (rateW + rateGap), centerRect.y + 9f, rateW, 32f, "×" + r, speed == r && !paused))
                {
                    paused = false;
                    speed = r;
                }
            }
        }

        // Centered Bottom Dock strictly within OverUI zone y > height - 68 (y = height - 64 .. height - 3)
        void DrawBottomDock()
        {
            bool hasMark = W.returnPoint04 != null;
            float btnH = 34f;
            float gap = 6f;
            float wTown = 116f, wPeople = 102f, wJournal = 112f, wBack = 88f, wPhoto = 84f;
            float totalBtns = wTown + wPeople + wJournal + 156f + gap + wPhoto + (hasMark ? wBack : 0f) + (hasMark ? 4f : 3f) * gap;
            float dockW = totalBtns + 20f;
            float dockX = Mathf.Max(192f, (width - dockW) * 0.5f);
            float dockY = height - 65f;

            var dockRect = new Rect(dockX, dockY, dockW, 42f);
            Art03Chrome.DrawPill(dockRect, 0.95f);

            float bx = dockRect.x + 10f;
            float by = dockRect.y + 4f;
            if (TapIcon(bx, by, wTown, btnH, ru["town"], Art03Icon.Home)) Home();
            bx += wTown + gap;
            if(Tap(bx,by,156f,btnH,"Эпохи  ·  +10 лет  T"))EnterEra042();
            bx+=156f+gap;

            if (TapIcon(bx, by, wPeople, btnH, ru["people"], Art03Icon.People, roster))
            {
                bool open = !roster;
                Select(0);
                roster = open;
            }
            bx += wPeople + gap;

            if (TapIcon(bx, by, wJournal, btnH, ru["journal"], Art03Icon.Journal, journal))
            {
                bool open = !journal;
                Select(0);
                journal = open;
            }
            bx += wJournal + gap;

            if (hasMark)
            {
                if (TapIcon(bx, by, wBack, btnH, ru["back"], Art03Icon.Back)) ReturnToMark();
                bx += wBack + gap;
            }

            if (TapIcon(bx, by, wPhoto, btnH, ru["photo"], Art03Icon.Photo)) ToggleOverlay(true);

            // Subtle compact shortcut ribbon right below the dock, still inside y > height - 68
            float ribbonW = Mathf.Min(width - 40f, 892f);
            var ribRect = new Rect((width - ribbonW) * 0.5f, height - 21f, ribbonW, 18f);
            Art03Chrome.DrawSolid(ribRect, new Color(0.025f, 0.080f, 0.102f, 0.88f));
            Art03Chrome.DrawSolid(new Rect(ribRect.x, ribRect.y, ribRect.width, 1f), new Color(Art03Chrome.BrassDim.r, Art03Chrome.BrassDim.g, Art03Chrome.BrassDim.b, 0.52f));
            Text(ribRect.x + 6f, ribRect.y, ribRect.width - 12f, ribRect.height,
                ru["shortcuts"] + "    |    " + ru["observer"], micro, Art03Chrome.HintText);
        }

        // Preserved helper method delegating to procedural 48x48 voxel portraits synced with Models/Figures.
        void Portrait(Person p)
        {
            int age = frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day);
            Art03Portraits.DrawPortrait(new Rect(14f, 18f, 78f, 78f), p, age, true, IsElder041(p.id));
        }
    }
}
