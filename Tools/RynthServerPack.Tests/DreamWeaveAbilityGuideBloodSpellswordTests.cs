using System;
using System.Linq;
using RynthCore.Plugin.RynthDreamWeave;
using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// RynthDreamWeave's Ability Guide, Blood Mage and Spellsword (Plugins\RynthCore.Plugin.RynthDreamWeave\DreamWeave\
// AbilityGuide.BloodSpellsword.cs, 2026-12-06): each ability's rows against the worked examples of
// Docs\DreamWeave-Class-Abilities.md (the server's default tunables) at no skill, skill 200 Trained (x1.18) and skill 400
// Specialized (x1.56). The doc rounds to 0.1, so a figure matches within 0.06.
internal static class DreamWeaveAbilityGuideBloodSpellswordTests
{
    private const double Tol = 0.06;
    private static readonly GuideAffinity None = GuideAffinity.None;
    private static readonly GuideAffinity T200 = new(200, false);
    private static readonly GuideAffinity S400 = new(400, true);

    public static void Register(Runner r)
    {
        r.Add("dw guide: the Blood Mage and Spellsword abilities are all there, at the doc's tier, ranks, cost and skill", Roster);
        r.Add("dw guide: every Blood Mage and Spellsword ability reads within the page's limits (summary, notes, one cost per rank)", Limits);
        r.Add("dw guide: Hemomancy (rank 5: 10 / 11.8 / 15.6, ranks 1-5 by 2)", Hemomancy);
        r.Add("dw guide: Sanguine Reserve (per charge 7 / 8.26 / 10.92; full pool 35 / 41.3 / 54.6, rank 1 pool 21 / 24.8 / 32.8)", SanguineReserve);
        r.Add("dw guide: Transfusion (rank 3: 100 / 118 / 156, rank 1: 40 / 47.2 / 62.4, uncapped)", Transfusion);
        r.Add("dw guide: Weakened Blood (the skill scales only the slow: rank 3 30 / 35.4 / 46.8, floored at 50)", WeakenedBlood);
        r.Add("dw guide: Crimson Harvest (no skill: 2/3/4 extra, 3/4/5 in all, 8 m)", CrimsonHarvest);
        r.Add("dw guide: Malediction (costs 2; intensity 10/20/30 / 11.8/23.6/35.4 / 15.6/31.2/46.8, duration stays 25)", Malediction);
        r.Add("dw guide: Blood Price (rank 3: 30 / 35.4 / 46.8; the cost never scales)", BloodPrice);
        r.Add("dw guide: Exsanguinate (full pool of 5: 105 / 123.9 / 163.8; pools of 4 and 3)", Exsanguinate);
        r.Add("dw guide: Sanguine Ward (rank 3: 120 / 141.6 / 187.2 of the lost health; 42 / 49.6 / 65.5 of the basis; cost unscaled)", SanguineWard);
        r.Add("dw guide: Spellblade (25 / 29.5 / 39.0 at every rank, +20 cap, level cap 3/5/7)", Spellblade);
        r.Add("dw guide: Spellweave (rank 5: 15 / 17.7 / 23.4)", Spellweave);
        r.Add("dw guide: Resonance (no skill: per stack 1.2/2.4/3.6, full ramp 6/12/18)", Resonance);
        r.Add("dw guide: Runeblade (22 / 26.0 / 34.3 at every rank, +20 cap, level cap 3/5/7)", Runeblade);
        r.Add("dw guide: Runic Ward (rank 3: share 9 / 10.62 / 14.04, cap 30 fixed, fill 3.33x / 2.8x / 2.1x)", RunicWard);
        r.Add("dw guide: Sundermark (rank 3: 19 / 22.4 / 29.6, rank 1: 7 / 8.3 / 10.9, +20 cap)", Sundermark);
        r.Add("dw guide: Spellsurge (no skill: 0.67/1.33/2 per stack, full ramp 3.35/6.65/10)", Spellsurge);
        r.Add("dw guide: Volatile Elements (rank 3: 24 / 28.3 / 37.4, rank 1: 8 / 9.4 / 12.5, +20 cap)", VolatileElements);
        r.Add("dw guide: Spellstorm (no skill: 5/10/15, nine projectiles)", Spellstorm);
        r.Add("dw guide: Cascade (rank 3: 15 / 17.7 / 23.4, rank 1: 5 / 5.9 / 7.8, +20 cap)", Cascade);
        r.Add("dw guide: Dispelling Dance (rank 3: 22 / 26.0 / 34.3, rank 1: 10 / 11.8 / 15.6, +20 cap)", DispellingDance);
    }

