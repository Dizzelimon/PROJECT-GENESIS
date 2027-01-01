using Genesis;
using System;
using System.Linq;

namespace Genesis
{
    // Test-only access to the pure selection, separate from the event path below.
    public sealed partial class StoryDirector03
    {
        internal string Probe05(Person lead, string trigger = "Build") => Counterpart(trigger, lead, out _);
    }
}

static partial class Program
{
    static Voice03 Voice05(World w, string id) => w.story03.voices.Single(v => v.id == id);

    static Life Loss05(string cause = "raid", int spite = 0, bool remote = false)
    {
        var world = Fixture();
        world.minute = 299;
        var sim = Load(world, (w, e) =>
        {
            if (w.minute == 300)
            {
                Fact(w, "City", "c/1", "c/1", "Брод", 20).participants.Add("p/1");
                Fact(w, "Stock", "c/1", "c/1", "food", 80);
                var loss = Fact(w, "TradeLost", "p/3", "c/1", cause, 12);
                loss.participants.AddRange(new[] { "p/3", "p/4" });
            }
            if (w.minute == 360)
            {
                w.Citizen(2).at = w.Citizen(4).at;
                if (remote)
                {
                    Fact(w, "Route", "r/1", "c/1", "open", 60, "c/2");
                    Fact(w, "Citizen", "p/5", "c/2", "resident", 30);
                }
            }
            if (remote && w.minute == 420) Fact(w, "Citizen", "p/5", "c/1", "resident", 30);
        });
        Hours(sim, 1);
        var b = world.story03;
        Check(b.pending.Single(a => a.family == "cargo").witness == "p/4", "loss cast");
        b.rng = 1;
        var lead = Voice05(world, "p/5");
        var skeptic = Voice05(world, "p/2");
        lead.ambition = "office";
        lead.caution = 50;
        skeptic.ambition = "care";
        foreach (var v in new[] { lead, skeptic, Voice05(world, "p/4") }) v.ties.Clear();
        Voice05(world, "p/4").ties.Add(new Tie03 { with = lead.id, trust = 100 });
        skeptic.ties.Add(new Tie03 { with = "p/4", trust = -80 });
        lead.ties.Add(new Tie03 { with = "p/3", spite = spite });
        Hours(sim, 2);
        Check(b.pending.All(a => a.family != "cargo"), "cargo must release the trader");
        Check(b.secrets.Single().know.Any(k => k.who == lead.id), "missing listener");
        return sim;
    }

    static void Cast05(World w, int actor = 5)
    {
        foreach (var v in w.story03.voices)
        {
            v.influence = 30;
            v.cooldown = v.id == "p/" + actor || v.id == "p/3" || v.id == "p/4" ? 0 : 9999;
        }
        w.Citizen(3).building = 60;
        w.Citizen(4).building = 52;
        w.Citizen(3).mining = w.Citizen(4).mining = 0;
        w.story03.rng = 7841; // allow the morning event
        w.Record(Russian, "Opened", w.Citizen(actor), null, "мастерская");
    }

    static void Build05(Life sim, string expected, int actor = 5, bool ui = false)
    {
        sim.Feed03 = (w, e) => Cast05(w, actor);
        var world = sim.w;
        if (ui) SocialRead05.Rows(world, "p/" + actor);
        Hours(sim, 1);
        var pair = world.story03.pending.Single(a => a.family == "works");
        Check(pair.lead == "p/" + actor && pair.other == expected, "Opened partner " + pair.other);
        var before = Save.Encode(world);
        if (ui)
        {
            SocialRead05.Rows(world, "");
            SocialRead05.Rows(world, pair.lead);
            new Chronicle03(world, pair.lead).Thread(pair.chain);
        }
        sim.Stories03.Advance(world.exchange03);
        Check(before.SequenceEqual(Save.Encode(world)), "duplicate tick / UI");
    }

