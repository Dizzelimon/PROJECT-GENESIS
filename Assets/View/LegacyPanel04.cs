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
            if (profile == null) { Line(ru["noRecords04"]); return; }
            var dynasty = a.Dynasty(p.id);
            if (dynasty.Length >= 4) Line(ru["family04"] + " • " + dynasty[1],true);
            var custom = a.Culture(p.id);
            if (custom != null)
            {
                Line(ru["custom04"] + " • " + custom.name);
                Line(custom.feast + " · " + custom.rite);
            }
            var faith = a.Belief(p.id);
            if (faith != null)
            {
                Line(ru["faith04"] + " • " + faith.symbol,true);
                Line(faith.teaching);
            }
            Line(string.Format(ru["emotions04"],profile.hope,profile.fear,profile.grief));
            Line(string.Format(ru["thanks04"],profile.gratitude,profile.attachment));
            Line(profile.reason,true);
            if (p.heirId > 0)
            {
                Line(ru["heir04"],true);
                Link(p.heirId,"",true);
                if (selected != p.id) return;
            }
            var tales = a.Knowledge(p.id);
            if (tales.Length > 0) Line(ru["stories04"],true);
            foreach (string tale in tales) Line(tale);
            var events = a.Biography(p.id);
            for (int i=events.Length-1; i>=Math.Max(0,events.Length-10); i--)
                Line(Date(W.DayAtMinute(events[i].minute)) + " · " + events[i].text);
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
                for (int i=all.Count-1;i>=0 && count<recent.Length;i--)
                {
                    var item = all[i];
                    if (item.kind == "kin" || item.kind == "city" || item.kind == "rule" ||
                        item.kind == "war" || item.kind == "watch") continue;
                    recent[count++] = item.Copy();
                }
                Array.Resize(ref recent,count);
                milestones = recent;
            }
            BeginRows(101,h-112);
            if (milestones.Length == 0 && feed.Length == 0) Line(ru["noRecords04"]);
            foreach (var item in milestones)
            {
                Line(Date(W.DayAtMinute(item.minute)),true);
                Line(item.text);
                if (item.located && RowButton(ru["location"])) { JumpTo(new Cell(item.x,item.z)); break; }
                if (item.actor.StartsWith("p/",StringComparison.Ordinal) &&
                    int.TryParse(item.actor.Substring(2),out int id)) Link(id,"");
                if (!journal) break;
            }
            if (journal && feed.Length>0) Line(ru["public04"],true);
            foreach (var entry in feed)
            {
                if (!journal) break;
                Line(entry.date,true);
                Line(entry.text);
                foreach (string key in entry.links)
                {
                    if (!key.StartsWith("p/",StringComparison.Ordinal) || !int.TryParse(key.Substring(2),out int id)) continue;
                    Link(id,"");
                    break;
                }
            }
            EndRows();
        }
    }
}
