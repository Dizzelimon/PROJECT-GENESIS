using System;
using System.Collections.Generic;
namespace Genesis
{
    public sealed class Words
    {
        readonly Dictionary<string, string> data = new Dictionary<string, string>();
        public Words(string table)
        {
            foreach (var row in table.Split('\n'))
            {
                int i = row.IndexOf('=');
                if (i > 0)
                    data[row.Substring(0, i)] = row.Substring(i + 1).Trim();
            }
        }
        public string this[object key] => data.TryGetValue(key.ToString(), out var value) ? value : key.ToString();
    }

    public interface IIdentitySource
    {
        void Initialize(World w);
        string Epithet(Person p);
    }
    public interface IChildNames
    {
        string Given(World w, Person child);
    }
    public sealed class Names : IIdentitySource, IChildNames
    {
        readonly Words text;
        readonly string[] rows;
        public Names(string cultures, Words text)
        {
            this.text = text;
            rows = cultures.Trim().Split('\n');
        }
        public void Initialize(World w)
        {
            int main = w.Roll(rows.Length);
            var used = new HashSet<string>();
            var clans = new Dictionary<int, string>();
            foreach (var p in w.people)
            {
                var row = rows[w.Roll(7) == 0 ? w.Roll(rows.Length) : main].Trim().Split('|');
                string Pick(int n)
                {
                    string[] parts = row[n].Split(n == 7 ? '*' : ' ');
                    return parts[w.Roll(parts.Length)];
                }
                p.origin = row[0];
                if (!clans.TryGetValue(p.home, out p.clan))
                {
                    p.clan = Pick(3);
                    clans[p.home] = p.clan;
                }
                for (int attempt = 0; ; attempt++)
                {
                    string first = attempt < 3 && w.Roll(4) > 0 ? Pick(p.female ? 2 : 1) : Pick(4) + Pick(p.female ? 6 : 5);
                    p.first = first + (attempt >= 10 ? " " + p.id : "");
                    if (used.Add(p.Name))
                        break;
                }
                w.Record(text, "Birth", p, null, p.origin, p.birth * 1440);
                w.Record(text, "Profession", p, null, text[p.job]);
            }
            var towns = rows[main].Trim().Split('|')[7].Split('*');
            w.name = towns[w.Roll(towns.Length)];
            w.events.Sort((a, b) => a.when.CompareTo(b.when));
        }
        public string Given(World w, Person child)
        {
            var row = (Array.Find(rows, r => r.StartsWith(child.origin + "|", StringComparison.Ordinal)) ?? rows[0]).Split('|');
            string Part(int i)
            {
                var parts = row[i].Split(' ');
                return parts[w.Roll(parts.Length)];
            }
            for (int i = 0; i < 12; i++)
            {
                string name = i < 3 ? Part(child.female ? 2 : 1) : Part(4) + Part(child.female ? 6 : 5);
                if (!w.people.Exists(p => p.clan == child.clan && p.first == name))
                    return name;
            }
            return Part(child.female ? 2 : 1) + " " + child.id;
        }
        public string Epithet(Person p) => p.helps >= 4 ? text["KindName"] : p.sheep >= 14 ? text["SheepName"] : p.harvests >= 8 ? text["CropName"] : "";
    }
    [Serializable]
    public class Entry
    {
        public int when, a, b;
        public Cell place;
        public string kind, description;
    }
    public partial class Person
    {
        public List<Entry> memories = new List<Entry>();
    }
    public partial class World
    {
        public List<Entry> events = new List<Entry>();
        static void Remember(List<Entry> book, Entry e, int cap)
        {
            if (book.Count >= cap)
            {
                bool Vital(string k) => k == "Birth" || k == "Named" || k == "Death" || k == "Died" ||
                    k == "Parent" || k == "Guardian" || k == "Union" || k == "Grown" || k == "Legacy";
                int first = book.FindIndex(v => v.kind == "Meet" || v.kind == "Aid");
                if (first < 0)
                    first = book.FindIndex(v => !Vital(v.kind));
                if (first < 0 && !Vital(e.kind))
                    return;
                book.RemoveAt(Math.Max(0, first));
            }
            book.Add(e);
        }
        public void Record(Words t, string kind, Person p, Person other = null, string detail = null, int? when = null, string before = null)
        {
            if (kind == "Aid" && p.memories.Exists(v => v.b == other.id && v.kind == kind && minute - v.when < 1440))
                return;
            var e = new Entry
            {
                when = when ?? minute,
                a = p.id,
                b = other?.id ?? 0,
                place = p.at,
                kind = kind,
                description = string.Format(t[kind], before ?? p.Name, detail ?? other?.Name ?? "")
            };
            Remember(events, e, 360);
            Remember(p.memories, e, 32);
            if (other != null)
                Remember(other.memories, e, 32);
        }
    }
}