    static void Social05Checks()
    {
        var live = Loss05();
        var checkpoint = Save.Encode(live.w);
        Life Copy() => Load(Save.Decode(checkpoint));
        var b = live.w.story03;
        var secret = b.secrets.Single();
        var initial = SocialRead05.Rows(live.w, "p/5").Single();
        var doubt = SocialRead05.Rows(live.w, "p/2").Single();
        Check(initial.kind == "rumor" && initial.source == "p/4" && initial.actor == "p/5" &&
            initial.other == "p/3" && initial.confidence == 83 && initial.weight == 0, "source rumor");
        Check(doubt.kind == "doubt" && doubt.confidence == 45 && doubt.certainty == "rumor" &&
            doubt.chain == initial.chain && doubt.weight == 0, "same report, different confidence");
        Check(SocialRead05.Rows(live.w, "p/4").Any(r => r.kind == "witness" && r.source == ""), "witness");
        Check(!secret.know.Any(k => k.who == "p/3") && SocialRead05.Rows(live.w, "p/3").Length == 0, "uninformed");
        Build05(live, "p/4");
        var resumed = Copy();
        Build05(resumed, "p/4", ui: true);
        Check(Save.Encode(live.w).SequenceEqual(Save.Encode(resumed.w)), "reload / no UI");
        var avoid = SocialRead05.Rows(live.w, "p/5").Single(r => r.kind == "avoid");
        var page = b.pages.Single(p => p.id == avoid.page);
        Check(page.cause == initial.page && page.related == b.pending.Single(a => a.family == "works").chain &&
            avoid.chain == initial.chain && avoid.weight < -8 && avoid.weight >= -20 &&
            avoid.source == "p/4" && avoid.certainty == "private" && page.audience.SequenceEqual(new[] { "p/5" }), "reason");
        foreach (var viewer in new[] { "", "p/1", "p/2", "p/3", "p/4" })
        {
            Check(!SocialRead05.Rows(live.w, viewer).Any(r => r.page == avoid.page), "private reason");
            Check(!new Chronicle03(live.w, viewer).Thread(secret.fact).Any(r => r.kind == "avoid" ||
                r.cause == page.id || r.related == page.id), "private links");
        }
        Check(SocialRead05.Rows(live.w, "").Length == 0 &&
            new Chronicle03(live.w).Thread(secret.fact).All(r => !r.links.Contains("p/4")), "public source");
        var off = Copy();
        off.Stories03.DisableSocial05 = true;
        Build05(off, "p/3");
        Check(off.w.story03.pages.All(p => p.kind != "avoid" && p.kind != "cooperate"), "disabled");
        var control = Copy();
        control.w.story03.secrets.Single().know.RemoveAll(k => k.who == "p/5");
        Build05(control, "p/3");
        var skeptical = Copy();
        Build05(skeptical, "p/3", 2);
        Check(SocialRead05.Rows(skeptical.w, "p/2").Single(r => r.kind == "cooperate").weight == 0, "doubt contribution");
        var cleared = Loss05("frost");
        Build05(cleared, "p/3");
        var rows = SocialRead05.Rows(Save.Decode(Save.Encode(cleared.w)), "p/5");
        Check(rows.Select(r => r.kind).SequenceEqual(new[] { "rumor", "correction", "cooperate" }) &&
            rows[0].confidence == 83 && rows[1].confidence == 85 && rows[1].source == "" &&
            rows[2].weight == 0 && rows[2].source == "", "personal rebuttal");
        var remote = Loss05("frost", remote: true);
        Check(remote.w.story03.secrets.Single().verdict == "cleared" &&
            SocialRead05.Rows(remote.w, "p/5").All(r => r.kind != "correction"), "missed council");
        Build05(remote, "p/4");
        var hostile = Loss05("frost", 98);
        Build05(hostile, "p/4");
        Check(Voice05(hostile.w, "p/5").Bond("p/3").spite == 98 &&
            SocialRead05.Rows(hostile.w, "p/5").Single(r => r.kind == "avoid").weight == 0, "independent grudge");
        Console.WriteLine($"PASS Social05 TradeLost -> Opened: p/5 {initial.confidence}/100 ({avoid.weight}) -> p/4; control/off p/3; p/2 {doubt.confidence}/100 -> p/3");
        Console.WriteLine("PASS Social05 correction -> p/3; missed council / prior spite 98 -> p/4; privacy, replay, UI and duplicate tick");
        Social05Edges(checkpoint);
        Social05History(checkpoint, live.w);
    }

