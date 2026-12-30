using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Genesis
{
    // Bounded dispatch: obsolete builds finish off-thread and are never published.
    public sealed class StreamGrid<T>
    {
        sealed class Job
        {
            public Cell key;
            public bool far, discard;
            public Task<T> task;
            public double ms;
        }
        readonly Dictionary<Cell, bool> live = new Dictionary<Cell, bool>();
        readonly List<Job> jobs = new List<Job>();
        readonly List<Cell> drop = new List<Cell>();
        readonly HashSet<Cell> dirty = new HashSet<Cell>();
        public int Count => live.Count;
        public int Running => jobs.Count;
        public double LastMs
        {
            get; private set;
        }
        public bool Contains(Cell id) => live.ContainsKey(id);
        static int Dist(Cell a, Cell b) => Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.z - b.z));
        public void Invalidate(Cell id)
        {
            if (live.ContainsKey(id))
                dirty.Add(id);
            foreach (var j in jobs)
                if (j.key.Equals(id))
                    j.discard = true;
        }
        public void Pump(Cell center, int radius, Func<Cell, bool, Func<T>> prepare, Action<Cell, T> apply, Action<Cell> unload)
        {
            drop.Clear();
            foreach (var pair in live)
                if (Dist(pair.Key, center) > radius)
                    drop.Add(pair.Key);
            foreach (var id in drop)
            {
                unload(id);
                live.Remove(id);
                dirty.Remove(id);
            }
            int quota = 2;
            for (int i = jobs.Count - 1; i >= 0 && quota > 0; i--)
            {
                Job j = jobs[i];
                if (!j.task.IsCompleted)
                    continue;
                jobs.RemoveAt(i);
                T data = j.task.GetAwaiter().GetResult();
                int d = Dist(j.key, center);
                if (j.discard || d > radius || j.far != (d > 2))
                    continue;
                LastMs = j.ms;
                apply(j.key, data);
                live[j.key] = j.far;
                dirty.Remove(j.key);
                quota--;
            }
            for (int d = 0; d <= radius && jobs.Count < 4; d++)
                for (int z = -d; z <= d && jobs.Count < 4; z++)
                    for (int x = -d; x <= d && jobs.Count < 4; x++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != d)
                            continue;
                        Cell id = center.Offset(x, z);
                        if (live.TryGetValue(id, out bool far) && far == (d > 2) && !dirty.Contains(id))
                            continue;
                        bool pending = false;
                        foreach (var other in jobs)
                            if (other.key.Equals(id))
                                pending = true;
                        if (pending)
                            continue;
                        var j = new Job { key = id, far = d > 2 };
                        var produce = prepare(id, j.far);
                        j.task = Task.Run(() => { var watch = Stopwatch.StartNew(); var result = produce(); j.ms = watch.Elapsed.TotalMilliseconds; return result; });
                        jobs.Add(j);
                    }
        }
    }
}
