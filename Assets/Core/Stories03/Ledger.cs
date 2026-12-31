using System;
using System.Collections.Generic;

namespace Genesis
{
    public partial class World
    {
        public StoryBook03 story03 = new StoryBook03();

        // The existing history manager protects milestones when trimming memories.
        internal void Recall03(Person p, string line)
        {
            if (p == null) return;
            Remember(p.memories, new Entry { when = minute, place = p.at, a = p.id,
                kind = "Chronicle", description = line }, 32);
        }
    }

    [Serializable]
    public sealed partial class StoryBook03
    {
        public int schema = 1, lastHour = -1;
        public uint rng;
        public List<long> processed = new List<long>();
        public List<Town03> towns = new List<Town03>();
        public List<Road03> roads = new List<Road03>();
        public List<Voice03> voices = new List<Voice03>();
        public List<Thread03> pending = new List<Thread03>();
        public List<Page03> pages = new List<Page03>();
        public List<Secret03> secrets = new List<Secret03>();
        public List<string> diagnostics = new List<string>();
    }

    [Serializable]
    public sealed class Town03
    {
        public string id = "", name = "", owner = "", occupying = "";
        public int people, stamp, tension;
        public long food, money;
        public List<string> leaders = new List<string>();
    }

    [Serializable]
    public sealed class Road03
    {
        public string id = "", a = "", b = "", access = "";
        public int minutes, stamp;
        public string Other(string town) => a == town ? b : b == town ? a : "";
    }

    [Serializable]
    public sealed partial class Voice03
    {
        public string id = "", town = "c/1", status = "resident", name = "";
        public int age, stamp = -1;
        public bool Available => age >= 16 && status == "resident";
    }

    [Serializable]
    public sealed class Thread03
    {
        public long chain, last, order, related, quantity;
        public int start, due, expires, stage;
        public string family = "", town = "", lead = "", other = "", witness = "", judge = "";
        public string route = "", plan = "", outcome = "", obstacle = "", ally = "";
    }

    [Serializable]
    public sealed class Page03
    {
        public long id, chain, cause, related;
        public int minute;
        public string family = "", kind = "", town = "", line = "", certainty = "fact";
        public List<string> actors = new List<string>(), audience = new List<string>();
        public List<Option03> options = new List<Option03>();
    }

    [Serializable]
    public sealed class Option03
    {
        public string key = "", label = "";
        public int goal, risk, loyalty, temper, need, distance, chance;
        public int Score => goal - risk + loyalty + temper + need - distance + chance;
    }

    [Serializable]
    public sealed partial class Secret03
    {
        public long fact;
        public int expires, proof;
        public string source = "", suspect = "", truth = "", claim = "", verdict = "";
        public List<Belief03> know = new List<Belief03>();
    }

    [Serializable]
    public sealed class Belief03
    {
        public string who = "", from = "", version = "";
        public int confidence, minute;
    }
}
