using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        // code | workshop discipline | prerequisite | practice | adoption hours | localised name
        public const string Discoveries03 =
            "plough|farm||8|6|Лемех\nrotation|farm|plough|14|12|Севооборот\nirrigation|farm|rotation|20|24|Орошение\n" +
            "stones|storage||6|6|Жернова\ncellar|storage|stones|12|12|Погреб\nsalt|storage|cellar|20|24|Засолка\n" +
            "saw|build||6|4|Рамная пила\nframe|build|saw|12|8|Каркас\nmasonry|build|frame|18|12|Кладка\n" +
            "mine|metal||6|6|Штольни\nsmelt|metal|mine|12|8|Горн\nsteel|metal|smelt|18|18|Закалка\n" +
            "wheel|haul||6|4|Обод\naxle|haul|wheel|14|8|Вагоны\nescort|haul|axle|18|12|Дозоры\n" +
            "ration|army||6|6|Сухари\ndrill|army|ration|12|12|Строй\nsiege|army|drill|20|24|Осадное дело";

        public sealed class Idea03
        {
            public string key, field, requires, name;
            public int xp, hours;
        }
        List<Idea03> ideas03 = Parse03(Discoveries03);
        public string DiscoveryName03(string key)=>ideas03.Find(x=>x.key==key)?.name??key;
        public void LoadFrontier03(string rows) => ideas03 = Parse03(rows);
        static List<Idea03> Parse03(string rows)
        {
            var list = new List<Idea03>();
            foreach (string line in rows.Trim().Split('\n'))
            {
                var a = line.Trim().Split('|');
                if (a.Length != 6 || a[0] == "" || a[5] == "" || list.Any(x => x.key == a[0]) ||
                    !new[] { "farm", "storage", "build", "metal", "haul", "army" }.Contains(a[1]) ||
                    !int.TryParse(a[3], out int xp) || xp < 1 || xp > 10000 ||
                    !int.TryParse(a[4], out int hours) || hours < 1 || hours > 720)
                    throw new FormatException(line);
                list.Add(new Idea03 { key = a[0], field = a[1], requires = a[2], xp = xp, hours = hours, name = a[5] });
            }
            foreach (var idea in list)
            {
                string key = idea.requires;
                var seen = new HashSet<string>();
                while (key != "")
                {
                    if (!seen.Add(key))
                        throw new FormatException("cycle " + key);
                    key = list.Find(x => x.key == key)?.requires ?? throw new FormatException("requires " + key);
                }
            }
            return list;
        }

        void Learn03(City03 c, Idea03 idea, int worker, int points, string source, long cause)
        {
            if (idea == null || Knows03(c, idea.key) || idea.requires != "" && !Knows03(c, idea.requires))
                return;
            var k = c.knowledge.Find(q => q.key == idea.key);
            if (k == null)
            {
                k = new Study03 { key = idea.key, carrier = worker, source = source, cause = cause };
                c.knowledge.Add(k);
            }
            if (k.due != 0)
                return;
            if (k.carrier != worker && Person03(k.carrier)?.dead == false)
            {
                k.mentor = k.carrier;
                points++;
            }
            k.carrier = worker;
            k.xp = Math.Min(idea.xp, k.xp + points);
            if (k.xp == idea.xp)
                k.due = checked(w.minute + idea.hours * 60);
        }
        void Study03(City03 c, string field, int worker, int points)
        {
            var idea = ideas03.Find(x => x.field == field && !Knows03(c, x.key) &&
                (x.requires == "" || Knows03(c, x.requires)));
            Learn03(c, idea, worker, points, c.id, 0);
        }
        void ExchangeIdeas03(City03 a, City03 b, int trader)
        {
            Study03(a, "haul", trader, 3);
            Study03(b, "haul", trader, 3);
            foreach (var idea in ideas03)
            {
                var source = Knows03(a, idea.key) ? a : b;
                var dest = source == a ? b : a;
                if (!Knows03(source, idea.key) || Knows03(dest, idea.key))
                    continue;
                var mentor = source.knowledge.Find(q => q.key == idea.key);
                Learn03(dest, idea, trader, 4, source.id, mentor.cause);
                break;
            }
        }
        void HomePractice03(City03 c)
        {
            void Practice(string field, Job job, int actual, ref int previous)
            {
                if (actual <= previous)
                    return;
                var worker = w.people.Where(p => !p.dead && p.job == job)
                    .OrderByDescending(p => p.Skill(job)).ThenBy(p => p.id).FirstOrDefault();
                if (worker != null)
                    Study03(c, field, worker.id, Math.Min(3, actual - previous));
                previous = actual;
            }
            Practice("farm", Job.Farmer, w.ledger.harvested, ref c.harvestMark);
            Practice("storage", Job.Farmer, w.ledger.ground, ref c.flourMark);
            Practice("metal", Job.Mason, w.ledger.toolsMade, ref c.toolMark);
            Practice("build", Job.Builder, w.ledger.construction, ref c.buildMark);
        }

        void Adopt03()
        {
            foreach (var c in F03.cities)
                foreach (var k in c.knowledge)
                {
                    if (k.learned > 0 || k.due == 0 || k.due > w.minute)
                        continue;
                    var host = Residents03(c).FirstOrDefault(p => !p.dead && p.Adult(w.Day));
                    if (host == null)
                        continue;
                    if (Person03(k.carrier)?.dead != false)
                    {
                        k.carrier = host.id;
                        k.due = w.minute + 360;
                        continue;
                    }
                    k.learned = w.minute;
                    var x = Emit03("Discovery", "p/" + k.carrier, k.source, c.id, k.key, k.xp, k.cause);
                    k.cause = x.id;
                    if (k.mentor > 0)
                        x.participants.Add("p/" + k.mentor);
                    x.participants.Add(P03(host));
                }
        }
    }
}
