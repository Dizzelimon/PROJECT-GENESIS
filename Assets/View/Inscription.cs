using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Genesis
{
    // An optional in-camera caption for the field photographer, independent of the control panels.
    public sealed partial class GenesisGame
    {
        bool inscription;
        Mesh plaque;
        Material lettering;
        int plateId, plateMinute, plateWidth, plateHeight;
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
            if (plateId != p.id || plateMinute != W.minute || plateWidth != FrameWidth || plateHeight != FrameHeight)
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
            Box(36, 36, 431, 156, Ink);
            Box(36, 36, 4, 156, Gold);
            Box(59, 140, 385, 1, new Color(.56f, .83f, .71f, .43f));
            var names = new[] { W.name + "   /   " + ru["S" + frame.season] + "   /   " + Date(W.Day),
                p.Name, Caption(p.job) + "     " + ru["age"] + "   " + frame.ageYears[p.id] + "     #" + p.id,
                p.dead ? ru["lost"] : Caption(p.goal) };
            int[] sizes = { 15, 23, 15, 17 };
            int[] baselines = { 159, 110, 82, 54 };
            Color[] colors = { Mint, Light, Muted, Gold };
            for (int i = 0; i < names.Length; i++)
            {
                sizes[i] = Mathf.RoundToInt(sizes[i] * k);
                face.RequestCharactersInTexture(names[i], sizes[i]);
            }
            for (int i = 0; i < names.Length; i++)
            {
                float length = 0;
                foreach (char ch in names[i])
                    if (face.GetCharacterInfo(ch, out var glyph, sizes[i])) length += glyph.advance;
                float scale = Mathf.Min(1 / k, 384 / Mathf.Max(1, length));
                float x = 59, y = baselines[i];
                foreach (char ch in names[i])
                {
                    if (!face.GetCharacterInfo(ch, out var g, sizes[i])) continue;
                    void Point(int a, int b, Vector2 uv) => Vertex(x + a * scale, y + b * scale, colors[i], new Vector3(uv.x, uv.y, 1));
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
            plaque.bounds = new Bounds(Vector3.zero, Vector3.one * 3);
            lettering.mainTexture = face.material.mainTexture;
            plateId = p.id;
            plateMinute = W.minute;
        }
    }
}
