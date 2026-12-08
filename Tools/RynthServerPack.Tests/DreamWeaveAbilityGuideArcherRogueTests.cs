using System;
using System.Linq;
using RynthCore.Plugin.RynthDreamWeave;
using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// RynthDreamWeave's Ability Guide, the Archer and Rogue data (DreamWeave\AbilityGuide.ArcherRogue.cs, 2026-12-06):
// every ability's worked example in Docs\DreamWeave-Class-Abilities.md, read back through the model at no skill,
// at skill 200 Trained (x1.18) and at skill 400 Specialized (x1.56). The doc rounds to 0.1, so the tolerance is 0.06.
internal static class DreamWeaveAbilityGuideArcherRogueTests
{
    private const double Tol = 0.06;
    private static readonly GuideAffinity T200 = new(200, false);
    private static readonly GuideAffinity S400 = new(400, true);

    public static void Register(Runner r)
    {
        r.Add("dw guide: Archer and Rogue are all there, 7 + 8, with the doc's tier, ranks, cost and skill", Roster);
        r.Add("dw guide: Hunter's Mark: 2% a rank, x1.18 / x1.56 on rank 5 and on rank 1", HuntersMark);
        r.Add("dw guide: Multishot: the arrow count, 60% per arrow, 70.8 / 93.6 with the skill, overflow a third", Multishot);
        r.Add("dw guide: Deadeye: 9.5% a rank, uncapped", Deadeye);
        r.Add("dw guide: Fast Aim: the low-end lift and the fastest shot's accuracy", FastAim);
        r.Add("dw guide: Pinning Shot: the chance, scaled by Assess Creature with its +20 point cap, the fixed timings", PinningShot);
        r.Add("dw guide: Long Draw: the peak by rank, half of it at 32.5 m, the 15 / 50 m ramp", LongDraw);
        r.Add("dw guide: Double Volley: the chance, uncapped by the +20 point rule", DoubleVolley);
        r.Add("dw guide: Poison Weapon: the flat tick by rank, uncapped", PoisonWeapon);
        r.Add("dw guide: Opportunist: 2% a rank, x1.18 / x1.56", Opportunist);
        r.Add("dw guide: Parry: the chance by rank (before pooling) and the 50% pool", Parry);
        r.Add("dw guide: Riposte: 40 / 70 / 100% at any skill, no affinity", Riposte);
        r.Add("dw guide: Acid Proc: the poison bonus with its +20 point cap at rank 3 and 400 Specialized; the rank-free proc", AcidProc);
        r.Add("dw guide: Attack Speed: 6% a rank, uncapped", AttackSpeed);
        r.Add("dw guide: Killer Instinct: per Opening and at 3 Openings, the crit chance unscaled", KillerInstinct);
        r.Add("dw guide: Pocket Sand: the chance with its +20 point cap (rank 3 at 400 Specialized = 65%)", PocketSand);
        r.Add("dw guide: every Archer and Rogue row reads as rank 1..max with no skill equal to its base, and never falls below it", Sanity);
    }

    private static GuideAbility Get(string name) => AbilityGuide.All.First(a => a.Name == name);

    private static double Val(string name, int row, int rank, GuideAffinity aff) => Get(name).Rows[row].At(rank, aff);

    // One golden: the row's value at rank, with no skill, at 200 Trained and at 400 Specialized.
    private static void Golden(string name, int row, int rank, double none, double t200, double s400)
    {
        string tag = $"{name} row {row} rank {rank}";
        Check.Near(Val(name, row, rank, GuideAffinity.None), none, Tol, tag + " no skill");
        Check.Near(Val(name, row, rank, T200), t200, Tol, tag + " 200 Trained");
        Check.Near(Val(name, row, rank, S400), s400, Tol, tag + " 400 Specialized");
    }

