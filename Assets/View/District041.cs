using System;
using System.Linq;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool district041;
        int city041, tab041, tool041, strength041=800, trip041;
        string order041="";
        readonly string[] brushes041={"rain","fire","plant","raise","lower","heal"};
        readonly string[] titles041={"Дождь","Огонь","Лес","Поднять","Снизить","Лечить"};
        readonly string[] tabs041={"Совет","Пути","Природа"};

        static string Status041(string key)=>key switch
        {
            "Completed"=>"Готово","Accepted"=>"Принято","Rejected"=>"Отказ","Cancelled"=>"Отменено",
            "success"=>"выполнено","no_stock"=>"не хватает запасов","blocked"=>"нет доступа",
            "unknown_kind"=>"команда неизвестна","invalid"=>"цель недоступна","stale"=>"истёк срок",
            "cart"=>"обоз","army"=>"отряд","move"=>"переселенцы","prison"=>"пленные","freed"=>"освобождённые",
            "loading"=>"погрузка","return"=>"возврат","travel"=>"в пути","backtrack"=>"обход","gather"=>"сбор",
            "delivered"=>"доставлено","relief"=>"помощь","food"=>"еда","wood"=>"дерево","stone"=>"камень",
            "grain"=>"зерно","cloth"=>"ткань","metal"=>"металл","no_access"=>"нет доступа",_=>key
        };

        void District041()
        {
            var f=W.frontier03;
            var n=W.nature04;
            float x=width-426;
            var box=new Rect(x,72,414,Mathf.Min(555,height-144));
            Art03Chrome.DrawFramedPanel(box,true,true,.98f);
            GUI.BeginGroup(box);
            if(Tap(361,12,39,30,"×"))district041=false;
            if(f.cities.Count==0)
            {
                Text(20,18,330,68,"Донесения из городов придут к началу следующего часа.",label,Gold);
                GUI.EndGroup();return;
            }
            city041%=f.cities.Count;
            var c=f.cities[city041];
            Text(18,9,333,32,c.name+"   ·   "+c.id,header,Gold);
            if(Tap(16,49,46,30,"‹"))city041=(city041+f.cities.Count-1)%f.cities.Count;
            if(Tap(68,49,223,30,"К городу   "+c.at))Focus(c.at,24);
            if(Tap(297,49,47,30,"›"))city041++;
            if(Tap(349,49,49,30,"H")){city041=0;Home();}
            for(int i=0;i<3;i++)if(Tap(16+i*129,87,124,32,tabs041[i],tab041==i))tab041=i;
            float y=126;
            void Row(string s,Color? color=null,float h=24)
            {Text(19,y,376,h,s,small,color??Light);y+=h;}
            void Band(string s)
            {y+=3;Panel(17,y,380,1,Muted);y+=4;Row(s,Gold);}
            string Citizen(int id)=>sim.Person03(id)?.Name??"Нет кандидата";
            if(tab041==0)
            {
                var m=W.Mayor041(c.id);
                if(m!=null && m.elder>0)
                {
                    if(Tap(17,y,380,26,"Староста   "+Citizen(m.elder)+"   ·   №"+m.elder))
                    {
                        if(W.Citizen(m.elder)!=null){district041=false;Visit(m.elder);}
                        else Focus(c.at,12);
                    }
                    y+=28;
                }
                else Row("Староста   ·   вакансия",Mint);
                if(m!=null)
                {
                    Row($"Доверие {m.trust}%    ·    с {m.began} мин    ·    выборы {m.changes}",Muted);
                    if(m.previous>0)Row("Предшественник   "+Citizen(m.previous),Muted);
                }
                var state=W.story03.states.Find(q=>q.id==c.owner && !q.retired);
                if(state!=null && int.TryParse(state.Authority.Replace("p/",""),out int id))
                    Row("Правитель   "+Citizen(id)+"   ·   "+state.id);
                Band("Население   ·   текущий год");
                foreach(var k in new[]{c.id,"*"})
                {
                    var r=W.Census041(k);
                    if(r!=null)Row($"{(k=="*"?"Регион":"Город")}   {r.start} → {r.end}   ·   +{r.born} / −{r.deaths}   ·   въезд {r.arrivals}   выезд {r.left}");
                }
                Band("Решения совета");
                if(c.id=="c/1")
                {
                    Row(m?.motive??"Заявок пока нет",Light,28);
                    var b=W.HouseById(m?.current??0)??W.houses.FindLast(q=>q.opened041>0);
                    if(b!=null && Tap(17,y,380,30,"№"+b.id+"   "+Caption(b.planned)+"   ·   "+(b.kind==Structure.Site?b.progress+"/4":"открыто "+b.opened041)))
                    {district041=false;Select(b.id);Focus(b.at,10);}
                    y+=33;
                    if(!string.IsNullOrEmpty(m?.obstacle))Row(m.obstacle,Gold);
                    var gate=W.village041.wall.Find(q=>q.gate);
                    if(gate!=null && Tap(17,y,380,29,$"Ворота {gate.at}   ·   {(gate.closed?"закрыты":"открыты")}   ·   охрана {gate.guard}"))Focus(gate.at,8);
                    y+=gate==null?0:34;
                    Row($"Собрано зерна {W.ledger.harvested}   ·   потери {W.lostGrain041}",Mint);
                }
                else Row($"Построено {c.buildings.Count}    ·    очередь {c.queue.Count}    ·    заданий {c.jobs.Count}");
                if(y+24<box.height)Row(sim.Forecast04(c.id),Gold);
            }
            if(tab041==1)
            {
                Row($"Еда {sim.Free03(c.id,"food")}   ·   зерно {sim.Free03(c.id,"grain")}   ·   казна {sim.Free03(c.id,"money")}",Mint);
                Row($"Дерево {sim.Free03(c.id,"wood")}   ·   камень {sim.Free03(c.id,"stone")}   ·   цена еды {sim.Price03(c.id,"food",0)}");
                var tech=c.knowledge.OrderByDescending(q=>q.xp).Take(3).Select(q=>sim.DiscoveryName03(q.key)+" "+q.xp);
                Row("Навыки    "+string.Join("    ",tech),Light,36);
                Band("Торговые пути");
                foreach(var r in f.roads.Where(q=>q.a==c.id || q.b==c.id).Take(3))
                    Row($"{r.id}   {r.a} → {r.b}    ·    {r.minutes} мин    ·    {(r.closed?"закрыто":r.unsafeRoad?"опасно":"открыто")}");
                Band("Караваны и отряды");
                if(f.trips.Count>0)
                {
                    trip041%=f.trips.Count;var t=f.trips[trip041];
                    if(Tap(16,y,300,30,$"{t.Account}  {Status041(t.type)}   {t.from} → {t.goal}   ·   {sim.Position03(t)}"))Focus(sim.Position03(t),9);
                    if(Tap(322,y,76,30,"Ещё"))trip041++;
                    y+=34;
                    Row($"{Status041(t.phase)}    ·    людей {t.party.Count}    ·    пайки {t.rations}    ·    {Status041(t.item)} {t.amount}");
                    if(t.type=="cart")Row($"{(t.aid041?"Помощь":"Торговля")}    ·    платит {t.Payer041}    ·    резерв {t.escrow}",Mint);
                }
                else Row("Сейчас в пути никого нет",Muted);
                var last=f.orders.FindLast(q=>q.kind=="Transfer" || q.key=="relief");
                if(last!=null)Row($"Заказ №{last.id}   ·   {Status041(last.status)}   {Status041(last.result)}");
            }
            if(tab041==2)
            {
                var center=Flight04.Position(W.camera);
                var hazard=n.hazards.FindLast(q=>q.town==c.id && q.end==0);
                if(Tap(16,y,382,32,sim.Forecast04(c.id)))Focus(hazard?.at??c.at,11);
                y+=35;
                Row($"Вода {n.waterReserve}%   ·   дикие {n.wild}   ·   овцы {W.animals.Count(q=>q.species==Species.Sheep)}");
                Row($"Ремонт {n.restored}/{n.damage}   ·   дерево {n.wood}   камень {n.stone}   труд {n.labor} мин",Muted);
                Band("Воздействие   ·   центр камеры "+center);
                for(int i=0;i<6;i++)if(Tap(16+(i%3)*129,y+(i/3)*33,124,30,titles041[i],tool041==i))tool041=i;
                y+=69;
                if(Tap(16,y,121,29,"Сила "+strength041))strength041=strength041>=1000?200:strength041+200;
                if(Tap(143,y,121,29,"Радиус "+n.radius))n.radius=(n.radius+1)%6;
                if(Tap(270,y,128,29,n.sandbox?"Бесплатно":"Цена ×"+n.cost,n.sandbox))
                {if(n.sandbox){n.sandbox=false;n.cost=1;}else if(n.cost>=3)n.sandbox=true;else n.cost++;}
                y+=34;
                string key=brushes041[tool041];
                var patient=key=="heal"?sim.Person03(selected):null;
                var at=patient?.at??center;
                var p=sim.PreviewNature04(key,at,strength041,n.radius);
                Row($"Клеток {p.cells.Count}    ·    цена {p.price}    ·    доступно {n.power}",Mint);
                bool allowed=p.cells.Count>0 && p.price<=n.power && (key!="heal" || patient!=null && !patient.dead && patient.health<100);
                Row(key=="heal"?patient?.Name??"Сначала выберите жителя":p.risk=="blocked"?"Место занято":p.risk=="no_stock"?"Не хватает сил":p.risk,Gold,32);
                if(allowed && Tap(16,y,382,31,"Применить   ·   "+titles041[tool041]))
                {
                    try
                    {
                        if(key=="raise" || key=="lower")Save.Write(FileAt("before-terrain"),W);
                        var local=f.cities.OrderBy(q=>q.at.Distance(at)).First();
                        long id=sim.Intervene04(key,at,strength041,patient==null?"":"p/"+patient.id,local.id);
                        order041="Заявка №"+id+"   ·   на следующем часу";
                    }
                    catch(Exception ex){order041="Не удалось записать копию";Debug.LogException(ex);}
                }
                y+=34;
                var receipt=n.receipts.LastOrDefault(r=>brushes041.Contains(r.key));
                if(W.exchange04.requests.Exists(q=>q.actor=="player"))Row(order041,Muted);
                if(receipt!=null)Row($"№{receipt.id}    {Status041(receipt.status)}    {Status041(receipt.result)}    ·    {receipt.delivered}",Mint);
            }
            GUI.EndGroup();
        }
    }
}
