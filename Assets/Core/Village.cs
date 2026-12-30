using System;
using System.Collections.Generic;

namespace Genesis
{
    public enum Structure
    {
        Hearth, Well, Depot, Home, Field, Site
    }
    public enum Job
    {
        Farmer, Mason, Woodcutter, Builder, Shepherd, Child
    }
    public enum Trait
    {
        Diligent, Sociable, Gentle, Quiet, Hardy
    }
    public enum ActionKind
    {
        Decide, Drink, Eat, Sleep, Rest, Chop, Mine, Plant, Harvest, Deliver, Build, Chat, Help, Tend, Care, Learn
    }
    public enum Species
    {
        Sheep, Deer, Boar, Hare, Fox
    }
    [Serializable]
    public class House
    {
        public int id, style, growth, progress;
        public Structure kind;
        public Cell at;
        public Cell Door => at.Offset(0, -2);
    }
    [Serializable]
    public class Animal
    {
        public int id;
        public Species species;
        public Cell at, range;
    }
    [Serializable]
    public class Bond
    {
        public int id, affinity;
    }
    [Serializable]
    public partial class Person
    {
        public int id, birth, look, home;
        public bool female, dead;
        public string first, clan, nick = "", title = "", origin;
        public string Name => (title.Length == 0 ? "" : title + " ") + first + " " + clan + (nick.Length == 0 ? "" : " «" + nick + "»");
        public Job job;
        public Trait trait;
        public Cell at, target;
        public int health = 100, hunger, thirst, fatigue, mood = 80, social;
        public int wood, stone, food, work, sheep, helps, harvests;
        public ActionKind goal;
        public int subject, remaining;
        public List<int> family = new List<int>();
        public List<Bond> bonds = new List<Bond>();
        public List<Cell> path = new List<Cell>();
    }

    public partial class World
    {
        public int Alive
        {
            get
            {
                int n = 0;
                foreach (var p in people)
                    if (!p.dead)
                        n++;
                return n;
            }
        }
        public Cell center;
        public int food, wood, stone;
        public List<House> houses = new List<House>();
        public List<Person> people = new List<Person>();
        public List<Animal> animals = new List<Animal>();
        public House Find(Structure kind) => houses.Find(h => h.kind == kind);
        public House HouseById(int id) => houses.Find(h => h.id == id);
        public Person Citizen(int id) => people.Find(p => p.id == id);
    }

    public static class Village
    {
        static Cell Locate(Atlas map)
        {
            int best = int.MinValue;
            var result = new Cell();
            for (int v = -202; v <= 238; v += 11)
                for (int side = -1; side <= 1; side += 2)
                {
                    Cell c = map.Bank(v, side * (Math.Abs(v - 44) < 28 ? 34 : 22));
                    var mid = map.Read(c);
                    if (mid.Wet)
                        continue;
                    int score = 0, trees = 0, fields = 0, rocks = 0, bad = 0;
                    for (int i = -18; i <= 18; i += 3)
                        for (int j = -18; j <= 18; j += 3)
                        {
                            Tile s = map.Read(c.Offset(i, j));
                            if (s.Wet)
                            {
                                bad++;
                                continue;
                            }
                            if (s.Tree)
                                trees++;
                            if (s.Fertile)
                                fields++;
                            if (s.cover == Cover.Rock)
                                rocks++;
                            score -= Math.Abs(s.y - mid.y);
                        }
                    score += Math.Min(12, trees) * 15 + Math.Min(fields, 85) * 6 + Math.Min(3, rocks) * 13 - bad * 90;
                    if (score > best)
                    {
                        best = score;
                        result = c;
                    }
                }
            return result;
        }

