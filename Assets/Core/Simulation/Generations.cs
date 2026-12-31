using System;
using System.Collections.Generic;

namespace Genesis
{
    public partial class Person
    {
        public int motherId, fatherId, guardianId, partnerId, generation, nextBirth, deathDay = -1;
        public List<int> formerHousehold = new List<int>();
        public List<int> childIds = new List<int>();
        public int heirId, heirlooms;
        public string cause = "";
        public bool Adult(int day) => Age(day) >= 16;
        public int Affinity(int id) => bonds.Find(b => b.id == id)?.affinity ?? 0;
    }

    public partial class World
    {
        public int births, deaths, unions, wards;
        // Relationships are independent of living arrangements. Former household IDs
        // from v1 stay in formerHousehold for display but never establish parentage.
        public bool Related(Person a, Person b)
        {
            bool DescendsFrom(Person child, Person possibleAncestor)
            {
                var visited = new HashSet<int>();
                var stack = new Stack<Person>();
                stack.Push(child);
                while (stack.Count > 0)
                {
                    var q = stack.Pop();
                    if (q == null || !visited.Add(q.id))
                        continue;
                    if (q.id == possibleAncestor.id)
                        return true;
                    if (q.motherId > 0)
                        stack.Push(Citizen(q.motherId));
                    if (q.fatherId > 0)
                        stack.Push(Citizen(q.fatherId));
                }
                return false;
            }
            if (DescendsFrom(a, b) || DescendsFrom(b, a))
                return true;
            // A shared parent or grandparent excludes siblings, uncles/aunts and first cousins.
            var near = new HashSet<int>();
            foreach (var id in new[] { a.id, a.motherId, a.fatherId })
            {
                var p = Citizen(id);
                if (p == null)
                    continue;
                near.Add(p.motherId);
                near.Add(p.fatherId);
            }
            near.Remove(0);
            foreach (var id in new[] { b.id, b.motherId, b.fatherId })
            {
                var p = Citizen(id);
                if (p != null && (near.Contains(p.motherId) || near.Contains(p.fatherId)))
                    return true;
            }
            return false;
        }
    }

