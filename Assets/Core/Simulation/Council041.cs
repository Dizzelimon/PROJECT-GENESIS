using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    [Serializable]
    public sealed class Year041
    {
        public string town;
        public int year, start, born, arrivals, deaths, left, end;
        public bool Balanced => start + born + arrivals - deaths - left == end;
        public override string ToString() => $"{year} г. · {start} → {end} · рожд. {born} · умерло {deaths} · прибыло {arrivals} · выбыло {left}";
    }
    [Serializable]
    public sealed class Resident041
    {
        public int id;
        public string town;
    }
    [Serializable]
    public sealed class Council041
    {
        public string town, motive="", obstacle="", outcome="";
        public int elder, began, vote, trust=65, current, previous, changes;
    }
    [Serializable]
    public sealed class Barrier041
    {
        public Cell at;
        public bool gate, closed, stone;
        public int condition=100, guard;
    }
    [Serializable]
    public sealed class Village041
    {
        public List<Year041> years=new List<Year041>();
        public List<Resident041> residents=new List<Resident041>();
        public List<Council041> councils=new List<Council041>();
        public List<Barrier041> wall=new List<Barrier041>();
        public List<int> applicants=new List<int>();
        public int gateRevision, alarmUntil, nextSegment, maintenance, roads, tolls;
        public string obstacle="";
        public bool initialized;
    }
    public partial class World
    {
        public Village041 village041=new Village041();
        public Council041 Mayor041(string town="c/1") => village041.councils.Find(q=>q.town==town);
        public Year041 Census041(string town="*") => village041.years.FindLast(q=>q.town==town);
    }
}
