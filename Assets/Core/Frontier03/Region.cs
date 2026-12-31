using System;
using System.Collections.Generic;
using System.Linq;

namespace Genesis
{

    public partial class World
    {
        public Region03 frontier03 = new Region03();
    }

    [Serializable]
    public sealed class Region03
    {
        public int nextTrip = 1, revision, deliveries, migrants, shortages, recoveries, losses;
        public uint rng;
        public List<City03> cities = new List<City03>();
        public List<FrontierRoad03> roads = new List<FrontierRoad03>();
        public List<Trip03> trips = new List<Trip03>();
        public List<Balance03> accounts = new List<Balance03>();
        public List<Receipt03> orders = new List<Receipt03>();
        public long retiredFacts041;
        public List<FactSummary03> archive = new List<FactSummary03>();
        public List<Signal03> facts = new List<Signal03>();
        public List<Entry03> journal = new List<Entry03>();
        public List<string> diagnostics = new List<string>();
        public List<Move03> moves = new List<Move03>();
        public List<int> deceased = new List<int>();
        public List<Battle03> battles = new List<Battle03>();
        public List<Signal03> stops = new List<Signal03>();
    }

    [Serializable]
    public sealed class FactSummary03
    {
        public long id, chain, cause, amount;
        public int minute;
        public string kind, place, key;
    }

    [Serializable]
    public sealed class City03
    {
        public string id, name, specialty, owner = "", occupation = "", rank = "";
        public Cell at;
        public int beds, water, soil, forest, rock, store = 360, moneyTax, foodTax, population, dated;
        public long exports, imports;
        public int pressure041, shelter041;
        public bool hungry;
        public int nextTax, output, deaths, births;
        public int harvestMark, flourMark, toolMark, buildMark;
        public int pendingMoney = -1, pendingFood = -1;
        public string taxpayer = "";
        public List<Study03> knowledge = new List<Study03>();
        public List<Work03> jobs = new List<Work03>();
        public List<Site03> buildings = new List<Site03>();
        public List<Site03> queue = new List<Site03>();
        public List<int> founders = new List<int>();
        // Empty for c/1. Its inhabitants belong to World.people.
        public List<Person> locals = new List<Person>();
    }

    [Serializable]
    public sealed class Study03
    {
        public Study03 Copy() => (Study03)MemberwiseClone();
        public string key, source;
        public int xp, carrier, mentor, due, learned;
        public long cause;
    }

    [Serializable]
    public sealed class Work03
    {
        public string product;
        public int worker, due, count;
    }

    [Serializable]
    public sealed class Lot03
    {
        public int quantity, expiry;
        public long cause;
    }

    [Serializable]
    public sealed class Move03
    {
        public int person, minute, previousHome, address;
        public string from, to;
        public Job job;
    }

    [Serializable]
    public sealed class Site03
    {
        public int id, hours, beds041;
        public string kind, district;
        public Cell at;
    }

    [Serializable]
    public sealed class FrontierRoad03
    {
        public string id, a, b;
        public int minutes, climb, span;
        public bool closed, unsafeRoad, bridge, pier;
        public List<Cell> path = new List<Cell>();
    }

    [Serializable]
    public sealed class Battle03
    {
        public Battle03 Copy() => (Battle03)MemberwiseClone();
        public long id, order;
        public int minute, men, morale, skill, gear, defenders, terrain, weather, walls, attack, defence, siege;
        public string city, side, outcome;
    }

    [Serializable]
    public sealed class Trip03
    {
        public int id, step, due, speed = 10, wait, nextMeal, expires, price, fee, guards;
        public long order, chain, cause;
        public string type = "cart", phase = "loading", from, to, node, road = "", goal;
        public string source, recipient, item, sender, receiver, reason = "";
        public int amount, rations, escrow;
        public string war, side, enemy;
        public int gear, morale = 80, experience, siege, daily, assembled;
        public long returning, petition041;
        public bool aid041, settled041;
        public string Payer041 => aid041 ? from : recipient;
        public List<Person> party = new List<Person>();
        public string Account => "v/" + id;
    }

    [Serializable]
    public sealed class Receipt03
    {
        public long id, chain, cause, accepted, last, amount, requested;
        public int created, answered;
        public string actor, target, place, kind, key, status, result;
    }

    [Serializable]
    public sealed class Balance03
    {
        public string owner, item;
        public int stock, held;
        public List<Lot03> lots = new List<Lot03>();
        public long opening, made, received, used, sent, lost;
        public long Expected => checked(opening + made + received - used - sent - lost);
    }

    [Serializable]
    public sealed class Entry03
    {
        public int minute, count;
        public long cause;
        public string from, to, item, reason;
    }
}
