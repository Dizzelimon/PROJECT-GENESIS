using System;
using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    public enum Art03Icon
    {
        Sun, Dawn, Moon,
        Clear, Rain, Snow, Fog, Storm,
        People, Food, Wood, Stone,
        Pause, Play, FastForward,
        Home, Roster, Journal, Back, Photo, Menu,
        Compass, Eye, HouseJump,
        Heart, Bolt, Smile, Grain, Drop,
        Tool, Rest, Chat, Book, Close,
        Crown, Shield, Fire, Tree, Raise, Lower, Heal, Road, Scroll, Map
    }

    // Unified PROJECT GENESIS 0.3.0 UI visual system:
    // deep blue-teal enameled surfaces, double brass hairlines, stepped voxel corners,
    // procedural voxel icons, wheat crests, needs bars, and Stage 4 preview-only A/B widgets.
    public static class Art03Chrome
    {
        public static readonly Color PanelTop = new Color(0.055f, 0.145f, 0.175f, 0.95f);
        public static readonly Color PanelBot = new Color(0.028f, 0.088f, 0.112f, 0.97f);
        public static readonly Color Surface = new Color(0.075f, 0.185f, 0.215f, 0.94f);
        public static readonly Color SurfaceHover = new Color(0.115f, 0.265f, 0.305f, 0.96f);
        public static readonly Color SurfaceActive = new Color(0.165f, 0.355f, 0.385f, 0.98f);
        public static readonly Color Trough = new Color(0.032f, 0.085f, 0.102f, 0.96f);

        public static readonly Color Brass = new Color(0.847f, 0.678f, 0.337f, 1f);        // #D8AD56
        public static readonly Color BrassBright = new Color(0.965f, 0.804f, 0.435f, 1f);  // #F6CD6F
        public static readonly Color BrassDim = new Color(0.510f, 0.404f, 0.208f, 0.82f);  // #826735
        public static readonly Color BrassHair = new Color(0.670f, 0.530f, 0.265f, 0.52f);

        public static readonly Color Cream = new Color(0.969f, 0.941f, 0.863f, 1f);        // #F7F0DC
        public static readonly Color Sage = new Color(0.725f, 0.863f, 0.835f, 1f);         // #B9DCD5 — crisp in Linear space
        public static readonly Color Mint = new Color(0.553f, 0.882f, 0.769f, 1f);         // #8DE1C4
        public static readonly Color Muted = new Color(0.667f, 0.773f, 0.761f, 1f);        // #AAC5C2
        public static readonly Color HintText = new Color(0.690f, 0.792f, 0.776f, 1f);     // #B0CAC6
        public static readonly Color Shadow = new Color(0.015f, 0.055f, 0.070f, 0.86f);

        public static readonly Color HealthGreen = new Color(0.408f, 0.722f, 0.314f, 1f);  // #68B850
        public static readonly Color EnergyAmber = new Color(0.910f, 0.694f, 0.220f, 1f);  // #E8B138
        public static readonly Color MoodSky = new Color(0.227f, 0.635f, 0.855f, 1f);      // #3AA2DA
        public static readonly Color HungerWarm = new Color(0.855f, 0.522f, 0.235f, 1f);   // #DA853C
        public static readonly Color ThirstAqua = new Color(0.320f, 0.725f, 0.790f, 1f);   // #52B9C9

        static Texture2D panelGrad;
        static Texture2D barGrad;
        static Texture2D wheatCrest;
        static Texture2D heraldryPreviewTex;
        static Texture2D townMapPreviewTex;
        static readonly Dictionary<Art03Icon, Texture2D> icons = new Dictionary<Art03Icon, Texture2D>();

        static Texture2D PanelGrad
        {
            get
            {
                if (panelGrad) return panelGrad;
                const int h = 64;
                var cols = new Color[h];
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1); // 0=bottom, 1=top
                    cols[y] = Color.Lerp(PanelBot, PanelTop, Mathf.SmoothStep(0f, 1f, t));
                }
                panelGrad = new Texture2D(1, h, TextureFormat.RGBA32, false)
                {
                    name = "Art03_PanelGrad",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                panelGrad.SetPixels(cols);
                panelGrad.Apply(false, true);
                return panelGrad;
            }
        }

        static Texture2D BarGrad
        {
            get
            {
                if (barGrad) return barGrad;
                const int h = 16;
                var cols = new Color[h];
                for (int y = 0; y < h; y++)
                {
                    float t = y / (float)(h - 1);
                    float lum = t > 0.55f ? Mathf.Lerp(1.0f, 1.22f, (t - 0.55f) / 0.45f) : Mathf.Lerp(0.76f, 1.0f, t / 0.55f);
                    cols[y] = new Color(lum, lum, lum, 1f);
                }
                barGrad = new Texture2D(1, h, TextureFormat.RGBA32, false)
                {
                    name = "Art03_BarGrad",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                barGrad.SetPixels(cols);
                barGrad.Apply(false, true);
                return barGrad;
            }
        }

        public static void DrawSolid(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0f || r.height <= 0f) return;
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        public static void DrawBorder(Rect r, float thickness, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawSolid(new Rect(r.x, r.y, r.width, thickness), c);
            DrawSolid(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            DrawSolid(new Rect(r.x, r.y, thickness, r.height), c);
            DrawSolid(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        public static void DrawFramedPanel(Rect r, bool doubleBorder = true, bool cornerOrnaments = true, float alpha = 0.96f)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Subtle outer drop shadow for legibility over snow/sky/rain
            DrawSolid(new Rect(r.x + 2f, r.y + 3f, r.width, r.height), new Color(0.01f, 0.04f, 0.05f, 0.42f * alpha));

            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, PanelGrad);
            GUI.color = prev;

            // Subtle inner top gleam
            DrawSolid(new Rect(r.x + 2f, r.y + 1f, r.width - 4f, 1f), new Color(0.45f, 0.72f, 0.72f, 0.16f * alpha));

            // Outer brass border
            DrawBorder(r, 1.5f, new Color(Brass.r, Brass.g, Brass.b, 0.92f * alpha));
            if (doubleBorder && r.width > 24f && r.height > 24f)
                DrawBorder(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), 1f,
                    new Color(BrassHair.r, BrassHair.g, BrassHair.b, BrassHair.a * alpha));

            if (cornerOrnaments && r.width > 24f && r.height > 24f)
                DrawCornerBrackets(r, alpha);
        }

        public static void DrawPill(Rect r, float alpha = 0.95f)
        {
            if (Event.current.type != EventType.Repaint) return;
            // Stepped chamfered pill matching 01-Morning.png & 02-Evening.png top/bottom floating pills
            DrawSolid(new Rect(r.x + 2f, r.y + 3f, r.width - 4f, r.height), new Color(0.01f, 0.04f, 0.05f, 0.40f * alpha));

            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y, r.width - 6f, r.height), PanelGrad);
            GUI.DrawTexture(new Rect(r.x, r.y + 3f, r.width, r.height - 6f), PanelGrad);
            GUI.color = prev;

            Color b = new Color(Brass.r, Brass.g, Brass.b, 0.92f * alpha);
            Color hi = new Color(BrassBright.r, BrassBright.g, BrassBright.b, 0.70f * alpha);
            Color inner = new Color(BrassHair.r, BrassHair.g, BrassHair.b, 0.46f * alpha);

            // Outer stepped brass perimeter
            DrawSolid(new Rect(r.x + 3f, r.y, r.width - 6f, 1.5f), b);
            DrawSolid(new Rect(r.x + 3f, r.yMax - 1.5f, r.width - 6f, 1.5f), b);
            DrawSolid(new Rect(r.x, r.y + 3f, 1.5f, r.height - 6f), b);
            DrawSolid(new Rect(r.xMax - 1.5f, r.y + 3f, 1.5f, r.height - 6f), b);
            // Stepped chamfer corner notches
            DrawSolid(new Rect(r.x + 1.5f, r.y + 1.5f, 2.5f, 2.5f), hi);
            DrawSolid(new Rect(r.xMax - 4f, r.y + 1.5f, 2.5f, 2.5f), hi);
            DrawSolid(new Rect(r.x + 1.5f, r.yMax - 4f, 2.5f, 2.5f), hi);
            DrawSolid(new Rect(r.xMax - 4f, r.yMax - 4f, 2.5f, 2.5f), hi);

            if (r.height >= 28f && r.width >= 40f)
                DrawBorder(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), 1f, inner);
        }

        static void DrawCornerBrackets(Rect r, float alpha)
        {
            Color hi = new Color(BrassBright.r, BrassBright.g, BrassBright.b, 0.92f * alpha);
            const float s = 6f;
            // Top-left
            DrawSolid(new Rect(r.x, r.y, s, 2f), hi);
            DrawSolid(new Rect(r.x, r.y, 2f, s), hi);
            DrawSolid(new Rect(r.x + 3f, r.y + 3f, 2f, 2f), hi);
            // Top-right
            DrawSolid(new Rect(r.xMax - s, r.y, s, 2f), hi);
            DrawSolid(new Rect(r.xMax - 2f, r.y, 2f, s), hi);
            DrawSolid(new Rect(r.xMax - 5f, r.y + 3f, 2f, 2f), hi);
            // Bottom-left
            DrawSolid(new Rect(r.x, r.yMax - 2f, s, 2f), hi);
            DrawSolid(new Rect(r.x, r.yMax - s, 2f, s), hi);
            DrawSolid(new Rect(r.x + 3f, r.yMax - 5f, 2f, 2f), hi);
            // Bottom-right
            DrawSolid(new Rect(r.xMax - s, r.yMax - 2f, s, 2f), hi);
            DrawSolid(new Rect(r.xMax - 2f, r.yMax - s, 2f, s), hi);
            DrawSolid(new Rect(r.xMax - 5f, r.yMax - 5f, 2f, 2f), hi);
        }

        public static void DrawDivider(float x, float y, float w, float alpha = 0.65f)
        {
            if (Event.current.type != EventType.Repaint || w <= 8f) return;
            Color c = new Color(Brass.r, Brass.g, Brass.b, alpha);
            Color dim = new Color(BrassDim.r, BrassDim.g, BrassDim.b, alpha * 0.6f);
            float mid = x + w * 0.5f;
            DrawSolid(new Rect(x, y, w * 0.25f, 1f), dim);
            DrawSolid(new Rect(x + w * 0.25f, y, w * 0.50f, 1f), c);
            DrawSolid(new Rect(x + w * 0.75f, y, w * 0.25f, 1f), dim);
            // Tiny brass center diamond
            DrawSolid(new Rect(mid - 2f, y - 1f, 4f, 3f), new Color(BrassBright.r, BrassBright.g, BrassBright.b, alpha));
        }

        public static void DrawVerticalDivider(float x, float y, float h, float alpha = 0.58f)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawSolid(new Rect(x, y, 1f, h), new Color(Brass.r, Brass.g, Brass.b, alpha));
        }

        public static void DrawWheatCrest(float centerX, float topY)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!wheatCrest) wheatCrest = BuildWheatCrestTexture();
            float w = 72f, h = 18f;
            GUI.DrawTexture(new Rect(centerX - w * 0.5f, topY, w, h), wheatCrest, ScaleMode.StretchToFill, true);
        }

        public static void DrawTextShadow(Rect r, string text, GUIStyle style, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            var prev = GUI.contentColor;
            if (Event.current.type == EventType.Repaint)
            {
                GUI.contentColor = Shadow;
                GUI.Label(new Rect(r.x + 1f, r.y + 1.2f, r.width, r.height), text, style);
            }
            GUI.contentColor = color;
            GUI.Label(r, text, style);
            GUI.contentColor = prev;
        }

        public static bool DrawButton(Rect r, string text, GUIStyle style, bool active = false,
            Art03Icon? icon = null, bool emphasize = false)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color fill = active
                    ? SurfaceActive
                    : emphasize
                        ? (hover ? new Color(0.24f, 0.42f, 0.42f, 0.98f) : new Color(0.16f, 0.32f, 0.34f, 0.96f))
                        : (hover ? SurfaceHover : Surface);

                DrawSolid(r, fill);
                // Top inner subtle highlight
                DrawSolid(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 1f),
                    active || emphasize ? new Color(1f, 0.90f, 0.62f, 0.28f) : new Color(0.65f, 0.85f, 0.85f, 0.12f));

                Color border = active || emphasize ? BrassBright : hover ? Brass : BrassDim;
                DrawBorder(r, active || emphasize ? 1.5f : 1f, border);

                // Warm golden bottom glow strip for active state (01-Morning / 02-Evening dock!)
                if (active)
                {
                    DrawSolid(new Rect(r.x + 4f, r.yMax - 3f, r.width - 8f, 2f), BrassBright);
                    DrawSolid(new Rect(r.x + 8f, r.yMax - 4f, r.width - 16f, 1f), new Color(1f, 0.95f, 0.72f, 0.75f));
                }

                Color textCol = active ? BrassBright : emphasize ? Cream : hover ? Cream : new Color(0.94f, 0.91f, 0.82f);
                if (icon.HasValue)
                {
                    bool compactBtn = r.width <= 112f;
                    float icoSz = compactBtn ? Mathf.Min(14f, r.height - 12f) : Mathf.Min(18f, r.height - 10f);
                    if (string.IsNullOrEmpty(text))
                    {
                        DrawIcon(new Rect(r.x + (r.width - icoSz) * 0.5f, r.y + (r.height - icoSz) * 0.5f, icoSz, icoSz), icon.Value);
                    }
                    else
                    {
                        float pad = compactBtn ? 5f : 8f;
                        float gap = compactBtn ? 3f : 4f;
                        float availW = r.width - pad - icoSz - gap - 4f;
                        float textW = style.CalcSize(new GUIContent(text)).x;
                        if (textW > availW + 2f && compactBtn)
                        {
                            // Guarantee zero clipping or icon overlap on narrow buttons
                            DrawTextShadow(new Rect(r.x + 2f, r.y, r.width - 4f, r.height), text, style, textCol);
                        }
                        else
                        {
                            DrawIcon(new Rect(r.x + pad, r.y + (r.height - icoSz) * 0.5f, icoSz, icoSz), icon.Value);
                            DrawTextShadow(new Rect(r.x + pad + icoSz + gap, r.y, availW, r.height), text, style, textCol);
                        }
                    }
                }
                else
                {
                    DrawTextShadow(r, text, style, textCol);
                }
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static bool DrawTab(Rect r, string text, GUIStyle style, bool active)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color fill = active ? new Color(0.145f, 0.310f, 0.340f, 0.98f) : hover ? SurfaceHover : new Color(0.058f, 0.145f, 0.172f, 0.92f);
                DrawSolid(r, fill);
                DrawBorder(r, 1f, active ? Brass : hover ? BrassDim : new Color(BrassDim.r, BrassDim.g, BrassDim.b, 0.45f));
                if (active)
                    DrawSolid(new Rect(r.x + 2f, r.yMax - 2.5f, r.width - 4f, 2.5f), BrassBright);
                DrawTextShadow(r, text, style, active ? BrassBright : hover ? Cream : Sage);
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static void DrawNeedBar(Rect r, Art03Icon icon, string labelText, float normalized, Color fillColor, GUIStyle labelStyle)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Mathf.Clamp01(normalized);
            float ico = 16f;
            DrawIcon(new Rect(r.x, r.y + (r.height - ico) * 0.5f, ico, ico), icon);

            float labelW = 104f;
            DrawTextShadow(new Rect(r.x + ico + 6f, r.y, labelW, r.height), labelText, labelStyle, Cream);

            float barX = r.x + ico + 6f + labelW + 4f;
            float barW = Mathf.Max(40f, r.xMax - barX);
            float barH = 10f;
            float barY = r.y + (r.height - barH) * 0.5f;
            var barRect = new Rect(barX, barY, barW, barH);

            DrawSolid(barRect, Trough);
            if (t > 0.004f)
            {
                float fw = Mathf.Max(2f, (barW - 2f) * t);
                var prev = GUI.color;
                GUI.color = fillColor;
                GUI.DrawTexture(new Rect(barX + 1f, barY + 1f, fw, barH - 2f), BarGrad);
                GUI.color = prev;
            }
            DrawBorder(barRect, 1f, BrassDim);
        }

        public static void DrawProgressBar(Rect r, float normalized, Color fillColor)
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawSolid(r, Trough);
            float t = Mathf.Clamp01(normalized);
            if (t > 0.004f)
            {
                var prev = GUI.color;
                GUI.color = fillColor;
                GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * t, r.height - 2f), BarGrad);
                GUI.color = prev;
            }
            DrawBorder(r, 1f, BrassDim);
        }

        public static void DrawTrustBar(Rect r, string labelText, int trust, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Mathf.Clamp01(trust / 100f);
            Color fill = trust >= 60 ? HealthGreen : trust >= 35 ? EnergyAmber : new Color(0.84f, 0.36f, 0.28f, 1f);
            float lw = 112f;
            DrawTextShadow(new Rect(r.x, r.y, lw, r.height), labelText, style, Sage);
            var barRect = new Rect(r.x + lw + 4f, r.y + (r.height - 10f) * 0.5f, Mathf.Max(40f, r.width - lw - 46f), 10f);
            DrawProgressBar(barRect, t, fill);
            DrawTextShadow(new Rect(barRect.xMax + 4f, r.y, 38f, r.height), trust + "%", style, fill);
        }

        public static void DrawEmotionBar(Rect r, string labelText, int value, Color fillColor, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Mathf.Clamp01(value / 100f);
            float lw = 114f;
            DrawTextShadow(new Rect(r.x, r.y, lw, r.height), labelText, style, Cream);
            var barRect = new Rect(r.x + lw + 4f, r.y + (r.height - 9f) * 0.5f, Mathf.Max(40f, r.width - lw - 38f), 9f);
            DrawProgressBar(barRect, t, fillColor);
            DrawTextShadow(new Rect(barRect.xMax + 4f, r.y, 30f, r.height), value.ToString(), style, Sage);
        }

        public static void DrawCompassRose(float cx, float cy, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color bg = new Color(0.03f, 0.09f, 0.11f, 0.85f);
            DrawSolid(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), bg);
            DrawBorder(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), 1f, BrassDim);
            float arm = radius - 3f;
            DrawSolid(new Rect(cx - 1f, cy - arm, 2f, arm * 2f), Brass);
            DrawSolid(new Rect(cx - arm, cy - 1f, arm * 2f, 2f), Brass);
            // Bright north needle tip
            DrawSolid(new Rect(cx - 2f, cy - arm, 4f, arm * 0.55f), BrassBright);
            DrawSolid(new Rect(cx - 2.5f, cy - 2.5f, 5f, 5f), Cream);
        }

        public static void DrawIcon(Rect r, Art03Icon icon, Color? tint = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = GetIcon(icon);
            if (!tex) return;
            var prev = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }

        public static Art03Icon ActivityIcon(ActionKind goal)
        {
            switch (goal)
            {
                case ActionKind.Harvest:
                case ActionKind.Plant:
                case ActionKind.Deliver:
                case ActionKind.Mill:
                case ActionKind.Bake:
                case ActionKind.Eat:
                    return Art03Icon.Food;
                case ActionKind.Chop:
                    return Art03Icon.Wood;
                case ActionKind.Mine:
                    return Art03Icon.Stone;
                case ActionKind.Build:
                case ActionKind.Forge:
                    return Art03Icon.Tool;
                case ActionKind.Drink:
                    return Art03Icon.Drop;
                case ActionKind.Rest:
                case ActionKind.Sleep:
                    return Art03Icon.Rest;
                case ActionKind.Chat:
                    return Art03Icon.Chat;
                case ActionKind.Help:
                case ActionKind.Care:
                case ActionKind.Tend:
                    return Art03Icon.Heart;
                case ActionKind.Learn:
                    return Art03Icon.Book;
                default:
                    return Art03Icon.Compass;
            }
        }

        public static Art03Icon TimeIcon(int hour)
        {
            if (hour >= 5 && hour < 8 || hour >= 17 && hour < 20) return Art03Icon.Dawn;
            if (hour >= 8 && hour < 17) return Art03Icon.Sun;
            return Art03Icon.Moon;
        }

        public static Art03Icon WeatherIcon(string key)
        {
            if (key == "Rain") return Art03Icon.Rain;
            if (key == "Snow") return Art03Icon.Snow;
            if (key == "Fog") return Art03Icon.Fog;
            if (key == "Storm") return Art03Icon.Storm;
            return Art03Icon.Clear;
        }

        // -------------------------------------------------------------------
        // Stage 4 Preview-Only Future A/B UI Components
        // Strictly outside live gameplay! Safe when sim == null.
        // -------------------------------------------------------------------

        static Font previewFont;
        static GUIStyle previewTitleStyle, previewBodyStyle, previewBadgeStyle;
        static void EnsurePreviewStyles()
        {
            if (previewTitleStyle != null) return;
            if (!previewFont)
                previewFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 16);

            previewTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = previewFont,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            previewTitleStyle.normal.textColor = Color.white;

            previewBodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = previewFont,
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            previewBodyStyle.normal.textColor = Color.white;

            previewBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                font = previewFont,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            previewBadgeStyle.normal.textColor = Color.white;
        }

        public static void DrawEventBannerPreview(Rect rect)
        {
            EnsurePreviewStyles();
            DrawPill(rect, 0.96f);
            float pad = 12f;
            float embH = Mathf.Clamp(rect.height - 20f, 26f, 40f);
            float embW = embH * (48f / 28f);
            Art03Branding.DrawEmblem(new Rect(rect.x + pad, rect.y + (rect.height - embH) * 0.5f, embW, embH));

            float badgeW = 100f;
            var badgeRect = new Rect(rect.xMax - pad - badgeW, rect.y + 10f, badgeW, 20f);
            DrawSolid(badgeRect, new Color(0.28f, 0.22f, 0.08f, 0.95f));
            DrawBorder(badgeRect, 1f, Brass);
            DrawTextShadow(badgeRect, "ПРЕДПРОСМОТР", previewBadgeStyle, BrassBright);

            float tx = rect.x + pad + embW + 12f;
            float tw = rect.width - pad * 2f - embW - 12f - badgeW - 10f;
            DrawTextShadow(new Rect(tx, rect.y + 10f, tw, 24f), "Событие долины • Праздник первого снопа", previewTitleStyle, BrassBright);
            DrawTextShadow(new Rect(tx, rect.y + 36f, tw, 26f), "Тестовый виджет A/B: община собралась у очага, настроение жителей растёт", previewBodyStyle, Cream);
        }

        public static void DrawHeraldryPreview(Rect rect)
        {
            EnsurePreviewStyles();
            DrawFramedPanel(rect, true, true, 0.96f);
            float pad = 14f;
            var badgeRect = new Rect(rect.xMax - pad - 96f, rect.y + 10f, 96f, 20f);
            DrawSolid(badgeRect, new Color(0.28f, 0.22f, 0.08f, 0.95f));
            DrawBorder(badgeRect, 1f, Brass);
            DrawTextShadow(badgeRect, "ПРЕДПРОСМОТР", previewBadgeStyle, BrassBright);

            DrawTextShadow(new Rect(rect.x + pad, rect.y + 8f, rect.width - 126f, 24f), "Герб поселения", previewTitleStyle, BrassBright);
            DrawDivider(rect.x + pad, rect.y + 38f, rect.width - pad * 2f);

            if (!heraldryPreviewTex) heraldryPreviewTex = BuildHeraldryShieldTexture();
            float shieldH = Mathf.Min(rect.height - 92f, rect.width - 40f);
            float shieldW = shieldH * 0.84f;
            if (Event.current.type == EventType.Repaint && shieldH > 20f)
                GUI.DrawTexture(new Rect(rect.x + (rect.width - shieldW) * 0.5f, rect.y + 46f, shieldW, shieldH),
                    heraldryPreviewTex, ScaleMode.ScaleToFit, true);

            Art03Branding.DrawDisplayText(
                new Rect(rect.x + pad, rect.yMax - 36f, rect.width - pad * 2f, 24f),
                "Светлая Бухта • Год 124",
                Cream, TextAnchor.MiddleCenter, 1.0f, 0.52f, true);
        }

        public static void DrawTownMapPreview(Rect rect)
        {
            EnsurePreviewStyles();
            DrawFramedPanel(rect, true, true, 0.96f);
            float pad = 14f;
            var badgeRect = new Rect(rect.xMax - pad - 96f, rect.y + 10f, 96f, 20f);
            DrawSolid(badgeRect, new Color(0.28f, 0.22f, 0.08f, 0.95f));
            DrawBorder(badgeRect, 1f, Brass);
            DrawTextShadow(badgeRect, "ПРЕДПРОСМОТР", previewBadgeStyle, BrassBright);

            DrawTextShadow(new Rect(rect.x + pad, rect.y + 8f, rect.width - 126f, 24f), "Карта поселения (A/B)", previewTitleStyle, BrassBright);
            DrawDivider(rect.x + pad, rect.y + 38f, rect.width - pad * 2f);

            if (!townMapPreviewTex) townMapPreviewTex = BuildTownMapPreviewTexture();
            var mapRect = new Rect(rect.x + pad, rect.y + 46f, rect.width - pad * 2f, rect.height - 82f);
            if (Event.current.type == EventType.Repaint && mapRect.height > 24f)
            {
                GUI.DrawTexture(mapRect, townMapPreviewTex, ScaleMode.StretchToFill, false);
                DrawBorder(mapRect, 1.5f, Brass);
            }
            DrawTextShadow(new Rect(rect.x + pad, rect.yMax - 28f, rect.width - pad * 2f, 20f),
                "Река • Мост • Мельница • Зал общины • Поля (тестовые данные)", previewBodyStyle, Sage);
        }

        // -------------------------------------------------------------------
        // Procedural Pixel/Voxel Icon & Ornament Generators
        // -------------------------------------------------------------------

        static Texture2D GetIcon(Art03Icon id)
        {
            if (icons.TryGetValue(id, out var existing) && existing)
                return existing;
            var tex = BuildIconTexture(id);
            icons[id] = tex;
            return tex;
        }

        static Color32 Hex(int rgb, byte a = 255) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);

        static Texture2D BuildFromAscii(string name, string[] rows, Func<char, Color32> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                int dstY = h - 1 - y;
                for (int x = 0; x < w; x++)
                    px[dstY * w + x] = palette(row[x]);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildWheatCrestTexture()
        {
            const int w = 72, h = 18;
            var px = new Color32[w * h];
            Color32 hi = Hex(0xFFE699), gold = Hex(0xE2AE46), bronze = Hex(0x9A6E24), sh = Hex(0x061519, 170);

            void Put(int x, int y, Color32 c)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                px[(h - 1 - y) * w + x] = c;
            }
            void Grain(int cx, int cy, int dir)
            {
                Put(cx, cy + 1, sh);
                Put(cx, cy, gold);
                Put(cx + dir, cy - 1, hi);
                Put(cx + dir, cy, gold);
                Put(cx + dir * 2, cy - 1, bronze);
            }
            // Central curved golden stems crossing at center (x=35..36)
            for (int dx = 0; dx < 28; dx++)
            {
                int y = 13 - (dx * dx) / 140;
                Put(36 + dx, y + 1, sh);
                Put(35 - dx, y + 1, sh);
                Put(36 + dx, y, dx < 12 ? gold : bronze);
                Put(35 - dx, y, dx < 12 ? gold : bronze);
            }
            // Symmetric golden wheat ears along both arches
            for (int i = 0; i < 5; i++)
            {
                int rx = 41 + i * 5;
                int ry = 12 - i;
                Grain(rx, ry - 2, 1);
                Grain(rx, ry + 2, 1);
                int lx = 30 - i * 5;
                Grain(lx, ry - 2, -1);
                Grain(lx, ry + 2, -1);
            }
            // Center golden knot diamond
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (Math.Abs(dx) + Math.Abs(dy) <= 2)
                        Put(36 + dx, 12 + dy, Math.Abs(dx) + Math.Abs(dy) <= 1 ? hi : gold);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Art03_WheatCrest",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildIconTexture(Art03Icon id)
        {
            Color32 GoldPal(char c)
            {
                switch (c)
                {
                    case 'H': return Hex(0xFFF0AE);
                    case 'G': return Hex(0xE4B34C);
                    case 'B': return Hex(0x9A6F28);
                    case 'S': return Hex(0x06161B, 185);
                    case 'W': return Hex(0xF7F0DC);
                    case 'C': return Hex(0x63C6D4);
                    case 'T': return Hex(0x3E8A8C);
                    case 'R': return Hex(0xE0684B);
                    case 'K': return Hex(0xC9966E);
                    case 'D': return Hex(0x6E472B);
                    case 'M': return Hex(0xA8B5BC);
                    case 'E': return Hex(0x74C860);
                    default: return new Color32(0, 0, 0, 0);
                }
            }

            switch (id)
            {
                case Art03Icon.Sun:
                case Art03Icon.Clear:
                    return BuildFromAscii("Ico_Sun", new[]
                    {
                        ".......GG.......",
                        ".......HH.......",
                        "..G....HH....G..",
                        "...G..GGGG..G...",
                        ".....GHHHHG.....",
                        "....GHHHHHHG....",
                        "...GHHHHHHHHG...",
                        "GG.GHHHHHHHHG.GG",
                        "GG.GHHHHHHHHG.GG",
                        "...GHHHHHHHHG...",
                        "....GHHHHHHG....",
                        ".....GHHHHG.....",
                        "...G..GGGG..G...",
                        "..G....BB....G..",
                        ".......BB.......",
                        "................"
                    }, GoldPal);

                case Art03Icon.Dawn:
                    return BuildFromAscii("Ico_Dawn", new[]
                    {
                        "................",
                        ".......GG.......",
                        "...G...HH...G...",
                        "....G..HH..G....",
                        "................",
                        "..G...GGGG...G..",
                        ".....GHHHHG.....",
                        "....GHHHHHHG....",
                        "....GHHHHHHG....",
                        "...BGHHHHHHGB...",
                        ".GGGGHHHHHHGGGG.",
                        "..BBBBBBBBBBBB..",
                        "....GGGGGGGG....",
                        "......BBBB......",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Moon:
                    return BuildFromAscii("Ico_Moon", new[]
                    {
                        "................",
                        "......GGGG......",
                        "....GGHHHHG.....",
                        "...GHHHHG.......",
                        "..GHHHHG........",
                        "..GHHHG....H....",
                        "..GHHHG.........",
                        "..GHHHG.........",
                        "..GHHHG.........",
                        "..GHHHHG........",
                        "...GHHHHG..G....",
                        "....GGHHHHHG....",
                        "......GGGGG.....",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Rain:
                    return BuildFromAscii("Ico_Rain", new[]
                    {
                        "................",
                        ".....WWWWW......",
                        "...WWMMMMMWW....",
                        "..WMMMMMMMMMW...",
                        "..MMMMMMMMMMM...",
                        "...MMMMMMMMM....",
                        "................",
                        "....C...C...C...",
                        "...C...C...C....",
                        "...C...C...C....",
                        ".....C...C......",
                        "....C...C...C...",
                        "....C...C..C....",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Snow:
                    return BuildFromAscii("Ico_Snow", new[]
                    {
                        ".......W........",
                        ".....W.W.W......",
                        "......WWW.......",
                        "..W....W....W...",
                        "...W...W...W....",
                        ".W..W..W..W..W..",
                        "..WWWWWWWWWWW...",
                        "......WWW.......",
                        "..WWWWWWWWWWW...",
                        ".W..W..W..W..W..",
                        "...W...W...W....",
                        "..W....W....W...",
                        "......WWW.......",
                        ".....W.W.W......",
                        ".......W........",
                        "................"
                    }, GoldPal);

                case Art03Icon.Fog:
                    return BuildFromAscii("Ico_Fog", new[]
                    {
                        "................",
                        "................",
                        "...WWWWWWWWWW...",
                        "................",
                        ".MMMMMMMMMMMMM..",
                        "................",
                        "..WWWWWWWWWWWW..",
                        "................",
                        ".MMMMMMMMMMMM...",
                        "................",
                        "...WWWWWWWWW....",
                        "................",
                        "....MMMMMMM.....",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Storm:
                    return BuildFromAscii("Ico_Storm", new[]
                    {
                        ".....MMMMM......",
                        "...MMMMMMMMM....",
                        "..MMMMMMMMMMM...",
                        "..MMMMMMMMMMM...",
                        "....MMMMMMM.....",
                        ".......HHH......",
                        "......HHH.......",
                        ".....HHHHH......",
                        "........HH......",
                        ".......HH.......",
                        "......HH........",
                        ".....GG.........",
                        "....G...........",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.People:
                case Art03Icon.Roster:
                    return BuildFromAscii("Ico_People", new[]
                    {
                        "................",
                        "...DDD....DDD...",
                        "..DKKKD..DKKKD..",
                        "..KKKKK..KKKKK..",
                        "..KSKSK..KSKSK..",
                        "...KKK....KKK...",
                        "................",
                        "..TTTTT..GGGGG..",
                        ".TTTTTTTGGGGGGG.",
                        ".TTTTTTTGGGGGGG.",
                        ".TTWWWTTGGWWWGG.",
                        ".TTTTTTTGGGGGGG.",
                        "..TTTTT..GGGGG..",
                        "..BB.BB..BB.BB..",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Food:
                case Art03Icon.Grain:
                    return BuildFromAscii("Ico_Food", new[]
                    {
                        "...........HH...",
                        "..........HHH...",
                        "........GGHH....",
                        ".......GHHHG....",
                        "......GGHHG.....",
                        ".....GHHHG......",
                        "....GGHHG.......",
                        "...GHHHG........",
                        "...GGGG.........",
                        "....DDDD........",
                        "...GDDD.........",
                        "..GG.D..........",
                        ".GG.............",
                        "B...............",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Wood:
                    return BuildFromAscii("Ico_Wood", new[]
                    {
                        "................",
                        "................",
                        "....DDDDDDDD....",
                        "...DGGGGGGDHD...",
                        "...DDDDDDDDHD...",
                        "..DDDDDDDDDD....",
                        ".DGGGGGGDHDHD...",
                        ".DDDDDDDDHDHD...",
                        ".DGGGGGGDHDDD...",
                        ".DDDDDDDDDHD....",
                        "..DDDDDDDDD.....",
                        "...BBBBBBB......",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Stone:
                    return BuildFromAscii("Ico_Stone", new[]
                    {
                        "................",
                        "................",
                        ".....WWWWWW.....",
                        "...WWMMMMMMW....",
                        "..WMMMMMMMMMM...",
                        "..MMMTTTTMMMM...",
                        ".WMMMMMMMMMMMM..",
                        ".MMMMMMWWMMMMM..",
                        ".MMMMMMMMMMMMM..",
                        "..MMMMMMMMMMM...",
                        "..TTTTTTTTTTT...",
                        "...TTTTTTTTT....",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Pause:
                    return BuildFromAscii("Ico_Pause", new[]
                    {
                        "................",
                        "................",
                        "...HHH....HHH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...HGH....HGH...",
                        "...GBG....GBG...",
                        "...BBB....BBB...",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Play:
                    return BuildFromAscii("Ico_Play", new[]
                    {
                        "................",
                        "................",
                        "....HH..........",
                        "....HHHH........",
                        "....HGGHHH......",
                        "....HGGGGHHH....",
                        "....HGGGGGGHH...",
                        "....HGGGGGGGH...",
                        "....HGGGGGGHH...",
                        "....HGGGGHHH....",
                        "....HGGHHH......",
                        "....BBBB........",
                        "....BB..........",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.FastForward:
                    return BuildFromAscii("Ico_FF", new[]
                    {
                        "................",
                        "................",
                        "..HH.....HH.....",
                        "..HHH....HHH....",
                        "..HGGH...HGGH...",
                        "..HGGGH..HGGGH..",
                        "..HGGGGH.HGGGGH.",
                        "..HGGGGH.HGGGGH.",
                        "..HGGGH..HGGGH..",
                        "..HGGH...HGGH...",
                        "..BBB....BBB....",
                        "..BB.....BB.....",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Home:
                case Art03Icon.HouseJump:
                    return BuildFromAscii("Ico_Home", new[]
                    {
                        ".......HH.......",
                        "......HHHH......",
                        ".....HGGGGH.....",
                        "....HGGGGGGH....",
                        "...HGGGGGGGGH...",
                        "..HGGGGGGGGGGH..",
                        ".HGGGBBBBBGGGGH.",
                        "...WWWWWWWWWW...",
                        "...WGGWWWWGGW...",
                        "...WGGWWWWGGW...",
                        "...WWWWDDWWWW...",
                        "...WWWWDDWWWW...",
                        "...WWWWDDWWWW...",
                        "..BBBBBBBBBBBB..",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Journal:
                case Art03Icon.Book:
                    return BuildFromAscii("Ico_Journal", new[]
                    {
                        "................",
                        "................",
                        ".GGGGGG..GGGGGG.",
                        ".GWWWWG..GWWWWG.",
                        ".GWBBWG..GWBBWG.",
                        ".GWWWWG..GWWWWG.",
                        ".GWBBWG..GWBBWG.",
                        ".GWWWWG..GWWWWG.",
                        ".GWBBWG..GWBBWG.",
                        ".GWWWWGGGGWWWWG.",
                        ".GGGGGGGGGGGGGG.",
                        "..BBBBBBBBBBBB..",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Back:
                    return BuildFromAscii("Ico_Back", new[]
                    {
                        "................",
                        "................",
                        "......HH........",
                        ".....HHH........",
                        "....HGGH........",
                        "...HGGGGGGGGGG..",
                        "..HGGGGGGGGGGGH.",
                        "..HGGGGGGGGGGGH.",
                        "...HGGGGGGGGGG..",
                        "....HGGH........",
                        ".....BBB........",
                        "......BB........",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Photo:
                    return BuildFromAscii("Ico_Photo", new[]
                    {
                        "................",
                        "................",
                        ".....GGGGGG.....",
                        "..GGGGGGGGGGGG..",
                        ".GWWWWWWWWWWWWG.",
                        ".GW...GGGG...WG.",
                        ".GW..GCCCCG..WG.",
                        ".GW..GCWWCG..WG.",
                        ".GW..GCCCCG..WG.",
                        ".GW...GGGG...WG.",
                        ".GWWWWWWWWWWWWG.",
                        "..BBBBBBBBBBBB..",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Menu:
                    return BuildFromAscii("Ico_Menu", new[]
                    {
                        "................",
                        "................",
                        "..HHHHHHHHHHHH..",
                        "..GGGGGGGGGGGG..",
                        "................",
                        "................",
                        "..HHHHHHHHHHHH..",
                        "..GGGGGGGGGGGG..",
                        "................",
                        "................",
                        "..HHHHHHHHHHHH..",
                        "..GGGGGGGGGGGG..",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Compass:
                    return BuildFromAscii("Ico_Compass", new[]
                    {
                        ".......HH.......",
                        ".....GGHHGG.....",
                        "....G..HH..G....",
                        "...G...HH...G...",
                        "..G....HH....G..",
                        "..G...HHHH...G..",
                        ".G...HHGGHH...G.",
                        "HHHHHHHBBHHHHHHH",
                        ".G...HHGGHH...G.",
                        "..G...HHHH...G..",
                        "..G....GG....G..",
                        "...G...GG...G...",
                        "....G..GG..G....",
                        ".....GGBBGG.....",
                        ".......BB.......",
                        "................"
                    }, GoldPal);

                case Art03Icon.Eye:
                    return BuildFromAscii("Ico_Eye", new[]
                    {
                        "................",
                        "................",
                        "................",
                        ".....GGGGGG.....",
                        "...GGWWWWWWGG...",
                        "..GWWCCCCCCWWG..",
                        ".GWWCCWWWWCCWWG.",
                        ".GWWCCWSSWCCWWG.",
                        ".GWWCCWWWWCCWWG.",
                        "..GWWCCCCCCWWG..",
                        "...GGWWWWWWGG...",
                        ".....BBBBBB.....",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Heart:
                    return BuildFromAscii("Ico_Heart", new[]
                    {
                        "................",
                        "................",
                        "...GGG....GGG...",
                        "..GHHHG..GHHHG..",
                        ".GHHHHHGGHHHHHG.",
                        ".GHHHHHHHHHHHHG.",
                        ".GHHHHHHHHHHHHG.",
                        "..GHHHHHHHHHHG..",
                        "...GHHHHHHHHG...",
                        "....GHHHHHHG....",
                        ".....GHHHHG.....",
                        "......GHHG......",
                        ".......BB.......",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Bolt:
                    return BuildFromAscii("Ico_Bolt", new[]
                    {
                        "........HH......",
                        ".......HHH......",
                        "......HGGH......",
                        ".....HGGH.......",
                        "....HGGH........",
                        "...HGGGGHHHH....",
                        "...GGGGGGHH.....",
                        "........HGH.....",
                        ".......HGH......",
                        "......HGH.......",
                        ".....HGH........",
                        "....HGH.........",
                        "...BGB..........",
                        "...BB...........",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Smile:
                    return BuildFromAscii("Ico_Smile", new[]
                    {
                        "................",
                        ".....GGGGGG.....",
                        "...GGHHHHHHGG...",
                        "..GHHHHHHHHHHG..",
                        "..GHHSSHHSSHHG..",
                        ".GHHHSSHHSSHHHG.",
                        ".GHHHHHHHHHHHHG.",
                        ".GHHHHHHHHHHHHG.",
                        ".GHHSHHHHHHSHHG.",
                        "..GHHSSSSSSHHG..",
                        "..GHHHHHHHHHHG..",
                        "...GGHHHHHHGG...",
                        ".....BBBBBB.....",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Drop:
                    return BuildFromAscii("Ico_Drop", new[]
                    {
                        "................",
                        ".......CC.......",
                        "......CCCC......",
                        ".....CCWWCC.....",
                        "....CCWWCCCC....",
                        "...CCWWCCCCCC...",
                        "...CCWCCCCCCC...",
                        "..CCCCCCCCCCCC..",
                        "..CCCCCCCCCCCC..",
                        "..CCCCCCCCCCCC..",
                        "...CCCCCCCCCC...",
                        "....CCCCCCCC....",
                        ".....TTTTTT.....",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Tool:
                    return BuildFromAscii("Ico_Tool", new[]
                    {
                        "................",
                        "........WWWW....",
                        ".......WMMMMW...",
                        "......WMMMMMM...",
                        "......WMMMMM....",
                        ".......DDDD.....",
                        "......DDD.......",
                        ".....DDD........",
                        "....DDD.........",
                        "...DDD..........",
                        "..DDD...........",
                        ".DDD............",
                        ".DD.............",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Rest:
                    return BuildFromAscii("Ico_Rest", new[]
                    {
                        ".......RR.......",
                        "......RRRR......",
                        ".....RRHHRR.....",
                        "....RRHHHHRR....",
                        "....RHHHHHHR....",
                        "...RRHHHHHHRR...",
                        "...RHHGGGGHHR...",
                        "....RGGGGGG.....",
                        ".....GGGGGG.....",
                        "..DDDDDDDDDDDD..",
                        ".DDD........DDD.",
                        "..BBBBBBBBBBBB..",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Chat:
                    return BuildFromAscii("Ico_Chat", new[]
                    {
                        "................",
                        "................",
                        "..GGGGGGGGGGGG..",
                        ".GWWWWWWWWWWWWG.",
                        ".GWWBBBBBBBBWWG.",
                        ".GWWWWWWWWWWWWG.",
                        ".GWWBBBBBBWWWWG.",
                        ".GWWWWWWWWWWWWG.",
                        "..GGGGGGGGGGGG..",
                        "....GGG.........",
                        "...GG...........",
                        "..G.............",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Crown:
                    return BuildFromAscii("Ico_Crown", new[]
                    {
                        "................",
                        ".......HH.......",
                        "......HHHH......",
                        ".HH...HGGH...HH.",
                        ".HGH..HGGH..HGH.",
                        ".HGGH.HGGH.HGGH.",
                        ".HGGGHGGGGHGGGH.",
                        ".HGGGGGGGGGGGGH.",
                        ".HGRGGRGGRGGRGH.",
                        ".HGGGGGGGGGGGGH.",
                        ".GGGGGGGGGGGGGG.",
                        "..BBBBBBBBBBBB..",
                        "..HHHHHHHHHHHH..",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Shield:
                    return BuildFromAscii("Ico_Shield", new[]
                    {
                        "................",
                        "..HHHHHHHHHHHH..",
                        ".HGGGGGGGGGGGGH.",
                        ".HGTTTTTTTTTTGH.",
                        ".HGT..GHHG..TGH.",
                        ".HGT.GHHHHG.TGH.",
                        ".HGTGGGGGGGGTGH.",
                        ".HGTTTTTTTTTTGH.",
                        "..HGTTCCCCTTGH..",
                        "..HGTCCCCCCTGH..",
                        "...HGTTTTTTGH...",
                        "....HGGTTGGH....",
                        ".....HGGGGH.....",
                        "......BBBB......",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Fire:
                    return BuildFromAscii("Ico_Fire", new[]
                    {
                        "........R.......",
                        ".......RR.......",
                        "......RRR.......",
                        ".....RRRRR......",
                        "....RRRHRRR.....",
                        "...RRRHHRRRR....",
                        "...RRHHHHRRR....",
                        "..RRRHHHHHRRR...",
                        "..RRHHHHHHRRR...",
                        "..RRHGGGGHHRR...",
                        "...RGGGGGGGR....",
                        "...RGGGGGGGR....",
                        "....GGGGGGG.....",
                        ".....BBBBB......",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Tree:
                    return BuildFromAscii("Ico_Tree", new[]
                    {
                        ".......EE.......",
                        "......EEEE......",
                        ".....EEEEEE.....",
                        "....EEEEEEEE....",
                        ".....EETTEE.....",
                        "...EEEEEEEEEE...",
                        "..EEEEEEEEEEEE..",
                        "....EEETTEEE....",
                        "..EEEEEEEEEEEE..",
                        ".EEEEEEEEEEEEEE.",
                        "...TTTTTTTTTT...",
                        "......DDDD......",
                        "......DDDD......",
                        ".....DDDDDD.....",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Raise:
                    return BuildFromAscii("Ico_Raise", new[]
                    {
                        ".......HH.......",
                        "......HHHH......",
                        ".....HGGGGH.....",
                        "....HGGGGGGH....",
                        "...HGGHHHHGGH...",
                        "......HGGH......",
                        "......HGGH......",
                        "......HGGH......",
                        ".....GGGGGG.....",
                        "....GGGGGGGG....",
                        "...DDDDDDDDDD...",
                        "..DDDDDDDDDDDD..",
                        ".BBBBBBBBBBBBBB.",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Lower:
                    return BuildFromAscii("Ico_Lower", new[]
                    {
                        "................",
                        "......HGGH......",
                        "......HGGH......",
                        "......HGGH......",
                        "...HGGHHHHGGH...",
                        "....HGGGGGGH....",
                        ".....HGGGGH.....",
                        "......HHHH......",
                        ".......HH.......",
                        ".DDDD......DDDD.",
                        ".DDDDD....DDDDD.",
                        ".DDDDDDDDDDDDDD.",
                        "..BBBBBBBBBBBB..",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Heal:
                    return BuildFromAscii("Ico_Heal", new[]
                    {
                        "................",
                        ".....EEEEEE.....",
                        ".....EHHHHE.....",
                        ".....EHHHHE.....",
                        ".....EHHHHE.....",
                        ".EEEEEHHHHEEEEE.",
                        ".EHHHHHHHHHHHHE.",
                        ".EHHHHHHHHHHHHE.",
                        ".EHHHHHHHHHHHHE.",
                        ".EEEEEHHHHEEEEE.",
                        ".....EHHHHE.....",
                        ".....EHHHHE.....",
                        ".....EEEEEE.....",
                        "......TTTT......",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Road:
                    return BuildFromAscii("Ico_Road", new[]
                    {
                        "................",
                        ".....GGGGGG.....",
                        "....GDDDDDDG....",
                        "....GDDWWDDG....",
                        "...GDDDDDDDDG...",
                        "...GDDWWWWDDG...",
                        "..GDDDDDDDDDDG..",
                        "..GDDDDWWDDDDG..",
                        ".GDDDDDDDDDDDDG.",
                        ".GDDDDWWWWDDDDG.",
                        ".GDDDDDDDDDDDDG.",
                        ".BBBBBBBBBBBBBB.",
                        "................",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Scroll:
                    return BuildFromAscii("Ico_Scroll", new[]
                    {
                        "................",
                        "...GGGGGGGGGG...",
                        "..GWWWWWWWWWWG..",
                        "..GWWWWWWWWWWG..",
                        "...GWWWWWWWWG...",
                        "...GWBBBBBBWG...",
                        "...GWWWWWWWWG...",
                        "...GWBBBBBBWG...",
                        "...GWWWWWWWWG...",
                        "...GWBBBBBBWG...",
                        "...GWWWWWWWWG...",
                        "..GWWWWWWWWWWG..",
                        "..GGGGGGGGGGGG..",
                        "...BBBBBBBBBB...",
                        "................",
                        "................"
                    }, GoldPal);

                case Art03Icon.Map:
                    return BuildFromAscii("Ico_Map", new[]
                    {
                        "................",
                        ".GGGG.GGGG.GGGG.",
                        ".GEEG.GCCG.GEEG.",
                        ".GEEG.GCCG.GEEG.",
                        ".GEEEGCCCCGEEEG.",
                        ".GEEG.GCCG.GEEG.",
                        ".GDDG.GCCG.GEEG.",
                        ".GDDG.GCCG.GDDG.",
                        ".GEEG.GCCG.GDDG.",
                        ".GEEG.GCCG.GEEG.",
                        ".GEEG.GHHG.GEEG.",
                        ".GGGG.GGGG.GGGG.",
                        "..BBB..BBB..BB..",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);

                default: // Close
                    return BuildFromAscii("Ico_Close", new[]
                    {
                        "................",
                        "................",
                        "...HH......HH...",
                        "..HGGH....HGGH..",
                        "...HGGH..HGGH...",
                        "....HGGHHGGH....",
                        ".....HGGGGH.....",
                        "......HGGH......",
                        ".....HGGGGH.....",
                        "....HGGHHGGH....",
                        "...HGGH..HGGH...",
                        "..HGGH....HGGH..",
                        "...BB......BB...",
                        "................",
                        "................",
                        "................"
                    }, GoldPal);
            }
        }

        static Texture2D BuildHeraldryShieldTexture()
        {
            const int w = 96, h = 112;
            var px = new Color32[w * h];
            Color32 tealTop = Hex(0x16414C), tealBot = Hex(0x0B242B), water = Hex(0x2D8894);
            Color32 gold = Hex(0xDFAC46), hi = Hex(0xFFF0AA), bronze = Hex(0x8C6422);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0=top, 1=bottom
                float halfW = ny < 0.56f
                    ? 42f
                    : 42f * Mathf.Cos(((ny - 0.56f) / 0.44f) * Mathf.PI * 0.5f);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                    if (dx > halfW || y < 6 || y > h - 6) continue;
                    bool outerRim = dx > halfW - 3.5f || y < 10 || ny > 0.94f;
                    bool innerRim = !outerRim && (dx > halfW - 5.5f || y < 12);
                    Color32 col;
                    if (outerRim) col = (y < 24 || dx < 14f) ? hi : gold;
                    else if (innerRim) col = bronze;
                    else
                    {
                        col = Color32.Lerp(tealTop, tealBot, ny);
                        // Wavy turquoise river chevron at bottom third
                        float wave = Mathf.Sin(x * 0.22f) * 2.5f;
                        if (Mathf.Abs(y - (74f + wave)) < 4.5f) col = water;
                        else if (Mathf.Abs(y - (84f + wave)) < 2.2f) col = new Color32(104, 198, 206, 255);
                    }
                    px[(h - 1 - y) * w + x] = col;
                }
            }

            // Stamp stepped golden sunrise emblem onto upper shield center
            int ox = (w - 48) / 2;
            int oy = 24;
            for (int gy = 0; gy < 28; gy++)
            {
                string row = Art03Branding.EmblemGrid[gy];
                for (int gx = 0; gx < 48; gx++)
                {
                    char c = row[gx];
                    if (c == '.') continue;
                    int x = ox + gx, y = oy + gy;
                    if (x >= 0 && x < w && y >= 0 && y < h)
                        px[(h - 1 - y) * w + x] = Art03Branding.EmblemColor(c);
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Art03_HeraldryPreview",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildTownMapPreviewTexture()
        {
            const int w = 240, h = 96;
            var px = new Color32[w * h];
            Color32 grassA = Hex(0x284A42), grassB = Hex(0x335A4A), hill = Hex(0x1D3938), ridge = Hex(0x26484A);
            Color32 river = Hex(0x2F8E9B), riverDeep = Hex(0x226F7E), riverEdge = Hex(0x63BCB8), road = Hex(0xA18966);
            Color32 fieldA = Hex(0xD4A13B), fieldB = Hex(0xB68329), roofTile = Hex(0xC8643E), roofCopper = Hex(0x528C7F);
            Color32 roofThatch = Hex(0xDEB048), brass = Hex(0xF2CA69), treeDark = Hex(0x18342A), treeLight = Hex(0x2E583B);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float rx = 162f + Mathf.Sin(y * 0.072f) * 20f + (y - 48f) * 0.18f;
                    float rd = Mathf.Abs(x - rx);
                    Color32 col;
                    if (rd < 6.5f) col = riverDeep;
                    else if (rd < 11.0f) col = river;
                    else if (rd < 13.0f) col = riverEdge;
                    else if (y < 14 + Mathf.Sin(x * 0.055f) * 5f) col = ridge;
                    else if (y < 24 + Mathf.Sin(x * 0.06f + 1f) * 6f) col = hill;
                    else col = ((x / 8 + y / 8) % 2 == 0) ? grassA : grassB;

                    // Main village crossroads + bridge lane
                    if (Mathf.Abs(y - 50) <= 2 && x > 32 && x < 208) col = road;
                    if (Mathf.Abs(x - 94) <= 2 && y > 22 && y < 82) col = road;
                    // Terraced golden wheat fields southwest
                    if (x >= 20 && x <= 74 && y >= 58 && y <= 84)
                        col = (x % 5 == 0) ? grassA : ((x / 5) % 2 == 0 ? fieldA : fieldB);

                    px[(h - 1 - y) * w + x] = col;
                }
            }

            void StampBox(int cx, int cy, int bw, int bh, Color32 c)
            {
                for (int dy = -bh / 2; dy <= bh / 2; dy++)
                    for (int dx = -bw / 2; dx <= bw / 2; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (x >= 0 && x < w && y >= 0 && y < h)
                            px[(h - 1 - y) * w + x] = c;
                    }
            }

            // Voxel tree groves on valley perimeter
            int[,] trees = { {24,32}, {34,26}, {46,30}, {132,26}, {198,28}, {212,38}, {204,72}, {192,78}, {116,80} };
            for (int i = 0; i < trees.GetLength(0); i++)
            {
                StampBox(trees[i, 0], trees[i, 1], 7, 7, treeDark);
                StampBox(trees[i, 0], trees[i, 1] - 1, 5, 5, treeLight);
            }

            // Community Hall (copper roof + gold finial), Watermill at riverbank, Bridge, Cottages, Hearth
            StampBox(94, 34, 18, 11, roofCopper);
            StampBox(94, 34, 4, 4, brass);
            StampBox(146, 44, 14, 10, roofCopper); // Watermill
            StampBox(154, 46, 4, 8, Hex(0x6E472B)); // Mill wheel
            StampBox(166, 50, 18, 5, brass);       // Arched bridge
            StampBox(54, 38, 12, 8, roofTile);
            StampBox(70, 28, 11, 8, roofThatch);
            StampBox(118, 32, 12, 8, roofTile);
            StampBox(114, 66, 12, 8, roofTile);
            StampBox(94, 50, 5, 5, Hex(0xFF9E30)); // Hearth

            // Crisp brass compass rose top-right
            StampBox(220, 16, 1, 15, brass);
            StampBox(220, 16, 15, 1, brass);
            StampBox(220, 16, 5, 5, Hex(0x9A6F28));
            StampBox(220, 16, 3, 3, Hex(0xFFF0AE));

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Art03_TownMapPreview",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static void Dispose()
        {
            if (panelGrad) { UnityEngine.Object.Destroy(panelGrad); panelGrad = null; }
            if (barGrad) { UnityEngine.Object.Destroy(barGrad); barGrad = null; }
            if (wheatCrest) { UnityEngine.Object.Destroy(wheatCrest); wheatCrest = null; }
            if (heraldryPreviewTex) { UnityEngine.Object.Destroy(heraldryPreviewTex); heraldryPreviewTex = null; }
            if (townMapPreviewTex) { UnityEngine.Object.Destroy(townMapPreviewTex); townMapPreviewTex = null; }
            if (previewFont) { UnityEngine.Object.Destroy(previewFont); previewFont = null; }
            previewTitleStyle = previewBodyStyle = previewBadgeStyle = null;
            foreach (var kv in icons)
                if (kv.Value) UnityEngine.Object.Destroy(kv.Value);
            icons.Clear();
        }
    }
}
