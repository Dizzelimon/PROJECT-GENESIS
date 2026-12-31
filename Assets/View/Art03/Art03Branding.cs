using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Genesis
{
    // Original PROJECT GENESIS 0.3.0 branding: stepped voxel golden sunrise emblem
    // and custom Cyrillic/Latin wedge-serif display typography backed by
    // Assets/Resources/Art03/Branding/ (zero third-party fonts, zero Latin-for-Cyrillic fallback).
    public static class Art03Branding
    {
        public sealed class GlyphData
        {
            public char ch;
            public string id;
            public int width;
            public int advance;
            public byte[] alpha; // width * cellHeight, values 0..255
        }

        public static readonly string[] EmblemGrid =
        {
            "................................................",
            ".......................BB.......................",
            ".......................BB.......................",
            ".......................GG.......................",
            "..................B....GG....B..................",
            "..................B....HH....B..................",
            "..................G....HH....G..................",
            "..................G..H.HH.H..G..................",
            "...........B......GG...HH...GG......B...........",
            "............B...H.HH...HH...HH.H...B............",
            "............BG.....H........H.....GB............",
            ".............GG....BBBBBBBBBB....GG.............",
            "..............GH..BGGGGGGGGGGB..HG..............",
            "...............HHBGGBGGGGGGGBGBHH...............",
            "............H...BGGGBHHHHHHBGGGB...H............",
            ".......B........BGGHHHHHHHHHHGGB........B.......",
            "........BGGG...BGGHHHHHHHHHHHHGGB...GGGB........",
            "..........GGHH.BGHHHHHHHHHHHHHHGB.HHGG..........",
            "..............BBGHHHHHHHHHHHHHHGBB..............",
            "..............BBGHHHHHHHHHHHHHHGBB..............",
            "..............BBGHHHHHHHHHHHHHHGBB..............",
            "...RRRRRRGGGGGGGGHHHHHHHHHHHHHHGGGGGGGGRRRRRR...",
            "......BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB......",
            "................................................",
            "...........RRRRRRRGGGGGGGGGGGGRRRRRRR...........",
            "................................................",
            "..................BBBBBBBBBBBB..................",
            "................................................"
        };

        const int EmblemW = 48;
        const int EmblemH = 28;
        const int MaxTextCache = 96;

        static bool loaded;
        static int cellHeight = 40;
        static int capTop = 7;
        static int baseline = 31;

        static readonly Dictionary<char, GlyphData> glyphs = new Dictionary<char, GlyphData>();
        static readonly Dictionary<long, float> kerning = new Dictionary<long, float>();
        static readonly Dictionary<string, Texture2D> textCache = new Dictionary<string, Texture2D>();
        static readonly Queue<string> textCacheOrder = new Queue<string>();

        static Texture2D emblemTex;
        static Texture2D smallEmblemTex;

        static long KernKey(char a, char b) => ((long)a << 16) | b;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            LoadGlyphTable();
            LoadKerningTable();
        }

        static void LoadGlyphTable()
        {
            glyphs.Clear();
            var asset = Resources.Load<TextAsset>("Art03/Branding/GlyphTable");
            if (!asset || string.IsNullOrEmpty(asset.text))
                return;

            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int i = 0;
            while (i < lines.Length)
            {
                string line = lines[i++];
                if (line.Length == 0) continue;
                if (line[0] == '#')
                {
                    if (line.IndexOf("CELL_HEIGHT", StringComparison.Ordinal) >= 0)
                    {
                        var toks = line.Split(' ');
                        for (int t = 0; t + 1 < toks.Length; t++)
                        {
                            if (toks[t] == "CELL_HEIGHT" && int.TryParse(toks[t + 1], out int chVal)) cellHeight = chVal;
                            else if (toks[t] == "CAP_TOP" && int.TryParse(toks[t + 1], out int ctVal)) capTop = ctVal;
                            else if (toks[t] == "BASELINE" && int.TryParse(toks[t + 1], out int blVal)) baseline = blVal;
                        }
                    }
                    continue;
                }
                if (!line.StartsWith("GLYPH ", StringComparison.Ordinal))
                    continue;

                var parts = line.Split(' ');
                if (parts.Length < 5) continue;
                if (!int.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int cp)) continue;
                string gid = parts[2];
                if (!int.TryParse(parts[3], out int w)) continue;
                if (!int.TryParse(parts[4], out int adv)) continue;

                var data = new byte[w * cellHeight];
                for (int row = 0; row < cellHeight && i < lines.Length; row++, i++)
                {
                    string rstr = lines[i];
                    int cols = Math.Min(w, rstr.Length);
                    int dstRow = row * w;
                    for (int col = 0; col < cols; col++)
                    {
                        int nib = HexValue(rstr[col]);
                        data[dstRow + col] = (byte)(nib * 17);
                    }
                }
                char c = (char)cp;
                glyphs[c] = new GlyphData { ch = c, id = gid, width = w, advance = adv, alpha = data };
            }
        }

        static void LoadKerningTable()
        {
            kerning.Clear();
            var asset = Resources.Load<TextAsset>("Art03/Branding/Kerning");
            if (!asset || string.IsNullOrEmpty(asset.text))
                return;

            var lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0 || line[0] == '#' || !line.StartsWith("KERN ", StringComparison.Ordinal))
                    continue;
                int comment = line.IndexOf('#');
                if (comment >= 0) line = line.Substring(0, comment);
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4) continue;
                if (!int.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int leftCp)) continue;
                if (!int.TryParse(parts[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rightCp)) continue;
                if (!float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float delta)) continue;
                kerning[KernKey((char)leftCp, (char)rightCp)] = delta;
            }
        }

        static int HexValue(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            return 0;
        }

        public static bool HasGlyph(char c)
        {
            EnsureLoaded();
            return glyphs.ContainsKey(c);
        }

        public static Color32 EmblemColor(char code)
        {
            switch (code)
            {
                case 'H': return new Color32(255, 240, 168, 255);
                case 'G': return new Color32(229, 180, 74, 255);
                case 'R': return new Color32(200, 147, 54, 255);
                case 'B': return new Color32(148, 104, 36, 255);
                default: return new Color32(0, 0, 0, 0);
            }
        }

        public static Texture2D GetEmblemTexture()
        {
            if (emblemTex) return emblemTex;
            emblemTex = BuildEmblemTexture(2, true);
            return emblemTex;
        }

        public static Texture2D GetSmallEmblemTexture()
        {
            if (smallEmblemTex) return smallEmblemTex;
            smallEmblemTex = BuildEmblemTexture(1, true);
            return smallEmblemTex;
        }

        static Texture2D BuildEmblemTexture(int scale, bool withShadow)
        {
            int pad = scale;
            int w = EmblemW * scale + pad * 2;
            int h = EmblemH * scale + pad * 2;
            var pixels = new Color32[w * h];
            var shadowCol = new Color32(6, 19, 23, 190);

            void FillCell(int gx, int gy, int ox, int oy, Color32 col)
            {
                int px0 = pad + gx * scale + ox;
                // Unity Texture2D y=0 is bottom; flip grid y
                int py0 = h - 1 - (pad + (gy + 1) * scale - 1 + oy);
                for (int dy = 0; dy < scale; dy++)
                {
                    int py = py0 + dy;
                    if (py < 0 || py >= h) continue;
                    int row = py * w;
                    for (int dx = 0; dx < scale; dx++)
                    {
                        int px = px0 + dx;
                        if (px < 0 || px >= w) continue;
                        pixels[row + px] = col;
                    }
                }
            }

            if (withShadow)
            {
                int sx = Math.Max(1, scale / 2);
                int sy = Math.Max(1, scale);
                for (int y = 0; y < EmblemH; y++)
                {
                    string row = EmblemGrid[y];
                    for (int x = 0; x < EmblemW; x++)
                        if (row[x] != '.')
                            FillCell(x, y, sx, sy, shadowCol);
                }
            }

            for (int y = 0; y < EmblemH; y++)
            {
                string row = EmblemGrid[y];
                for (int x = 0; x < EmblemW; x++)
                {
                    char c = row[x];
                    if (c == '.') continue;
                    FillCell(x, y, 0, 0, EmblemColor(c));
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Art03_SunriseEmblem_" + scale,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        public static void DrawEmblem(Rect rect) => DrawEmblem(rect, 1f);

        public static void DrawEmblem(Rect rect, float alpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = rect.width <= 58f ? GetSmallEmblemTexture() : GetEmblemTexture();
            if (!tex) return;
            float aspect = (float)tex.width / tex.height;
            float rw = rect.width;
            float rh = rw / aspect;
            if (rh > rect.height)
            {
                rh = rect.height;
                rw = rh * aspect;
            }
            var dst = new Rect(
                rect.x + (rect.width - rw) * 0.5f,
                rect.y + (rect.height - rh) * 0.5f,
                rw, rh);
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(dst, tex, ScaleMode.StretchToFill, true);
            GUI.color = prev;
        }

        public static Texture2D RenderTextTexture(string text, Color topColor, Color bottomColor, float tracking = 1.2f, bool shadow = true)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(text) || glyphs.Count == 0)
                return null;

            string key = string.Concat(
                text, "|",
                ColorUtility.ToHtmlStringRGBA(topColor), "|",
                ColorUtility.ToHtmlStringRGBA(bottomColor), "|",
                Mathf.RoundToInt(tracking * 10f).ToString(CultureInfo.InvariantCulture), "|",
                shadow ? "1" : "0");

            if (textCache.TryGetValue(key, out var cached) && cached)
                return cached;

            GlyphData space = glyphs.TryGetValue(' ', out var sp) ? sp : null;
            float totalAdv = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (!glyphs.TryGetValue(ch, out var g)) g = space;
                if (g == null) continue;
                if (i > 0)
                {
                    if (kerning.TryGetValue(KernKey(text[i - 1], ch), out float kd))
                        totalAdv += kd;
                    totalAdv += tracking;
                }
                totalAdv += g.advance;
            }

            const int padX = 4;
            const int padY = 4;
            int texW = Math.Max(4, Mathf.CeilToInt(totalAdv) + padX * 2 + 4);
            int texH = cellHeight + padY * 2;
            var pixels = new Color32[texW * texH];

            void BlitGlyph(GlyphData g, float ox, float oy, bool isShadow)
            {
                int ix0 = Mathf.FloorToInt(ox + 0.5f);
                int iy0 = Mathf.FloorToInt(oy + 0.5f);
                float span = Math.Max(1f, baseline - capTop);

                for (int gy = 0; gy < cellHeight; gy++)
                {
                    int pyTopDown = iy0 + gy;
                    if (pyTopDown < 0 || pyTopDown >= texH) continue;
                    int py = texH - 1 - pyTopDown;
                    int dstRow = py * texW;
                    int srcRow = gy * g.width;

                    float t = Mathf.Clamp01((gy - capTop) / span);
                    float cr = Mathf.Lerp(topColor.r, bottomColor.r, t);
                    float cg = Mathf.Lerp(topColor.g, bottomColor.g, t);
                    float cb = Mathf.Lerp(topColor.b, bottomColor.b, t);
                    float ca = Mathf.Lerp(topColor.a, bottomColor.a, t);

                    for (int gx = 0; gx < g.width; gx++)
                    {
                        byte rawA = g.alpha[srcRow + gx];
                        if (rawA == 0) continue;
                        int px = ix0 + gx;
                        if (px < 0 || px >= texW) continue;

                        if (isShadow)
                        {
                            byte sa = (byte)Mathf.Min(255, Mathf.RoundToInt(rawA * 0.78f * ca));
                            var cur = pixels[dstRow + px];
                            if (sa > cur.a)
                                pixels[dstRow + px] = new Color32(6, 18, 22, sa);
                        }
                        else
                        {
                            float af = (rawA / 255f) * ca;
                            var cur = pixels[dstRow + px];
                            float da = cur.a / 255f;
                            float outA = af + da * (1f - af);
                            if (outA > 0.001f)
                            {
                                float inv = 1f / outA;
                                float or_ = (cr * af + (cur.r / 255f) * da * (1f - af)) * inv;
                                float og_ = (cg * af + (cur.g / 255f) * da * (1f - af)) * inv;
                                float ob_ = (cb * af + (cur.b / 255f) * da * (1f - af)) * inv;
                                pixels[dstRow + px] = new Color32(
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(or_ * 255f), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(og_ * 255f), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(ob_ * 255f), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
                            }
                        }
                    }
                }
            }

            if (shadow)
            {
                float cursor = padX;
                for (int i = 0; i < text.Length; i++)
                {
                    char ch = text[i];
                    if (!glyphs.TryGetValue(ch, out var g)) g = space;
                    if (g == null) continue;
                    if (i > 0)
                    {
                        if (kerning.TryGetValue(KernKey(text[i - 1], ch), out float kd)) cursor += kd;
                        cursor += tracking;
                    }
                    BlitGlyph(g, cursor + 1.5f, padY + 2f, true);
                    cursor += g.advance;
                }
            }

            {
                float cursor = padX;
                for (int i = 0; i < text.Length; i++)
                {
                    char ch = text[i];
                    if (!glyphs.TryGetValue(ch, out var g)) g = space;
                    if (g == null) continue;
                    if (i > 0)
                    {
                        if (kerning.TryGetValue(KernKey(text[i - 1], ch), out float kd)) cursor += kd;
                        cursor += tracking;
                    }
                    BlitGlyph(g, cursor, padY, false);
                    cursor += g.advance;
                }
            }

            var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
            {
                name = "Art03_DisplayText",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            while (textCacheOrder.Count >= MaxTextCache)
            {
                string oldKey = textCacheOrder.Dequeue();
                if (textCache.TryGetValue(oldKey, out var oldTex))
                {
                    if (oldTex) UnityEngine.Object.Destroy(oldTex);
                    textCache.Remove(oldKey);
                }
            }
            textCache[key] = tex;
            textCacheOrder.Enqueue(key);
            return tex;
        }

        public static void DrawDisplayText(Rect rect, string text, Color color) =>
            DrawDisplayText(rect, text, color, TextAnchor.MiddleCenter, 1.2f, 1.0f, true);

        public static void DrawDisplayText(Rect rect, string text, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, float tracking = 1.2f, float maxScale = 1.0f, bool shadow = true)
        {
            DrawDisplayGradientText(rect, text, color, Color.Lerp(color, new Color(color.r * 0.85f, color.g * 0.78f, color.b * 0.65f, color.a), 0.35f),
                align, tracking, maxScale, shadow);
        }

        public static void DrawDisplayGradientText(Rect rect, string text, Color topColor, Color bottomColor,
            TextAnchor align = TextAnchor.MiddleCenter, float tracking = 1.2f, float maxScale = 1.0f, bool shadow = true)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text))
                return;

            var tex = RenderTextTexture(text, topColor, bottomColor, tracking, shadow);
            if (!tex) return;

            float scale = Math.Min(maxScale, Math.Min(rect.width / tex.width, rect.height / tex.height));
            if (scale <= 0.01f) return;
            float rw = tex.width * scale;
            float rh = tex.height * scale;

            float dx = rect.x;
            if (align == TextAnchor.MiddleCenter || align == TextAnchor.UpperCenter || align == TextAnchor.LowerCenter)
                dx = rect.x + (rect.width - rw) * 0.5f;
            else if (align == TextAnchor.MiddleRight || align == TextAnchor.UpperRight || align == TextAnchor.LowerRight)
                dx = rect.xMax - rw;

            float dy = rect.y + (rect.height - rh) * 0.5f;
            if (align == TextAnchor.UpperLeft || align == TextAnchor.UpperCenter || align == TextAnchor.UpperRight)
                dy = rect.y;
            else if (align == TextAnchor.LowerLeft || align == TextAnchor.LowerCenter || align == TextAnchor.LowerRight)
                dy = rect.yMax - rh;

            GUI.DrawTexture(new Rect(dx, dy, rw, rh), tex, ScaleMode.StretchToFill, true);
        }

        public static void DrawWordmarkLockup(Rect rect, string subtitle = null, bool showEmblem = true)
        {
            if (Event.current.type != EventType.Repaint) return;
            float y = rect.y;
            if (showEmblem)
            {
                float embH = Mathf.Min(rect.height * 0.34f, 56f);
                DrawEmblem(new Rect(rect.x, y, rect.width, embH));
                y += embH + 2f;
            }
            float projH = Mathf.Min(rect.height * 0.16f, 24f);
            DrawDisplayGradientText(
                new Rect(rect.x, y, rect.width, projH),
                "P R O J E C T",
                new Color(0.96f, 0.92f, 0.80f),
                new Color(0.84f, 0.70f, 0.44f),
                TextAnchor.MiddleCenter, 2.2f, 0.62f, true);
            y += projH - 2f;

            float genH = Mathf.Min(rect.height * 0.34f, 54f);
            DrawDisplayGradientText(
                new Rect(rect.x, y, rect.width, genH),
                "G E N E S I S",
                new Color(1.00f, 0.97f, 0.85f),
                new Color(0.88f, 0.68f, 0.30f),
                TextAnchor.MiddleCenter, 3.6f, 1.35f, true);
            y += genH + 2f;

            if (!string.IsNullOrEmpty(subtitle))
            {
                float subH = Mathf.Max(18f, rect.yMax - y);
                float lineW = Mathf.Min(54f, rect.width * 0.14f);
                float midY = y + subH * 0.5f;
                Art03Chrome.DrawSolid(new Rect(rect.x + 12f, midY, lineW, 1f), Art03Chrome.BrassDim);
                Art03Chrome.DrawSolid(new Rect(rect.xMax - 12f - lineW, midY, lineW, 1f), Art03Chrome.BrassDim);
                DrawDisplayGradientText(
                    new Rect(rect.x + lineW + 18f, y, rect.width - (lineW + 18f) * 2f, subH),
                    subtitle,
                    Art03Chrome.Cream,
                    new Color(0.85f, 0.82f, 0.70f),
                    TextAnchor.MiddleCenter, 1.2f, 0.58f, true);
            }
        }

        // Showcase-only preview verifying Sunrise Emblem, PROJECT GENESIS wordmark,
        // full Russian Cyrillic accent font (incl. Ё Й Д Ж Л Ц Щ), digits & punctuation.
        // Adapts cleanly to both wide banner rects (e.g. 1224x162) and tall poster rects.
        // Safe to call when sim == null.
        public static void DrawBrandingSheetPreview(Rect rect)
        {
            Art03Chrome.DrawFramedPanel(rect, true, true, 0.96f);
            float pad = 12f;

            if (rect.height < 260f)
            {
                // Wide horizontal showcase layout (fits Art03ShowcaseOverlay's 1224x162 banner cleanly!)
                float leftW = Mathf.Clamp(rect.width * 0.29f, 260f, 360f);
                DrawWordmarkLockup(new Rect(rect.x + pad, rect.y + 8f, leftW - pad, rect.height - 16f), "РОД И ВРЕМЕНА ГОДА", true);

                float divX = rect.x + leftW + 6f;
                Art03Chrome.DrawVerticalDivider(divX, rect.y + 14f, rect.height - 28f, 0.72f);

                float rx = divX + 14f;
                float rw = rect.xMax - rx - pad;
                var rows = new[]
                {
                    ("КЛЮЧЕВЫЕ ГЛИФЫ:  Ё ё  •  Й й  •  Д д  •  Ж ж  •  Л л  •  Ц ц  •  Щ щ", new Color(1f, 0.95f, 0.76f), new Color(0.88f, 0.69f, 0.33f)),
                    ("А Б В Г Д Е Ё Ж З И Й К Л М Н О П Р С Т У Ф Х Ц Ч Ш Щ Ъ Ы Ь Э Ю Я  •  0123456789", Art03Chrome.Cream, new Color(0.86f, 0.79f, 0.64f)),
                    ("а б в г д е ё ж з и й к л м н о п р с т у ф х ц ч ш щ ъ ы ь э ю я  •  «»—•.,:;/!?()+-×№", Art03Chrome.Cream, new Color(0.82f, 0.77f, 0.66f)),
                    ("Мастерица Всеслава Добромилова «Хранительница Золотого Колоса»  •  Светлая Бухта", Art03Chrome.Mint, new Color(0.55f, 0.78f, 0.72f))
                };
                float rowH = (rect.height - 20f) / rows.Length;
                for (int i = 0; i < rows.Length; i++)
                {
                    DrawDisplayGradientText(
                        new Rect(rx, rect.y + 10f + i * rowH, rw, rowH - 2f),
                        rows[i].Item1,
                        rows[i].Item2,
                        rows[i].Item3,
                        TextAnchor.MiddleLeft,
                        1.0f,
                        0.72f,
                        true);
                }
                return;
            }

            float innerW = rect.width - pad * 2f;
            float y = rect.y + pad;

            DrawWordmarkLockup(new Rect(rect.x + pad, y, innerW, 152f), "РОД И ВРЕМЕНА ГОДА", true);
            y += 158f;
            Art03Chrome.DrawDivider(rect.x + pad, y, innerW);
            y += 10f;

            var samples = new[]
            {
                ("КЛЮЧЕВЫЕ ГЛИФЫ:  Ё ё  Й й  Д д  Ж ж  Л л  Ц ц  Щ щ", new Color(1f, 0.95f, 0.76f), new Color(0.88f, 0.69f, 0.33f)),
                ("А Б В Г Д Е Ё Ж З И Й К Л М Н О П Р С Т У Ф Х Ц Ч Ш Щ Ъ Ы Ь Э Ю Я", Art03Chrome.Cream, new Color(0.86f, 0.79f, 0.64f)),
                ("а б в г д е ё ж з и й к л м н о п р с т у ф х ц ч ш щ ъ ы ь э ю я", Art03Chrome.Cream, new Color(0.82f, 0.77f, 0.66f)),
                ("A B C D E F G H I J K L M N O P Q R S T U V W X Y Z   •   0123456789", Art03Chrome.Sage, Art03Chrome.Muted),
                ("«» — • . , : ; / ! ? ( ) + - × №   •   Светлая Бухта   •   07:40 / 18:20", new Color(0.95f, 0.87f, 0.64f), Art03Chrome.Brass),
                ("Мастерица Всеслава Добромилова «Хранительница Золотого Колоса»", Art03Chrome.Mint, new Color(0.55f, 0.78f, 0.72f))
            };

            float rh = Mathf.Max(22f, (rect.yMax - y - pad) / samples.Length);
            for (int i = 0; i < samples.Length; i++)
            {
                DrawDisplayGradientText(
                    new Rect(rect.x + pad, y + i * rh, innerW, rh - 2f),
                    samples[i].Item1,
                    samples[i].Item2,
                    samples[i].Item3,
                    TextAnchor.MiddleCenter,
                    1.0f,
                    0.68f,
                    true);
            }
        }

        public static void Dispose()
        {
            if (emblemTex) { UnityEngine.Object.Destroy(emblemTex); emblemTex = null; }
            if (smallEmblemTex) { UnityEngine.Object.Destroy(smallEmblemTex); smallEmblemTex = null; }
            foreach (var kv in textCache)
                if (kv.Value) UnityEngine.Object.Destroy(kv.Value);
            textCache.Clear();
            textCacheOrder.Clear();
            glyphs.Clear();
            kerning.Clear();
            loaded = false;
        }
    }
}
