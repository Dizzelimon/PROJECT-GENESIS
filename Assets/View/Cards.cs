using UnityEngine;
using System.Collections.Generic;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        static readonly Job[] jobs = (Job[])System.Enum.GetValues(typeof(Job));
        float row, extent;
        void Tab(float x, float y, float w, int index, string key)
        {
            if (!Tap(x, y, w, 32, ru[key], page == index)) return;
            page = index;
            scroll = Vector2.zero;
        }
        void BeginRows(float y, float h)
        {
            scroll = GUI.BeginScrollView(new Rect(13, y, 318, h), scroll, new Rect(0, 0, 292, Mathf.Max(extent, h)));
            row = 0;
        }
        void EndRows()
        {
            extent = row;
            GUI.EndScrollView();
        }
        void Line(string text, bool heading = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            float h = Mathf.Max(29, label.CalcHeight(new GUIContent(text), 285) + 6);
            Text(3, row, 285, h, text, label, heading ? Gold : Light);
            row += h;
        }
        bool RowButton(string text)
        {
            float h = Mathf.Max(34, button.CalcHeight(new GUIContent(text), 284) + 8);
            bool tapped = Tap(2, row, 287, h, text);
            row += h + 5;
            return tapped;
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
            if (p != null && RowButton(p.Name + suffix + (p.dead ? " / " + ru["lost"] : ""))) Visit(id, tree);
        }
        void DirectoryPanel(float h)
        {
            Text(18, 12, 264, 33, ru["people"], header, Gold);
            Text(17, 47, 307, 24, ru["search"], small, Muted);
            GUI.SetNextControlName("query");
            var input = GUI.TextField(new Rect(17, 74, 307, 35), query, 55, field);
            typing = GUI.GetNameOfFocusedControl() == "query";
            if (query != input)
            {
                query = input;
                scroll = Vector2.zero;
            }
            if (Tap(17, 117, 184, 34, filter == 0 ? ru["all"] : Caption(jobs[filter - 1])))
            {
                filter = (filter + 1) % (jobs.Length + 1);
                scroll = Vector2.zero;
            }
            if (Tap(207, 117, 117, 34, ru[departed ? "departed" : "alive"]))
            {
                departed = !departed;
                scroll = Vector2.zero;
            }
            BeginRows(162, h - 174);
            foreach (var p in W.people)
            {
                if (departed != p.dead || filter > 0 && p.job != jobs[filter - 1] ||
                    p.Name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (RowButton(p.Name + "   /   " + Caption(p.job))) Visit(p.id);
            }
            if (row == 0) Line(ru["emptyList"]);
            EndRows();
        }
        void Entries(List<Entry> book, int y, float h, string summary = "")
        {
            BeginRows(y, h);
            Line(summary, true);
            for (int i = book.Count - 1; i >= 0; i--)
            {
                var e = book[i];
                float size = Mathf.Max(42, small.CalcHeight(new GUIContent(e.description), 287) + 6);
                if (row + size + 72 >= scroll.y && row <= scroll.y + h)
                {
                    Text(3, row, 287, 24, Date(W.DayAtMinute(e.when)), small, Mint);
                    Text(3, row + 24, 287, size, e.description, small);
                    float top = row + 25 + size;
                    if (Tap(2, top, 83, 30, ru["location"]))
                    {
                        Select(0);
                        Focus(e.place);
                    }
                    if (W.Citizen(e.a) != null && Tap(90, top, 95, 30, ru["person"] + " " + e.a)) Visit(e.a);
                    if (e.b != 0 && W.Citizen(e.b) != null && Tap(190, top, 98, 30, ru["person"] + " " + e.b)) Visit(e.b);
                }
                row += size + 71;
            }
            EndRows();
        }
        void Group(string key, List<int> ids)
        {
            if (ids.Count == 0) return;
            Line(ru[key], true);
            for (int i = 0; i < ids.Count; i++)
            {
                Link(ids[i], "", true);
                if (selected != treeOwner) break;
            }
        }
        int treeOwner;
        void Family(Person p)
        {
            treeOwner = p.id;
            Group("parents", frame.parentIds);
            if (selected != p.id) return;
            if (frame.partnerId > 0)
            {
                Line(ru["partner"], true);
                Link(frame.partnerId, "", true);
            }
            if (selected != p.id) return;
            Group("children", frame.childIds);
            if (selected != p.id) return;
            if (p.guardianId > 0)
            {
                Line(ru["caregiver"], true);
                Link(p.guardianId, "", true);
            }
            if (selected != p.id) return;
            if (p.mentorId > 0)
            {
                Line(ru["masterLink"], true);
                Link(p.mentorId, "", true);
            }
            if (selected != p.id) return;
            if (p.home > 0)
            {
                var household = new List<int>();
                foreach (var q in W.people)
                    if (!q.dead && q.id != p.id && q.home == p.home) household.Add(q.id);
                Group("household", household);
            }
            if (selected != p.id) return;
            if (p.bonds.Count > 0) Line(ru["friends"], true);
            foreach (var b in p.bonds) Link(b.id, (b.affinity >= 0 ? "   +" : "   ") + b.affinity);
        }
        void Profile(Person p, float h)
        {
            Portrait(p);
            Text(84, 6, 204, 80, p.Name, label);
            int age = frame.ageYears.TryGetValue(p.id, out int value) ? value : p.Age(W.Day);
            Text(17, 89, 311, 26, $"{age}   /   {Caption(p.job)}   /   {Caption(p.trait)}", small, Mint);
            string state = p.dead ? ru["lost"] : p.goal == ActionKind.Deliver && p.path.Count == 0 ? ru["unload"] : Caption(p.goal);
            Text(17, 114, 312, 39, state, label, Gold);
            if (!p.dead)
            {
                if (Tap(16, 158, 100, 34, ru["focus"])) Focus(p.at, 5);
                bool follow = W.camera.follow == p.id;
                if (Tap(121, 158, 100, 34, ru[follow ? "unlock" : "follow"], follow)) Follow(p.id);
            }
            var home = W.HouseById(p.home);
            if (home != null && Tap(226, 158, 98, 34, ru["goHome"]))
            {
                Select(home.id);
                Focus(home.at, 11);
                return;
            }
            Tab(16, 205, 100, 0, "person");
            Tab(121, 205, 100, 1, "familyTab");
            Tab(226, 205, 98, 2, "trade");
            if (!p.dead || !string.IsNullOrEmpty(frame.decisionReason)) Tab(16, 242, 100, 3, "choice");
            Tab(121, 242, 100, 4, "bio");
            Tab(226, 242, 98, 5, "beliefs04");
            if (page == 4) { Entries(p.memories, 286, h - 296); return; }
            BeginRows(286, h - 296);
            if (page == 0)
            {
                Line(p.Name);
                Line(p.origin + "  /  " + Date(p.birth), true);
                void Bar(string key, float t, Color c)
                {
                    Text(3, row, 135, 23, ru[key], small);
                    Panel(138, row + 8, 148, 7, new Color(.19f, .25f, .25f));
                    Panel(138, row + 8, 148 * Mathf.Clamp01(t), 7, c);
                    row += 23;
                }
                if (!p.dead)
                {
                    Bar("health", p.health / 100f, Mint);
                    Bar("hunger", p.hunger / 800f, Gold);
                    Bar("thirst", p.thirst / 970f, Gold);
                    Bar("energy", 1 - p.fatigue / 1300f, Mint);
                    Bar("mood", p.mood / 100f, Mint);
                    Line(ru["inventory"], true);
                    Line(Goods(p.food, p.wood, p.stone));
                    if (p.grain > 0) Line(ru["grainCargo"] + "   " + p.grain);
                }
            }
            if (page == 1) Family(p);
            if (page == 5) LegacyPanel(p);
            if (page == 2)
            {
                Line(Caption(p.job), true);
                Line(frame.skillSummary);
                Line(ru["completed"] + "   " + p.work);
                Line(ru["crops"] + "   " + p.harvests);
                Line(ru["flock"] + "   " + p.sheep);
                Line(ru["helped"] + "   " + p.helps);
            }
            if (page == 3)
            {
                Line(frame.decisionReason, true);
                if (!p.dead && p.goal != ActionKind.Decide)
                {
                    Line(ru["destination"] + "   " + p.target);
                    Line(p.path.Count > 0 ? ru["moving"] : ru["remaining"] + "   " + p.remaining);
                    if (RowButton(ru["location"])) Focus(p.target);
                    if (p.subject != 0 && W.HouseById(p.subject) is House site &&
                        RowButton(Caption(site.kind))) { Select(site.id); Focus(site.at, 11); }
                    if (p.subject > 0) Link(p.subject);
                }
            }
            EndRows();
        }

        void StockPanel(float h)
        {
            BeginRows(103, h - 115);
            Line(Goods(W.food, W.wood, W.stone), true);
            foreach (var line in frame.stockLines) Line(line);
            var depot = W.Find(Structure.Depot);
            if (depot != null && RowButton(Caption(depot.kind))) { Select(depot.id); Focus(depot.at, 11); }
            EndRows();
        }
        void Inspect(House house, Animal animal, float h)
        {
            if (house == null && animal == null) return;
            Cell at = house?.at ?? animal.at;
            Text(18, 13, 270, 34, house != null ? Caption(house.kind) : Caption(animal.species), header, Gold);
            Text(18, 54, 300, 30, (selected < 0 ? "" : "#" + selected + "     ") + ru["at"] + "   " + at, small, Muted);
            if (Tap(17, 96, 306, 37, ru["focus"])) Focus(at, house == null ? 5 : 10);
            BeginRows(149, h - 161);
            if (house == null) Line(ru["rangeAt"] + "   " + animal.range);
            else
            {
                if (house.kind == Structure.Field) Line(ru["growth"] + "  " + house.growth / 3 + "%");
                if (house.kind == Structure.Site) Line(ru["progress"] + "  " + house.progress * 25 + "%");
                if (house.kind == Structure.Depot)
                {
                    Line(Goods(W.food, W.wood, W.stone));
                    foreach (var line in frame.stockLines) Line(line);
                }
                if (house.kind == Structure.Home)
                {
                    Line(ru["occupants"], true);
                    foreach (var p in W.people) if (p.home == house.id) Link(p.id);
                }
            }
            EndRows();
        }
    }
}
