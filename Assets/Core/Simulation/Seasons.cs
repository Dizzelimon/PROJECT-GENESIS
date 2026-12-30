using System;

namespace Genesis
{
    public enum WeatherKind
    {
        Clear, Rain, Snow, Fog, Storm
    }

    [Serializable]
    public sealed class Climate
    {
        public WeatherKind kind;
        public uint state;
        public int until, strength, moisture = 60, degrees, periods;
        public bool Cold => degrees < 3;
        public bool Stress => degrees < 0 || degrees >= 33 || moisture <= 20 || kind == WeatherKind.Storm;
        public float Intensity => strength / 100f;
        public void Forecast(World w, Habitat biome)
        {
            if (w.minute < until)
                return;
            if (periods++ == 0)
                state = Dice.Hash(w.seed, 920, 211);
            int Next(int n) => Dice.Below(ref state, n);
            int regional = biome == Habitat.Taiga || biome == Habitat.Pines || biome == Habitat.Tundra ? -6 :
                biome == Habitat.Dune || biome == Habitat.Jungle || biome == Habitat.Savannah ? 8 : 0;
            int season = w.Season;
            degrees = (season == 0 ? 14 : season == 1 ? 27 : season == 2 ? 11 : -4) + regional + Next(13) - 6;
            int rain = (season == 1 ? 19 : 38) - regional;
            int roll = Next(100);
            kind = roll < 6 ? WeatherKind.Storm : roll < rain ? (degrees < 2 ? WeatherKind.Snow : WeatherKind.Rain)
                : roll < rain + 13 ? WeatherKind.Fog : WeatherKind.Clear;
            strength = kind == WeatherKind.Clear ? 0 : 35 + Next(66);
            int seasonEnd = (w.Day - w.Day % (w.daysPerYear / 4) + w.daysPerYear / 4) * 1440;
            until = Math.Min(seasonEnd, w.minute + 180 + Next(601));
        }
        public void Hour()
        {
            int rain = kind == WeatherKind.Storm || kind == WeatherKind.Rain ? 2 + strength / 20 :
                kind == WeatherKind.Snow ? 1 : kind == WeatherKind.Fog ? 0 : degrees >= 28 ? -2 : -1;
            moisture = Math.Max(0, Math.Min(100, moisture + rain));
        }
        public bool Plantable => degrees >= 0 && moisture > 4;
        public bool Growing(int minute) => minute % (degrees < 0 ? 5 : Stress ? 3 : moisture > 85 ? 2 : 1) == 0;
        public int Yield(int skill) => Math.Max(3, 14 + skill / 24 - (degrees < 0 ? 6 : 0)
            - (moisture < 20 ? 5 : 0) - (degrees >= 33 ? 3 : 0) - (kind == WeatherKind.Storm ? 3 : 0));
    }
    public partial class World
    {
        public Climate weather = new Climate();
        public int fuelShortage, hungryHours, emergencyShifts, winterStores, sickness;
        public bool Rationing => food < 3 * Alive;
    }
    public sealed partial class Life
    {
        Habitat localClimate;
        void Conditions()
        {
            w.weather.Forecast(w, localClimate);
            if (w.minute % 60 != 0)
                return;
            w.weather.Hour();
            if (w.Rationing)
                w.hungryHours++;
            if (w.minute % 1440 == 0 && w.Season == 3)
                w.winterStores = w.food;
            if (!w.weather.Cold || w.fuelShortage == 0)
                return;
            foreach (var p in w.people)
            {
                if (p.dead || !p.Adult(w.Day) || p.sickUntil > w.minute)
                    continue;
                if (Dice.Hash(w.seed, p.id, w.minute / 60) % 1000 < Math.Min(20, w.fuelShortage))
                {
                    p.sickUntil = w.minute + 400;
                    w.sickness++;
                }
            }
        }
        // Health, care and emergency work are still evaluated every minute.
        int MealThreshold => w.Rationing ? 485 : 350;
    }
}