    private static void Roster()
    {
        (string Name, GuideClass Class, int Tier, int Ranks, int Cost, string? Skill)[] want =
        {
            ("Hunter's Mark", GuideClass.Archer, 1, 5, 1, "Assess Creature"),
            ("Multishot", GuideClass.Archer, 1, 3, 1, "Assess Creature"),
            ("Deadeye", GuideClass.Archer, 2, 3, 1, "Fletching"),
            ("Fast Aim", GuideClass.Archer, 2, 3, 1, "Run"),
            ("Pinning Shot", GuideClass.Archer, 2, 3, 1, "Assess Creature"),
            ("Long Draw", GuideClass.Archer, 3, 3, 1, "Missile Weapons"),
            ("Double Volley", GuideClass.Archer, 3, 3, 1, "Run"),
            ("Poison Weapon", GuideClass.Rogue, 1, 3, 1, "Alchemy"),
            ("Opportunist", GuideClass.Rogue, 1, 5, 1, "Sneak Attack"),
            ("Parry", GuideClass.Rogue, 2, 3, 1, "Deception"),
            ("Riposte", GuideClass.Rogue, 2, 3, 1, null),
            ("Acid Proc", GuideClass.Rogue, 2, 3, 2, "Alchemy"),
            ("Attack Speed", GuideClass.Rogue, 3, 3, 2, "Lockpick"),
            ("Killer Instinct", GuideClass.Rogue, 3, 3, 2, "Sneak Attack"),
            ("Pocket Sand", GuideClass.Rogue, 3, 3, 1, "Deception"),
        };
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.Archer), 7, "7 Archer abilities");
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.Rogue), 8, "8 Rogue abilities");
        foreach (var w in want)
        {
            GuideAbility a = Get(w.Name);
            Check.Eq(a.Class, w.Class, w.Name + " class");
            Check.Eq(a.Tier, w.Tier, w.Name + " tier");
            Check.Eq(a.MaxRank, w.Ranks, w.Name + " ranks");
            Check.Eq(a.TotalCost, w.Cost * w.Ranks, w.Name + " total cost");
            Check.Eq(a.Skill, w.Skill, w.Name + " affinity skill");
            Check.True(a.Summary.Length is > 0 and <= 260, w.Name + " summary length");
            Check.True(a.Rows.Length > 0, w.Name + " has rows");
        }
    }

    private static void HuntersMark()
    {
        // Row 0: damage taken. Rank 5 base 10%: 11.8% at 200 Trained, 15.6% at 400 Specialized.
        Golden("Hunter's Mark", 0, 5, 10, 11.8, 15.6);
        Golden("Hunter's Mark", 0, 1, 2, 2.36, 3.12);
        Golden("Hunter's Mark", 0, 3, 6, 7.08, 9.36);
        Golden("Hunter's Mark", 1, 1, 10, 10, 10);   // the mark lasts 10 s, unscaled
    }

    private static void Multishot()
    {
        Golden("Multishot", 0, 3, 3, 3, 3);                  // arrows: rank = count, unscaled
        Golden("Multishot", 1, 1, 60, 70.8, 93.6);           // each extra arrow
        Golden("Multishot", 2, 1, 20, 23.6, 31.2);           // a leftover arrow: a third
        // The 100% ceiling: Assess Creature 800 Trained = x1.72 would be 103.2%, clamped to 100.
        Check.Near(Val("Multishot", 1, 3, new GuideAffinity(800, false)), 100, Tol, "the ceiling bites at 100%");
        Check.Near(Val("Multishot", 2, 3, new GuideAffinity(800, false)), 100.0 / 3.0, Tol, "and a leftover arrow is a third of it");
    }

    private static void Deadeye()
    {
        Golden("Deadeye", 0, 3, 28.5, 33.6, 44.5);
        Golden("Deadeye", 0, 1, 9.5, 11.2, 14.8);
        Golden("Deadeye", 0, 2, 19, 22.4, 29.6);
    }

    private static void FastAim()
    {
        // Row 0: the lift in points (rank 3 base b = 0.30). Row 1: the fastest shot = 0.6 + b.
        Golden("Fast Aim", 0, 3, 30, 35.4, 46.8);
        Golden("Fast Aim", 1, 3, 0.9, 0.954, 1.068);
        Golden("Fast Aim", 1, 1, 0.7, 0.718, 0.756);
        // The [0, 1] clamp: Run 2600 Trained x3.34 would make b = 1.002 at rank 3; it stops at 1.0 (fastest shot 1.6).
        var huge = new GuideAffinity(2600, false);
        Check.Near(Val("Fast Aim", 0, 3, huge), 100, Tol, "the lift clamps at 100 points");
        Check.Near(Val("Fast Aim", 1, 3, huge), 1.6, 0.001, "and the fastest shot meets the top end, 1.6");
    }

    private static void PinningShot()
    {
        Golden("Pinning Shot", 0, 3, 30, 35.4, 46.8);        // 400 Spec adds 16.8 points: under the cap
        Golden("Pinning Shot", 0, 1, 10, 11.8, 15.6);
        // The cap: Assess Creature 600 Specialized = x1.84 would add 25.2 points at rank 3; it adds 20.
        Check.Near(Val("Pinning Shot", 0, 3, new GuideAffinity(600, true)), 50, Tol, "the +20 point cap bites at rank 3");
        Golden("Pinning Shot", 1, 2, 5, 5, 5);               // pin 5 s
        Golden("Pinning Shot", 2, 2, 8, 8, 8);               // immune 8 s
        Golden("Pinning Shot", 3, 2, 20, 20, 20);            // slowed to 20% speed
        Golden("Pinning Shot", 4, 2, 10, 10, 10);            // slow 10 s
    }

    private static void LongDraw()
    {
        Golden("Long Draw", 0, 3, 30, 35.4, 46.8);
        Golden("Long Draw", 0, 1, 10, 11.8, 15.6);
        Golden("Long Draw", 0, 2, 20, 23.6, 31.2);
        Golden("Long Draw", 1, 3, 15, 17.7, 23.4);           // half the peak at 32.5 m
        Golden("Long Draw", 2, 3, 15, 15, 15);               // no bonus at or below 15 m
        Golden("Long Draw", 3, 3, 50, 50, 50);               // full bonus at 50 m
    }

    private static void DoubleVolley()
    {
        Golden("Double Volley", 0, 3, 30, 35.4, 46.8);
        Golden("Double Volley", 0, 1, 10, 11.8, 15.6);
        // Uncapped: Run 1000 Specialized = x2.4 makes rank 3 72%, well past 30 + 20.
        Check.Near(Val("Double Volley", 0, 3, new GuideAffinity(1000, true)), 72, Tol, "no +20 point cap on Double Volley");
    }

    private static void PoisonWeapon()
    {
        Golden("Poison Weapon", 0, 3, 36, 42.5, 56.2);
        Golden("Poison Weapon", 0, 1, 12, 14.2, 18.7);
        Golden("Poison Weapon", 0, 2, 24, 28.3, 37.4);
    }

    private static void Opportunist()
    {
        Golden("Opportunist", 0, 5, 10, 11.8, 15.6);
        Golden("Opportunist", 0, 1, 2, 2.36, 3.12);
        Golden("Opportunist", 0, 4, 8, 9.44, 12.48);
    }

    private static void Parry()
    {
        Golden("Parry", 0, 3, 24, 28.3, 37.4);               // before pooling
        Golden("Parry", 0, 1, 8, 9.4, 12.5);
        Golden("Parry", 1, 3, 50, 50, 50);                   // the pooled cap with Shield Block
    }

    private static void Riposte()
    {
        Golden("Riposte", 0, 1, 40, 40, 40);
        Golden("Riposte", 0, 2, 70, 70, 70);
        Golden("Riposte", 0, 3, 100, 100, 100);
        Check.False(Get("Riposte").Rows.Any(x => x.Scales), "no row scales: no affinity");
    }

    private static void AcidProc()
    {
        // Row 3: the poison bonus. Rank 3 (75%): 200T -> 88.5; 400S would add 42 points, capped to 20 -> 95.
        Golden("Acid Proc", 3, 3, 75, 88.5, 95);
        Golden("Acid Proc", 3, 1, 25, 29.5, 39);
        Golden("Acid Proc", 3, 2, 50, 59, 70);
        // Row 0: the proc chance is a flat 30% at every rank, no skill.
        Golden("Acid Proc", 0, 1, 30, 30, 30);
        Golden("Acid Proc", 0, 3, 30, 30, 30);
        // The cap binds at rank 3 once x > 1.267 (Alchemy about 297 Trained / 191 Specialized).
        Check.Near(Val("Acid Proc", 3, 3, new GuideAffinity(400, false)), 95, Tol, "Alchemy 400 Trained: x1.36 adds 27, capped to 20");
        Check.Near(Val("Acid Proc", 3, 3, new GuideAffinity(150, false)), 75 + 75 * 0.135, Tol, "Alchemy 150 Trained: under the cap");
        Golden("Acid Proc", 1, 3, 3, 3, 3);                  // 3 ticks
    }

    private static void AttackSpeed()
    {
        Golden("Attack Speed", 0, 3, 18, 21.2, 28.1);
        Golden("Attack Speed", 0, 1, 6, 7.1, 9.4);
        Golden("Attack Speed", 0, 2, 12, 14.2, 18.7);
    }

    private static void KillerInstinct()
    {
        // Row 0: per Opening. Row 1: at 3 Openings. Row 2: the +2% crit chance per Opening, never scaled.
        Golden("Killer Instinct", 0, 1, 4, 4.72, 6.24);
        Golden("Killer Instinct", 0, 2, 7, 8.26, 10.92);
        Golden("Killer Instinct", 0, 3, 10, 11.8, 15.6);
        Golden("Killer Instinct", 1, 1, 12, 14.16, 18.72);
        Golden("Killer Instinct", 1, 2, 21, 24.78, 32.76);
        Golden("Killer Instinct", 1, 3, 30, 35.4, 46.8);
        Golden("Killer Instinct", 2, 3, 2, 2, 2);
        Golden("Killer Instinct", 3, 1, 3, 3, 3);            // at most 3 Openings
        Golden("Killer Instinct", 4, 1, 8, 8, 8);            // 8 s window
    }

    private static void PocketSand()
    {
        Golden("Pocket Sand", 0, 3, 45, 53.1, 65.0);         // the cap bites: 45 + min(25.2, 20) = 65
        Golden("Pocket Sand", 0, 1, 15, 17.7, 23.4);
        Golden("Pocket Sand", 0, 2, 30, 35.4, 46.8);
        // Past the cap it stays at 65.
        Check.Near(Val("Pocket Sand", 0, 3, new GuideAffinity(800, true)), 65, Tol, "stays at 65% however high the skill");
        Golden("Pocket Sand", 1, 2, 40, 40, 40);            // attack skills drop 40
        Golden("Pocket Sand", 2, 2, 20, 20, 20);            // for 20 s
    }

    private static void Sanity()
    {
        foreach (GuideAbility a in AbilityGuide.All.Where(x => x.Class is GuideClass.Archer or GuideClass.Rogue))
        {
            Check.True(a.Notes is { Length: >= 2 and <= 5 }, a.Name + " has 2 to 5 notes");
            foreach (string n in a.Notes!)
                Check.True(n.Length <= 200 && !n.Contains('—'), a.Name + " note is short and has no em dash");
            foreach (GuideRow row in a.Rows)
            {
                for (int rank = 1; rank <= a.MaxRank; rank++)
                {
                    double none = row.At(rank, GuideAffinity.None);
                    Check.True(none >= 0, $"{a.Name} / {row.Label} rank {rank}: not negative");
                    Check.True(row.At(rank, T200) >= none - 1e-9, $"{a.Name} / {row.Label} rank {rank}: 200 Trained is not below no skill");
                    Check.True(row.At(rank, S400) >= row.At(rank, T200) - 1e-9, $"{a.Name} / {row.Label} rank {rank}: 400 Specialized is not below 200 Trained");
                    if (!row.Scales)
                        Check.Near(row.At(rank, S400), none, 1e-9, $"{a.Name} / {row.Label} rank {rank}: an unscaled row does not move");
                }
            }
        }
    }
}
