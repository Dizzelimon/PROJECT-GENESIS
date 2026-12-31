using System;
using System.Collections.Generic;
namespace Genesis
{
    // Bounded four-neighbour flood search. Preallocated storage per active region.
    sealed class Navigation
    {
        readonly int W, Mid;
        int[] offsets;
        readonly int[] back, queue;
        readonly bool[] blocked;
        readonly int[] height;
        readonly Cell center;

        public readonly List<Cell> trees = new List<Cell>(), rocks = new List<Cell>();
        int Index(Cell p) => p.x - center.x + Mid + (p.z - center.z + Mid) * W;
        Cell At(int i) => center.Offset(i % W - Mid, i / W - Mid);
        public Navigation(World w, Atlas map, Dictionary<Cell, Edit> edits)
        {
            center = w.center;
            Mid = 35;
            foreach (var h in w.houses)
                Mid = Math.Max(Mid, 10 + Math.Max(Math.Abs(h.at.x - center.x), Math.Abs(h.at.z - center.z)));
            W = 2 * Mid + 1;
            back = new int[W * W];
            queue = new int[W * W];
            height = new int[W * W];
            blocked = new bool[W * W];
            reachable = new bool[W * W];
            offsets = new[] { 1, -1, W, -W };
            for (int i = 0; i < blocked.Length; i++)
            {
                var p = At(i);
                var t = map.Read(p, edits);
                height[i] = t.y;
                blocked[i] = t.Wet || i < W || i >= W * (W - 1) || i % W == 0 || i % W == W - 1;
                if (blocked[i])
                    continue;
                if (t.Tree)
                    trees.Add(p);
                if (t.cover == Cover.Rock || t.cover == Cover.Ore)
                    rocks.Add(p);
            }
            foreach (var h in w.houses)
            {
                if (h.kind == Structure.Field)
                    continue;
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        blocked[Index(h.at.Offset(x, z))] = true;
            }
            foreach(var wall in w.village041.wall)
                if(wall.condition>0 && (!wall.gate || wall.closed) && Free(wall.at))
                    blocked[Index(wall.at)]=true;
            Flood(w.Find(Structure.Hearth).Door);
            for (int i = 0; i < back.Length; i++)
                reachable[i] = back[i] != 0;
        }
        readonly bool[] reachable;
        public bool Reachable(Cell p) => Free(p) && reachable[Index(p)];
        public void Restore(Tile t, Cell c)
        {
            var list = t.Tree ? trees : rocks;
            int idx = list.FindIndex(p => Index(p) > Index(c));
            list.Insert(idx < 0 ? list.Count : idx, c);
        }
        public bool Free(Cell p) => Math.Abs(p.x - center.x) < Mid && Math.Abs(p.z - center.z) < Mid && !blocked[Index(p)];
        public bool Step(Cell a, Cell b) => Free(a) && Free(b) && a.Distance(b) == 1 &&
            Math.Abs(height[Index(a)] - height[Index(b)]) <= 2;
        public bool Valid(Person p)
        {
            Cell prev = p.at;
            for (int i = p.path.Count - 1; i >= 0; i--)
            {
                if (!Step(prev, p.path[i]))
                    return false;
                prev = p.path[i];
            }
            return Free(prev) && prev.Equals(p.target);
        }
        public int Distance041(Cell from,Cell to)
        {
            if(!Free(from) || !Reachable(to)) return -1;
            int end=Index(to);
            Flood(from,end);
            if(back[end]==0)return -1;
            int distance=0;
            while(end!=Index(from)){distance++;end=back[end];}
            return distance;
        }
        public bool Route(Person p, Cell target)
        {
            p.path.Clear();
            if (!Free(target) || !Free(p.at))
                return false;
            int start = Index(p.at), end = Index(target);
            Flood(p.at, end);
            if (back[end] == 0)
                return false;
            for (int i = end; i != start; i = back[i])
                p.path.Add(At(i));
            return true;
        }
        void Flood(Cell point, int end = 0)
        {
            int start = Index(point);
            Array.Clear(back, 0, back.Length);
            int n = 1;
            queue[0] = start;
            back[start] = start;
            for (int q = 0; q < n && back[end] == 0; q++)
            {
                int cur = queue[q];
                foreach (int offset in offsets)
                {
                    int j = cur + offset;
                    if (blocked[j] || back[j] != 0 || Math.Abs(height[cur] - height[j]) > 2)
                        continue;
                    back[j] = cur;
                    queue[n++] = j;
                }
            }
        }
    }
}