    public sealed partial class Life
    {
        void MoveIn(Person p, int home, string why)
        {
            if (p.home == home)
                return;
            p.home = home;
            if (p.goal == ActionKind.Sleep || p.Age(w.Day) < 6)
                Release(p);
            w.Record(text, "Relocated", p, null, why);
        }
        void Adopt(Person child)
        {
            Person best = null;
            int top = int.MinValue;
            foreach (var p in w.people)
            {
                if (p.dead || !p.Adult(w.Day))
                    continue;
                int score = (p.id == child.motherId || p.id == child.fatherId ? 10000 : 0)
                    + (p.home == child.home ? 200 : 0) + p.health + p.Affinity(child.id);
                if (score > top)
                {
                    top = score;
                    best = p;
                }
            }
            child.guardianId = best?.id ?? 0;
            if (best == null)
                return;
            MoveIn(child, best.home, text["GuardianHome"]);
            w.Record(text, "Guardian", child, best);
            w.wards++;
        }
        void Die(Person p, string reason)
        {
            if (p.dead)
                return;
            Release(p);
            p.health = 0;
            p.dead = true;
            p.cause = text[reason];
            p.deathDay = w.Day;
            w.deaths++;
            if (w.camera.follow == p.id)
                w.camera.follow = 0;
            var partner = w.Citizen(p.partnerId);
            if (partner != null)
                partner.partnerId = 0;
            p.partnerId = 0;
            Person heir = null;
            foreach (int child in p.childIds)
            {
                var q = w.Citizen(child);
                if (q != null && !q.dead)
                {
                    heir = q;
                    break;
                }
            }
            heir = heir ?? partner;
            if (heir != null)
            {
                p.heirId = heir.id;
                heir.heirlooms += p.heirlooms;
                w.Record(text, "Legacy", heir, p);
            }
            p.heirlooms = 0;
            w.grain += p.grain;
            p.grain = 0;
            w.wood += p.wood;
            w.food += p.food;
            w.stone += p.stone;
            p.wood = p.food = p.stone = 0;
            p.home = 0;
            foreach (var q in w.people)
            {
                if (q.dead)
                    continue;
                q.bonds.RemoveAll(b => b.id == p.id);
                if (q.guardianId == p.id)
                    Adopt(q);
                if (q.subject == p.id)
                    Release(q);
            }
            // Keep ID and milestones reachable through Citizen, drop heavy transient data.
            p.path = new List<Cell>();
            p.bonds = new List<Bond>();
            p.memories.RemoveAll(e => e.kind == "Meet" || e.kind == "Aid");
            w.Record(text, "Died", p, null, p.cause);
            w.Note042("death","c/1",p.first+" "+p.clan+" · "+p.Age(w.Day)+" лет · "+p.cause);
        }
        void Partner(Person p)
        {
            if (p.partnerId != 0 || p.Age(w.Day) < 18)
                return;
            Person best = null;
            int highest = 0;
            foreach (var b in p.bonds)
            {
                if (b.affinity < 30)
                    continue;
                var q = w.Citizen(b.id);
                if (q == null || q.dead || q.partnerId != 0 || q.female == p.female || q.Age(w.Day) < 18)
                    continue;
                int gap = Math.Abs(q.Age(w.Day) - p.Age(w.Day));
                int score = b.affinity + (p.trait == q.trait ? 15 : 0) - gap * 2;
                if (gap > 16 || score <= highest || w.Related(p, q))
                    continue;
                highest = score;
                best = q;
            }
            if (best == null)
                return;
            p.partnerId = best.id;
            best.partnerId = p.id;
            int home = LeastOccupied();
            MoveIn(p, home, text["Together"]);
            MoveIn(best, home, text["Together"]);
            foreach (var kid in w.people)
                if (!kid.dead && (kid.guardianId == p.id || kid.guardianId == best.id))
                    MoveIn(kid, home, text["Together"]);
            w.Record(text, "Union", p, best);
            w.unions++;
            if(w.people.FindAll(q=>!q.dead&&q.home==home).Count>4 && !w.village041.applicants.Contains(p.id))
                w.village041.applicants.Add(p.id);
            var mother = p.female ? p : best;
            mother.nextBirth = Math.Max(mother.nextBirth, w.Day + w.daysPerYear * 3 / 4);
        }
        int LeastOccupied()
        {
            int best = 0, least = int.MaxValue;
            foreach (var h in w.houses)
            {
                if (h.kind != Structure.Home)
                    continue;
                int n = 0;
                foreach (var p in w.people)
                    if (!p.dead && p.home == h.id)
                        n++;
                if (n < least)
                {
                    best = h.id;
                    least = n;
                }
            }
            return best;
        }
        void Newborn(Person m, Person f)
        {
            var c = new Person
            {
                id = w.nextId++,
                female = w.Roll(2) == 0,
                birth = w.Day,
                yearLength = w.daysPerYear,
                motherId = m.id,
                fatherId = f.id,
                guardianId = m.id,
                home = m.home,
                at = w.HouseById(m.home).Door,
                generation = Math.Max(f.generation, m.generation) + 1,
                look = (w.Roll(10) == 0 ? w.Roll(100) : m.look / 100) * 100 + (w.Roll(10) == 0 ? w.Roll(100) : f.look % 100),
                trait = w.Roll(8) == 0 ? (Trait)w.Roll(5) : (w.Roll(2) == 0 ? m.trait : f.trait),
                clan = w.Roll(2) == 0 ? m.clan : f.clan,
                origin = m.origin,
                aptitude = w.Roll(12) == 0 ? (Job)w.Roll(5) : (w.Roll(2) == 0 ? m.job : f.job),
                job = Job.Child
            };
            c.first = (names as IChildNames)?.Given(w, c) ?? m.first + " " + c.id;
            foreach (var parent in new[] { m, f })
            {
                parent.childIds.Add(c.id);
                parent.family.Add(c.id);
                c.family.Add(parent.id);
                w.Record(text, "Parent", parent, c);
            }
            w.people.Add(c);
            w.births++;
            w.Record(text, "Birth", c, null, w.name);
            m.nextBirth = w.Day + (2 + w.Roll(3)) * w.daysPerYear;
        }
        void Families()
        {
            int initial = w.people.Count;
            for (int i = 0; i < initial; i++)
            {
                var p = w.people[i];
                if (p.dead)
                    continue;
                int age = p.Age(w.Day);
                if (age >= 64 + Dice.Hash(w.seed, p.id, 620) % 23)
                {
                    Die(p, "OldAge");
                    continue;
                }
                if (age < 16)
                {
                    var guardian = w.Citizen(p.guardianId);
                    if (guardian == null || guardian.dead)
                        Adopt(p);
                    else if (age < 6 && guardian.home != p.home)
                        MoveIn(p, guardian.home, text["GuardianHome"]);
                    continue;
                }
                if (p.job == Job.Child)
                {
                    p.guardianId = 0;
                    p.job = BestTrade(p);
                    p.lastSwitch = w.Day;
                    w.Record(text, "Grown", p, null, text[p.job]);
                }
                Partner(p);
                if (!p.female || p.partnerId == 0 || p.nextBirth > w.Day || age > 43 ||
                    p.health < 70 || p.childIds.Count >= 4 || w.food < 2 * w.Alive)
                    continue;
                var mate = w.Citizen(p.partnerId);
                if (mate != null && !mate.dead && mate.health >= 70 && w.Roll(w.daysPerYear) < 2)
                    Newborn(p, mate);
            }
        }
    }
}
