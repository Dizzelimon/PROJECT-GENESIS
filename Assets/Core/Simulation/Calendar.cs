using System;

namespace Genesis
{
    public partial class World
    {
        public int daysPerYear = 12;
        public int YearAt(int day) => 100 + Atlas.Floor(day, daysPerYear);
        public int Ordinal(int day) => (day % daysPerYear + daysPerYear) % daysPerYear;
        public int Season => Ordinal(Day) * 4 / daysPerYear;
        public int DayAtMinute(int value) => Atlas.Floor(value, TicksPerDay);
    }

    public partial class Person
    {
        public int yearLength = 12;
        public int Age(int day) => Math.Max(0, Atlas.Floor((deathDay >= 0 ? Math.Min(day, deathDay) : day) - birth, yearLength));
    }
}
