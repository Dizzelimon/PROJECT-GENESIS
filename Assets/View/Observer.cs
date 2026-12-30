using UnityEngine;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool hidden, photo, beforePhoto;
        Cell? destination;
        Lens mark;
        void ResetObserver()
        {
            hidden = photo = inscription = false;
            plateId = 0;
            destination = null;
            mark = null;
            scroll = Vector2.zero;
        }
        void ToggleOverlay(bool freeze = false)
        {
            if (photo) paused = beforePhoto;
            hidden = freeze && !photo || !hidden;
            photo = hidden && freeze;
            inscription = false;
            if (photo)
            {
                beforePhoto = paused;
                paused = true;
            }
        }
        void Remember()
        {
            var c = W.camera;
            mark = new Lens { x = c.x, z = c.z, zoom = c.zoom, yaw = c.yaw, pitch = c.pitch };
        }
        void ReturnToMark()
        {
            if (mark == null) return;
            var back = mark;
            Remember();
            destination = null;
            var c = W.camera;
            c.follow = 0;
            c.x = back.x;
            c.z = back.z;
            c.zoom = back.zoom;
            c.yaw = back.yaw;
            c.pitch = back.pitch;
        }
        void Travel(float dt)
        {
            var c = W.camera;
            if (c.follow != 0)
            {
                var who = W.Citizen(c.follow);
                if (who == null || who.dead) c.follow = 0;
                else destination = who.at;
            }
            if (!destination.HasValue) return;
            double dx = destination.Value.x + .5 - c.x, dz = destination.Value.z + .5 - c.z;
            // Do not request intermediate chunks on an inter-region jump.
            double dist = dx * dx + dz * dz;
            double f = dist > 180 * 180 || dist < .0001 ? 1 : 1 - System.Math.Exp(-dt * (c.follow > 0 ? 13 : 7));
            c.x += dx * f;
            c.z += dz * f;
            if (f >= 1) destination = null;
        }
        Rect MapArea => new Rect(16, Screen.height / Scale - 239, 162, 162);
        bool OverUI(Vector3 mouse)
        {
            if (hidden) return photo && inscription && mouse.x / Scale < 470 && mouse.y / Scale < 195;
            float x = mouse.x / Scale, y = (Screen.height - mouse.y) / Scale;
            float w = Screen.width / Scale, h = Screen.height / Scale;
            return y < 66 || y > h - 68 || MapArea.Contains(new Vector2(x, y)) ||
                (journal || roster || selected != 0) && x > w - 363 ||
                metrics && y < 143 && x < 798 ||
                Time.realtimeSinceStartup < toastUntil && Mathf.Abs(x - w / 2) < 251 && y > h - 122;
        }
        void Marker(float x, float y)
        {
            for (int i = 0; i < 4; i++)
            {
                Panel(x - 10 + i * 2, y - 22 + i * 4, 20 - i * 4, 6, Ink);
                Panel(x - 8 + i * 2, y - 21 + i * 4, 16 - i * 4, 4, Gold);
            }
        }
        void MiniMap()
        {
            var area = MapArea;
            var texture = view.Chart(radius, out var from, out int size);
            GUI.BeginGroup(area);
            float w = area.width;
            GUI.DrawTexture(new Rect(0, 0, w, w), texture);
            Vector2 Point(double x, double z) => new Vector2((float)(x - from.x) * w / size, w - (float)(z - from.z) * w / size);
            foreach (var h in W.houses)
            {
                var p = Point(h.at.x + .5, h.at.z + .5);
                Panel(p.x - 1, p.y - 1, 3, 3, Ink);
            }
            Vector2 Corner(int i)
            {
                var v = view.GroundPoint(new Vector3(i == 0 || i == 3 ? 0 : Screen.width, i < 2 ? 0 : Screen.height));
                return Point(view.origin.x + (double)v.x, view.origin.z + (double)v.z);
            }
            var prev = Corner(3);
            for (int i = 0; i < 4; i++)
            {
                var end = Corner(i);
                // Stay in the map group's local coordinates, including when GUI.matrix is scaled.
                if (Event.current.type == EventType.Repaint)
                {
                    int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(prev, end)), 1, 512);
                    for (int j = 0; j < steps; j++)
                    {
                        Vector2 q = Vector2.Lerp(prev, end, j / (float)steps);
                        if (q.x >= 0 && q.y >= 0 && q.x < w && q.y < w) Panel(q.x, q.y, 1.6f, 1.6f, Light);
                    }
                }
                prev = end;
            }
            var c = Point(W.camera.x, W.camera.z);
            Panel(c.x - 3, c.y - 3, 7, 7, Ink);
            Panel(c.x - 2, c.y - 2, 5, 5, Gold);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && new Rect(0, 0, w, w).Contains(e.mousePosition))
            {
                var cell = from.Offset(Mathf.FloorToInt(size * e.mousePosition.x / w), Mathf.FloorToInt(size * (1 - e.mousePosition.y / w)));
                if (view.grid.Contains(Atlas.Chunk(cell))) Focus(cell, W.camera.zoom);
                e.Use();
            }
            GUI.EndGroup();
        }
    }

    public sealed partial class WorldView
    {
        readonly Dictionary<Cell, int[]> swatches = new Dictionary<Cell, int[]>();
        bool mapDirty;
        Texture2D chart;
        Color32[] pixels;
        Cell corner;
        public Vector3 GroundPoint(Vector3 mouse)
        {
            var ray = eye.ScreenPointToRay(mouse);
            float d = ray.direction.y >= -.01f ? 350 : Mathf.Clamp((elevation - ray.origin.y) / ray.direction.y, 0, 350);
            return ray.GetPoint(d);
        }
        public Texture2D Chart(int radius, out Cell from, out int size)
        {
            var central = Atlas.Chunk(new Cell((int)System.Math.Floor(lens.x), (int)System.Math.Floor(lens.z)));
            from = new Cell((central.x - radius) * Atlas.Size, (central.z - radius) * Atlas.Size);
            size = (radius * 2 + 1) * Atlas.Size;
            if (!chart || chart.width != size)
            {
                if (chart) UnityEngine.Object.Destroy(chart);
                chart = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                pixels = new Color32[size * size];
                mapDirty = true;
            }
            if (!mapDirty && corner.Equals(from)) return chart;
            corner = from;
            mapDirty = false;
            System.Array.Fill(pixels, new Color32(20, 33, 37, 255));
            foreach (var pair in swatches)
            {
                int dx = pair.Key.x * Atlas.Size - from.x, dz = pair.Key.z * Atlas.Size - from.z;
                if (dx < 0 || dz < 0 || dx >= size || dz >= size) continue;
                for (int i = 0; i < pair.Value.Length; i++)
                {
                    int rgb = pair.Value[i];
                    pixels[(dz + i / Atlas.Size) * size + dx + i % Atlas.Size] =
                        new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                }
            }
            chart.SetPixels32(pixels);
            chart.Apply(false);
            return chart;
        }
    }
}
