using UnityEngine;

namespace Genesis
{
    public sealed partial class Inhabitants
    {
        GameObject region041;
        Cell origin041, chunk041;
        int hour041=-1, radius041, wall041, gate041;
        void RegionalFrame041(int radius)
        {
            var point=Flight04.Position(w.camera);
            var chunk=Atlas.Chunk(point);
            int hour=w.minute/60;
            int wall=w.village041.wall.Count;
            int gate=w.village041.gateRevision;
            if(origin041.Equals(view.origin) && chunk041.Equals(chunk) && hour041==hour &&
               radius041==radius && wall041==wall && gate041==gate)return;
            gate041=gate;
            hour041=hour;radius041=radius;wall041=wall;chunk041=chunk;origin041=view.origin;
            int reach=(radius+1)*Atlas.Size;
            var min=point.Offset(-reach,-reach);var max=point.Offset(reach,reach);
            var m=new Voxels();
            void Block(Vector3 p,float x,float y,float z,float a,float b,float d,int color)
                =>m.Box(p.x+x,p.y+y,p.z+z,a,b,d,color);
            foreach(var s in w.village041.wall)
            {
                if(s.condition<=0 || s.at.Distance(point)>reach*2)continue;
                var p=Position(s.at);
                bool vertical=Mathf.Abs(s.at.x-w.center.x)==16;
                int wood=s.stone?0x96948B:0x805337;
                for(int i=-1;i<=1;i++)
                {
                    if(s.gate && !s.closed && i==0)continue;
                    float dx=vertical?0:i*.33f,dz=vertical?i*.33f:0;
                    float h=s.gate?1.56f:.38f+s.condition*.008f;
                    Block(p,dx,0,dz,.29f,h,.29f,wood);
                    Block(p,dx,h,dz,.17f,.12f,.17f,0xC69C6D);
                }
                if(s.gate)Block(p,0,1.56f,0,vertical?.42f:1.13f,.19f,vertical?1.13f:.42f,0x4F3A2D);
            }
            foreach(var q in simulation.FrontierView03(min,max).marks)
            {
                if(q.kind=="building" && q.id.StartsWith("c/"))
                {
                    var p=Position(q.at);
                    Block(p,0,0,0,1.95f,1.38f,1.8f,0xD5B58A);
                    Block(p,0,0,-.92f,.51f,.98f,.08f,0x574339);
                    for(int i=0;i<4;i++)Block(p,0,1.38f+i*.21f,0,2.4f,.22f,2.2f-.49f*i,
                        q.key=="home"?0x9E4939:0x466A74);
                }
                if(q.kind=="cart" || q.kind=="army" || q.kind=="move")
                {
                    var p=Position(q.at);
                    Block(p,0,.2f,0,.88f,.38f,1.24f,0x916640);
                    foreach(float dx in new[]{-.47f,.47f})
                        Block(p,dx,.05f,0,.14f,.46f,.49f,0x47372B);
                    Block(p,0,.58f,0,.8f,.39f,.94f,0xF5D79F);
                    Block(p,.36f,.59f,0,.07f,1.3f,.07f,0x56372B);
                    Block(p,.59f,1.55f,0,.48f,.32f,.06f,q.kind=="army"?0xC33F32:0x208775);
                }
            }
            foreach(var q in simulation.NatureView04(min,max).marks)
            {
                var p=Position(q.at);
                if(q.kind=="ruin")
                    for(int i=-1;i<=1;i++)Block(p,i*.39f,.08f,-.2f,.37f,i==0?.58f:.32f,.45f,0x66544A);
                if(q.water>0)Block(p,0,.015f,0,1,.04f*q.water,1,0x4792A4);
                else if(q.ash>0 || q.snow>0)Block(p,0,.01f,0,.96f,.03f,.96f,q.ash>0?0x514C49:0xE2EDF3);
                if(q.burn>0)
                {
                    Block(p,0,0,0,.52f,.24f+q.burn*.014f,.48f,0xD84D1A);
                    Block(p,.08f,.1f,.07f,.34f,.21f+q.burn*.018f,.35f,0xFFB338);
                }
            }
            WorldView.Release(region041);
            region041=m.points.Count==0?null:view.Draw("Region",m,view.solid,Vector3.zero);
        }
    }
}
