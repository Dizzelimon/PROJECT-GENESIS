using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool era042;
        int city042, section042, offset042, years042, progress042;
        string recap042="", issue042="";
        byte[] undo042;
        Task<World> future042;
        CancellationTokenSource stop042;
        Action request042;
        readonly List<TurningPoint042> records042=new List<TurningPoint042>();
        readonly Color danger042=new Color(1f,.57f,.37f);

        void EnterEra042(int city=0)
        {
            era042=true;
            issue042="";
            city042=city;
            offset042=0;
            section042=0;
            district041=false;
            ClearBrushPreview041();
            RefreshNews042();
        }

        void RefreshNews042()
        {
            records042.Clear();
            records042.AddRange(W.history042);
            // Old worlds saved the battle reports and the court register separately.
            foreach(var battle in W.frontier03.battles)
                if(!W.history042.Exists(x=>x.minute==battle.minute && x.kind=="battle" && x.city==battle.city))
                    records042.Add(new TurningPoint042{minute=battle.minute,city=battle.city,kind="battle",
                        line=(battle.outcome=="occupied"?"Город занят":battle.outcome=="repelled"?"Штурм отбит":"Осада")+
                        " · ополчение "+battle.men+" · оборона "+battle.defenders});
            foreach(var reign in W.story03.reigns)
            {
                var state=W.story03.states.Find(a=>a.id==reign.state);
                if(state==null || W.history042.Exists(x=>x.minute==reign.start && x.city==state.capital && x.kind=="reign"))continue;
                records042.Add(new TurningPoint042{minute=reign.start,city=state.capital,kind="reign",
                    line=Law042(reign.law)+" · "+reign.name});
            }
            records042.Sort((a,b)=>b.minute.CompareTo(a.minute));
        }

        void StartYears042(int years)
        {
            if(future042!=null)return;
            try
            {
                var bytes=Save.Encode(W);
                if(!smoking)Save.Write(FileAt("before-years"),W);
                var lexicon=Resources.Load<TextAsset>("Russian").text+"\n"+Resources.Load<TextAsset>("Presentation/Observer").text;
                var culture=Resources.Load<TextAsset>("Cultures").text;
                var stories=Resources.Load<TextAsset>("Stories03/Chronicles").text;
                var beliefs=Resources.Load<TextAsset>("Beliefs04/Traditions").text;
                stop042=new CancellationTokenSource();
                var token=stop042.Token;
                years042=years;
                progress042=0;
                issue042="";
                future042=Task.Run(()=>
                {
                    var words=new Words(lexicon);
                    var run=new Life(Save.Decode(bytes),words,new Names(culture,words));
                    run.Stories03.Configure(new StoryRules03(stories));
                    run.Beliefs04.Configure(beliefs,run.Person03);
                    run.AdvanceYears042(years,()=>token.IsCancellationRequested,n=>Volatile.Write(ref progress042,n));
                    var audit=run.Audit03();
                    if(audit!="")throw new InvalidDataException(audit);
                    token.ThrowIfCancellationRequested();
                    return Save.Decode(Save.Encode(run.w));
                },token);
            }
            catch(Exception e){issue042="Не удалось начать расчёт. Мир не изменён.";Debug.LogWarning(e.Message);}
        }

        static int Towns042(World w)=>Math.Max(w.Alive>0?1:0,w.frontier03.cities.Count(c=>c.population>0));
        void FinishYears042()
        {
            var task=future042;
            if(task==null || !task.IsCompleted)return;
            future042=null;
            bool cancelled=stop042.IsCancellationRequested;
            stop042.Dispose();
            stop042=null;
            if(task.IsCanceled || cancelled){issue042="Расчёт отменён. Время не изменилось.";return;}
            if(task.IsFaulted)
            {
                Debug.LogWarning(task.Exception.GetBaseException().Message);
                issue042="Не удалось проверить результат. Исходный мир сохранён.";
                return;
            }
            var old=W;
            var next=task.Result;
            var recap=$"+{years042} лет    •    Люди {old.Alive} → {next.Alive}    •    Здания {old.houses.Count} → {next.houses.Count}    •    Поселения {Towns042(old)} → {Towns042(next)}\n"+
                $"Родились {next.births-old.births}    •    Умерли {next.deaths-old.deaths}    •    Войны {next.wars042-old.wars042}    •    Битвы {next.battles042-old.battles042}    •    Доставки {next.frontier03.deliveries-old.frontier03.deliveries}";
            var backup=Save.Encode(old);
            Open(next);
            paused=true;
            EnterEra042();
            section042=1;
            recap042=recap;
            undo042=backup;
            if(!smoking)Store("auto");
        }

        void RestoreEra042()
        {
            if(undo042==null || future042!=null)return;
            Open(Save.Decode(undo042));
            paused=true;
            EnterEra042();
            if(!smoking)Store("auto");
            issue042="Возвращён мир до перемотки.";
        }

        static string Law042(string law)=>law switch{"crown"=>"Королевство","union"=>"Союз городов",_=>"Совет"};
        static string Treaty042(string status)=>status switch{
            "war"=>"Война","truce"=>"Перемирие","embargo"=>"Эмбарго","alliance"=>"Союз","trade"=>"Торговля",_=>"Нет договора"};
        string Name042(string id)=>W.frontier03.cities.Find(c=>c.id==id)?.name??W.name;
        string Person042(string key)
        {
            if(string.IsNullOrEmpty(key) || !key.StartsWith("p/") || !int.TryParse(key.Substring(2),out int id))return "вакансия";
            var p=sim.Person03(id);
            return p==null?"вакансия":p.first+" "+p.clan+" · "+p.Age(W.Day)+" лет";
        }
        string CityLaw042(City03 city)
        {
            if(city.population==0)return "Заброшено";
            if(!string.IsNullOrEmpty(city.occupation))return "Оккупация";
            var s=W.story03.states.Find(q=>q.id==city.owner && !q.retired);
            return s==null?city.rank:Law042(s.law);
        }

        void EraPanel042()
        {
            Panel(0,0,width,height,new Color(.02f,.06f,.075f,.77f));
            float x=(width-976)*.5f,y=(height-594)*.5f;
            Art03Chrome.DrawFramedPanel(new Rect(x,y,976,594),true,true,.99f);
            x+=22;y+=18;
            Text(x,y,430,33,"Владения и летопись",header,Art03Chrome.BrassBright);
            Text(x+440,y,355,33,Date(W.Day)+"   •   "+W.daysPerYear+" дней в году",label,Mint);
            if(future042!=null || request042!=null)
            {
                float f=Volatile.Read(ref progress042)/1000f;
                Text(x,y+187,932,42,"Проходит "+years042+" лет   •   "+Mathf.RoundToInt(f*100)+"%",button,Gold);
                Panel(x+141,y+246,650,8,new Color(.12f,.25f,.26f));
                Panel(x+141,y+246,650*f,8,Mint);
                Text(x,y+270,932,30,"Идёт расчёт каждой минуты. До завершения можно вернуться без изменений.",centerSmall,Light);
                if(Tap(x+374,y+329,184,39,"Отменить"))stop042?.Cancel();
                return;
            }
            if(Tap(x+815,y,117,33,"Закрыть")){era042=false;return;}
            Art03Chrome.DrawDivider(x,y+43,932);
            var cities=W.frontier03.cities;
            city042=Mathf.Clamp(city042,0,Math.Max(0,cities.Count-1));
            Text(x,y+51,292,26,"ПОСЕЛЕНИЯ   ·   "+Towns042(W)+" живых",small,Gold);
            if(cities.Count==0)Text(x,y+84,286,80,"Сведения о соседях появятся в начале следующего часа.",small,Muted);
            for(int i=0;i<cities.Count && i<10;i++)
            {
                var c=cities[i];float top=y+81+i*35;
                if(Tap(x,top,246,31,c.name,city042==i)){city042=i;section042=0;offset042=0;}
                Text(x+251,top,44,31,c.population>0?c.population.ToString():"—",button,c.population>0?Mint:danger042);
            }
            float l=x+312;
            if(Tap(l,y+54,193,33,"Власть и связи",section042==0)){section042=0;offset042=0;}
            if(Tap(l+201,y+54,185,33,"Летопись",section042==1)){section042=1;offset042=0;}
            if(Tap(l+394,y+54,226,33,"Войны и династии",section042==2)){section042=2;offset042=0;}
            if(section042==0 && cities.Count>0)CityPanel042(cities[city042],l,y+97);
            if(section042>0)NewsPanel042(l,y+97);
            Art03Chrome.DrawDivider(x,y+440,932);
            string facts=$"Родились {W.births}   •   Умерли {W.deaths}   •   От старости {W.people.Count(p=>p.dead&&p.cause==ru["OldAge"])}   •   Здания {W.houses.Count}   •   Доставки {W.frontier03.deliveries}";
            Text(x,y+447,932,46,issue042!=""?issue042:recap042!=""?recap042:facts+"\nПеред перемоткой сохраняется копия. После расчёта мир встанет на паузу.",label,issue042!=""?danger042:Light);
            Text(x,y+505,132,39,"Пропустить",buttonLeft,Gold);
            int k=0;
            foreach(int n in new[]{1,10,25,50,100})
            {
                if(Tap(x+121+k*116,y+505,108,39,n==1?"+1 год":"+"+n+" лет",n==10))
                {years042=n;progress042=0;request042=()=>StartYears042(n);}
                k++;
            }
            if(undo042!=null && Tap(x+708,y+505,224,39,"Вернуть прежний мир"))request042=RestoreEra042;
        }

        void CityPanel042(City03 c,float x,float y)
        {
            var state=W.story03.states.Find(q=>q.id==c.owner&&!q.retired);
            Text(x,y,464,29,c.name+"   ·   "+CityLaw042(c),header,Gold);
            if(Tap(x+474,y,146,32,"К поселению"))
            {
                era042=false;
                JumpTo(c.at);
                return;
            }
            string rule=c.population==0?"Здесь больше никто не живёт. Дома заброшены.":
                (state?.law=="crown"?"На троне   ":"Правитель   ")+Person042(state?.ruler);
            Text(x,y+36,620,27,rule,label,c.population==0?danger042:Light);
            string succession=state?.law=="crown" && c.population>0?"Наследник   "+Person042(state.heir):
                "Постройки "+(c.id=="c/1"?W.houses.Count:c.buildings.Count)+"   •   Еда "+sim.Free03(c.id,"food")+"   •   Дерево "+sim.Free03(c.id,"wood");
            Text(x,y+63,620,22,succession,small,Mint);
            var people=c.id=="c/1"?W.people:c.locals;
            var eldest=people.Where(p=>!p.dead).OrderBy(p=>p.birth).FirstOrDefault();
            Text(x,y+89,620,23,(eldest==null?"Нет жителей":"Старший житель   "+eldest.first+" · "+eldest.Age(W.Day)+" лет")+
                "   •   Умерли "+(c.id=="c/1"?W.deaths:c.deaths)+"   •   Старость "+people.Count(p=>p.dead&&p.cause==ru["OldAge"]),small,Muted);
            Art03Chrome.DrawDivider(x,y+118,620);
            Text(x,y+124,620,23,"СОСЕДИ                         ДОГОВОР           ДОВЕРИЕ       ДОРОГА",small,Gold);
            var roads=W.frontier03.roads.Where(r=>r.a==c.id||r.b==c.id).ToArray();
            PageButtons042(x+464,y+121,roads.Length,5);
            for(int i=0;i<5 && offset042+i<roads.Length;i++)
            {
                var r=roads[offset042+i];float top=y+153+35*i;
                int index=W.frontier03.cities.FindIndex(q=>q.id==(r.a==c.id?r.b:r.a));
                if(index<0)continue;
                var other=W.frontier03.cities[index];
                var d=W.story03.relations.Find(q=>q.a==c.owner&&q.b==other.owner||q.b==c.owner&&q.a==other.owner);
                bool present=c.population>0 && other.population>0;
                if(Tap(x,top,182,30,other.name)){city042=index;offset042=0;break;}
                Text(x+194,top,117,30,!present?"Пустошь":c.owner==other.owner?"Свои":Treaty042(d?.treaty),small,!present||d?.treaty=="war"?danger042:Mint);
                Text(x+318,top,87,30,present&&d!=null?d.trust.ToString("+0;-0;0"):"—",label,Light);
                Text(x+404,top,214,30,r.closed?"Перекрыта":r.unsafeRoad?"Опасна":"Открыта",small,r.closed?danger042:Muted);
            }
        }

        void PageButtons042(float x,float y,int count,int size)
        {
            int pages=Math.Max(1,(count+size-1)/size);
            offset042=Mathf.Clamp(offset042,0,(pages-1)*size);
            if(pages==1)return;
            if(Tap(x,y,31,26,"‹"))offset042=Math.Max(0,offset042-size);
            Text(x+34,y,82,26,(offset042/size+1)+" / "+pages,centerSmall,Light);
            if(Tap(x+119,y,31,26,"›"))offset042=Math.Min((pages-1)*size,offset042+size);
        }
        void NewsPanel042(float x,float y)
        {
            var news=section042==1?records042:records042.FindAll(q=>q.kind=="war"||q.kind=="battle"||q.kind=="peace"||
                q.kind=="reign"||q.kind=="claim"||q.kind=="border"||q.kind=="reform"||q.kind=="break");
            Text(x,y,450,27,"СОБЫТИЯ РЕГИОНА   ·   "+news.Count,small,Gold);
            PageButtons042(x+464,y,news.Count,5);
            if(news.Count==0)Text(x,y+68,620,50,"Пока в летописи нет записей.",label,Muted);
            for(int i=0;i<5 && i+offset042<news.Count;i++)
            {
                var e=news[i+offset042];float top=y+32+i*60;
                int day=W.DayAtMinute(e.minute);
                bool danger=e.kind=="war"||e.kind=="battle"||e.kind=="death"||e.kind=="claim";
                Text(x,top,432,19,W.YearAt(day)+" г.  ·  "+(W.Ordinal(day)+1)+" д.     "+Name042(e.city),small,danger?danger042:Mint);
                Text(x,top+18,611,38,e.line,small,Light);
            }
        }
    }
}
