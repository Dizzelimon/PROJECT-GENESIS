using System.Collections.Generic;

namespace Genesis
{
    // Pure queries for the presentation bridge. Calling them must never advance any RNG.
    public partial class World
    {
        public List<string> StockLines(Words t) => new List<string>
        {
            string.Format(t["FoodStore"], food, Capacity),
            string.Format(t["MillStore"], grain, flour),
            string.Format(t["ToolsStore"], wood, stone, durability),
            string.Format(t["Losses"], ledger.spoiled, ledger.logsBurned)
        };
        public string VillageSummary(Words t) => string.Format(t["Census"], Alive, births, deaths,
            houses.FindAll(h => h.kind == Structure.Home).Count, ledger.completed);
    }
    public partial class Person
    {
        public string SkillSummary(Words t) => string.Format(t["Training"], farming, mining, forestry,
            building, husbandry, lessons, reputation);
    }
}
