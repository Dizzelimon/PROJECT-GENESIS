using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public partial class Person
    {
        public int began041, progressed041, duration041, cooldown041, nextVisit041;
        public Cell failed041;
        public List<string> decisions041 = new List<string>();
        public string Progress041()
        {
            string held = waitingUntil > 0 ? "ожидаю поставку до " + waitingUntil :
                goal == ActionKind.Build ? "4 дерева, 2 камня" : goal == ActionKind.Plant ? "1 семя" :
                goal == ActionKind.Mill ? "6 зерна" : goal == ActionKind.Bake ? "6 муки" :
                goal == ActionKind.Forge ? "2 дерева, 2 камня" :
                goal == ActionKind.Care || goal == ActionKind.Eat ? "1 порция" :
                Life.Exclusive(goal) ? "место " + target : "нет";
            string left = path.Count>0 ? $"В пути, ещё {path.Count} кл." :
                $"Выполнено {Math.Max(0,duration041-remaining)} из {duration041} мин";
            return left+" · бронь "+held+(hasTool?" и инструмент":"")+" · движение или работа на минуте "+progressed041;
        }
    }

    public sealed partial class Life
    {
        void Trace041(Person p,string reason)
        {
            if(p.decisions041.Count>=6) p.decisions041.RemoveAt(0);
            p.decisions041.Add($"{w.minute} · {reason} · {p.target}");
        }
        void Begin041(Person p)
        {
            p.progressed041=p.began041=w.minute;
            p.duration041=p.remaining;
            if(p.goal==ActionKind.Rest && p.Age(w.Day)>=6)
                p.decisionReason = p.fatigue>200 ? "Отдых до восстановления сил" : "Свободное время, подходящих заказов нет";
            if(p.waitingUntil>0) p.decisionReason="Жду материалы для стройки";
            Trace041(p,text[p.goal]);
        }
        bool Reconsider041(Person p)
        {
            if(p.goal==ActionKind.Decide || p.waitingUntil>w.minute) return false;
            if(p.progressed041>0 && w.minute-p.progressed041>120) return true;
            if((p.goal==ActionKind.Care || p.goal==ActionKind.Help || p.goal==ActionKind.Learn) &&
                (w.Citizen(p.subject) is not Person q || q.dead || q.at.Distance(p.target)>2)) return true;
            return p.subject>0 && (p.goal==ActionKind.Plant || p.goal==ActionKind.Harvest || p.goal==ActionKind.Build)
                && !TaskExists(p);
        }
        Cell Yard041(Person p,Cell origin,int range)
        {
            int k=(int)(Dice.Hash(w.seed,p.id,w.minute/24)%8);
            for(int i=0;i<8;i++)
            {
                int d=(k+i)%8;
                var cell=origin.Offset((d%3-1)*range, (d/3-1)*range);
                if(!cell.Equals(p.at)&&nav.Reachable(cell)&&!busy.Contains(cell)&&
                    !w.people.Exists(q=>!q.dead && q.id!=p.id && q.target.Equals(cell)))return cell;
            }
            return origin;
        }
        House Service041(Structure kind,Person p,House fallback)
        {
            House best=fallback;
            int score=int.MaxValue;
            foreach(var h in w.houses)
            {
                if(h.kind!=kind || h.integrity041==0 || !nav.Reachable(h.Door))continue;
                int distance=p.at.Distance(h.Door);
                if(distance>=score)continue;
                int crowd=0;
                foreach(var q in w.people) if(!q.dead && q.target.Equals(h.Door)&&q.goal!=ActionKind.Decide) crowd++;
                if(distance+crowd*3<score){score=distance+crowd*3;best=h;}
            }
            return best;
        }
    }
}
