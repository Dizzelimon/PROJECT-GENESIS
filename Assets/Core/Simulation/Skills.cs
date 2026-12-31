using System;
using System.Collections.Generic;

namespace Genesis
{
    public partial class Person
    {
        public int farming, mining, forestry, building, husbandry;
        public int mentorId, lessons, nextLesson, lastSwitch, sickUntil, reputation, caredFor;
        public string decisionReason = "";
        public ActionKind nextTask;
        public int decisionUtility, routeLength;
        public Job aptitude;
        public int Skill(Job j)
        {
            switch (j)
            {
                case Job.Farmer:
                    return farming;
                case Job.Mason:
                    return mining;
                case Job.Woodcutter:
                    return forestry;
                case Job.Builder:
                    return building;
                case Job.Shepherd:
                    return husbandry;
                default:
                    return 0;
            }
        }
        public void Practice(Job j, int amount)
        {
            int value = Math.Min(100, Skill(j) + amount);
            switch (j)
            {
                case Job.Farmer:
                    farming = value;
                    break;
                case Job.Mason:
                    mining = value;
                    break;
                case Job.Woodcutter:
                    forestry = value;
                    break;
                case Job.Builder:
                    building = value;
                    break;
                case Job.Shepherd:
                    husbandry = value;
                    break;
            }
        }
    }

    public partial class World
    {
        public int teaching, jobChanges, interrupted, careVisits, feuds;
        public bool skillsReady;
    }

    public sealed partial class Life
    {
        int meals;
        public int MealsReserved => meals;
        public int WorkClaims => busy.Count;
        static bool Meal(ActionKind a) => a == ActionKind.Eat || a == ActionKind.Care;
        void RestoreTasks()
        {
            foreach (var p in w.people)
            {
                if (!w.skillsReady && p.job != Job.Child)
                {
                    p.aptitude = p.job;
                    p.Practice(p.job, 30 + p.look % 21);
                }
                if (p.goal == ActionKind.Decide)
                    continue;
                if (p.dead || !TaskExists(p) || !nav.Valid(p) || (Meal(p.goal) && meals >= w.food)
                    || (Exclusive(p.goal) && !busy.Add(p.target)))
                {
                    p.hasTool = false;
                    p.waitingUntil = 0;
                    p.goal = ActionKind.Decide;
                    p.subject = p.remaining = 0;
                    p.path.Clear();
                    continue;
                }
                if (p.goal == ActionKind.Build && p.waitingUntil == 0 && (Wood < 4 || Stone < 2))
                {
                    p.waitingUntil = w.minute + 240;
                    p.decisionReason = text["AwaitDelivery"];
                    p.hasTool = false;
                }
                Claim(p, 1);
                if (!ReservationsValid)
                {
                    Claim(p, -1);
                    p.hasTool = false;
                    if (Exclusive(p.goal))
                        busy.Remove(p.target);
                    p.goal = ActionKind.Decide;
                    p.subject = 0;
                    p.path.Clear();
                    continue;
                }
                if (Meal(p.goal))
                    meals++;
                if (string.IsNullOrEmpty(p.decisionReason))
                    Explain(p);
            }
            w.skillsReady = true;
        }

        bool TaskExists(Person p)
        {
            switch (p.goal)
            {
                case ActionKind.Help:
                case ActionKind.Care:
                case ActionKind.Learn:
                    return w.Citizen(p.subject)?.dead == false;
                case ActionKind.Tend:
                    return w.animals.Exists(a => a.id == p.subject && a.at.Equals(p.target));
                case ActionKind.Build:
                case ActionKind.Plant:
                case ActionKind.Harvest:
                    var site = w.HouseById(p.subject);
                    if (site == null || !site.Door.Equals(p.target))
                        return false;
                    if (p.goal == ActionKind.Build)
                        return site.kind == Structure.Site;
                    return site.kind == Structure.Field && site.growth == (p.goal == ActionKind.Plant ? 0 : 300);
                case ActionKind.Chop:
                    return atlas.Read(p.target, edits).Tree;
                case ActionKind.Mine:
                    var cover = atlas.Read(p.target, edits).cover;
                    return cover == Cover.Rock || cover == Cover.Ore;
                default:
                    return true;
            }
        }

