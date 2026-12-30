using System;
using System.Linq;
using Genesis;

partial class Program
{
    static void WeatherTest()
    {
        var control = Start(7841, 40);
        var frost = new Life(Save.Decode(Save.Encode(control.w)), text, names);
        foreach (var s in new[] { control, frost })
        {
            bool cold = s == frost;
            var climate = s.w.weather;
            climate.until = s.w.minute + 4321;
            climate.strength = cold ? 100 : 10;
            climate.kind = cold ? WeatherKind.Snow : WeatherKind.Fog;
            climate.degrees = cold ? -12 : 18;
            for (int i = 0; i < 4320; i++)
            {
                s.Tick();
                Check(s.ReservationsValid && s.w.ledger.Balanced(s.w), "weather balance");
            }
            var w = s.w;
            Console.WriteLine($"season {climate.degrees} C: harvested={w.ledger.harvested}, food={w.food}, fuel={w.ledger.logsBurned}, shortage hours={w.hungryHours}, emergency shifts={w.emergencyShifts}, alive={w.Alive}");
        }
        Check(control.w.ledger.harvested > frost.w.ledger.harvested && control.w.food > frost.w.food &&
            frost.w.emergencyShifts > control.w.emergencyShifts && frost.w.ledger.logsBurned > control.w.ledger.logsBurned, "frost");
        var a = Start(3791, 20);
        var b = Start(3791, 40);
        for (int i = 0; i < 12 * 1440; i++)
        {
            a.Tick();
            b.Tick();
            Check(a.w.weather.state == b.w.weather.state && a.w.weather.kind == b.w.weather.kind, "independent weather");
        }
        Console.WriteLine("PASS independent weather for a full year and controlled frost comparison");
    }
}
