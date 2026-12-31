using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Genesis
{
    // Pure text input. A Unity host and a replay tool can use the very same asset.
    public sealed class StoryRules03
    {
        internal readonly Dictionary<string, string[]> families = new Dictionary<string, string[]>();
        readonly Dictionary<string, string[]> paths = new Dictionary<string, string[]>();
        internal readonly Dictionary<string, string> endings = new Dictionary<string, string>();
        internal static readonly string[] Effects = { "accord", "rift", "pledge", "reform", "challenge", "guild", "strike", "quell", "mutiny" };
        static readonly string[] Triggers = { "Legacy", "TradeLost", "Fire", "Shortage", "Triangle", "Lesson",
            "Work", "Route", "Gossip", "Union", "Division", "Battle", "Discovery", "Feud", "Guardian", "Build" };
        public int Count => families.Count;
        public StoryRules03(string source)
        {
            int number = 0;
            foreach (var row in source.TrimStart('\uFEFF').Split('\n'))
            {
                number++;
                var s = row.Trim();
                if (s.Length == 0 || s[0] == '#') continue;
                string[] f = s.Split('|').Select(x => x.Trim()).ToArray();
                if (f.Any(string.IsNullOrEmpty)) throw new InvalidDataException("Пустое поле, строка " + number);
                if (f[0] == "family" && f.Length == 9 && Triggers.Contains(f[2]) &&
                    f[3].Split(',').Length == 2 && f[3].Split(',').All(r => !string.IsNullOrWhiteSpace(r)) &&
                    !families.ContainsKey(f[1])) families.Add(f[1], f);
                else if (f[0] == "path" && f.Length == 5 && !paths.ContainsKey(f[1])) paths.Add(f[1], f);
                else if (f[0] == "end" && f.Length == 3 && Effects.Contains(f[1]) && !endings.ContainsKey(f[1])) endings.Add(f[1], f[2]);
                else throw new InvalidDataException("Некорректная запись, строка " + number);
            }
            var seen = new HashSet<string>();
            var ends = new HashSet<string>();
            void Walk(string name, HashSet<string> stack, HashSet<string> local)
            {
                if (!name.StartsWith("@", StringComparison.Ordinal))
                {
                    if (!endings.ContainsKey(name)) throw new InvalidDataException("Нет исхода " + name);
                    ends.Add(name);
                    local.Add(name);
                    return;
                }
                if (!paths.TryGetValue(name.Substring(1), out var path)) throw new InvalidDataException("Нет пути " + name);
                if (!stack.Add(name) || stack.Count > 4) throw new InvalidDataException("Цикл или глубина " + name);
                seen.Add(name);
                foreach (string edge in path.Skip(2)) Walk(edge, stack, local);
                stack.Remove(name);
            }
            foreach (var f in families.Values)
            {
                var local = new HashSet<string>();
                foreach (var path in new[] { f[6], f[8] }) Walk("@" + path, new HashSet<string>(), local);
                if (local.Count < 2) throw new InvalidDataException("Нет развилки " + f[1]);
            }
            if (!families.ContainsKey("cargo") || seen.Count != paths.Count || ends.Count != endings.Count)
                throw new InvalidDataException("Потерянная завязка или недостижимый исход");
        }
        internal string[] For(string trigger, int turn)
        {
            var available = families.Values.Where(x => x[2] == trigger).OrderBy(x => x[1], StringComparer.Ordinal).ToList();
            return available.Count == 0 ? null : available[turn % available.Count];
        }
        internal string Edge(string path, int choice) => paths[path][choice + 2];
    }

    public sealed partial class StoryDirector03
    {
        StoryRules03 rules;
        public void Configure(StoryRules03 catalog) => rules = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }
}