        public static World Found(int seed, int count = 0)
        {
            var map = new Atlas(seed);
            var w = new World { seed = seed, rng = Dice.Hash(seed, 22, 17), center = Locate(map) };
            if (count == 0)
                count = 20 + w.Roll(21);
            w.camera.x = w.center.x + .5;
            w.camera.z = w.center.z + .5;
            w.food = count * 5;
            w.wood = 8;
            w.stone = 5;
            var lots = new List<Cell>();
            for (int z = -2; z <= 2; z++)
                for (int x = -2; x <= 2; x++)
                    if (x != 0 || z != 0)
                        lots.Add(w.center.Offset(x * 6, z * 6));
            lots.Sort((a, b) => a.Distance(w.center).CompareTo(b.Distance(w.center)));
            var clear = new Dictionary<Cell, Edit>();
            void Set(Cell p, int y, Cover cover)
            {
                clear[p] = new Edit { at = p, height = y, cover = cover };
            }
            int baseY = map.Read(w.center).y;
            for (int i = -15; i <= 15; i++)
                for (int j = -15; j <= 15; j++)
                {
                    var p = w.center.Offset(i, j);
                    Tile t = map.Read(p);
                    int y = Math.Max(baseY - 1, Math.Min(baseY + 1, t.y));
                    bool road = Math.Abs(i - 3) % 6 == 0 || Math.Abs(j - 3) % 6 == 0;
                    if (road || t.Wet || y != t.y)
                        Set(p, y, road ? Cover.Road : Cover.Grass);
                }
            // Taper the graded lots into the hillside, keeping open water intact.
            for (int i = -24; i <= 24; i++)
                for (int j = -24; j <= 24; j++)
                {
                    int edge = Math.Max(Math.Abs(i), Math.Abs(j)) - 15;
                    if (edge <= 0)
                        continue;
                    var p = w.center.Offset(i, j);
                    var t = map.Read(p);
                    if (t.Wet)
                        continue;
                    var q = w.center.Offset(Math.Max(-15, Math.Min(15, i)), Math.Max(-15, Math.Min(15, j)));
                    int edgeY = map.Read(q, clear).y;
                    int y = (int)Math.Round(edgeY + (t.y - edgeY) * (edge / 9.0));
                    if (t.y != y)
                        Set(p, y, t.cover);
                }
            House Add(Structure kind)
            {
                Cell c = w.center;
                if (kind != Structure.Hearth)
                {
                    int index = w.Roll(Math.Min(lots.Count, kind == Structure.Well || kind == Structure.Depot ? 3 : 12));
                    c = lots[index];
                    lots.RemoveAt(index);
                }
                int y = Math.Max(baseY - 1, Math.Min(baseY + 1, map.Read(c).y));
                for (int i = -2; i <= 2; i++)
                    for (int j = -2; j <= 2; j++)
                        Set(c.Offset(i, j), y, j == -2 || kind == Structure.Hearth ? Cover.Road : Cover.Bare);
                var h = new House { id = w.nextId++, kind = kind, style = w.Roll(1000), at = c };
                w.houses.Add(h);
                return h;
            }
            Add(Structure.Hearth);
            Add(Structure.Depot);
            Add(Structure.Well);
            var homes = new List<House>();
            for (int i = 0; i < Math.Min(11, (count + 4) / 5); i++)
                homes.Add(Add(Structure.Home));
            for (int i = 0; i < Math.Max(3, (count + 13) / 14); i++)
                Add(Structure.Field).growth = 60 + w.Roll(220);
            for (int i = 0; i < 3; i++)
                Add(Structure.Site);
            w.changes.AddRange(clear.Values);
            for (int i = 0; i < count; i++)
            {
                var home = homes[i % homes.Count];
                var p = new Person
                {
                    id = w.nextId++,
                    heirlooms = 1,
                    home = home.id,
                    birth = -w.daysPerYear * (16 + w.Roll(42)) - w.Roll(w.daysPerYear),
                    yearLength = w.daysPerYear,
                    female = w.Roll(2) == 0,
                    look = w.Roll(10000),
                    job = (Job)(i % 5),
                    trait = (Trait)w.Roll(5),
                    at = home.Door.Offset(w.Roll(3) - 1, 0),
                    hunger = w.Roll(560),
                    thirst = w.Roll(580),
                    fatigue = w.Roll(270),
                    social = w.Roll(800)
                };
                foreach (var other in w.people)
                    if (other.home == p.home)
                    {
                        p.family.Add(other.id);
                        other.family.Add(p.id);
                    }
                w.people.Add(p);
            }
            for (int i = 0; i < 14; i++)
            {
                var a = w.center.Offset(w.Roll(47) - 23, w.Roll(47) - 23);
                var t = map.Read(a, clear);
                if (t.Wet || t.Tree || w.houses.Exists(h => h.at.Distance(a) < 4))
                    continue;
                Species kind = i < 6 ? Species.Sheep : t.biome == Habitat.Taiga ? Species.Fox : t.biome == Habitat.Grove ? Species.Boar :
                    t.Fertile ? Species.Deer : Species.Hare;
                w.animals.Add(new Animal { id = w.nextId++, species = kind, at = a, range = a });
            }
            if (!w.animals.Exists(a => a.species == Species.Sheep))
            {
                var at = w.center.Offset(3, 3);
                w.animals.Add(new Animal { id = w.nextId++, species = Species.Sheep, at = at, range = at });
            }
            return w;
        }
    }
}
