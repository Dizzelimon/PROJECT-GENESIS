using UnityEngine;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        static readonly Job[] jobs = (Job[])System.Enum.GetValues(typeof(Job));
        float row, extent;

        bool IsElder041(int personId)
        {
            if (personId <= 0 || sim == null || W == null) return false;
            var councils = W.village041.councils;
            for (int i = 0; i < councils.Count; i++)
                if (councils[i].elder == personId) return true;
            return false;
        }

        void Tab(float x, float y, float w, int index, string key)
        {
            if (!Art03Chrome.DrawTab(new Rect(x, y, w, 30f), ru[key], tabStyle, page == index)) return;
            page = index;
            scroll = Vector2.zero;
        }

        void BeginRows(float y, float h)
        {
            scroll = GUI.BeginScrollView(new Rect(12f, y, 322f, Mathf.Max(40f, h)), scroll, new Rect(0, 0, 298f, Mathf.Max(extent, h)));
            row = 0f;
        }

        void EndRows()
        {
            extent = row;
            GUI.EndScrollView();
        }

        void SectionHeading(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            row += 4f;
            float tw = Mathf.Min(200f, small.CalcSize(new GUIContent(text)).x + 12f);
            float lineW = Mathf.Max(14f, (292f - tw) * 0.5f);
            float midY = row + 11f;
            Art03Chrome.DrawSolid(new Rect(2f, midY, lineW, 1f), Art03Chrome.BrassDim);
            Art03Chrome.DrawSolid(new Rect(294f - lineW, midY, lineW, 1f), Art03Chrome.BrassDim);
            Text(2f, row, 292f, 22f, text, centerSmall, Art03Chrome.BrassBright);
            row += 24f;
        }

        void Line(string text, bool heading = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (heading)
            {
                float h = Mathf.Max(26f, small.CalcHeight(new GUIContent(text), 290f) + 6f);
                Text(3f, row, 290f, h, text, small, Art03Chrome.BrassBright);
                row += h;
                return;
            }
            float lh = Mathf.Max(24f, label.CalcHeight(new GUIContent(text), 290f) + 5f);
            Text(3f, row, 290f, lh, text, label, Light);
            row += lh;
        }

        bool RowButton(string text)
        {
            float h = Mathf.Max(34f, buttonLeft.CalcHeight(new GUIContent(text), 278f) + 10f);
            bool tapped = Art03Chrome.DrawButton(new Rect(2f, row, 290f, h), text, button, false);
            row += h + 5f;
            return tapped;
        }

        bool PersonRowButton(Person p, string subtitle = "", string rightTag = "", Color? tagColor = null)
        {
            if (p == null) return false;
            float h = 44f;
            var r = new Rect(2f, row, 290f, h);
            bool hover = r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Art03Chrome.DrawSolid(r, hover ? Art03Chrome.SurfaceHover : Art03Chrome.Surface);
                Art03Chrome.DrawBorder(r, 1f, hover ? Art03Chrome.Brass : Art03Chrome.BrassDim);
                int age = frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day);
                Art03Portraits.DrawMiniPortrait(new Rect(r.x + 5f, r.y + 5f, 34f, 34f), p, age, hover, IsElder041(p.id));

                float rightW = string.IsNullOrEmpty(rightTag) ? 0f : 56f;
                float textW = r.width - 46f - rightW - 6f;
                string nameLine = p.Name + (p.dead ? " • " + ru["lost"] : "");
                if (string.IsNullOrEmpty(subtitle))
                {
                    Text(r.x + 44f, r.y + 2f, textW, h - 4f, nameLine, small, p.dead ? Art03Chrome.Muted : Art03Chrome.Cream);
                }
                else
                {
                    Text(r.x + 44f, r.y + 3f, textW, 19f, nameLine, small, p.dead ? Art03Chrome.Muted : Art03Chrome.Cream);
                    Text(r.x + 44f, r.y + 22f, textW, 20f, subtitle, small, Art03Chrome.Sage);
                }
                if (!string.IsNullOrEmpty(rightTag))
                    Text(r.xMax - rightW - 4f, r.y, rightW, h, rightTag, button, tagColor ?? Art03Chrome.BrassBright);
            }
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            row += h + 5f;
            return clicked;
        }

        void Visit(int id, bool tree = false)
        {
            var p = W.Citizen(id);
            if (p == null) return;
            Select(id);
            if (!p.dead) Focus(p.at);
            if (tree) page = 1;
        }

        void Link(int id, string suffix = "", bool tree = false)
        {
            var p = W.Citizen(id);
            if (p == null) return;
            string sub = Caption(p.job);
            string tag = string.IsNullOrWhiteSpace(suffix) ? "" : suffix.Trim();
            Color tagCol = tag.StartsWith("+") ? Art03Chrome.Mint : tag.StartsWith("-") ? Art03Chrome.HungerWarm : Art03Chrome.BrassBright;
            if (PersonRowButton(p, sub, tag, tagCol))
                Visit(id, tree);
        }

        // 3-column visual voxel portrait gallery for Family tab (directly inspired by 02-Evening.png!)
        void PortraitGroup(string key, List<int> ids)
        {
            if (ids.Count == 0) return;
            SectionHeading(ru[key]);

            const int cols = 3;
            const float gap = 6f;
            const float cellW = 92f;
            const float portSz = 60f;
            const float cellH = 92f;

            for (int i = 0; i < ids.Count; i += cols)
            {
                int count = Mathf.Min(cols, ids.Count - i);
                float totalW = count * cellW + (count - 1) * gap;
                float startX = (292f - totalW) * 0.5f;

                for (int c = 0; c < count; c++)
                {
                    var p = W.Citizen(ids[i + c]);
                    if (p == null) continue;
                    var r = new Rect(startX + c * (cellW + gap), row, cellW, cellH);
                    bool hover = r.Contains(Event.current.mousePosition);
                    if (Event.current.type == EventType.Repaint)
                    {
                        Art03Chrome.DrawSolid(r, hover ? Art03Chrome.SurfaceHover : new Color(0.055f, 0.140f, 0.168f, 0.90f));
                        Art03Chrome.DrawBorder(r, 1f, hover ? Art03Chrome.BrassBright : Art03Chrome.BrassDim);
                        int age = frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day);
                        Art03Portraits.DrawMiniPortrait(new Rect(r.x + (cellW - portSz) * 0.5f, r.y + 5f, portSz, portSz), p, age, hover, IsElder041(p.id));
                        string shortName = p.first + (p.dead ? " †" : "");
                        Text(r.x + 2f, r.y + portSz + 7f, cellW - 4f, 22f, shortName, centerSmall,
                            p.dead ? Art03Chrome.Muted : Art03Chrome.Cream);
                    }
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    {
                        Visit(p.id, true);
                        return;
                    }
                    if (selected != treeOwner) return;
                }
                row += cellH + 6f;
            }
        }

        void DirectoryPanel(float h)
        {
            Text(16f, 12f, 266f, 30f, ru["people"] + $"  ({W.Alive})", header, Art03Chrome.BrassBright);
            Art03Chrome.DrawDivider(14f, 44f, 316f);

            Text(14f, 50f, 316f, 20f, ru["search"], small, Art03Chrome.Sage);
            var qRect = new Rect(14f, 72f, 316f, 32f);
            GUI.SetNextControlName("query");
            var input = GUI.TextField(qRect, query, 55, field);
            Art03Chrome.DrawBorder(qRect, 1.2f, Art03Chrome.BrassDim);
            typing = GUI.GetNameOfFocusedControl() == "query";
            if (query != input)
            {
                query = input;
                scroll = Vector2.zero;
            }

            if (Tap(14f, 110f, 192f, 32f, filter == 0 ? ru["all"] : Caption(jobs[filter - 1])))
            {
                filter = (filter + 1) % (jobs.Length + 1);
                scroll = Vector2.zero;
            }
            if (Tap(212f, 110f, 118f, 32f, ru[departed ? "departed" : "alive"], departed))
            {
                departed = !departed;
                scroll = Vector2.zero;
            }

            BeginRows(152f, h - 164f);
            foreach (var p in W.people)
            {
                if (departed != p.dead || filter > 0 && p.job != jobs[filter - 1] ||
                    p.Name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                int age = frame.ageYears.TryGetValue(p.id, out int a) ? a : p.Age(W.Day);
                if (PersonRowButton(p, Caption(p.job) + " • " + FormatAge(age)))
                    Visit(p.id);
            }
            if (row == 0f) Line(ru["emptyList"]);
            EndRows();
        }

        void Entries(List<Entry> book, int y, float h, string summary = "")
        {
            BeginRows(y, h);
            if (!string.IsNullOrWhiteSpace(summary))
            {
                float sh = Mathf.Max(30f, small.CalcHeight(new GUIContent(summary), 278f) + 12f);
                var sr = new Rect(2f, row, 290f, sh);
                Art03Chrome.DrawSolid(sr, new Color(0.060f, 0.165f, 0.195f, 0.92f));
                Art03Chrome.DrawBorder(sr, 1f, Art03Chrome.BrassDim);
                Text(sr.x + 8f, sr.y + 4f, sr.width - 16f, sh - 8f, summary, small, Art03Chrome.BrassBright);
                row += sh + 8f;
            }

            for (int i = book.Count - 1; i >= 0; i--)
            {
                var e = book[i];
                float descH = Mathf.Max(34f, small.CalcHeight(new GUIContent(e.description), 274f) + 6f);
                float cardH = descH + 62f;
                if (row + cardH >= scroll.y && row <= scroll.y + h)
                {
                    var er = new Rect(2f, row, 290f, cardH);
                    Art03Chrome.DrawSolid(er, new Color(0.048f, 0.128f, 0.155f, 0.88f));
                    Art03Chrome.DrawBorder(er, 1f, new Color(Art03Chrome.BrassDim.r, Art03Chrome.BrassDim.g, Art03Chrome.BrassDim.b, 0.55f));
                    Text(er.x + 8f, er.y + 4f, er.width - 16f, 20f, Date(W.DayAtMinute(e.when)), small, Art03Chrome.Mint);
                    Text(er.x + 8f, er.y + 23f, er.width - 16f, descH, e.description, small, Art03Chrome.Cream);
                    float btnY = er.y + 26f + descH;
                    if (Tap(er.x + 6f, btnY, 82f, 28f, ru["location"]))
                    {
                        Select(0);
                        Focus(e.place);
                    }
                    if (W.Citizen(e.a) != null && Tap(er.x + 93f, btnY, 93f, 28f, ru["person"] + " " + e.a)) Visit(e.a);
                    if (e.b != 0 && W.Citizen(e.b) != null && Tap(er.x + 191f, btnY, 93f, 28f, ru["person"] + " " + e.b)) Visit(e.b);
                }
                row += cardH + 6f;
            }
            EndRows();
        }

        int treeOwner;
        void Family(Person p)
        {
            treeOwner = p.id;
            PortraitGroup("parents", frame.parentIds);
            if (selected != p.id) return;

            if (frame.partnerId > 0)
            {
                PortraitGroup("partner", new List<int> { frame.partnerId });
                if (selected != p.id) return;
            }

            PortraitGroup("children", frame.childIds);
            if (selected != p.id) return;

            if (p.guardianId > 0)
            {
                PortraitGroup("caregiver", new List<int> { p.guardianId });
                if (selected != p.id) return;
            }

            if (p.mentorId > 0)
            {
                PortraitGroup("masterLink", new List<int> { p.mentorId });
                if (selected != p.id) return;
            }

            if (p.home > 0)
            {
                var household = new List<int>();
                foreach (var q in W.people)
                    if (!q.dead && q.id != p.id && q.home == p.home) household.Add(q.id);
                PortraitGroup("household", household);
                if (selected != p.id) return;
            }

            if (p.bonds.Count > 0)
            {
                SectionHeading(ru["friends"]);
                foreach (var b in p.bonds)
                {
                    Link(b.id, (b.affinity >= 0 ? "+" : "") + b.affinity);
                    if (selected != p.id) return;
                }
            }
        }

        void Profile(Person p, float h)
        {
            int age = frame.ageYears.TryGetValue(p.id, out int value) ? value : p.Age(W.Day);
            bool elder = IsElder041(p.id);
            // 1. High-Detail 48x48 Voxel Portrait synced 1-to-1 with 3D villager + Golden Elder Crown when Mayor!
            Art03Portraits.DrawPortrait(new Rect(14f, 18f, 78f, 78f), p, age, true, elder);

            // 2. Identity Header (dynamically measures wrapped Name + Nickname so subtitle NEVER collides!)
            float infoX = 100f;
            float infoW = 200f; // Leaves space for top-right close button at x=306
            string baseName = (p.title.Length == 0 ? "" : p.title + " ") + p.first + " " + p.clan;
            bool multiLineName = header.CalcHeight(new GUIContent(baseName), infoW) > 26f;
            var nameStyle = multiLineName ? label : header;
            float nameH = Mathf.Max(22f, nameStyle.CalcHeight(new GUIContent(baseName), infoW) + 2f);
            Text(infoX, 16f, infoW, nameH, baseName, nameStyle, elder ? Art03Chrome.BrassBright : Art03Chrome.Cream);

            float infoY = 16f + nameH + 1f;
            if (p.nick.Length > 0)
            {
                string nickLine = "«" + p.nick + "»";
                float nickW = infoW + 24f;
                float nickH = Mathf.Max(18f, nickStyle.CalcHeight(new GUIContent(nickLine), nickW) + 4f);
                Text(infoX, infoY, nickW, nickH, nickLine, nickStyle, Art03Chrome.BrassBright);
                infoY += nickH + 2f;
            }

            if (elder)
            {
                var badge = new Rect(infoX, infoY + 1f, 108f, 20f);
                Art03Chrome.DrawSolid(badge, new Color(0.24f, 0.19f, 0.07f, 0.94f));
                Art03Chrome.DrawBorder(badge, 1f, Art03Chrome.BrassBright);
                Art03Chrome.DrawIcon(new Rect(badge.x + 4f, badge.y + 3f, 14f, 14f), Art03Icon.Crown);
                Text(badge.x + 22f, badge.y, badge.width - 24f, 20f, ru["elder041"], small, Art03Chrome.BrassBright);
                infoY += 23f;
            }
            else if (p.nick.Length == 0)
            {
                infoY = Mathf.Max(infoY + 6f, 56f);
            }

            string metaLine = $"{Caption(p.job)} • {FormatAge(age)}";
            Text(infoX, infoY, infoW + 28f, 19f, metaLine, small, Art03Chrome.Sage);
            Text(infoX, infoY + 19f, infoW + 28f, 19f, Caption(p.trait), small, Art03Chrome.Mint);

            float curY = Mathf.Max(104f, infoY + 42f);
            Art03Chrome.DrawDivider(14f, curY, 316f);
            curY += 6f;

            // 3. Highlighted Current Activity / Memorial Ribbon (matching 02-Evening.png!)
            string state = p.dead
                ? (p.female ? "Умерла · " : "Умер · ") + Date(p.deathDay) + (string.IsNullOrEmpty(p.cause) ? "" : " · " + p.cause)
                : (p.goal == ActionKind.Deliver && p.path.Count == 0 ? ru["unload"] : Caption(p.goal));
            float actH = p.dead ? Mathf.Max(30f, small.CalcHeight(new GUIContent(state), 274f) + 10f) : 30f;
            var actRect = new Rect(14f, curY, 316f, actH);
            Art03Chrome.DrawSolid(actRect, p.dead ? new Color(0.11f, 0.09f, 0.11f, 0.92f) : new Color(0.062f, 0.168f, 0.198f, 0.92f));
            Art03Chrome.DrawBorder(actRect, 1f, p.dead ? Art03Chrome.BrassDim : Art03Chrome.BrassHair);
            Art03Chrome.DrawIcon(new Rect(actRect.x + 8f, actRect.y + (actH - 18f) * 0.5f, 18f, 18f), p.dead ? Art03Icon.Scroll : Art03Chrome.ActivityIcon(p.goal));
            Text(actRect.x + 32f, actRect.y, actRect.width - 38f, actH, state, p.dead ? small : label, p.dead ? Art03Chrome.Muted : Art03Chrome.Cream);
            curY += actH + 6f;

            // 4. Quick Camera & Home Action Buttons (compact icon + 12px bold so Приблизить / Отпустить / К дому NEVER clip!)
            if (!p.dead)
            {
                if (TapIcon(14f, curY, 108f, 32f, ru["focus"], Art03Icon.Compass, false, false, true)) Focus(p.at, 5);
                bool follow = W.camera.follow == p.id;
                if (TapIcon(126f, curY, 108f, 32f, ru[follow ? "unlock" : "follow"], Art03Icon.Eye, follow, false, true)) Follow(p.id);
            }
            var home = W.HouseById(p.home);
            if (home != null && TapIcon(238f, curY, 92f, 32f, ru["goHome"], Art03Icon.HouseJump, false, false, true))
            {
                Select(home.id);
                Focus(home.at, 11);
                return;
            }
            curY += 39f;

            // 5. Six Citizen Tabs
            Tab(14f, curY, 102f, 0, "person");
            Tab(121f, curY, 102f, 1, "familyTab");
            Tab(228f, curY, 102f, 2, "trade");
            curY += 34f;
            if (!p.dead || !string.IsNullOrEmpty(frame.decisionReason)) Tab(14f, curY, 102f, 3, "choice");
            Tab(121f, curY, 102f, 4, "bio");
            Tab(228f, curY, 102f, 5, "beliefs04");
            curY += 37f;

            if (page == 4)
            {
                Entries(p.memories, Mathf.RoundToInt(curY), h - curY - 10f);
                return;
            }

            BeginRows(curY, h - curY - 10f);
            if (page == 0)
            {
                if (!p.dead)
                {
                    // Stylized 02-Evening.png Needs Bars with voxel icons!
                    void Bar(Art03Icon ico, string key, float t, Color c)
                    {
                        Art03Chrome.DrawNeedBar(new Rect(2f, row, 288f, 24f), ico, ru[key], t, c, small);
                        row += 26f;
                    }
                    Bar(Art03Icon.Heart, "health", p.health / 100f, Art03Chrome.HealthGreen);
                    Bar(Art03Icon.Bolt, "energy", 1f - p.fatigue / 1300f, Art03Chrome.EnergyAmber);
                    Bar(Art03Icon.Smile, "mood", p.mood / 100f, Art03Chrome.MoodSky);
                    Bar(Art03Icon.Grain, "hunger", p.hunger / 800f, Art03Chrome.HungerWarm);
                    Bar(Art03Icon.Drop, "thirst", p.thirst / 970f, Art03Chrome.ThirstAqua);
                    row += 4f;
                }

                SectionHeading(ru["bio"]);
                Line(p.Name);
                Line(p.origin + "  •  " + Date(p.birth), true);
                if (p.dead)
                {
                    Line((p.female ? "Умерла · " : "Умер · ") + Date(p.deathDay) + " · " + p.cause, true);
                    if (p.heirId > 0)
                    {
                        SectionHeading(ru["heir04"]);
                        Link(p.heirId, "", true);
                        if (selected != p.id) { EndRows(); return; }
                    }
                }

                if (!p.dead)
                {
                    SectionHeading(ru["inventory"]);
                    var invRect = new Rect(2f, row, 288f, 34f);
                    Art03Chrome.DrawSolid(invRect, new Color(0.050f, 0.135f, 0.162f, 0.90f));
                    Art03Chrome.DrawBorder(invRect, 1f, Art03Chrome.BrassHair);
                    Art03Chrome.DrawIcon(new Rect(invRect.x + 8f, invRect.y + 9f, 16f, 16f), Art03Icon.Food);
                    Text(invRect.x + 28f, invRect.y, 62f, 34f, p.food.ToString(), statStyle, Art03Chrome.BrassBright);
                    Art03Chrome.DrawIcon(new Rect(invRect.x + 98f, invRect.y + 9f, 16f, 16f), Art03Icon.Wood);
                    Text(invRect.x + 118f, invRect.y, 62f, 34f, p.wood.ToString(), statStyle, Art03Chrome.Cream);
                    Art03Chrome.DrawIcon(new Rect(invRect.x + 188f, invRect.y + 9f, 16f, 16f), Art03Icon.Stone);
                    Text(invRect.x + 208f, invRect.y, 72f, 34f, p.stone.ToString(), statStyle, Art03Chrome.Sage);
                    row += 40f;

                    if (p.grain > 0)
                    {
                        var gr = new Rect(2f, row, 288f, 28f);
                        Art03Chrome.DrawSolid(gr, new Color(0.11f, 0.18f, 0.14f, 0.85f));
                        Art03Chrome.DrawBorder(gr, 1f, Art03Chrome.BrassDim);
                        Art03Chrome.DrawIcon(new Rect(gr.x + 8f, gr.y + 6f, 16f, 16f), Art03Icon.Grain);
                        Text(gr.x + 30f, gr.y, gr.width - 36f, 28f, ru["grainCargo"] + ":  " + p.grain, small, Art03Chrome.BrassBright);
                        row += 34f;
                    }
                }
            }
            else if (page == 5) LegacyPanel(p);
            else if (page == 1)
            {
                Family(p);
            }
            else if (page == 2)
            {
                SectionHeading(Caption(p.job));
                Line(frame.skillSummary);
                row += 4f;
                void StatRow(string key, int val)
                {
                    var r = new Rect(2f, row, 288f, 28f);
                    Art03Chrome.DrawSolid(r, new Color(0.050f, 0.132f, 0.158f, 0.85f));
                    Art03Chrome.DrawBorder(r, 1f, Art03Chrome.BrassHair);
                    Text(r.x + 10f, r.y, 210f, 28f, ru[key], small, Art03Chrome.Sage);
                    Text(r.x + 216f, r.y, 64f, 28f, val.ToString(), button, Art03Chrome.BrassBright);
                    row += 32f;
                }
                StatRow("completed", p.work);
                StatRow("crops", p.harvests);
                StatRow("flock", p.sheep);
                StatRow("helped", p.helps);
            }
            else if (page == 3)
            {
                if (!string.IsNullOrWhiteSpace(frame.decisionReason))
                {
                    float rh = Mathf.Max(30f, small.CalcHeight(new GUIContent(frame.decisionReason), 274f) + 12f);
                    var rr = new Rect(2f, row, 288f, rh);
                    Art03Chrome.DrawSolid(rr, new Color(0.060f, 0.165f, 0.195f, 0.92f));
                    Art03Chrome.DrawBorder(rr, 1f, Art03Chrome.Brass);
                    Text(rr.x + 8f, rr.y + 4f, rr.width - 16f, rh - 8f, frame.decisionReason, small, Art03Chrome.BrassBright);
                    row += rh + 8f;
                }
                if (!p.dead)
                {
                    if (p.path.Count == 0 && p.duration041 > 0)
                    {
                        float frac = Mathf.Clamp01((p.duration041 - p.remaining) / (float)p.duration041);
                        Art03Chrome.DrawProgressBar(new Rect(2f, row, 288f, 10f), frac, Art03Chrome.Mint);
                        row += 15f;
                    }
                    Line(p.Progress041());
                    if (p.goal != ActionKind.Decide)
                    {
                        row += 4f;
                        Line(ru["destination"] + ":  " + p.target, true);
                        Line(p.path.Count > 0 ? ru["moving"] : ru["remaining"] + ":  " + p.remaining);
                        row += 4f;
                        if (RowButton(ru["location"])) Focus(p.target);
                        if (p.subject != 0 && W.HouseById(p.subject) is House site &&
                            RowButton(Caption(site.kind)))
                        {
                            Select(site.id);
                            Focus(site.at, 11);
                        }
                        if (p.subject > 0) Link(p.subject);
                    }
                }
                if (p.decisions041.Count > 0)
                {
                    SectionHeading("Последние решения");
                    for (int d = p.decisions041.Count - 1; d >= 0; d--)
                    {
                        string entry = p.decisions041[d];
                        float eh = Mathf.Max(24f, small.CalcHeight(new GUIContent(entry), 278f) + 8f);
                        var er = new Rect(2f, row, 288f, eh);
                        Art03Chrome.DrawSolid(er, new Color(0.045f, 0.122f, 0.148f, 0.85f));
                        Art03Chrome.DrawBorder(er, 1f, Art03Chrome.BrassHair);
                        Text(er.x + 6f, er.y + 3f, er.width - 12f, eh - 6f, entry, small, Art03Chrome.Sage);
                        row += eh + 4f;
                    }
                }
            }
            EndRows();
        }

        void StockPanel(float h)
        {
            BeginRows(96f, h - 108f);
            var sumRect = new Rect(2f, row, 288f, 38f);
            Art03Chrome.DrawSolid(sumRect, new Color(0.060f, 0.165f, 0.195f, 0.94f));
            Art03Chrome.DrawBorder(sumRect, 1f, Art03Chrome.Brass);
            Art03Chrome.DrawIcon(new Rect(sumRect.x + 8f, sumRect.y + 11f, 16f, 16f), Art03Icon.Food);
            Text(sumRect.x + 28f, sumRect.y, 66f, 38f, W.food.ToString(), statStyle, Art03Chrome.BrassBright);
            Art03Chrome.DrawIcon(new Rect(sumRect.x + 98f, sumRect.y + 11f, 16f, 16f), Art03Icon.Wood);
            Text(sumRect.x + 118f, sumRect.y, 66f, 38f, W.wood.ToString(), statStyle, Art03Chrome.Cream);
            Art03Chrome.DrawIcon(new Rect(sumRect.x + 188f, sumRect.y + 11f, 16f, 16f), Art03Icon.Stone);
            Text(sumRect.x + 208f, sumRect.y, 72f, 38f, W.stone.ToString(), statStyle, Art03Chrome.Sage);
            row += 46f;

            foreach (var line in frame.stockLines) Line(line);
            row += 4f;
            var depot = W.Find(Structure.Depot);
            if (depot != null && RowButton(Caption(depot.kind)))
            {
                Select(depot.id);
                Focus(depot.at, 11);
            }
            EndRows();
        }

        void Inspect(House house, Animal animal, float h)
        {
            if (house == null && animal == null) return;
            Cell at = house?.at ?? animal.at;
            Text(16f, 14f, 272f, 30f, house != null ? Caption(house.kind) : Caption(animal.species), header, Art03Chrome.BrassBright);
            Text(16f, 44f, 310f, 24f, (selected < 0 ? "" : "#" + selected + "   •   ") + ru["at"] + ":  " + at, small, Art03Chrome.Sage);
            Art03Chrome.DrawDivider(14f, 72f, 316f);
            if (TapIcon(14f, 82f, 316f, 34f, ru["focus"], Art03Icon.Compass)) Focus(at, house == null ? 5 : 10);

            BeginRows(128f, h - 140f);
            if (house == null)
            {
                Line(ru["rangeAt"] + ":  " + animal.range);
            }
            else
            {
                if (house.kind == Structure.Field)
                {
                    int pct = Mathf.Clamp(house.growth / 3, 0, 100);
                    Line(ru["growth"] + ":  " + pct + "%", true);
                    Art03Chrome.DrawProgressBar(new Rect(2f, row, 288f, 12f), pct / 100f, Art03Chrome.EnergyAmber);
                    row += 18f;
                    var fr = new Rect(2f, row, 288f, 66f);
                    Art03Chrome.DrawSolid(fr, new Color(0.048f, 0.130f, 0.156f, 0.90f));
                    Art03Chrome.DrawBorder(fr, 1f, Art03Chrome.BrassHair);
                    Text(fr.x + 8f, fr.y + 4f, fr.width - 16f, 19f, $"Поле №{house.parcel041}  •  полоса №{house.id}", small, Art03Chrome.BrassBright);
                    Text(fr.x + 8f, fr.y + 23f, fr.width - 16f, 19f, $"Пашня {house.tilled041} • посев {house.seeded041} • жатва {house.cut041}/{house.cells041}", small, Art03Chrome.Cream);
                    Text(fr.x + 8f, fr.y + 42f, fr.width - 16f, 19f, $"Плодородие {house.soil041}%  •  качество {house.quality041}%", small, Art03Chrome.Mint);
                    row += 72f;
                }
                Color intCol = house.integrity041 >= 80 ? Art03Chrome.HealthGreen : house.integrity041 >= 40 ? Art03Chrome.EnergyAmber : new Color(0.84f, 0.36f, 0.28f);
                Line($"Прочность {house.integrity041}%  •  вход {house.Door}", true);
                Art03Chrome.DrawProgressBar(new Rect(2f, row, 288f, 10f), house.integrity041 / 100f, intCol);
                row += 18f;
                if (house.ordered041 > 0)
                {
                    SectionHeading(Caption(house.planned) + " • " + house.reason041);
                    Line($"Заказ {house.ordered041}  •  ввод {(house.opened041 > 0 ? house.opened041.ToString() : "в работе")}");
                    if (house.buyer041 > 0) Link(house.buyer041);
                    if (house.builder041 > 0) Link(house.builder041);
                    if (house.sponsor041 > 0) Link(house.sponsor041);
                }
                if (house.kind == Structure.Site)
                {
                    Line($"Готово этапов {house.progress}/4 · смета 16 дерева, 8 камня");
                    int pct = Mathf.Clamp(house.progress * 25, 0, 100);
                    Line(ru["progress"] + ":  " + pct + "%", true);
                    Art03Chrome.DrawProgressBar(new Rect(2f, row, 288f, 12f), pct / 100f, Art03Chrome.HealthGreen);
                    row += 20f;
                }
                if (house.kind == Structure.Depot)
                {
                    Line(Goods(W.food, W.wood, W.stone), true);
                    foreach (var line in frame.stockLines) Line(line);
                }
                if (house.kind == Structure.Home)
                {
                    SectionHeading(ru["occupants"]);
                    foreach (var p in W.people)
                        if (p.home == house.id) Link(p.id);
                }
            }
            EndRows();
        }
    }
}
