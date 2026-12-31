using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Genesis;

partial class Program
{
    static void Prosperity()
    {
        const int seed = 3559;
        var s = Load(Village.Found(seed, 20));
        Hours(s);
        var blocked = Resume(s);
        foreach (var road in blocked.w.frontier03.roads)
            blocked.RoadStatus03(road.id, true, false, road.bridge, road.pier);
        Hours(s, 120);
        Hours(blocked, 120);
        var f = s.w.frontier03;
        var c = f.cities.OrderByDescending(c => c.exports - c.imports).First();
        var sale = s.BalanceFrontier03(c.id, "money");
        var closed = blocked.BalanceFrontier03(c.id, "money");
        var buyer = f.cities.OrderByDescending(c => c.imports).First();
        Console.WriteLine($"seed={seed} t={s.w.minute} {c.id} export={c.exports} import={c.imports} money {sale.opening}+{sale.received}-{sale.sent}={sale.closing} isolated={closed.closing} buyer={buyer.id} paid={buyer.imports} deliveries={f.deliveries}");
        Check(c.exports > c.imports && sale.closing > closed.closing && blocked.w.frontier03.deliveries == 0, "trade surplus");
    }
}