    private static GuideAbility Get(string name)
    {
        GuideAbility? a = AbilityGuide.All.FirstOrDefault(x => x.Name == name);
        Check.NotNull(a, $"{name} is in the guide");
        return a!;
    }

    private static double V(string name, int row, int rank, GuideAffinity aff) => Get(name).Rows[row].At(rank, aff);

    /// <summary>One row at one rank against the doc's three figures (no skill, 200 Trained, 400 Specialized).</summary>
    private static void Golden(string name, int row, int rank, double none, double t200, double s400)
    {
        Check.Near(V(name, row, rank, None), none, Tol, $"{name} row {row} rank {rank}, no skill");
        Check.Near(V(name, row, rank, T200), t200, Tol, $"{name} row {row} rank {rank}, 200 Trained");
        Check.Near(V(name, row, rank, S400), s400, Tol, $"{name} row {row} rank {rank}, 400 Specialized");
    }

    /// <summary>A row the skill does not change: the same figure for every standing.</summary>
    private static void Unscaled(string name, int row, int rank, double value)
        => Golden(name, row, rank, value, value, value);

    private static void Roster()
    {
        var expected = new (string Name, GuideClass Class, int Tier, int Ranks, int Cost, string? Skill)[]
        {
            ("Hemomancy", GuideClass.BloodMage, 1, 5, 1, "Healing"),
            ("Sanguine Reserve", GuideClass.BloodMage, 1, 3, 1, "Creature Enchantment"),
            ("Transfusion", GuideClass.BloodMage, 1, 3, 1, "Healing"),
            ("Weakened Blood", GuideClass.BloodMage, 2, 3, 1, "Creature Enchantment"),
            ("Crimson Harvest", GuideClass.BloodMage, 2, 3, 1, null),
            ("Malediction", GuideClass.BloodMage, 2, 3, 2, "Creature Enchantment"),
            ("Blood Price", GuideClass.BloodMage, 3, 3, 1, "Life Magic"),
            ("Exsanguinate", GuideClass.BloodMage, 3, 3, 1, "Creature Enchantment"),
            ("Sanguine Ward", GuideClass.BloodMage, 3, 3, 1, "Cooking"),
            ("Spellblade", GuideClass.Spellsword, 1, 3, 1, "Item Enchantment"),
            ("Spellweave", GuideClass.Spellsword, 1, 5, 1, "Item Enchantment"),
            ("Resonance", GuideClass.Spellsword, 1, 3, 1, null),
            ("Runeblade", GuideClass.Spellsword, 2, 3, 1, "Magic Item Tinkering"),
            ("Runic Ward", GuideClass.Spellsword, 2, 3, 1, "Item Tinkering"),
            ("Sundermark", GuideClass.Spellsword, 2, 3, 1, "Life Magic"),
            ("Spellsurge", GuideClass.Spellsword, 2, 3, 1, null),
            ("Volatile Elements", GuideClass.Spellsword, 2, 3, 1, "Item Tinkering"),
            ("Spellstorm", GuideClass.Spellsword, 3, 3, 1, null),
            ("Cascade", GuideClass.Spellsword, 3, 3, 1, "Item Enchantment"),
            ("Dispelling Dance", GuideClass.Spellsword, 3, 3, 1, "Item Tinkering"),
        };
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.BloodMage), 9, "nine Blood Mage abilities");
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.Spellsword), 11, "eleven Spellsword abilities");
        foreach (var e in expected)
        {
            GuideAbility a = Get(e.Name);
            Check.Eq(a.Class, e.Class, $"{e.Name} class");
            Check.Eq(a.Tier, e.Tier, $"{e.Name} tier");
            Check.Eq(a.MaxRank, e.Ranks, $"{e.Name} ranks");
            Check.Eq(a.Skill, e.Skill, $"{e.Name} affinity skill");
            Check.Eq(a.TotalCost, e.Cost * e.Ranks, $"{e.Name} total cost");
        }
        Check.Eq(Get("Malediction").CostText, "2 points each", "Malediction costs 2 a rank");
    }

    private static void Limits()
    {
        foreach (GuideAbility a in AbilityGuide.All.Where(x => x.Class is GuideClass.BloodMage or GuideClass.Spellsword))
        {
            Check.True(a.Summary.Length is > 0 and <= 260, $"{a.Name} summary length {a.Summary.Length}");
            Check.True(a.Notes != null && a.Notes.Length is >= 2 and <= 5, $"{a.Name} has 2 to 5 notes");
            foreach (string n in a.Notes ?? Array.Empty<string>())
            {
                Check.True(n.Length <= 200, $"{a.Name} note over 200 characters: {n}");
                Check.False(n.Contains('—') || n.Contains('–'), $"{a.Name} note has a dash that is not a hyphen");
            }
            Check.False(a.Summary.Contains('—') || a.Summary.Contains('–'), $"{a.Name} summary has a dash that is not a hyphen");
            Check.Eq(a.Cost.Length, a.MaxRank, $"{a.Name} gives one cost per rank");
            Check.True(a.Rows.Length > 0, $"{a.Name} has rows");
            foreach (GuideRow row in a.Rows)
            {
                Check.True(row.Label.Length > 0, $"{a.Name} row label");
                for (int rank = 1; rank <= a.MaxRank; rank++)
                    Check.True(!double.IsNaN(row.At(rank, S400)), $"{a.Name} / {row.Label} rank {rank} is a number");
            }
            // An ability with no affinity skill has no scaled row; one with a skill scales something.
            if (a.Skill == null) Check.False(a.Rows.Any(x => x.Scales), $"{a.Name} has no skill, so no scaled row");
            else Check.True(a.Rows.Any(x => x.Scales), $"{a.Name} names a skill, so a row is scaled by it");
        }
    }

    private static void Hemomancy()
    {
        Golden("Hemomancy", 0, 5, 10, 11.8, 15.6);
        double[] t = { 2.36, 4.72, 7.08, 9.44, 11.8 }, s = { 3.12, 6.24, 9.36, 12.48, 15.6 };
        for (int rank = 1; rank <= 5; rank++) Golden("Hemomancy", 0, rank, rank * 2, t[rank - 1], s[rank - 1]);
        Unscaled("Hemomancy", 1, 1, 5);
        Unscaled("Hemomancy", 2, 5, 8);
    }

    private static void SanguineReserve()
    {
        Golden("Sanguine Reserve", 0, 1, 7, 8.26, 10.92);
        Golden("Sanguine Reserve", 0, 3, 7, 8.26, 10.92);
        Golden("Sanguine Reserve", 2, 3, 35, 41.3, 54.6);
        Golden("Sanguine Reserve", 2, 1, 21, 24.8, 32.8);
        Golden("Sanguine Reserve", 2, 2, 28, 33.04, 43.68);
        for (int rank = 1; rank <= 3; rank++) Unscaled("Sanguine Reserve", 1, rank, rank + 2);
        Unscaled("Sanguine Reserve", 3, 3, 15);
    }

    private static void Transfusion()
    {
        Golden("Transfusion", 0, 3, 100, 118, 156);
        Golden("Transfusion", 0, 1, 40, 47.2, 62.4);
        Golden("Transfusion", 0, 2, 70, 82.6, 109.2);
        Check.True(V("Transfusion", 0, 3, S400) > 100, "Transfusion's share is uncapped: it can pass 100%");
        Unscaled("Transfusion", 1, 3, 10);
    }

    private static void WeakenedBlood()
    {
        Golden("Weakened Blood", 2, 3, 30, 35.4, 46.8);
        Golden("Weakened Blood", 2, 1, 10, 11.8, 15.6);
        Golden("Weakened Blood", 2, 2, 20, 23.6, 31.2);
        // The 50% floor: rank 3 reaches x1.667 near skill 476 Specialized; past it the slow stays at 50.
        Check.Near(V("Weakened Blood", 2, 3, new GuideAffinity(470, true)), 49.74, Tol, "Weakened Blood rank 3 just under the floor, 470 Specialized");
        Check.Near(V("Weakened Blood", 2, 3, new GuideAffinity(500, true)), 50, Tol, "Weakened Blood rank 3 floored, 500 Specialized");
        Check.Near(V("Weakened Blood", 2, 3, new GuideAffinity(1000, true)), 50, Tol, "Weakened Blood rank 3 floored, 1000 Specialized");
        Check.Near(V("Weakened Blood", 2, 3, new GuideAffinity(800, false)), 50, Tol, "Weakened Blood rank 3 floored, 800 Trained");
        // Chance, resistance and duration are not scaled.
        Unscaled("Weakened Blood", 0, 1, 25);
        Unscaled("Weakened Blood", 0, 3, 50);
        Unscaled("Weakened Blood", 1, 3, 3.10);
        Unscaled("Weakened Blood", 1, 1, 2.00);
        Unscaled("Weakened Blood", 3, 2, 20);
    }

    private static void CrimsonHarvest()
    {
        Check.Null(Get("Crimson Harvest").Skill, "Crimson Harvest has no affinity skill");
        for (int rank = 1; rank <= 3; rank++)
        {
            Unscaled("Crimson Harvest", 0, rank, rank + 1);
            Unscaled("Crimson Harvest", 1, rank, rank + 2);
            Unscaled("Crimson Harvest", 2, rank, 8);
        }
    }

    private static void Malediction()
    {
        Golden("Malediction", 0, 1, 10, 11.8, 15.6);
        Golden("Malediction", 0, 2, 20, 23.6, 31.2);
        Golden("Malediction", 0, 3, 30, 35.4, 46.8);
        for (int rank = 1; rank <= 3; rank++) Unscaled("Malediction", 1, rank, 25);
        Check.Eq(Get("Malediction").TotalCost, 6, "Malediction is 2 points a rank");
    }

    private static void BloodPrice()
    {
        Golden("Blood Price", 1, 3, 30, 35.4, 46.8);
        Golden("Blood Price", 1, 1, 10, 11.8, 15.6);
        Golden("Blood Price", 1, 2, 20, 23.6, 31.2);
        for (int rank = 1; rank <= 3; rank++)
        {
            Unscaled("Blood Price", 0, rank, rank + 2);
            Unscaled("Blood Price", 2, rank, 20);
        }
    }

    private static void Exsanguinate()
    {
        // Rows 0-2: a full pool of 3, 4 and 5 charges (Sanguine Reserve ranks 1-3), the same at each Exsanguinate rank.
        for (int rank = 1; rank <= 3; rank++)
        {
            Golden("Exsanguinate", 2, rank, 105, 123.9, 163.8);
            Golden("Exsanguinate", 1, rank, 84, 99.12, 131.04);
            Golden("Exsanguinate", 0, rank, 63, 74.34, 98.28);
        }
        // Against the plain ramp of Sanguine Reserve it is three times the figure.
        Check.Near(V("Exsanguinate", 2, 3, S400), 3 * V("Sanguine Reserve", 2, 3, S400), 0.01, "the burst is x3 the plain full-pool ramp");
        Unscaled("Exsanguinate", 3, 1, 3);
        Unscaled("Exsanguinate", 4, 1, 2);
        Unscaled("Exsanguinate", 4, 2, 3);
        Unscaled("Exsanguinate", 4, 3, 4);
        Unscaled("Exsanguinate", 5, 1, 25);
    }

    private static void SanguineWard()
    {
        // The ward fraction is scaled by Cooking; what you lose is not.
        Golden("Sanguine Ward", 1, 3, 120, 141.6, 187.2);
        Golden("Sanguine Ward", 1, 1, 60, 70.8, 93.6);
        Unscaled("Sanguine Ward", 0, 1, 75);
        Unscaled("Sanguine Ward", 0, 2, 55);
        Unscaled("Sanguine Ward", 0, 3, 35);
        // On a 1000-health basis (rank 3): lose 350, a ward of 420 base, about 496 and 655.
        Golden("Sanguine Ward", 2, 3, 42, 49.6, 65.5);
        Unscaled("Sanguine Ward", 3, 2, 15);
        Unscaled("Sanguine Ward", 4, 1, 100);
    }

    private static void Spellblade()
    {
        for (int rank = 1; rank <= 3; rank++) Golden("Spellblade", 0, rank, 25, 29.5, 39.0);
        // The added amount is capped at +20: 600 Specialized would add 21, so it stops at 45; 700 Specialized too.
        Check.Near(V("Spellblade", 0, 3, new GuideAffinity(500, true)), 42.5, Tol, "Spellblade below the cap, 500 Specialized");
        Check.Near(V("Spellblade", 0, 3, new GuideAffinity(600, true)), 45, Tol, "Spellblade capped at +20, 600 Specialized");
        Check.Near(V("Spellblade", 0, 1, new GuideAffinity(700, true)), 45, Tol, "Spellblade capped at +20, 700 Specialized");
        Check.Near(V("Spellblade", 0, 2, new GuideAffinity(1000, false)), 45, Tol, "Spellblade capped at +20, 1000 Trained");
        // Rank only raises the spell level cap: III / V / VII (the code stops short of level 8).
        Unscaled("Spellblade", 1, 1, 3);
        Unscaled("Spellblade", 1, 2, 5);
        Unscaled("Spellblade", 1, 3, 7);
        Unscaled("Spellblade", 2, 3, 1.78);
    }

    private static void Spellweave()
    {
        Golden("Spellweave", 0, 5, 15, 17.7, 23.4);
        Golden("Spellweave", 0, 1, 3, 3.54, 4.68);
        Golden("Spellweave", 0, 3, 9, 10.62, 14.04);
        Check.True(V("Spellweave", 0, 5, new GuideAffinity(2000, true)) > 50, "Spellweave has no cap on what the skill adds");
    }

    private static void Resonance()
    {
        Check.Null(Get("Resonance").Skill, "Resonance has no affinity skill");
        Unscaled("Resonance", 0, 1, 1.2);
        Unscaled("Resonance", 0, 2, 2.4);
        Unscaled("Resonance", 0, 3, 3.6);
        Unscaled("Resonance", 1, 3, 5);
        Unscaled("Resonance", 2, 1, 6);
        Unscaled("Resonance", 2, 2, 12);
        Unscaled("Resonance", 2, 3, 18);
        Unscaled("Resonance", 3, 3, 6);
    }

    private static void Runeblade()
    {
        for (int rank = 1; rank <= 3; rank++) Golden("Runeblade", 0, rank, 22, 26.0, 34.3);
        // The +20 cap binds near 649 Specialized (22 x (M - 1) = 20): 700 Specialized is 22 + 20.
        Check.Near(V("Runeblade", 0, 3, new GuideAffinity(600, true)), 22 + 22 * 0.84, Tol, "Runeblade below the cap, 600 Specialized");
        Check.Near(V("Runeblade", 0, 3, new GuideAffinity(700, true)), 42, Tol, "Runeblade capped at +20, 700 Specialized");
        Check.Near(V("Runeblade", 0, 1, new GuideAffinity(1100, false)), 42, Tol, "Runeblade capped at +20, 1100 Trained");
        Unscaled("Runeblade", 1, 1, 3);
        Unscaled("Runeblade", 1, 2, 5);
        Unscaled("Runeblade", 1, 3, 7);
        Unscaled("Runeblade", 2, 2, 1.78);
    }

    private static void RunicWard()
    {
        Golden("Runic Ward", 0, 3, 9, 10.62, 14.04);
        Golden("Runic Ward", 0, 1, 3, 3.54, 4.68);
        Golden("Runic Ward", 0, 2, 6, 7.08, 9.36);
        // The cap is fixed: no skill raises it.
        Unscaled("Runic Ward", 1, 1, 10);
        Unscaled("Runic Ward", 1, 2, 20);
        Unscaled("Runic Ward", 1, 3, 30);
        Unscaled("Runic Ward", 2, 3, 12);
        Unscaled("Runic Ward", 3, 3, 100);
        // Damage to fill a pool: about 3.33x max health, 2.8x at 200 Trained, 2.1x at 400 Specialized (the same at every rank).
        for (int rank = 1; rank <= 3; rank++) Golden("Runic Ward", 4, rank, 3.33, 2.82, 2.14);
    }

    private static void Sundermark()
    {
        Golden("Sundermark", 0, 3, 19, 22.4, 29.6);
        Golden("Sundermark", 0, 1, 7, 8.3, 10.9);
        Golden("Sundermark", 0, 2, 13, 15.3, 20.3);
        // At skill 800 Specialized rank 3 would add 21.28 points: capped at +20, so 39.
        Check.Near(V("Sundermark", 0, 3, new GuideAffinity(750, true)), 38.95, Tol, "Sundermark rank 3 just under the cap, 750 Specialized");
        Check.Near(V("Sundermark", 0, 3, new GuideAffinity(800, true)), 39, Tol, "Sundermark rank 3 capped at +20, 800 Specialized");
        Check.Near(V("Sundermark", 0, 3, new GuideAffinity(1000, true)), 39, Tol, "Sundermark rank 3 capped at +20, 1000 Specialized");
        Check.True(Get("Sundermark").Notes!.Any(n => n.Contains("400") && n.Contains("Incantation")), "Sundermark's note gives the level ladder up to 8 at 400");
    }

    private static void Spellsurge()
    {
        Check.Null(Get("Spellsurge").Skill, "Spellsurge has no affinity skill");
        Unscaled("Spellsurge", 0, 1, 0.67);
        Unscaled("Spellsurge", 0, 2, 1.33);
        Unscaled("Spellsurge", 0, 3, 2.0);
        Unscaled("Spellsurge", 1, 3, 5);
        Unscaled("Spellsurge", 2, 1, 3.35);
        Unscaled("Spellsurge", 2, 2, 6.65);
        Unscaled("Spellsurge", 2, 3, 10);
        Unscaled("Spellsurge", 3, 3, 10);
    }

    private static void VolatileElements()
    {
        Golden("Volatile Elements", 0, 3, 24, 28.3, 37.4);
        Golden("Volatile Elements", 0, 1, 8, 9.4, 12.5);
        Golden("Volatile Elements", 0, 2, 16, 18.9, 25.0);
        // 24 x (M - 1) passes 20 above M 1.833 (about 595 Specialized): capped at 24 + 20.
        Check.Near(V("Volatile Elements", 0, 3, new GuideAffinity(700, true)), 44, Tol, "Volatile Elements rank 3 capped at +20, 700 Specialized");
        Check.Near(V("Volatile Elements", 0, 3, new GuideAffinity(2000, false)), 44, Tol, "Volatile Elements rank 3 capped at +20, 2000 Trained");
        Check.Near(V("Volatile Elements", 0, 1, new GuideAffinity(2000, true)), 8 + 20, Tol, "Volatile Elements rank 1 capped at +20 too, 2000 Specialized");
    }

    private static void Spellstorm()
    {
        Check.Null(Get("Spellstorm").Skill, "Spellstorm has no affinity skill");
        Unscaled("Spellstorm", 0, 1, 5);
        Unscaled("Spellstorm", 0, 2, 10);
        Unscaled("Spellstorm", 0, 3, 15);
        Unscaled("Spellstorm", 1, 2, 9);
        Unscaled("Spellstorm", 2, 3, 1.78);
    }

    private static void Cascade()
    {
        Golden("Cascade", 0, 3, 15, 17.7, 23.4);
        Golden("Cascade", 0, 1, 5, 5.9, 7.8);
        Golden("Cascade", 0, 2, 10, 11.8, 15.6);
        // The cap bites above x2.33 at rank 3 (about 951 Specialized): capped at 15 + 20.
        Check.Near(V("Cascade", 0, 3, new GuideAffinity(900, true)), 15 + 15 * 1.26, Tol, "Cascade rank 3 below the cap, 900 Specialized");
        Check.Near(V("Cascade", 0, 3, new GuideAffinity(1000, true)), 35, Tol, "Cascade rank 3 capped at +20, 1000 Specialized");
        Check.Near(V("Cascade", 0, 3, new GuideAffinity(2000, false)), 35, Tol, "Cascade rank 3 capped at +20, 2000 Trained");
        Unscaled("Cascade", 1, 2, 8);
    }

    private static void DispellingDance()
    {
        Golden("Dispelling Dance", 0, 3, 22, 26.0, 34.3);
        Golden("Dispelling Dance", 0, 1, 10, 11.8, 15.6);
        Golden("Dispelling Dance", 0, 2, 16, 18.9, 25.0);
        // The cap bites above x1.91 at rank 3: 700 Specialized (x1.98) is 22 + 20.
        Check.Near(V("Dispelling Dance", 0, 3, new GuideAffinity(600, true)), 22 + 22 * 0.84, Tol, "Dispelling Dance rank 3 below the cap, 600 Specialized");
        Check.Near(V("Dispelling Dance", 0, 3, new GuideAffinity(700, true)), 42, Tol, "Dispelling Dance rank 3 capped at +20, 700 Specialized");
        Check.Near(V("Dispelling Dance", 0, 3, new GuideAffinity(1100, false)), 42, Tol, "Dispelling Dance rank 3 capped at +20, 1100 Trained");
    }
}
