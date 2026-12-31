using System;
using System.Linq;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool district041;
        int city041, tab041, tool041, strength041 = 800, trip041;
        string order041 = "";
        Vector2 scroll041;
        float extent041;
        bool brushActive041;

        readonly string[] brushes041 = { "rain", "fire", "plant", "raise", "lower", "heal" };
        readonly string[] titles041 = { "Дождь", "Огонь", "Лес", "Поднять", "Снизить", "Лечить" };
        readonly Art03Icon[] brushIcons041 = { Art03Icon.Rain, Art03Icon.Fire, Art03Icon.Tree, Art03Icon.Raise, Art03Icon.Lower, Art03Icon.Heal };
        readonly string[] tabs041 = { "Совет", "Пути", "Природа" };

        static string CultureLabel041(string cityId) => Art04Models.CultureOfCity(cityId) switch
        {
            1 => "Горная община",
            2 => "Степные скотоводы",
            _ => "Речные мастера"
        };

        void SetTerrainBrushPreview041(Cell center, int brushRadius, string brushKey)
        {
            if (view == null) return;
            view.SetBrushPreview041(center, brushRadius, brushKey, true);
            brushActive041 = true;
        }

        void ClearBrushPreview041()
        {
            if (!brushActive041 || view == null) return;
            view.SetBrushPreview041(default, 0, null, false);
            brushActive041 = false;
        }

        static string Status041(string key) => key switch
        {
            "Completed" => "Готово", "Accepted" => "Принято", "Rejected" => "Отказ", "Cancelled" => "Отменено",
            "success" => "выполнено", "no_stock" => "не хватает запасов", "blocked" => "нет доступа",
            "unknown_kind" => "команда неизвестна", "invalid" => "цель недоступна", "stale" => "истёк срок",
            "cart" => "обоз", "army" => "отряд", "move" => "переселенцы", "prison" => "пленные", "freed" => "освобождённые",
            "loading" => "погрузка", "return" => "возврат", "travel" => "в пути", "backtrack" => "обход", "gather" => "сбор",
            "delivered" => "доставлено", "relief" => "помощь", "food" => "еда", "wood" => "дерево", "stone" => "камень",
            "grain" => "зерно", "cloth" => "ткань", "metal" => "металл", "no_access" => "нет доступа", _ => key
        };

        // Strictly inside Observer.cs OverUI zone: district041 && x > width - 430 (x = width - 426, w = 414)
        void District041()
        {
            var f = W.frontier03;
            var n = W.nature04;
            float panelW = 414f;
            float panelH = Mathf.Min(568f, Mathf.Max(360f, height - 144f));
            var box = new Rect(width - 426f, 72f, panelW, panelH);

            Art03Chrome.DrawFramedPanel(box, true, true, 0.97f);
            Art03Chrome.DrawWheatCrest(box.x + panelW * 0.5f, box.y - 6f);
            GUI.BeginGroup(box);

            if (Art03Chrome.DrawButton(new Rect(panelW - 38f, 12f, 26f, 26f), "", button, false, Art03Icon.Close))
            {
                district041 = false;
                ClearBrushPreview041();
                GUI.EndGroup();
                return;
            }

            if (f.cities.Count == 0)
            {
                ClearBrushPreview041();
                Text(20f, 22f, 340f, 68f, "Донесения из городов придут к началу следующего часа.", label, Art03Chrome.BrassBright);
                GUI.EndGroup();
                return;
            }

            city041 = ((city041 % f.cities.Count) + f.cities.Count) % f.cities.Count;
            var c = f.cities[city041];

            // City Crest Header
            if (c.id == "c/1")
                Art03Branding.DrawEmblem(new Rect(14f, 10f, 40f, 24f));
            else
                Art03Chrome.DrawIcon(new Rect(18f, 12f, 22f, 22f), Art03Icon.Shield);
            float titleX = c.id == "c/1" ? 58f : 46f;
            Text(titleX, 6f, panelW - titleX - 44f, 22f, $"{c.name}  •  {c.id}", label, Art03Chrome.BrassBright);
            Text(titleX, 25f, panelW - titleX - 44f, 17f, CultureLabel041(c.id), small, Art03Chrome.Sage);

            // City Switcher & Jump Bar
            if (Tap(14f, 45f, 40f, 28f, "‹")) { city041 = (city041 + f.cities.Count - 1) % f.cities.Count; scroll041 = Vector2.zero; }
            if (TapIcon(58f, 45f, 248f, 28f, $"К городу  {c.at}", Art03Icon.Compass, false, false, true)) Focus(c.at, 24);
            if (Tap(310f, 45f, 40f, 28f, "›")) { city041 = (city041 + 1) % f.cities.Count; scroll041 = Vector2.zero; }
            if (TapIcon(354f, 45f, 46f, 28f, "", Art03Icon.Home)) { city041 = 0; Home(); }

            // Three Brass-Underlined Tabs
            for (int i = 0; i < 3; i++)
            {
                if (Art03Chrome.DrawTab(new Rect(14f + i * 130f, 80f, 126f, 30f), tabs041[i], tabStyle, tab041 == i))
                {
                    tab041 = i;
                    scroll041 = Vector2.zero;
                }
            }
            if (tab041 != 2) ClearBrushPreview041();

            float viewY = 116f;
            float viewH = Mathf.Max(120f, panelH - viewY - 12f);
            const float cw = 370f;
            scroll041 = GUI.BeginScrollView(new Rect(14f, viewY, 390f, viewH), scroll041, new Rect(0f, 0f, cw, Mathf.Max(extent041, viewH)));
            float y = 2f;

            void Row(string s, Color? color = null, float minH = 22f)
            {
                if (string.IsNullOrWhiteSpace(s)) return;
                float rh = Mathf.Max(minH, small.CalcHeight(new GUIContent(s), cw - 8f) + 4f);
                Text(4f, y, cw - 8f, rh, s, small, color ?? Art03Chrome.Cream);
                y += rh;
            }

            void Band(string s)
            {
                y += 4f;
                Art03Chrome.DrawDivider(2f, y, cw - 4f, 0.55f);
                y += 5f;
                Text(4f, y, cw - 8f, 20f, s, small, Art03Chrome.BrassBright);
                y += 22f;
            }

            string CitizenName(int id) => sim.Person03(id)?.Name ?? "Нет кандидата";

            if (tab041 == 0)
            {
                var m = W.Mayor041(c.id);
                if (m != null && m.elder > 0)
                {
                    var elderPerson = sim.Person03(m.elder);
                    var er = new Rect(2f, y, cw - 4f, 54f);
                    bool hoverE = er.Contains(Event.current.mousePosition);
                    if (Event.current.type == EventType.Repaint)
                    {
                        Art03Chrome.DrawSolid(er, hoverE ? Art03Chrome.SurfaceHover : new Color(0.062f, 0.168f, 0.198f, 0.94f));
                        Art03Chrome.DrawBorder(er, 1.4f, hoverE ? Art03Chrome.BrassBright : Art03Chrome.Brass);
                        if (elderPerson != null)
                        {
                            int eAge = frame.ageYears.TryGetValue(elderPerson.id, out int ea) ? ea : elderPerson.Age(W.Day);
                            Art03Portraits.DrawMiniPortrait(new Rect(er.x + 5f, er.y + 5f, 44f, 44f), elderPerson, eAge, hoverE, true);
                        }
                        else
                        {
                            Art03Chrome.DrawIcon(new Rect(er.x + 14f, er.y + 15f, 24f, 24f), Art03Icon.Crown);
                        }
                        Text(er.x + 56f, er.y + 5f, er.width - 64f, 22f, CitizenName(m.elder), label, Art03Chrome.BrassBright);
                        Text(er.x + 56f, er.y + 28f, er.width - 64f, 20f, $"Староста  •  №{m.elder}  •  с {m.began} мин  •  выборы {m.changes}", small, Art03Chrome.Sage);
                    }
                    if (GUI.Button(er, GUIContent.none, GUIStyle.none))
                    {
                        if (W.Citizen(m.elder) != null) { district041 = false; Visit(m.elder); }
                        else Focus(c.at, 12);
                    }
                    y += 60f;
                }
                else
                {
                    var vr = new Rect(2f, y, cw - 4f, 30f);
                    Art03Chrome.DrawSolid(vr, new Color(0.055f, 0.145f, 0.172f, 0.88f));
                    Art03Chrome.DrawBorder(vr, 1f, Art03Chrome.BrassDim);
                    Art03Chrome.DrawIcon(new Rect(vr.x + 8f, vr.y + 7f, 16f, 16f), Art03Icon.Crown);
                    Text(vr.x + 30f, vr.y, vr.width - 36f, 30f, "Староста  •  вакансия", small, Art03Chrome.Mint);
                    y += 35f;
                }

                if (m != null)
                {
                    Art03Chrome.DrawTrustBar(new Rect(4f, y, cw - 8f, 22f), "Доверие совета", m.trust, small);
                    y += 26f;
                    if (m.previous > 0) Row("Предшественник:  " + CitizenName(m.previous), Art03Chrome.Sage);
                }

                var state = W.story03.states.Find(q => q.id == c.owner && !q.retired);
                if (state != null && int.TryParse(state.Authority.Replace("p/", ""), out int rulerId))
                    Row($"Правитель:  {CitizenName(rulerId)}  •  {state.id}", Art03Chrome.Cream);

                Band("Население  •  текущий год");
                foreach (var k in new[] { c.id, "*" })
                {
                    var r = W.Census041(k);
                    if (r == null) continue;
                    var cr = new Rect(2f, y, cw - 4f, 40f);
                    Art03Chrome.DrawSolid(cr, new Color(0.045f, 0.125f, 0.150f, 0.88f));
                    Art03Chrome.DrawBorder(cr, 1f, Art03Chrome.BrassHair);
                    string scope = k == "*" ? "Регион" : "Город";
                    Text(cr.x + 8f, cr.y + 3f, 170f, 18f, $"{scope}:  {r.start} → {r.end}", small, Art03Chrome.Cream);
                    Text(cr.x + 178f, cr.y + 3f, 180f, 18f, $"+{r.born} рожд.  /  −{r.deaths} смерт.", small, r.deaths > r.born ? Art03Chrome.HungerWarm : Art03Chrome.Mint);
                    Text(cr.x + 8f, cr.y + 20f, cr.width - 16f, 18f, $"Миграция:  прибыло {r.arrivals}   •   выбыло {r.left}", small, Art03Chrome.Sage);
                    y += 45f;
                }

                Band("Решения совета и оборона");
                if (c.id == "c/1")
                {
                    Row(m?.motive ?? "Заявок пока нет", Art03Chrome.Cream, 24f);
                    var b = W.HouseById(m?.current ?? 0) ?? W.houses.FindLast(q => q.opened041 > 0);
                    if (b != null)
                    {
                        string bLabel = $"№{b.id}  {Caption(b.planned)}  •  " + (b.kind == Structure.Site ? $"этап {b.progress}/4" : $"открыто {b.opened041}");
                        if (TapIcon(2f, y, cw - 4f, 30f, bLabel, Art03Icon.Tool, false, false, true))
                        {
                            district041 = false;
                            Select(b.id);
                            Focus(b.at, 10);
                        }
                        y += 35f;
                    }
                    if (!string.IsNullOrEmpty(m?.obstacle))
                    {
                        var ob = new Rect(2f, y, cw - 4f, 26f);
                        Art03Chrome.DrawSolid(ob, new Color(0.22f, 0.14f, 0.06f, 0.90f));
                        Art03Chrome.DrawBorder(ob, 1f, Art03Chrome.EnergyAmber);
                        Text(ob.x + 8f, ob.y, ob.width - 16f, 26f, m.obstacle, small, Art03Chrome.BrassBright);
                        y += 30f;
                    }
                    var gate = W.village041.wall.Find(q => q.gate);
                    if (gate != null)
                    {
                        string gLabel = $"Ворота {gate.at}  •  {(gate.closed ? "закрыты" : "открыты")}  •  охрана #{gate.guard}";
                        if (TapIcon(2f, y, cw - 4f, 30f, gLabel, Art03Icon.Shield, gate.closed, false, true))
                            Focus(gate.at, 8);
                        y += 35f;
                    }
                    Row($"Собрано зерна: {W.ledger.harvested}   •   потери: {W.lostGrain041}", Art03Chrome.Mint);
                }
                else
                {
                    Row($"Построено: {c.buildings.Count}   •   очередь: {c.queue.Count}   •   заданий: {c.jobs.Count}", Art03Chrome.Cream);
                }
                Row(sim.Forecast04(c.id), Art03Chrome.BrassBright);
            }
            else if (tab041 == 1)
            {
                // Free Goods & Treasury Icon Card
                var gr = new Rect(2f, y, cw - 4f, 52f);
                Art03Chrome.DrawSolid(gr, new Color(0.050f, 0.135f, 0.162f, 0.92f));
                Art03Chrome.DrawBorder(gr, 1f, Art03Chrome.BrassHair);
                Text(gr.x + 10f, gr.y + 4f, gr.width - 20f, 20f,
                    $"Еда {sim.Free03(c.id, "food")}   •   Зерно {sim.Free03(c.id, "grain")}   •   Казна {sim.Free03(c.id, "money")}", small, Art03Chrome.Mint);
                Text(gr.x + 10f, gr.y + 26f, gr.width - 20f, 20f,
                    $"Дерево {sim.Free03(c.id, "wood")}   •   Камень {sim.Free03(c.id, "stone")}   •   Цена еды {sim.Price03(c.id, "food", 0)}", small, Art03Chrome.Cream);
                y += 58f;

                var tech = c.knowledge.OrderByDescending(q => q.xp).Take(3).Select(q => sim.DiscoveryName03(q.key) + " " + q.xp);
                Row("Навыки:  " + string.Join("   •   ", tech), Art03Chrome.Sage, 28f);

                Band("Торговые пути");
                foreach (var r in f.roads.Where(q => q.a == c.id || q.b == c.id).Take(4))
                {
                    Color rc = r.closed ? new Color(0.88f, 0.42f, 0.34f) : r.unsafeRoad ? Art03Chrome.EnergyAmber : Art03Chrome.Mint;
                    string st = r.closed ? "закрыто" : r.unsafeRoad ? "опасно" : "открыто";
                    Row($"{r.id}  {r.a} → {r.b}  •  {r.minutes} мин  •  {st}", rc);
                }

                Band("Караваны и отряды");
                if (f.trips.Count > 0)
                {
                    trip041 %= f.trips.Count;
                    var t = f.trips[trip041];
                    string tLabel = $"{t.Account} {Status041(t.type)} {t.from}→{t.goal} · {sim.Position03(t)}";
                    if (TapIcon(2f, y, 294f, 30f, tLabel, Art03Icon.Road, false, false, true))
                        Focus(sim.Position03(t), 9);
                    if (Tap(300f, y, 66f, 30f, "Ещё")) trip041++;
                    y += 35f;
                    Row($"{Status041(t.phase)}  •  людей {t.party.Count}  •  пайки {t.rations}  •  {Status041(t.item)} {t.amount}", Art03Chrome.Cream);
                    if (t.type == "cart")
                        Row($"{(t.aid041 ? "Помощь" : "Торговля")}  •  платит {t.Payer041}  •  резерв {t.escrow}", Art03Chrome.Mint);
                }
                else
                {
                    Row("Сейчас в пути никого нет", Art03Chrome.Muted);
                }

                var last = f.orders.FindLast(q => q.kind == "Transfer" || q.key == "relief");
                if (last != null)
                    Row($"Заказ №{last.id}  •  {Status041(last.status)} ({Status041(last.result)})", Art03Chrome.Sage);
            }
            else if (tab041 == 2)
            {
                var center = Flight04.Position(W.camera);
                var hazard = n.hazards.FindLast(q => q.town == c.id && q.end == 0);
                if (TapIcon(2f, y, cw - 4f, 32f, sim.Forecast04(c.id), hazard != null ? Art03Icon.Fire : Art03Icon.Sun, hazard != null, false, true))
                    Focus(hazard?.at ?? c.at, 11);
                y += 37f;

                var ecoRect = new Rect(2f, y, cw - 4f, 44f);
                Art03Chrome.DrawSolid(ecoRect, new Color(0.046f, 0.128f, 0.155f, 0.90f));
                Art03Chrome.DrawBorder(ecoRect, 1f, Art03Chrome.BrassHair);
                Text(ecoRect.x + 8f, ecoRect.y + 3f, ecoRect.width - 16f, 19f,
                    $"Вода {n.waterReserve}%   •   Дикие {n.wild}   •   Овцы {W.animals.Count(q => q.species == Species.Sheep)}", small, Art03Chrome.Cream);
                Text(ecoRect.x + 8f, ecoRect.y + 22f, ecoRect.width - 16f, 19f,
                    $"Ремонт {n.restored}/{n.damage}   •   Дерево {n.wood}  Камень {n.stone}  Труд {n.labor} мин", small, Art03Chrome.Sage);
                y += 50f;

                Band($"Кисти стихий  •  центр {center}");
                float bw = (cw - 12f) / 3f;
                for (int i = 0; i < 6; i++)
                {
                    float bx = 2f + (i % 3) * (bw + 4f);
                    float by = y + (i / 3) * 35f;
                    if (TapIcon(bx, by, bw, 31f, titles041[i], brushIcons041[i], tool041 == i, false, true))
                        tool041 = i;
                }
                y += 74f;

                // Strength / Radius / Price controls
                float pBtnW = (cw - 12f) / 3f;
                if (Tap(2f, y, pBtnW, 29f, "Сила " + strength041))
                    strength041 = strength041 >= 1000 ? 200 : strength041 + 200;
                if (Tap(6f + pBtnW, y, pBtnW, 29f, "Радиус " + n.radius))
                    n.radius = (n.radius + 1) % 6;
                if (Tap(10f + pBtnW * 2f, y, pBtnW, 29f, n.sandbox ? "Бесплатно" : "Цена ×" + n.cost, n.sandbox))
                {
                    if (n.sandbox) { n.sandbox = false; n.cost = 1; }
                    else if (n.cost >= 3) n.sandbox = true;
                    else n.cost++;
                }
                y += 35f;

                string key = brushes041[tool041];
                var patient = key == "heal" ? sim.Person03(selected) : null;
                var at = patient?.at ?? center;
                var p = sim.PreviewNature04(key, at, strength041, n.radius);

                // Push live terrain brush ring preview to WorldView!
                SetTerrainBrushPreview041(at, key == "heal" ? 0 : n.radius, key);

                bool allowed = p.cells.Count > 0 && p.price <= n.power && (key != "heal" || (patient != null && !patient.dead && patient.health < 100));
                string warningMsg = key == "heal"
                    ? (patient?.Name ?? "Сначала выберите жителя")
                    : p.risk == "blocked" ? "Место занято"
                    : p.risk == "no_stock" ? "Не хватает сил"
                    : p.risk;
                if ((key == "raise" || key == "lower") && string.IsNullOrEmpty(warningMsg))
                    warningMsg = "Создаст откат before-terrain-04.genesis";

                // Cost, Area & Warning Card
                var costCard = new Rect(2f, y, cw - 4f, string.IsNullOrEmpty(warningMsg) ? 34f : 58f);
                Art03Chrome.DrawSolid(costCard, allowed ? new Color(0.052f, 0.148f, 0.172f, 0.92f) : new Color(0.18f, 0.11f, 0.08f, 0.92f));
                Art03Chrome.DrawBorder(costCard, 1f, allowed ? Art03Chrome.Brass : Art03Chrome.EnergyAmber);
                Text(costCard.x + 8f, costCard.y + 5f, costCard.width - 16f, 22f,
                    $"Клеток: {p.cells.Count}   •   Цена: {p.price}   •   Силы: {n.power}", small, p.price <= n.power ? Art03Chrome.Mint : Art03Chrome.HungerWarm);
                if (!string.IsNullOrEmpty(warningMsg))
                    Text(costCard.x + 8f, costCard.y + 28f, costCard.width - 16f, 26f, warningMsg, small, allowed ? Art03Chrome.BrassBright : Art03Chrome.EnergyAmber);
                y += costCard.height + 6f;

                if (allowed)
                {
                    if (TapIcon(2f, y, cw - 4f, 34f, "Применить  •  " + titles041[tool041], brushIcons041[tool041], false, true))
                    {
                        try
                        {
                            if (key == "raise" || key == "lower") Save.Write(FileAt("before-terrain"), W);
                            var local = f.cities.OrderBy(q => q.at.Distance(at)).First();
                            long id = sim.Intervene04(key, at, strength041, patient == null ? "" : "p/" + patient.id, local.id);
                            order041 = $"Заявка №{id}  •  на следующем часу";
                        }
                        catch (Exception ex)
                        {
                            order041 = "Не удалось записать копию";
                            Debug.LogException(ex);
                        }
                    }
                }
                else
                {
                    var dis = new Rect(2f, y, cw - 4f, 32f);
                    Art03Chrome.DrawSolid(dis, new Color(0.04f, 0.095f, 0.115f, 0.72f));
                    Art03Chrome.DrawBorder(dis, 1f, new Color(Art03Chrome.BrassDim.r, Art03Chrome.BrassDim.g, Art03Chrome.BrassDim.b, 0.35f));
                    Text(dis.x, dis.y, dis.width, dis.height, "Применить недоступно", small, Art03Chrome.Muted);
                }
                y += 38f;

                var receipt = n.receipts.LastOrDefault(r => brushes041.Contains(r.key));
                if (W.exchange04.requests.Exists(q => q.actor == "player") && !string.IsNullOrEmpty(order041))
                    Row(order041, Art03Chrome.BrassBright);
                if (receipt != null)
                    Row($"Квитанция №{receipt.id}: {Status041(receipt.status)} ({Status041(receipt.result)}) • {receipt.delivered}", Art03Chrome.Mint);
            }

            extent041 = y + 6f;
            GUI.EndScrollView();
            GUI.EndGroup();
        }
    }
}
