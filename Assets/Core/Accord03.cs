using System;
using System.Collections.Generic;

namespace Genesis
{
    [Serializable]
    public sealed class Signal03
    {
        public long id, cause, chain, order;
        public int minute;
        public string kind = "", actor = "", target = "", place = "", key = "";
        public long amount;
        public List<string> participants = new List<string>();
    }

    [Serializable]
    public sealed class Exchange03
    {
        public int schema = 1;
        public long nextSignal = 1;
        public List<Signal03> commands = new List<Signal03>();
        public List<Signal03> results = new List<Signal03>();
        public List<Signal03> politics = new List<Signal03>();
    }

    public partial class World
    {
        public Exchange03 exchange03 = new Exchange03();
    }

    public sealed partial class Life
    {
        partial void FrontierHour03(Exchange03 exchange);
        partial void StoryHour03(Exchange03 exchange);

        public void AdvanceAge03()
        {
            Tick();
            if (w.minute % 60 != 0) return;
            var exchange = w.exchange03;
            exchange.results.Clear();
            FrontierHour03(exchange);
            exchange.commands.Clear();
            exchange.politics.Clear();
            StoryHour03(exchange);
        }
    }
}