    static void Social05Edges(byte[] checkpoint)
    {
        var sim = Load(Save.Decode(checkpoint));
        var w = sim.w;
        Cast05(w);
        var actor = w.Citizen(5);
        var lead = Voice05(w, "p/5");
        var suspect = Voice05(w, "p/3");
        var alternative = Voice05(w, "p/4");
        var secret = w.story03.secrets.Single();
        var belief = secret.know.Single(k => k.who == lead.id);
        while (lead.ties.Count < 12) lead.ties.Add(new Tie03 { with = "p/" + (100 + lead.ties.Count) });
        string Pick() => sim.Stories03.Probe05(actor);
        var before = Save.Encode(w);
        Check(Pick() == "p/4" && sim.Stories03.Probe05(actor, "Work") == "p/4" &&
            before.SequenceEqual(Save.Encode(w)), "pure scores / tie limit");
        alternative.status = "away";
        Check(Pick() == "p/3", "only candidate");
        alternative.status = "resident";
        alternative.cooldown = w.minute + 1;
        Check(Pick() == "p/3", "cooldown");
        alternative.cooldown = 0;
        alternative.town = "c/2";
        Check(Pick() == "p/3", "moved");
        alternative.town = "c/1";
        w.Citizen(4).dead = true;
        Check(Pick() == "p/3", "dead person");
        suspect.status = "dead";
        Check(Pick() == "", "no candidate");
        w.Citizen(4).dead = false;
        Check(Pick() == "p/4", "dead voice");
        suspect.status = "resident";
        w.Citizen(4).building = 39;
        Check(Pick() == "p/3", "bounded penalty");
        w.Citizen(4).building = 52;
        belief.confidence = 49;
        Check(Pick() == "p/3", "weak belief");
        belief.confidence = 83;
        var otherLoss = new Secret03 { fact = 8001, claim = secret.claim, suspect = suspect.id, expires = secret.expires };
        otherLoss.know.Add(new Belief03 { who = lead.id, version = "cleared", confidence = 85, minute = w.minute });
        w.story03.secrets.Add(otherLoss);
        Check(Pick() == "p/4", "another correction cannot erase the charge");
        w.story03.secrets.Remove(otherLoss);
        secret.expires = w.minute;
        w.Citizen(4).building = 60;
        Check(Pick() == "p/3", "expiry and numeric tie");
        secret.expires++;
        Check(Pick() == "p/4", "active");
        foreach (var page in w.story03.pages) page.social05 = null;
        Check(SocialRead05.Rows(Save.Decode(Save.Encode(w)), "p/5").Single().confidence == 83, "legacy report");
        Check(Pick() == "p/4", "legacy score");
        w.story03.pages.RemoveAll(p => p.kind == "rumor");
        Check(SocialRead05.Rows(w, "p/5").Length == 0 && Pick() == "p/4", "trimmed history");
        Console.WriteLine("PASS Social05 availability, death, move, expiry, order, legacy, archive, pure Build/Work with 12 ties");
    }

    static void Social05History(byte[] checkpoint, World decided)
    {
        foreach (bool blocked in new[] { false, true })
        {
            var sim = Load(Save.Decode(checkpoint));
            sim.Feed03 = (w, e) =>
            {
                Cast05(w);
                if (blocked) Voice05(w, "p/5").cooldown = 900;
                else
                {
                    // Founded binds real participants in OtherFact before Ambient.
                    var fact = Fact(w, "Founded", "p/5", "c/1");
                    fact.participants.Add("p/3");
                }
            };
            Hours(sim, 1);
            var pair = sim.w.story03.pending.SingleOrDefault(a => a.family == "works");
            Check(blocked ? pair == null : pair?.other == "p/3", "failed Begin or fixed pair");
            Check(sim.w.story03.pages.All(p => p.kind != "avoid" && p.kind != "cooperate"), "false motive");
        }

        var trimmed = Save.Decode(Save.Encode(decided));
        var report = trimmed.story03.pages.Single(p => p.kind == "rumor");
        report.audience.Remove("p/4");
        Check(SocialRead05.Rows(trimmed, "p/5").All(r => r.source == ""), "source redaction");
        report.audience.Clear();
        Check(SocialRead05.Rows(trimmed, "p/5").Length == 0, "orphan decision");
        var archived = Load(Save.Decode(Save.Encode(decided)));
        var world = archived.w;
        var book = world.story03;
        for (int i = 0; i < 850; i++)
        {
            long id = world.exchange03.nextSignal++;
            book.pages.Add(new Page03 { id = id, chain = id, minute = world.minute, line = "Город" });
        }
        world.minute = World.TicksPerDay;
        archived.Stories03.Advance(world.exchange03);
        Check(SocialRead05.Rows(world, "p/5").Any(r => r.kind == "avoid"), "active rumor archived");
        world.minute = 3 * World.TicksPerDay;
        archived.Stories03.Advance(world.exchange03);
        Check(!SocialRead05.Rows(world, "p/5").Any(r => r.chain == report.chain) &&
            book.summaries.Any(d => d.chain == report.chain && !d.summary.Contains("присвоить") &&
                !d.summary.Contains("напарника")), "digest exposed private reason");
        Console.WriteLine("PASS Social05 fixed pair, blocked Begin, missing evidence, redaction and archive privacy");
    }
}
