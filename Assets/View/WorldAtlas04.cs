using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Genesis
{
    public sealed partial class GenesisGame
    {
        bool surveying, shifting;
        Vector2 startDrag, offset;
        Cell requestedCenter;
        int requestedStep;
        Survey04 sheet;
        Task<Survey04> pendingSheet;
        CancellationTokenSource surveyStop;
        Texture2D paper;
        const float MapWidth = 448;
        static readonly Habitat[] biomes = (Habitat[])Enum.GetValues(typeof(Habitat));
        static Color32 Tint(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        string Region(Habitat habitat) => ru["area"+habitat];

        void CloseSurvey()
        {
            surveying = shifting = false;
            sheet = null;
            pendingSheet = null;
            surveyStop?.Cancel();
            surveyStop?.Dispose();
            surveyStop = null;
            if (paper) Destroy(paper);
            paper = null;
        }
        void Survey(Cell center,int step)
        {
            shifting = false;
            offset = Vector2.zero;
            requestedStep = Mathf.Clamp(step,1,64);
            requestedCenter = Survey04.Clamp(center,requestedStep);
            surveying = true;
            surveyStop?.Cancel();
            surveyStop?.Dispose();
            surveyStop = new CancellationTokenSource();
            var token = surveyStop.Token;
            var terrain = sim.atlas;
            var at = requestedCenter;
            int scale = requestedStep;
            pendingSheet = Task.Run(() => new Survey04(terrain,at,scale,token),token);
        }
        void SurveyUpdate()
        {
            if (pendingSheet == null || !pendingSheet.IsCompleted) return;
            var done = pendingSheet;
            pendingSheet = null;
            if (done.IsCanceled) return;
            if (done.IsFaulted)
            {
                Debug.LogException(done.Exception);
                CloseSurvey();
                Notify("atlasFailed");
                return;
            }
            sheet = done.Result;
            if (!paper)
                paper = new Texture2D(Survey04.Side,Survey04.Side,TextureFormat.RGBA32,false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var ink = new Color32[sheet.pixels.Length];
            for (int i=0;i<ink.Length;i++) ink[i] = Tint(sheet.pixels[i]);
            paper.SetPixels32(ink);
            paper.Apply(false);
        }
        void JumpTo(Cell p)
        {
            CloseSurvey();
            Select(0);
            sound041?.Relocate();
            Flight04.Jump(W,p,42);
        }
        void ExplorationBadge()
        {
            var c = Flight04.Position(W.camera);
            string area = Region(sim.atlas.Sample(c.x,c.z).biome);
            float top = height-293;
            Panel(16,top,162,54,Ink);
            if (Tap(16,top,162,29,ru["atlasKey"]+"  ·  "+area))
                Survey(c,8);
            Text(19,top+29,156,25,c.x+"   "+c.z,button,Gold);
        }
        void Pin(Cell at,Color color)
        {
            float px = MapWidth*.5f + (float)(at.x-sheet.center.x)/sheet.step*2 + 1;
            float py = MapWidth*.5f - (float)(at.z-sheet.center.z)/sheet.step*2 - 1;
            Panel(px-6,py-6,12,12,Ink);
            Panel(px-4,py-4,8,8,color);
        }
        void AtlasPanel()
        {
            Panel(0,0,width,height,new Color(.02f,.045f,.06f,.73f));
            GUI.BeginGroup(new Rect((width-880)/2,(height-568)/2,880,568));
            Panel(0,0,880,568,Ink);
            Panel(0,0,880,3,Gold);
            Text(21,8,352,43,ru["atlasTitle"],header,Gold);
            Text(265,10,202,37,requestedStep*Survey04.Side+" × "+requestedStep*Survey04.Side+"  ·  "+ru["north"],small,Muted);
            if (Tap(759,13,100,32,ru["closeAtlas"])) { CloseSurvey(); GUI.EndGroup(); return; }
            var box = new Rect(20,56,MapWidth,MapWidth);
            var e = Event.current;
            bool hover = box.Contains(e.mousePosition);
            var local = e.mousePosition-box.position;
            bool ready = sheet != null && pendingSheet == null;
            var where = Flight04.Position(W.camera);
            var point = hover && ready ? sheet.FromPointer(local.x/MapWidth,local.y/MapWidth) : where;
            var tile = sim.atlas.Sample(point.x,point.z);
            Panel(box.x,box.y,MapWidth,MapWidth,new Color(.09f,.18f,.21f));
            if (sheet != null)
            {
                GUI.BeginGroup(box);
                GUI.DrawTexture(new Rect(offset.x,offset.y,MapWidth,MapWidth),paper);
                if (!shifting)
                {
                    foreach(var city in W.frontier03.cities)Pin(city.at,Mint);
                    foreach(var trip in W.frontier03.trips)Pin(sim.Position03(trip),trip.type=="army"?Color.red:Gold);
                    foreach(var h in W.nature04.hazards)if(h.end==0)Pin(h.at,new Color(1f,.36f,.18f));
                    Pin(W.center,Gold);
                    Pin(where,Light);
                }
                GUI.EndGroup();
            }
            if (!ready)
            {
                Panel(108,255,272,42,Ink);
                Text(108,255,272,42,ru["surveying"],button,Mint);
            }
            if (ready && hover && e.type == EventType.ScrollWheel && !shifting)
            {
                int next = Mathf.Clamp(e.delta.y < 0 ? sheet.step/2 : sheet.step*2,1,64);
                if (next != sheet.step) Survey(sheet.Recenter(local.x/MapWidth,local.y/MapWidth,next),next);
                e.Use();
            }
            else if (ready && hover && e.type == EventType.MouseDown)
            {
                if (e.button == 0)
                {
                    e.Use();
                    JumpTo(point);
                    GUI.EndGroup();
                    return;
                }
                shifting = true;
                startDrag = e.mousePosition;
                e.Use();
            }
            else if (shifting && e.type == EventType.MouseDrag)
            {
                offset = e.mousePosition-startDrag;
                e.Use();
            }
            else if (shifting && e.rawType == EventType.MouseUp)
            {
                Survey(sheet.center.Offset(-Mathf.RoundToInt(offset.x*sheet.step/2),Mathf.RoundToInt(offset.y*sheet.step/2)),sheet.step);
                e.Use();
            }
            Text(20,507,448,27,ru["atlasMouse"],small,Light);
            Panel(21,542,9,9,Gold);
            Text(37,532,125,28,ru["town"],small,Gold);
            Panel(165,542,9,9,Light);
            Text(181,532,107,28,ru["lens"],small);
            if (Tap(316,517,70,34,"−")) Survey(requestedCenter,requestedStep*2);
            if (Tap(395,517,73,34,"+")) Survey(requestedCenter,requestedStep/2);

            Text(493,51,355,36,Region(tile.biome),header,Mint);
            Text(493,86,360,27,$"X {point.x}     Z {point.z}     {ru["altitude"]} {tile.y}",small);
            Text(493,119,358,24,ru["visitArea"],small,Gold);
            for (int i=0;i<biomes.Length;i++)
            {
                Habitat biome = biomes[i];
                float x = 493+i%2*187, y = 149+i/2*38;
                Panel(x,y,6,33,Tint(Survey04.Color(biome)));
                var place = ready ? sheet.places[(int)biome] : null;
                if (place.HasValue)
                {
                    if (Tap(x+6,y,171,33,Region(biome)))
                    {
                        JumpTo(place.Value);
                        GUI.EndGroup();
                        return;
                    }
                }
                else Text(x+15,y,160,33,Region(biome)+"  ·  —",small,Muted);
            }
            Text(493,453,366,48,ru["atlasNote"],small,Muted);
            if (Tap(493,510,175,40,ru["centerAtlas"])) Survey(where,8);
            if (Tap(680,510,179,40,ru["atlasHome"],true)) { CloseSurvey(); Home(); }
            GUI.EndGroup();
        }
    }
}
