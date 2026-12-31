using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{
    public sealed partial class Life
    {

        public int Price03(string owner, string item, int minutes) => QuoteFrontier03(owner, item, minutes).price;

        void Transfer03(Signal03 x, Receipt03 r)
        {
            if (x.key != "money" && x.key != "food" && x.key != "wood" && x.key != "stone")
            {
                Reject03(r, "unknown_kind");
                return;
            }
            var a = FrontierCity03(Address03(x.actor));
            var b = FrontierCity03(Address03(x.target));
            if (a == null || b == null || x.actor == x.target || !Commerce03(Controller03(a), Controller03(b)) ||
                a.occupation != "" && Controller03(a) != a.owner || b.occupation != "" && Controller03(b) != b.owner)
            {
                Reject03(r, "no_access");
                return;
            }
            if (x.amount <= 0 || x.amount > Free03(x.actor, x.key) || x.amount > Room03(x.target, x.key))
            {
                Reject03(r, "no_stock");
                return;
            }
            int n = (int)x.amount;
            if (x.key == "money" || a == b)
            {
                Post03(x.actor, x.target, x.key, n, "transfer", x.id);
                Answer03(r, "Completed", "paid", n);
                return;
            }
            Send03(a, b, x.actor, x.target, x.key, n, r);
        }

        bool Send03(City03 a, City03 b, string source, string recipient, string item, int n, Receipt03 r, bool gift=false, long petition=0)
        {
            bool Fail(string key)
            {
                if (r != null)
                    Reject03(r, key);
                return false;
            }
            int minutes = Duration03(a.id, b.id);
            if (minutes < 0 || F03.trips.Exists(q => q.type == "cart" && q.item == item &&
                q.from == b.id && q.to == a.id && q.amount > 0))
                return Fail("blocked");
            bool sale = !gift && source == a.id && recipient == b.id;
            string payer = gift ? a.id : recipient;
            int price = sale ? Price03(source, item, minutes) : 0, fee = sale || gift ? 1 + minutes / 360 : 0;
            int packs = minutes / 1440;
            if (n > 64 || n > Room03(recipient, item) || Free03(source, item) < n ||
                Free03(a.id, "food") < packs + (source == a.id && item == "food" ? n : 0) ||
                Free03(payer, "money") < n * (price + fee))
                return Fail("no_stock");
            var crew = Residents03(a).Where(p => Eligible03(a, p)).OrderBy(p => p.id).Take(n >= 24 ? 2 : 1).ToArray();
            if (crew.Length == 0 || crew.Length >= Residents03(a).Count(p => !p.dead))
                return Fail("no_access");
            var t = new Trip03
            {
                id = F03.nextTrip++,
                from = a.id,
                to = b.id,
                goal = b.id,
                node = a.id,
                aid041=gift, petition041=petition, source = source,
                recipient = recipient,
                item = item,
                amount = n,
                price = price,
                fee = fee,
                sender = Controller03(a),
                receiver = Controller03(b),
                escrow = n * (price + fee),
                rations = packs,
                guards = crew.Length - 1,
                due = w.minute + 60,
                nextMeal = w.minute + 1440,
                expires = item == "food" ? w.minute + 2880 : 0,
                order = r?.id ?? 0,
                chain = r?.chain ?? 0
            };
            if(a.id=="c/1" && w.Find(Structure.Market)!=null)t.speed++;
            if (Knows03(a, "wheel"))
                t.speed += 2;
            if (Knows03(a, "axle"))
                t.speed += 3;
            if (Knows03(a, "escort"))
                t.guards++;
            if (Free03(a.id, "cart") > 0)
            {
                Post03(a.id, "", "cart", 1, "harness", r?.id ?? 0);
                t.speed += 3;
            }
            F03.trips.Add(t);
            foreach (var p in crew)
                Board03(a, t, p);
            if (r != null)
            {
                Answer03(r, "Accepted", "reserved", n);
                t.cause = r.last;
            }
            // Staging is a sealed lot at origin, outside the stock available to v2 tasks.
            Post03(source, t.Account, item, n, "reserve", t.cause);
            if (item == "food")
                t.expires = Math.Min(t.expires, Account03(t.Account, item).lots[0].expiry);
            Post03(a.id, t.Account, "food", packs, "provisions", t.cause);
            if (t.escrow > 0)
                Account03(payer, "money").held += t.escrow;
            return true;
        }

        void Lose03(Trip03 t, int n, string reason, string captor = "")
        {
            n = Math.Min(t.amount, n);
            if (n <= 0)
                return;
            t.amount -= n;
            string trader = t.party.Count == 0 ? t.source : P03(t.party[0]);
            var x = Emit03("TradeLost", trader, captor, t.from, reason, n, t.cause, t.chain);
            if (t.chain == 0)
                t.chain = x.id;
            t.cause = x.id;
            x.participants.AddRange(t.party.Select(P03));
            Cell at = Position03(t);
            x.participants.AddRange(Residents03(FrontierCity03(t.from))
                .Where(p => !p.dead && p.at.Distance(at) <= 2).OrderBy(p => p.id).Select(P03));
            Post03(t.Account, captor, t.item, n, reason, x.id, true);
            if (t.amount == 0)
            {
                t.goal = t.from;
                t.reason = reason;
            }
        }

        partial void AidArrived041(Trip03 t,int delivered);
        void SettleCart03(Trip03 t, int delivered)
        {
            if(t.settled041)return;
            t.settled041=true;
            if(t.petition041!=0)AidArrived041(t,delivered);
            if (t.escrow > 0)
                Account03(t.Payer041, "money").held -= t.escrow;
            t.escrow = 0;
            if (delivered > 0)
            {
                Post03(t.Account, t.recipient, t.item, delivered, "unload", t.cause);
                Post03(t.recipient, t.source, "money", delivered * t.price, "sale", t.cause);
                Post03(t.Payer041, P03(t.party[0]), "money", delivered * t.fee, "haul", t.cause);
                FrontierCity03(t.from).exports += delivered * t.price;
                if(!t.aid041) FrontierCity03(t.to).imports += delivered * (t.price + t.fee);
                t.amount -= delivered;
                ExchangeIdeas03(FrontierCity03(t.from), FrontierCity03(t.to), t.party[0].id);
                F03.deliveries++;
            }
            var r = OrderRecord03(t.order);
            Answer03(r, delivered > 0 ? "Completed" : "Cancelled",
                delivered > 0 ? "delivered" : t.reason == "" ? "blocked" : t.reason, delivered);
            t.goal = t.from;
            t.phase = "return";
        }

        void Freight03(Trip03 t)
        {
            if (t.due > w.minute)
                return;
            if (t.goal != t.from && (Controller03(FrontierCity03(t.from)) != t.sender || Controller03(FrontierCity03(t.to)) != t.receiver ||
                Address03(t.recipient) != t.to || !Commerce03(t.sender, t.receiver)))
            {
                t.goal = t.from;
                t.reason = "no_access";
            }
            if (t.party.Count == 0)
                Lose03(t, t.amount, "crew");
            if (t.goal == t.from && t.escrow > 0)
            {
                Account03(t.Payer041, "money").held -= t.escrow;
                t.escrow = 0;
            }
            if (t.expires > 0 && w.minute >= t.expires && t.amount > 0)
            {
                Lose03(t, (t.amount + 3) / 4, "spoil");
                t.expires += 1440;
            }
            if (w.minute >= t.nextMeal)
            {
                t.nextMeal += 1440;
                if (t.rations > 0)
                {
                    t.rations--;
                    Post03(t.Account, "", "food", 1, "meal", t.cause);
                }
                else if (t.amount > 0 && t.goal != t.from)
                {
                    t.goal = t.from;
                    t.reason = "no_stock";
                }
            }
            if (!Travel03(t))
                return;
            if (t.node != t.from)
            {
                SettleCart03(t, Math.Min(t.amount, Room03(t.recipient, t.item)));
                return;
            }
            SettleCart03(t, 0);
            int back = Math.Min(t.amount, Room03(t.source, t.item));
            Post03(t.Account, t.source, t.item, back, "refund", t.cause);
            t.amount -= back;
            Lose03(t, t.amount, "overflow");
            int extra = Math.Min(t.rations, Room03(t.from, "food"));
            Post03(t.Account, t.from, "food", extra, "return", t.cause);
            Post03(t.Account, "", "food", t.rations - extra, "overflow", t.cause, true);
            Land03(t, FrontierCity03(t.from));
            Archive03(t);
        }

        void Incident03(Signal03 x, Receipt03 r)
        {
            var c = FrontierCity03(x.place);
            if (c == null || x.key!="relief" && x.actor != "" && x.actor != Controller03(c) && Address03(x.actor) != c.id)
            {
                Reject03(r, "no_access");
                return;
            }
            if (x.amount < 1 || x.amount > int.MaxValue)
            {
                Reject03(r, "no_stock");
                return;
            }
            int n = (int)x.amount;
            if (x.key == "theft" || x.key == "loss" || x.key == "fire")
            {
                if (x.key == "theft" && x.actor != "")
                {
                    if (x.actor == x.target)
                    {
                        Reject03(r, "no_access");
                        return;
                    }
                    n = Math.Min(n, Room03(x.actor, "food"));
                }
                var t = F03.trips.Find(q => q.type == "cart" && (q.from == c.id || q.node == c.id) &&
                    q.item == "food" && (q.Account == x.target || q.source == x.target && x.key == "loss"));
                var army = F03.trips.Find(q => q.type == "army" && q.node == c.id && q.Account == x.target);
                if (army != null)
                {
                    n = Math.Min(army.rations, n);
                    Post03(army.Account, x.key == "theft" ? x.actor : "", "food", n, x.key, x.id, true);
                    army.rations -= n;
                    army.cause = x.id;
                }
                else if (t != null)
                {
                    n = Math.Min(t.amount, n);
                    if (t.chain == 0)
                        t.chain = r.chain;
                    t.cause = x.id;
                    Lose03(t, n, x.key, x.key == "theft" ? x.actor : "");
                }
                else if (Address03(x.target) == c.id)
                {
                    n = Math.Min(Free03(x.target, "food"), n);
                    Post03(x.target, x.key == "theft" ? x.actor : "", "food", n, x.key, x.id, true);
                }
                else
                {
                    Reject03(r, "no_access");
                    return;
                }
                if (n == 0)
                    Reject03(r, "no_stock");
                else
                    Answer03(r, "Completed", x.key, n);
            }
            else
                Civil03(x, r);
        }
    }
}
