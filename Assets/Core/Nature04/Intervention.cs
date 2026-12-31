using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public sealed class Preview04
    {
        public int price, radius;
        public string risk="";
        public List<Cell> cells=new List<Cell>();
    }

    public sealed partial class Life
    {
        public Preview04 PreviewNature04(string kind,Cell at,int strength,int radius)
        {
            var p=new Preview04{radius=radius};
            if(radius<0 || radius>5 || strength<1 || strength>1000 ||
                Math.Abs((long)at.x)>100000000 || Math.Abs((long)at.z)>100000000 ||
                !new[]{"fire","rain","plant","raise","lower","heal"}.Contains(kind))
            {p.risk="invalid";return p;}
            if(kind=="heal")radius=0;
            for(int i=-radius;i<=radius;i++)for(int j=-radius;j<=radius;j++)
            {
                if(i*i+j*j>radius*radius)continue;
                Cell u=at.Offset(i,j);
                if(kind=="raise" || kind=="lower" || kind=="plant")
                {
                    if(atlas.Read(u,edits).Wet || busy.Contains(u) ||
                        w.houses.Exists(h=>Math.Abs(h.at.x-u.x)<=2 && Math.Abs(h.at.z-u.z)<=2) ||
                        w.people.Exists(q=>!q.dead && (q.at.Equals(u) || q.path.Contains(u) || q.target.Equals(u))) ||
                        F03.roads.Exists(r=>r.path.Contains(u)))continue;
                }
                p.cells.Add(u);
            }
            p.price=N04.sandbox?0:checked((1+p.cells.Count*strength/1000)*Math.Min(1000,Math.Max(1,N04.cost)));
            if(p.cells.Count==0)p.risk="blocked";
            else if(p.price>N04.power)p.risk="no_stock";
            else if(kind=="fire")p.risk="Огонь может перекинуться на дома и переправы";
            return p;
        }

        public long Intervene04(string kind,Cell at,int strength=800,string target="",string city="c/1")
        {
            var e=w.exchange04;
            var threat=N04.hazards.FindLast(h=>h.town==city && h.end==0 && (h.kind=="fire"||h.kind=="drought") && h.at.Equals(at));
            var m=new Note04{id=e.nextId++,brush041=N04.radius,actor="player",minute=w.minute,kind="Intervention",key=kind,
                x=at.x,z=at.z,amount=strength,target=target,city=city,cause=threat?.signal??0};
            e.requests.Add(m);
            if(kind=="rain")Beliefs04.TrackRain(m);
            return m.id;
        }
        void Result04(Decision04 d,string status,string key,int n=0)
        {
            if(d.status!=null && d.status!="Accepted")return;
            var m=Report04(status,"", "",d.town,key,n,d.at,
                d.key=="rain" && d.mitigated && d.cause!=0?d.cause:d.accepted!=0?d.accepted:d.id,d.id);
            d.status=status;d.result=key;d.last=m.id;
            if(status=="Accepted")d.accepted=m.id;
        }
        partial void AidArrived041(Trip03 t,int delivered)
        {
            var d=N04.receipts.Find(x=>x.id==t.petition041);
            if(d!=null)d.delivered=delivered>0?delivered:-1;
        }
        void Petition04(Note04 x,Decision04 d)
        {
            var c=FrontierCity03(d.town);
            if(c==null || x.amount<=0 || Id03(x.actor,"faith/")==0 && Id03(x.actor,"culture/")==0)
            {Result04(d,"Rejected","invalid");return;}
            if(x.key=="restore")
            {
                var r=N04.ruins.Find(q=>q.restored==0 && q.town==c.id && (x.target==q.Key || x.target==q.target));
                if(r!=null && !r.settlement && !N04.receipts.Exists(a=>a.key=="restore" && a.site==r.id && a.status=="Accepted"))
                {
                    d.site=r.id;d.index=r.work;
                    Result04(d,"Accepted","success",1);
                }
                else Result04(d,"Rejected","blocked");
            }
            else if(x.key=="shelter")
            {
                int n=Math.Min(Math.Max(0,12-c.shelter041),x.amount);
                var site=c.id=="c/1"?null:Plot03(c,"camp");
                if(c.id!="c/1" && site==null){Result04(d,"Rejected","blocked");return;}
                if(n<1 || Free03(c.id,"wood")<n){Result04(d,"Rejected","no_stock");return;}
                Post03(c.id,"","wood",n,"shelter",x.id);
                if(site!=null){site.beds041=n;c.buildings.Add(site);}
                c.shelter041+=n;c.beds+=n;
                Result04(d,"Completed","success",n);
            }
            else if(x.key=="relief")
            {
                int n=Math.Min(64,x.amount);
                var donor=F03.cities.Where(a=>a!=c && Free03(a.id,"food")>=n+Head03(a)*2 &&
                    Commerce03(Controller03(a),Controller03(c))).OrderBy(a=>a.at.Distance(c.at)).FirstOrDefault();
                if(donor==null){Result04(d,"Rejected","no_stock");return;}
                if(!Send03(donor,c,donor.id,c.id,"food",n,null,true,d.id))Result04(d,"Rejected","blocked");
                else Result04(d,"Accepted","success",n);
            }
            else Result04(d,"Rejected","unknown_kind");
        }
        void Requests04(Exchange04 exchange)
        {
            foreach(var d in N04.receipts.Where(x=>x.status=="Accepted").ToArray())
            {
                if(d.key=="relief")
                {
                    if(d.delivered!=0)Result04(d,d.delivered>0?"Completed":"Cancelled",d.delivered>0?"success":"blocked",Math.Max(0,d.delivered));
                }
                else if(d.key=="restore")
                {
                    var r=N04.ruins.Find(q=>q.id==d.site);
                    if(r!=null && r.work>d.index)Result04(d,"Completed","success",1);
                    else if(r==null || w.minute-d.minute>4320)Result04(d,"Cancelled","blocked");
                }
                else Apply04(d);
            }
            foreach(var x in exchange.requests.OrderBy(q=>q.id))
            {
                if(N04.receipts.Exists(a=>a.id==x.id))continue;
                var d=new Decision04{id=x.id,cause=x.cause,key=x.key,at=new Cell(x.x,x.z),town=x.city,amount=x.amount,minute=w.minute};
                N04.receipts.Add(d);
                if(x.id<1 || x.minute>w.minute || (long)w.minute-x.minute>60){Result04(d,"Rejected","stale");continue;}
                if(x.kind=="Petition"){Petition04(x,d);continue;}
                if(x.kind!="Intervention" || x.actor!="player"){Result04(d,"Rejected","unknown_kind");continue;}
                if(!new[]{"fire","rain","plant","raise","lower","heal"}.Contains(x.key))
                {Result04(d,"Rejected","unknown_kind");continue;}
                if(FrontierCity03(d.town)==null){Result04(d,"Rejected","invalid");continue;}
                var p=PreviewNature04(x.key,d.at,x.amount,x.brush041>=0?x.brush041:N04.radius);
                if(p.risk=="blocked"||p.risk=="no_stock"||p.risk=="invalid"){Result04(d,"Rejected",p.risk);continue;}
                if(x.key=="heal")
                {
                    var q=Person03(Id03(x.target,"p/"));
                    if(q==null||q.dead||q.health>=100){Result04(d,"Rejected","invalid");continue;}
                    int n=Math.Min(100-q.health,1+x.amount/10);
                    q.health+=n;q.sickUntil=0;N04.power-=p.price;
                    Result04(d,"Completed","success",n);continue;
                }
                d.cells=p.cells;d.price=p.price;d.radius=p.radius;N04.power-=p.price;
                if(d.cells.Count>16)Result04(d,"Accepted","success",d.cells.Count);
                else Apply04(d);
            }
        }
        void Apply04(Decision04 d)
        {
            int end=Math.Min(d.cells.Count,d.index+16);
            for(;d.index<end;d.index++)
            {
                Cell u=d.cells[d.index];
                if(d.key=="rain")
                {
                    var g=GroundAt04(u);g.moisture=Math.Min(100,g.moisture+1+d.amount/10);g.burn=0;
                    foreach(var h in N04.hazards.Where(q=>q.end==0 && q.at.Equals(u) && (q.kind=="fire"||q.kind=="drought")))
                    {
                        if(h.strength>0 && h.signal==d.cause)d.mitigated=true;
                        h.strength=Math.Max(0,h.strength-d.amount);
                        if(h.strength==0)h.phase="recovery";
                    }
                    d.delivered++;
                }
                else if(d.key=="fire")
                {
                    if(atlas.Read(u,edits).Wet)continue;
                    var spark=N04.hazards.Find(q=>q.order==d.id && q.kind=="fire");
                    if(spark==null)
                    {
                        if(atlas.Read(d.at,edits).Wet)continue;
                        spark=StartThreat04("fire",d.town,d.at,d.amount,d.id);
                    }
                    if(spark.end==0 && !spark.reached.Contains(u) && spark.front.Count<16){spark.front.Add(u);spark.reached.Add(u);}
                    d.delivered++;
                }
                else if(Modify04(d,u))d.delivered++;
            }
            if(d.index<d.cells.Count)return;
            if(d.delivered==0){N04.power+=d.price;Result04(d,d.accepted>0?"Cancelled":"Rejected","blocked");}
            else Result04(d,"Completed","success",d.delivered);
        }
        Ground04 GroundAt04(Cell at)
        {
            var g=N04.land.Find(q=>q.at.Equals(at));
            if(g==null)
            {
                var tile=atlas.Read(at,edits);
                g=new Ground04{at=at,moisture=tile.Wet?100:w.weather.moisture,
                    fuel=tile.Tree?100:tile.Wet || tile.cover==Cover.Rock?0:42,stampDay=w.Day};
                N04.land.Add(g);
            }
            g.stamp=++N04.revision;
            return g;
        }
        bool Modify04(Decision04 d,Cell u)
        {
            if(!PreviewNature04(d.key,u,d.amount,0).cells.Contains(u))return false;
            var t=atlas.Read(u,edits);
            int y=t.y;
            if(d.key=="raise")y++;
            if(d.key=="lower")y--;
            if(Math.Abs(y-atlas.Read(u).y)>4)return false;
            bool found=edits.TryGetValue(u,out var previous);
            var e=new Edit{at=u,height=y,cover=d.key=="plant"?Cover.Birch:t.cover};
            edits[u]=e;
            if(u.Distance(w.center)<160 && !Reconnect041())
            {
                if(!found)edits.Remove(u);else edits[u]=previous;
                return false;
            }
            if(found)w.changes.Remove(previous);
            w.changes.Add(e);
            GroundAt04(u).fuel=e.cover==Cover.Birch?100:0;
            TerrainChanged?.Invoke(u);
            return true;
        }
    }
}
