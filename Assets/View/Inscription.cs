using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Genesis
{
    // An optional in-camera caption for the field photographer (F9 + C), independent of IMGUI panels.
    // Works identically in both live window and -genesisOffscreen RenderTexture captures.
    // Stays strictly inside Observer.OverUI hit zone: x < 470, y_from_bottom < 195.
    public sealed partial class GenesisGame
    {
        bool inscription;
        Mesh plaque;
        Material lettering;
        int plateId, plateMinute, plateWidth, plateHeight, plateScaleKey;
        string plateName = "", plateState = "";
        readonly List<Vector3> corners = new List<Vector3>(), glyphs = new List<Vector3>();
        readonly List<Color32> inks = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        void CaptionFrame()
        {
            if (!photo || !inscription || selected <= 0) return;
            var p = W.Citizen(selected);
            if (p == null) return;
            if (!plaque)
            {
                plaque = new Mesh { name = "Field notes" };
                lettering = new Material(Resources.Load<Shader>("Presentation/Inscription"));
                Font.textureRebuilt += InvalidateText;
            }
            int sk = Mathf.RoundToInt(Scale * 100f);
            string curState = p.dead ? ru["lost"] : (p.goal == ActionKind.Deliver && p.path.Count == 0 ? ru["unload"] : Caption(p.goal));
            if (plateId != p.id || plateMinute != W.minute || plateWidth != FrameWidth || plateHeight != FrameHeight ||
                plateScaleKey != sk || plateName != p.Name || plateState != curState)
                Letter(p);
            var camera = view.eye;
            Graphics.DrawMesh(plaque, camera.transform.position + camera.transform.forward, Quaternion.identity,
                lettering, 0, camera, 0, null, ShadowCastingMode.Off, false);
        }

        void InvalidateText(Font changed) { if (changed == face) plateId = 0; }

        void Letter(Person p)
        {
            corners.Clear();
            glyphs.Clear();
            inks.Clear();
            triangles.Clear();
            plateWidth = FrameWidth;
            plateHeight = FrameHeight;
            float k = Scale;
            plateScaleKey = Mathf.RoundToInt(k * 100f);

            void Vertex(float x, float y, Color tint, Vector3 uv)
            {
                corners.Add(new Vector3(x * k / plateWidth, y * k / plateHeight, 0));
                glyphs.Add(uv);
                inks.Add(tint);
                int n = corners.Count;
                if (n % 4 != 0) return;
                triangles.Add(n - 4); triangles.Add(n - 3); triangles.Add(n - 2);
                triangles.Add(n - 4); triangles.Add(n - 2); triangles.Add(n - 1);
            }

            void Box(float x, float y, float w, float h, Color tint)
            {
                Vertex(x, y, tint, default);
                Vertex(x, y + h, tint, default);
                Vertex(x + w, y + h, tint, default);
                Vertex(x + w, y, tint, default);
            }

            void GradientBox(float x, float y, float w, float h, Color bottom, Color top)
            {
                Vertex(x, y, bottom, default);
                Vertex(x, y + h, top, default);
                Vertex(x + w, y + h, top, default);
                Vertex(x + w, y, bottom, default);
            }

            void Frame(float x, float y, float w, float h, float t, Color c)
            {
                Box(x, y, w, t, c);
                Box(x, y + h - t, w, t, c);
                Box(x, y, t, h, c);
                Box(x + w - t, y, t, h, c);
            }

            // Strictly within x < 470, y_from_bottom < 195 (24..464, 24..190)
            const float px = 24f, py = 24f, pw = 440f, ph = 166f;
            // Soft dark drop shadow
            Box(px + 3f, py - 3f, pw, ph, new Color(0.01f, 0.04f, 0.05f, 0.48f));
            // Deep blue-teal enameled background with vertical depth gradient
            GradientBox(px, py, pw, ph, Art03Chrome.PanelBot, Art03Chrome.PanelTop);
            // Outer brass border + inner antique hairline + stepped voxel corner brackets
            Frame(px, py, pw, ph, 1.8f, Art03Chrome.Brass);
            Frame(px + 4.5f, py + 4.5f, pw - 9f, ph - 9f, 1.0f, Art03Chrome.BrassHair);

            Color hi = Art03Chrome.BrassBright;
            const float cs = 7f;
            // Corner L-brackets (bottom-left, bottom-right, top-left, top-right)
            Box(px, py, cs, 2f, hi); Box(px, py, 2f, cs, hi);
            Box(px + pw - cs, py, cs, 2f, hi); Box(px + pw - 2f, py, 2f, cs, hi);
            Box(px, py + ph - 2f, cs, 2f, hi); Box(px, py + ph - cs, 2f, cs, hi);
            Box(px + pw - cs, py + ph - 2f, cs, 2f, hi); Box(px + pw - 2f, py + ph - cs, 2f, cs, hi);

            // Stepped golden voxel Sunrise Emblem rendered directly into the plaque mesh!
            float vox = 1.05f;
            float embX = px + 14f;
            float embTopY = py + ph - 12f;
            for (int gy = 0; gy < Art03Branding.EmblemGrid.Length; gy++)
            {
                string row = Art03Branding.EmblemGrid[gy];
                float wy = embTopY - (gy + 1) * vox;
                for (int gx = 0; gx < row.Length; gx++)
                {
                    char c = row[gx];
                    if (c == '.') continue;
                    Color32 col = Art03Branding.EmblemColor(c);
                    Box(embX + gx * vox, wy, vox + 0.05f, vox + 0.05f, col);
                }
            }

            // Ornamental brass divider separating header crest from citizen details
            float divY = py + 114f;
            Box(px + 14f, divY, pw - 28f, 1f, new Color(Art03Chrome.Brass.r, Art03Chrome.Brass.g, Art03Chrome.Brass.b, 0.62f));
            Box(px + pw * 0.5f - 2.5f, divY - 1f, 5f, 3f, hi);

            int age = frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day);
            string state = p.dead ? ru["lost"] : (p.goal == ActionKind.Deliver && p.path.Count == 0 ? ru["unload"] : Caption(p.goal));
            string clockStr = $"{W.Hour:00}:{W.minute % 60:00}";

            var lines = new[]
            {
                $"{ru["brand"]}   •   {W.name}",
                $"{ru["S" + frame.season]}   •   {Date(W.Day)}   •   {clockStr}",
                p.Name,
                $"{Caption(p.job)}   •   {FormatAge(age)}   •   {Caption(p.trait)}   •   #{p.id}",
                state
            };
            int[] sizes = { 13, 13, 21, 14, 16 };
            float[] startX = { px + 74f, px + 74f, px + 18f, px + 18f, px + 18f };
            float[] maxWidths = { pw - 90f, pw - 90f, pw - 36f, pw - 36f, pw - 36f };
            float[] baselines = { py + 142f, py + 123f, py + 84f, py + 58f, py + 31f };
            Color[] colors = { Art03Chrome.BrassBright, Art03Chrome.Sage, Art03Chrome.Cream, Art03Chrome.Sage, Art03Chrome.BrassBright };

            for (int i = 0; i < lines.Length; i++)
            {
                sizes[i] = Mathf.Max(10, Mathf.RoundToInt(sizes[i] * k));
                face.RequestCharactersInTexture(lines[i], sizes[i]);
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                float length = 0f;
                for (int c = 0; c < line.Length; c++)
                    if (face.GetCharacterInfo(line[c], out var glyph, sizes[i]))
                        length += glyph.advance;

                float scale = Mathf.Min(1f / k, maxWidths[i] / Mathf.Max(1f, length));
                float x = startX[i], y = baselines[i];

                for (int c = 0; c < line.Length; c++)
                {
                    if (!face.GetCharacterInfo(line[c], out var g, sizes[i])) continue;
                    void Point(int dx, int dy, Vector2 uv) =>
                        Vertex(x + dx * scale, y + dy * scale, colors[i], new Vector3(uv.x, uv.y, 1));
                    Point(g.minX, g.minY, g.uvBottomLeft);
                    Point(g.minX, g.maxY, g.uvTopLeft);
                    Point(g.maxX, g.maxY, g.uvTopRight);
                    Point(g.maxX, g.minY, g.uvBottomRight);
                    x += g.advance * scale;
                }
            }

            plaque.Clear();
            plaque.SetVertices(corners);
            plaque.SetColors(inks);
            plaque.SetUVs(0, glyphs);
            plaque.SetTriangles(triangles, 0);
            plaque.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            lettering.mainTexture = face.material.mainTexture;
            plateId = p.id;
            plateMinute = W.minute;
            plateName = p.Name;
            plateState = state;
        }
    }
}
