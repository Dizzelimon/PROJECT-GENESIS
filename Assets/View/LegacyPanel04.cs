using System;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        void LegacyPanel(Person p)
        {
            var a = sim.Beliefs04;
            var profile = a.Profile(p.id);
            if (profile == null)
            {
                Line(ru["noRecords04"]);
                return;
            }

            // 1. Dynasty & Culture Crest Card
            var dynasty = a.Dynasty(p.id);
            var custom = a.Culture(p.id);
            if (dynasty.Length >= 4 || custom != null)
            {
                float cardH = (dynasty.Length >= 4 ? 24f : 0f) + (custom != null ? 44f : 0f) + 12f;
                var cr = new Rect(2f, row, 288f, cardH);
                Art03Chrome.DrawSolid(cr, new Color(0.055f, 0.150f, 0.180f, 0.92f));
                Art03Chrome.DrawBorder(cr, 1f, Art03Chrome.BrassDim);
                float cy = cr.y + 6f;
                if (dynasty.Length >= 4)
                {
                    Art03Chrome.DrawIcon(new Rect(cr.x + 8f, cy + 2f, 16f, 16f), Art03Icon.Shield);
                    Text(cr.x + 28f, cy, cr.width - 36f, 22f, ru["family04"] + " • " + dynasty[1], small, Art03Chrome.BrassBright);
                    cy += 24f;
                }
                if (custom != null)
                {
                    Text(cr.x + 10f, cy, cr.width - 20f, 20f, ru["custom04"] + " • " + custom.name, small, Art03Chrome.Cream);
                    Text(cr.x + 10f, cy + 20f, cr.width - 20f, 20f, custom.feast + " · " + custom.rite, small, Art03Chrome.Mint);
                }
                row += cardH + 8f;
            }

            // 2. Belief / Faith Symbol Header Card
            var faith = a.Belief(p.id);
            if (faith != null)
            {
                float teachH = Mathf.Max(20f, small.CalcHeight(new GUIContent(faith.teaching), 268f) + 4f);
                float fh = 32f + teachH;
                var fr = new Rect(2f, row, 288f, fh);
                Art03Chrome.DrawSolid(fr, new Color(0.085f, 0.165f, 0.175f, 0.94f));
                Art03Chrome.DrawBorder(fr, 1.2f, Art03Chrome.Brass);
                Art03Chrome.DrawIcon(new Rect(fr.x + 8f, fr.y + 6f, 16f, 16f), Art03Icon.Scroll);
                Text(fr.x + 28f, fr.y + 4f, fr.width - 36f, 22f, ru["faith04"] + " • " + faith.symbol, small, Art03Chrome.BrassBright);
                Text(fr.x + 10f, fr.y + 26f, fr.width - 20f, teachH, faith.teaching, small, Art03Chrome.Cream);
                row += fh + 8f;
            }

            // 3. Visual Emotion & Memory Bars (hope, gratitude, attachment, fear, grief)
            SectionHeading("Отклик и чувства");
            Art03Chrome.DrawEmotionBar(new Rect(2f, row, 288f, 21f), ru["hope041"], profile.hope, Art03Chrome.HealthGreen, small); row += 23f;
            Art03Chrome.DrawEmotionBar(new Rect(2f, row, 288f, 21f), ru["gratitude041"], profile.gratitude, Art03Chrome.EnergyAmber, small); row += 23f;
            Art03Chrome.DrawEmotionBar(new Rect(2f, row, 288f, 21f), ru["attachment041"], profile.attachment, Art03Chrome.MoodSky, small); row += 23f;
            Art03Chrome.DrawEmotionBar(new Rect(2f, row, 288f, 21f), ru["fear041"], profile.fear, Art03Chrome.HungerWarm, small); row += 23f;
            Art03Chrome.DrawEmotionBar(new Rect(2f, row, 288f, 21f), ru["grief041"], profile.grief, new Color(0.64f, 0.56f, 0.78f, 1f), small); row += 26f;

            if (!string.IsNullOrWhiteSpace(profile.reason))
            {
                float rh = Mathf.Max(26f, small.CalcHeight(new GUIContent(profile.reason), 272f) + 10f);
                var rr = new Rect(2f, row, 288f, rh);
                Art03Chrome.DrawSolid(rr, new Color(0.058f, 0.155f, 0.184f, 0.90f));
                Art03Chrome.DrawBorder(rr, 1f, Art03Chrome.BrassHair);
                Text(rr.x + 8f, rr.y + 4f, rr.width - 16f, rh - 8f, profile.reason, small, Art03Chrome.BrassBright);
                row += rh + 8f;
            }

            if (p.heirId > 0)
            {
                SectionHeading(ru["heir04"]);
                Link(p.heirId, "", true);
                if (selected != p.id) return;
            }

            var tales = a.Knowledge(p.id);
            if (tales.Length > 0)
            {
                SectionHeading(ru["stories04"]);
                foreach (string tale in tales)
                {
                    float th = Mathf.Max(24f, small.CalcHeight(new GUIContent(tale), 272f) + 8f);
                    var tr = new Rect(2f, row, 288f, th);
                    Art03Chrome.DrawSolid(tr, new Color(0.044f, 0.120f, 0.146f, 0.85f));
                    Art03Chrome.DrawBorder(tr, 1f, Art03Chrome.BrassHair);
                    Text(tr.x + 8f, tr.y + 3f, tr.width - 16f, th - 6f, tale, small, Art03Chrome.Cream);
                    row += th + 5f;
                }
            }

            var events = a.Biography(p.id);
            if (events.Length > 0)
            {
                SectionHeading(ru["bio"]);
                for (int i = events.Length - 1; i >= Math.Max(0, events.Length - 10); i--)
                {
                    string dateStr = Date(W.DayAtMinute(events[i].minute));
                    string text = events[i].text;
                    float eh = Mathf.Max(22f, small.CalcHeight(new GUIContent(text), 274f) + 4f);
                    var er = new Rect(2f, row, 288f, eh + 22f);
                    Art03Chrome.DrawSolid(er, new Color(0.044f, 0.118f, 0.144f, 0.84f));
                    Art03Chrome.DrawBorder(er, 1f, Art03Chrome.BrassHair);
                    Text(er.x + 8f, er.y + 3f, er.width - 16f, 18f, dateStr, small, Art03Chrome.Mint);
                    Text(er.x + 8f, er.y + 20f, er.width - 16f, eh, text, small, Art03Chrome.Cream);
                    row += eh + 27f;
                }
            }
        }

        // Rebuild this public feed only when the simulation publishes another hour.
        World feedOwner;
        int feedHour = -1;
        StoryRow03[] feed;
        Mark04[] milestones;

        void ChroniclesPanel(float h)
        {
            int hour = W.minute / 60;
            if (feedOwner != W || feedHour != hour)
            {
                feedOwner = W;
                feedHour = hour;
                feed = new Chronicle03(W).Recent(20);
                var all = W.beliefs04.events;
                int count = 0;
                var recent = new Mark04[12];
                for (int i = all.Count - 1; i >= 0 && count < recent.Length; i--)
                {
                    var item = all[i];
                    if (item.kind == "kin" || item.kind == "city" || item.kind == "rule" ||
                        item.kind == "war" || item.kind == "watch") continue;
                    recent[count++] = item.Copy();
                }
                Array.Resize(ref recent, count);
                milestones = recent;
            }

            BeginRows(96f, h - 108f);
            if (milestones.Length == 0 && feed.Length == 0) Line(ru["noRecords04"]);

            foreach (var item in milestones)
            {
                float th = Mathf.Max(24f, small.CalcHeight(new GUIContent(item.text), 274f) + 6f);
                var mr = new Rect(2f, row, 288f, th + 24f);
                Art03Chrome.DrawSolid(mr, new Color(0.048f, 0.128f, 0.155f, 0.88f));
                Art03Chrome.DrawBorder(mr, 1f, Art03Chrome.BrassHair);
                Text(mr.x + 8f, mr.y + 4f, mr.width - 16f, 18f, Date(W.DayAtMinute(item.minute)), small, Art03Chrome.Mint);
                Text(mr.x + 8f, mr.y + 22f, mr.width - 16f, th, item.text, small, Art03Chrome.Cream);
                row += th + 28f;

                if (item.located && RowButton(ru["location"])) { JumpTo(new Cell(item.x, item.z)); break; }
                if (item.actor.StartsWith("p/", StringComparison.Ordinal) &&
                    int.TryParse(item.actor.Substring(2), out int id)) Link(id, "");
                if (!journal) break;
            }

            if (journal && feed.Length > 0) SectionHeading(ru["public04"]);
            foreach (var entry in feed)
            {
                if (!journal) break;
                float th = Mathf.Max(24f, small.CalcHeight(new GUIContent(entry.text), 274f) + 6f);
                var er = new Rect(2f, row, 288f, th + 24f);
                Art03Chrome.DrawSolid(er, new Color(0.046f, 0.125f, 0.152f, 0.88f));
                Art03Chrome.DrawBorder(er, 1f, Art03Chrome.BrassHair);
                Text(er.x + 8f, er.y + 4f, er.width - 16f, 18f, entry.date, small, Art03Chrome.BrassBright);
                Text(er.x + 8f, er.y + 22f, er.width - 16f, th, entry.text, small, Art03Chrome.Cream);
                row += th + 28f;

                foreach (string key in entry.links)
                {
                    if (!key.StartsWith("p/", StringComparison.Ordinal) || !int.TryParse(key.Substring(2), out int id)) continue;
                    Link(id, "");
                    break;
                }
            }
            EndRows();
        }
    }
}
