using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        Region03 F03 => w.frontier03;
        City03 FrontierCity03(string key) => F03.cities.Find(c => c.id == key);
        static bool BaseGoods03(string key) => key == "food" || key == "wood" || key == "stone" || key == "grain";
        static bool IsHome03(Balance03 b) => b.owner == "c/1" && BaseGoods03(b.item);
        int LedgerStart03(string item) => item switch
        {
            "wood" => w.ledger.startWood,
            "stone" => w.ledger.startStone,
            "grain" => w.ledger.startGrain,
            _ => w.ledger.startFood
        };
        Balance03 Lookup03(string owner, string item) =>
            F03.accounts.Find(b => b.owner == owner && b.item == item);

        Balance03 Account03(string owner, string item, int opening = 0)
        {
            var b = Lookup03(owner, item);
            if (b != null)
                return b;
            b = new Balance03 { owner = owner, item = item, stock = opening, opening = opening };
            if (IsHome03(b))
                b.opening = LedgerStart03(item);
            if (item == "food" && opening > 0 && FrontierCity03(owner) != null && !IsHome03(b))
                b.lots.Add(new Lot03 { quantity = opening, expiry = w.minute + 4320 });
            F03.accounts.Add(b);
            return b;
        }

        public int Free03(string owner, string item)
        {
            int value = Lookup03(owner, item)?.stock ?? 0;
            if (owner == "c/1")
                value = item switch
                {
                    "food" => w.food - meals,
                    "wood" => Wood,
                    "stone" => Stone,
                    "grain" => Math.Max(0, Grain - seedFloor),
                    "flour" => Flour,
                    "tools" => w.durability - toolsHeld,
                    _ => value
                };
            return value - (Lookup03(owner, item)?.held ?? 0);
        }

        int Room03(string owner, string item)
        {
            var c = FrontierCity03(owner);
            if (item == "money" || c == null)
                return int.MaxValue - (Lookup03(owner, item)?.stock ?? 0);
            if (owner == "c/1" && BaseGoods03(item))
            {
                int n = item switch
                {
                    "food" => w.food,
                    "wood" => w.wood,
                    "stone" => w.stone,
                    _ => w.grain
                };
                return Math.Max(0, w.Capacity - n);
            }
            return Math.Max(0, c.store - (Lookup03(owner, item)?.stock ?? 0));
        }

        // Save v2 validates the old equation on decode. Keep its original opening
        // separately and bridge only external flows into the four adjustable terms.
        void Change03(Balance03 b, int n)
        {
            checked
            {
                if (!IsHome03(b))
                {
                    b.stock += n;
                    return;
                }
                switch (b.item)
                {
                    case "food":
                        w.food += n;
                        w.ledger.startFood += n;
                        break;
                    case "wood":
                        w.wood += n;
                        w.ledger.startWood += n;
                        break;
                    case "stone":
                        w.stone += n;
                        w.ledger.startStone += n;
                        break;
                    case "grain":
                        w.grain += n;
                        w.ledger.startGrain += n;
                        break;
                }
            }
        }

        void Post03(string from, string to, string item, int n, string reason, long cause = 0, bool loss = false)
        {
            if (n == 0 || from == to)
                return;
            if (n < 0 || (from != "" && n > Free03(from, item)) || (to != "" && n > Room03(to, item)))
                throw new InvalidOperationException($"{w.minute} {reason} {from}>{to} {item} {n} #{cause}");
            int expiry = 0;
            checked
            {
                if (from != "")
                {
                    var b = Account03(from, item);
                    Change03(b, -n);
                    int left = n;
                    while (left > 0 && b.lots.Count > 0)
                    {
                        var lot = b.lots[0];
                        if (expiry == 0)
                            expiry = lot.expiry;
                        int taken = Math.Min(left, lot.quantity);
                        left -= taken;
                        lot.quantity -= taken;
                        if (lot.quantity == 0)
                            b.lots.RemoveAt(0);
                    }
                    if (to != "")
                        b.sent += n;
                    else if (loss)
                        b.lost += n;
                    else
                        b.used += n;
                }
                if (to != "")
                {
                    var b = Account03(to, item);
                    Change03(b, n);
                    if (item == "food" && !IsHome03(b))
                    {
                        int shelf = Shelf03(FrontierCity03(to));
                        var lot = new Lot03 { quantity = n, cause = cause, expiry = expiry == 0 ? w.minute + shelf : expiry };
                        int i = b.lots.FindIndex(x => x.expiry > lot.expiry);
                        if (i < 0)
                            b.lots.Add(lot);
                        else
                            b.lots.Insert(i, lot);
                    }
                    if (from == "")
                        b.made += n;
                    else
                        b.received += n;
                }
                if (loss)
                    F03.losses += n;
            }
            var log = F03.journal;
            log.Add(new Entry03
            {
                minute = w.minute,
                from = from,
                to = to,
                item = item,
                count = n,
                reason = reason,
                cause = cause
            });
            if (log.Count > 512)
                log.RemoveRange(0, 64);
        }

        void Archive03(Trip03 t)
        {
            foreach (var b in F03.accounts.FindAll(x => x.owner == t.Account))
            {
                if (b.stock != 0 || b.Expected != 0 || b.held != 0)
                    throw new InvalidOperationException("Unsettled " + t.Account + " " + b.item);
                var a = Account03("settled", b.item);
                checked
                {
                    a.received += b.received;
                    a.sent += b.sent;
                    a.used += b.used;
                    a.lost += b.lost;
                }
                F03.accounts.Remove(b);
            }
            F03.trips.Remove(t);
        }

        public string Audit03()
        {
            if (!w.ledger.Balanced(w) || !ReservationsValid)
                return "c/1 ledger @" + w.minute;
            var global = new Dictionary<string, long>();
            foreach (var b in F03.accounts)
            {
                long actual = IsHome03(b) ? LedgerStart03(b.item) : b.stock;
                if (b.item == "food" && !IsHome03(b) && b.lots.Sum(x => x.quantity) != b.stock)
                    return $"@{w.minute} {b.owner} food lots";
                if (b.Expected != actual || b.held < 0 || (!IsHome03(b) && b.stock < b.held))
                {
                    var e = F03.journal.FindLast(x => x.item == b.item && (x.from == b.owner || x.to == b.owner));
                    return $"@{w.minute} {b.owner}/{b.item} expected {b.Expected} got {actual} held {b.held} #{e?.cause} {e?.reason}";
                }
                global.TryGetValue(b.item, out long delta);
                global[b.item] = checked(delta + b.sent - b.received);
            }
            foreach (var g in global)
                if (g.Value != 0)
                    return $"@{w.minute} net {g.Key} {g.Value}";
            return "";
        }
    }
}
