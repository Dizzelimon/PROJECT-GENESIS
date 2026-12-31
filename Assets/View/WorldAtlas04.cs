using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool surveying, shifting;
        Vector2 startDrag, offset;
        Cell requestedCenter;
        int requestedStep;
        Survey04 sheet;
        Task<Survey04> pendingSheet;
        CancellationTokenSource surveyStop;
        Texture2D paper;
        const float MapWidth = 448f;
        static readonly Habitat[] biomes = (Habitat[])Enum.GetValues(typeof(Habitat));
        static Color32 Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        string Region(Habitat habitat) => ru["area" + habitat];

        void CloseSurvey()
        {
            surveying = shifting = false;
            sheet = null;
            pendingSheet = null;
            surveyStop?.Cancel();
            surveyStop?.Dispose();
            surveyStop = null;
            if (paper) Destroy(paper);
            paper = null;
        }

        void Survey(Cell center, int step)
        {
            shifting = false;
            offset = Vector2.zero;
            requestedStep = Mathf.Clamp(step, 1, 64);
            requestedCenter = Survey04.Clamp(center, requestedStep);
            surveying = true;
            surveyStop?.Cancel();
            surveyStop?.Dispose();
            surveyStop = new CancellationTokenSource();
            var token = surveyStop.Token;
            var terrain = sim.atlas;
            var at = requestedCenter;
            int scale = requestedStep;
            pendingSheet = Task.Run(() => new Survey04(terrain, at, scale, token), token);
        }

        void SurveyUpdate()
        {
            if (pendingSheet == null || !pendingSheet.IsCompleted) return;
            var done = pendingSheet;
            pendingSheet = null;
            if (done.IsCanceled) return;
            if (done.IsFaulted)
            {
                Debug.LogException(done.Exception);
                CloseSurvey();
                Notify("atlasFailed");
                return;
            }
            sheet = done.Result;
            if (!paper)
                paper = new Texture2D(Survey04.Side, Survey04.Side, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var ink = new Color32[sheet.pixels.Length];
            for (int i = 0; i < ink.Length; i++) ink[i] = Tint(sheet.pixels[i]);
            paper.SetPixels32(ink);
            paper.Apply(false);
        }

        void JumpTo(Cell p)
        {
            CloseSurvey();
            Select(0);
            sound041?.Relocate();
            Flight04.Jump(W, p, 42);
        }

        // Strictly inside Observer.cs OverUI zone: x in [16..178], y in [height-327..height-74]
        void ExplorationBadge()
        {
            var c = Flight04.Position(W.camera);
            string area = Region(sim.atlas.Sample(c.x, c.z).biome);
            float top = height - 294f;
            var badgeRect = new Rect(16f, top, 162f, 50f);
            Art03Chrome.DrawFramedPanel(badgeRect, false, false, 0.95f);
            if (TapIcon(18f, top + 2f, 158f, 26f, "M · " + area, Art03Icon.Map, false, false, true))
                Survey(c, 8);
            Text(18f, top + 28f, 158f, 20f, $"{c.x}   •   {c.z}", centerSmall, Art03Chrome.BrassBright);
        }

        void Pin(Cell at, Color color, bool large = false)
        {
            float px = MapWidth * 0.5f + (float)(at.x - sheet.center.x) / sheet.step * 2f + 1f;
            float py = MapWidth * 0.5f - (float)(at.z - sheet.center.z) / sheet.step * 2f - 1f;
            float outer = large ? 13f : 11f;
            float inner = large ? 9f : 7f;
            Panel(px - outer * 0.5f, py - outer * 0.5f, outer, outer, Ink);
            Panel(px - inner * 0.5f, py - inner * 0.5f, inner, inner, color);
        }

        void AtlasPanel()
        {
            Panel(0, 0, width, height, new Color(0.018f, 0.045f, 0.060f, 0.78f));
            const float panelW = 886f;
            const float panelH = 578f;
            var panelRect = new Rect((width - panelW) * 0.5f, Mathf.Max(14f, (height - panelH) * 0.5f), panelW, panelH);
            Art03Chrome.DrawFramedPanel(panelRect, true, true, 0.97f);
            Art03Chrome.DrawWheatCrest(panelRect.x + panelW * 0.5f, panelRect.y - 6f);

            GUI.BeginGroup(panelRect);
            // Header with Sunrise Emblem + Display Title + Scale/North + Close Button
            Art03Branding.DrawEmblem(new Rect(18f, 12f, 44f, 28f));
            Art03Branding.DrawDisplayGradientText(
                new Rect(68f, 10f, 210f, 32f),
                ru["atlasTitle"],
                Art03Chrome.BrassBright,
                Art03Chrome.Brass,
                TextAnchor.MiddleLeft,
                1.0f,
                0.68f,
                true);
            Text(286f, 14f, 260f, 26f, $"{requestedStep * Survey04.Side} × {requestedStep * Survey04.Side}   •   {ru["north"]}", small, Art03Chrome.Sage);
            if (TapIcon(panelW - 118f, 12f, 100f, 30f, ru["closeAtlas"], Art03Icon.Close, false, false, true))
            {
                CloseSurvey();
                GUI.EndGroup();
                return;
            }
            Art03Chrome.DrawDivider(18f, 48f, panelW - 36f);

            // Framed Map Canvas (448x448)
            var box = new Rect(20f, 58f, MapWidth, MapWidth);
            var e = Event.current;
            bool hover = box.Contains(e.mousePosition);
            var local = e.mousePosition - box.position;
            bool ready = sheet != null && pendingSheet == null;
            var where = Flight04.Position(W.camera);
            var point = hover && ready ? sheet.FromPointer(local.x / MapWidth, local.y / MapWidth) : where;
            var tile = sim.atlas.Sample(point.x, point.z);

            Art03Chrome.DrawSolid(new Rect(box.x - 2f, box.y - 2f, MapWidth + 4f, MapWidth + 4f), Art03Chrome.Trough);
            if (sheet != null)
            {
                GUI.BeginGroup(box);
                GUI.DrawTexture(new Rect(offset.x, offset.y, MapWidth, MapWidth), paper);
                if (!shifting)
                {
                    // Render ONLY live world cities, caravans/armies, active hazards, home & camera!
                    foreach (var city in W.frontier03.cities) Pin(city.at, city.population>0?Art03Chrome.Mint:Art03Chrome.Sage);
                    foreach (var trip in W.frontier03.trips) Pin(sim.Position03(trip), trip.type == "army" ? new Color(0.92f, 0.32f, 0.24f) : Art03Chrome.EnergyAmber);
                    foreach (var h in W.nature04.hazards) if (h.end == 0) Pin(h.at, new Color(1f, 0.42f, 0.16f));
                    Pin(W.center, Art03Chrome.BrassBright, true);
                    Pin(where, Art03Chrome.Cream);
                }
                // Stepped brass Compass Rose in top-right corner of map canvas
                Art03Chrome.DrawCompassRose(MapWidth - 22f, 22f, 15f);
                GUI.EndGroup();
            }
            Art03Chrome.DrawBorder(new Rect(box.x - 2f, box.y - 2f, MapWidth + 4f, MapWidth + 4f), 1.8f, Art03Chrome.Brass);

            if (!ready)
            {
                var loadRect = new Rect(112f, 260f, 264f, 40f);
                Art03Chrome.DrawPill(loadRect, 0.95f);
                Text(loadRect.x, loadRect.y, loadRect.width, loadRect.height, ru["surveying"], button, Art03Chrome.Mint);
            }

            if (ready && hover && e.type == EventType.ScrollWheel && !shifting)
            {
                int next = Mathf.Clamp(e.delta.y < 0 ? sheet.step / 2 : sheet.step * 2, 1, 64);
                if (next != sheet.step) Survey(sheet.Recenter(local.x / MapWidth, local.y / MapWidth, next), next);
                e.Use();
            }
            else if (ready && hover && e.type == EventType.MouseDown)
            {
                if (e.button == 0)
                {
                    e.Use();
                    JumpTo(point);
                    GUI.EndGroup();
                    return;
                }
                shifting = true;
                startDrag = e.mousePosition;
                e.Use();
            }
            else if (shifting && e.type == EventType.MouseDrag)
            {
                offset = e.mousePosition - startDrag;
                e.Use();
            }
            else if (shifting && e.rawType == EventType.MouseUp)
            {
                Survey(sheet.center.Offset(-Mathf.RoundToInt(offset.x * sheet.step / 2f), Mathf.RoundToInt(offset.y * sheet.step / 2f)), sheet.step);
                e.Use();
            }

            // Mouse hint & live legend directly below map
            Text(20f, 511f, 344f, 20f, ru["atlasMouse"], small, Art03Chrome.Sage);
            if (Tap(372f, 514f, 44f, 32f, "−")) Survey(requestedCenter, requestedStep * 2);
            if (Tap(422f, 514f, 46f, 32f, "+")) Survey(requestedCenter, requestedStep / 2);

            // Crisp live entity legend (Town, Cities, Caravans/Armies, Active Hazards, Camera)
            void LegendDot(float lx, Color col, string lbl, float lw)
            {
                Panel(lx, 544f, 9f, 9f, Ink);
                Panel(lx + 1f, 545f, 7f, 7f, col);
                Text(lx + 13f, 536f, lw, 24f, lbl, small, col);
            }
            LegendDot(20f, Art03Chrome.BrassBright, ru["town"], 82f);
            LegendDot(112f, Art03Chrome.Mint, ru["citiesLegend041"], 62f);
            LegendDot(182f, Art03Chrome.EnergyAmber, ru["routesLegend041"], 98f);
            LegendDot(288f, new Color(1f, 0.42f, 0.16f), ru["hazardsLegend041"], 62f);
            LegendDot(358f, Art03Chrome.Cream, ru["lens"], 64f);

            // Right Biome Inspector & Jump Directory
            float rx = 492f;
            float rw = panelW - rx - 20f;
            Text(rx, 56f, rw, 30f, Region(tile.biome), header, Art03Chrome.Mint);
            Text(rx, 86f, rw, 22f, $"X {point.x}   •   Z {point.z}   •   {ru["altitude"]} {tile.y}", small, Art03Chrome.Cream);
            Art03Chrome.DrawDivider(rx, 112f, rw);
            Text(rx, 118f, rw, 22f, ru["visitArea"], small, Art03Chrome.BrassBright);

            float colW = (rw - 10f) * 0.5f;
            for (int i = 0; i < biomes.Length; i++)
            {
                Habitat biome = biomes[i];
                float bx = rx + (i % 2) * (colW + 10f);
                float by = 144f + (i / 2) * 37f;
                Panel(bx, by, 6f, 31f, Tint(Survey04.Color(biome)));
                var place = ready ? sheet.places[(int)biome] : null;
                if (place.HasValue)
                {
                    if (Tap(bx + 6f, by, colW - 6f, 31f, Region(biome)))
                    {
                        JumpTo(place.Value);
                        GUI.EndGroup();
                        return;
                    }
                }
                else
                {
                    Art03Chrome.DrawSolid(new Rect(bx + 6f, by, colW - 6f, 31f), new Color(0.04f, 0.105f, 0.128f, 0.72f));
                    Text(bx + 14f, by, colW - 18f, 31f, Region(biome) + " · —", small, Art03Chrome.Muted);
                }
            }

            Text(rx, 448f, rw, 48f, ru["atlasNote"], small, Art03Chrome.Sage);
            float actW = (rw - 10f) * 0.5f;
            if (TapIcon(rx, 510f, actW, 38f, ru["centerAtlas"], Art03Icon.Compass, false, false, true)) Survey(where, 8);
            if (TapIcon(rx + actW + 10f, 510f, actW, 38f, ru["atlasHome"], Art03Icon.Home, true, true, true))
            {
                CloseSurvey();
                Home();
            }
            GUI.EndGroup();
        }
    }
}
