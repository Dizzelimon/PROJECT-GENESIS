#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Optional test probe for a disposable copy only. Never install in the shipping project.
using System;
using System.Linq;
using Genesis;
using UnityEngine;

static class FrontierPlayerProbe
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Check()
    {
        if (!Environment.GetCommandLineArgs().Contains("-genesisSmoke")) return;
        var words = new Words(Resources.Load<TextAsset>("Russian").text);
        var names = new Names(Resources.Load<TextAsset>("Cultures").text,words);
        Life Run(World w) => new Life(w,words,names);
        var s=Run(Village.Found(7841,20));
        Life other=null;
        for (int i=0;i<4320;i++)
        {
            s.AdvanceAge03();
            other?.AdvanceAge03();
            if (i==2159) other=Run(Save.Decode(Save.Encode(s.w)));
            if (s.w.minute%60==0 && s.Audit03()!="") throw new Exception(s.Audit03());
        }
        var f=s.w.frontier03;
        if (f.cities.Count<3 || f.deliveries==0 || !Save.Encode(s.w).SequenceEqual(Save.Encode(other.w)))
            throw new Exception("Frontier03 player replay");
        Debug.Log($"PASS Frontier03 ticks=4320 cities={f.cities.Count} deliveries={f.deliveries} replay=identical");
    }
}
#endif