        static Job Trade(ActionKind a)
        {
            switch (a)
            {
                case ActionKind.Forge:
                case ActionKind.Mine:
                    return Job.Mason;
                case ActionKind.Chop:
                    return Job.Woodcutter;
                case ActionKind.Build:
                    return Job.Builder;
                case ActionKind.Tend:
                    return Job.Shepherd;
                case ActionKind.Mill:
                case ActionKind.Bake:
                case ActionKind.Harvest:
                case ActionKind.Plant:
                    return Job.Farmer;
                default:
                    return Job.Child;
            }
        }
        Job BestTrade(Person p)
        {
            Job job = p.aptitude;
            for (int i = 0; i < 5; i++)
                if (p.Skill((Job)i) > p.Skill(job))
                    job = (Job)i;
            return job;
        }
        void Staff()
        {
            var count = new int[5];
            foreach (var p in w.people)
                if (!p.dead && p.job != Job.Child)
                    count[(int)p.job]++;
            for (int i = 0; i < 5; i++)
            {
                int need = i == 0 && w.food < 4 * w.Alive ? Math.Max(1, w.Alive / 6) : 1;
                if (count[i] >= need)
                    continue;
                Person best = null;
                foreach (var p in w.people)
                {
                    if (p.dead || p.job == Job.Child || (int)p.job == i || count[(int)p.job] <= 1 ||
                        p.lastSwitch + w.daysPerYear > w.Day)
                        continue;
                    if (best == null || p.Skill((Job)i) > best.Skill((Job)i))
                        best = p;
                }
                if (best == null)
                    continue;
                count[(int)best.job]--;
                count[i]++;
                best.job = (Job)i;
                best.lastSwitch = w.Day;
                w.jobChanges++;
                w.Record(text, "SwitchJob", best, null, text[best.job]);
            }
        }
        bool Emergency(Person p)
        {
            if (p.goal == ActionKind.Decide || p.goal == ActionKind.Drink || p.goal == ActionKind.Eat ||
                !p.Adult(w.Day) && p.Age(w.Day) < 6)
                return false;
            if (p.thirst >= 1000 || p.hunger >= 880 && w.food > meals)
                return true;
            return p.sickUntil > w.minute && p.goal != ActionKind.Sleep;
        }
        void Explain(Person p)
        {
            string key = p.goal.ToString();
            if (p.goal == ActionKind.Sleep && p.sickUntil > w.minute)
                key = "Sick";
            p.decisionReason = text["Why" + key];
            if (p.goal == ActionKind.Care || p.goal == ActionKind.Help || p.goal == ActionKind.Learn)
                p.decisionReason += " • " + w.Citizen(p.subject)?.Name;
            if (p.goal == ActionKind.Build)
                p.decisionReason += " • " + text[w.HouseById(p.subject).planned];
            if (p.nextTask != ActionKind.Decide)
                p.decisionReason += " • " + text["Then"] + " " + text[p.nextTask];
        }
        void Lesson(Person p)
        {
            var q = w.Citizen(p.subject);
            if (q == null || q.dead || q.job == Job.Child || p.at.Distance(q.at) > 3)
                return;
            if (p.mentorId != q.id || p.lessons == 0)
                w.Record(text, "Mentor", p, q);
            p.mentorId = q.id;
            p.lessons++;
            w.teaching++;
            p.nextLesson = w.minute + 720;
            if (p.Skill(q.job) < q.Skill(q.job))
                p.Practice(q.job, p.aptitude == q.job ? 4 : 2);
            q.reputation++;
            Meet(p, q);
        }
        void Care(Person p)
        {
            var c = w.Citizen(p.subject);
            if (c == null || c.dead || c.at.Distance(p.at) > 2 || w.food <= 0)
                return;
            w.food--;
            w.ledger.eaten++;
            c.hunger = c.thirst = 0;
            c.health = Math.Min(100, c.health + 4);
            c.caredFor++;
            p.reputation++;
            w.careVisits++;
            if (c.caredFor == 1)
                w.Record(text, "FirstCare", p, c);
        }
        void Childhood(Person p)
        {
            if (p.Age(w.Day) < 6)
            {
                var home=w.HouseById(p.home);
                bool night=w.Hour<6 || w.Hour>=21;
                bool play=p.Age(w.Day)>=2 && !night && p.sickUntil<=w.minute && p.thirst<650 && p.hunger<450 &&
                    !w.people.Exists(q=>q.goal==ActionKind.Care && q.subject==p.id);
                p.goal=play?ActionKind.Play:night || p.sickUntil>w.minute?ActionKind.Sleep:ActionKind.Rest;
                p.target=play?Yard041(p,home.Door,1):home.Door;
                p.remaining=play?32:night?120:48;
                p.subject=0;
                p.decisionReason=play?"Игра во дворе под присмотром":night?"Сон дома":text["Nursery"];
                return;
            }
            if (w.minute < p.nextLesson || p.hunger > 350 || p.thirst > 440 || p.fatigue > 700 ||
                w.Hour < 7 || w.Hour > 19)
                return;
            Person best = null;
            int value = 0;
            foreach (var q in w.people)
            {
                if (q.dead || q.job == Job.Child || q.path.Count > 0 || q.remaining < 14 || q.Skill(q.job) < 20)
                    continue;
                int distance = p.at.Distance(q.at);
                if (q.remaining < distance + 11)
                    continue;
                int score = q.Skill(q.job) + (p.mentorId == q.id ? 140 : 0) + (p.aptitude == q.job ? 60 : 0)
                    + (q.id == p.guardianId ? 35 : 0) - distance;
                if (score > value)
                {
                    best = q;
                    value = score;
                }
            }
            if (best == null)
                return;
            p.goal = ActionKind.Learn;
            p.target = best.at;
            p.subject = best.id;
            p.remaining = 9;
        }
    }
}
