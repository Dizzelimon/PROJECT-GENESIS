using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Genesis;
class Program {
    static void Main(){
        var text=new Words(File.ReadAllText("Assets/Resources/Russian.txt"));
        var names=new Names(File.ReadAllText("Assets/Resources/Cultures.txt"),text);
        foreach(int n in new[]{28,40,100}){
            var sim=new Life(Village.Found(7841,n),text,names);
            var w=sim.w;
            var sw=Stopwatch.StartNew();
            for(int i=0;i<14400;i++)sim.Tick();
            Console.WriteLine($"{n} {w.name} pos={w.center} dead={w.people.Count(p=>p.dead)} named={w.people.Count(p=>p.nick.Length>0)} food={w.food} wood={w.wood} rock={w.stone} builds={w.houses.Count(p=>p.progress==4)} work={w.people.Sum(p=>p.work)} memory={w.people.Max(p=>p.memories.Count)} elapsed={sw.ElapsedMilliseconds}");
        }
    }
}
