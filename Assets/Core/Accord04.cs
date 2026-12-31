using System;
using System.Collections.Generic;

namespace Genesis
{
    [Serializable]
    public sealed class Note04
    {
        public long id, cause, order;
        public int minute, x, z, amount, brush041=-1;
        public string kind = "", actor = "", target = "", city = "", key = "";
        public List<string> people = new List<string>();
    }

    [Serializable]
    public sealed class Exchange04
    {
        public int schema = 1;
        public long nextId = 1;
        public List<Note04> requests = new List<Note04>();
        public List<Note04> facts = new List<Note04>();
    }

    public partial class World
    {
        public Exchange04 exchange04 = new Exchange04();
    }

    public sealed partial class Life
    {
        partial void NatureHour04(Exchange04 exchange);
        partial void BeliefsHour04(Exchange04 exchange);

        public void AdvanceAge04()
        {
            AdvanceAge03();
            if (w.minute % 60 != 0) return;
            var exchange = w.exchange04;
            exchange.facts.Clear();
            NatureHour04(exchange);
            exchange.requests.Clear();
            BeliefsHour04(exchange);
        }
    }
}
