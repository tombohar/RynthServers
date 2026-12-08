using System;
using System.Linq;
using RynthCore.Plugin.RynthDreamWeave;
using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// RynthDreamWeave's Ability Guide, the Vanguard and Berserker pages (AbilityGuide.VanguardBerserker.cs, 2026-12-06):
// every ability's golden numbers against the worked examples of Docs\DreamWeave-Class-Abilities.md - no skill,
// skill 200 Trained (x1.18) and skill 400 Specialized (x1.56) - and the caps that bite. The doc rounds to 0.1, so
// values are compared within 0.06.
internal static class DreamWeaveAbilityGuideVanguardBerserkerTests
{
    private const double Tol = 0.06;
    private static readonly GuideAffinity None = GuideAffinity.None;
    private static readonly GuideAffinity T200 = new(200, false);
    private static readonly GuideAffinity S400 = new(400, true);

    public static void Register(Runner r)
    {
        r.Add("dw guide: Vanguard and Berserker are all there, with their tiers, ranks, costs and skills", Roster);
        r.Add("dw guide: Vanguard and Berserker texts fit (summary, notes, ASCII only)", Texts);
        r.Add("dw guide: Thorns - the rank term, the divisor rider (+4.0 / +11.1 points) and the total", Thorns);
        r.Add("dw guide: Rallying Presence - 5% / 5.9% / 7.8% at rank 5, and half of it for you", RallyingPresence);
        r.Add("dw guide: Kinetic Charge - 20/40/60% scaled by Armor Tinkering", KineticCharge);
        r.Add("dw guide: Shield Block - 20% / 23.6% / 31.2% at rank 3, and the +20 point cap", ShieldBlock);
        r.Add("dw guide: Taunt - radius 15/30/65 m, an 11 s hold, no skill", Taunt);
        r.Add("dw guide: Cloaked in Power - a 10% floor, 11.8% / 15.6%, and the +20 point cap", CloakedInPower);
        r.Add("dw guide: Battle Hardened - 15% / 30% / 50% at 300 / 600 / 1000 Strength", BattleHardened);
        r.Add("dw guide: Reflect - 18% -> 21.2% / 28.1%, the window 0.45 -> 0.53 / 0.70 s, and the cap on the chance only", Reflect);
        r.Add("dw guide: Frenzy - 2.5% a stack, 2.95% / 3.9%, and the peak at the stack cap", Frenzy);
        r.Add("dw guide: Bloodlust - its own 0.12 rate for Trained and Specialized alike", Bloodlust);
        r.Add("dw guide: Adrenaline - 4/8/12/16/20%, unscaled", Adrenaline);
        r.Add("dw guide: Executioner - 21% -> 24.8% / 32.8% at rank 3", Executioner);
        r.Add("dw guide: Break Armor - Imperil III/V/VII, a 15% chance -> 17.7% / 23.4%, and the +20 point cap", BreakArmor);
        r.Add("dw guide: Heavy Blows - the stretch, +16.7/33.3/50% at full power, +19.7/39.3/59.0 and +26/52/78 with skill", HeavyBlows);
        r.Add("dw guide: Intimidate - 15/30/45 -> 17.7/35.4/53.1 and 23.4/46.8/70.2 defense points", Intimidate);
        r.Add("dw guide: Whirlwind - 1/2/3 extra targets for 35/75/100% more stamina, unscaled", Whirlwind);
        r.Add("dw guide: Berserk Rage - 5 s immune, x1.5, a 90/60/30 s cooldown, unscaled", BerserkRage);
    }

    private static GuideAbility Get(string name)
    {
        GuideAbility? a = AbilityGuide.All.FirstOrDefault(x => x.Name == name);
        Check.NotNull(a, name + " is in the guide");
        return a!;
    }

    private static double V(string name, int row, int rank, GuideAffinity aff)
    {
        GuideAbility a = Get(name);
        if (row >= a.Rows.Length) { Check.True(false, name + " has a row " + row); return double.NaN; }
        return a.Rows[row].At(rank, aff);
    }

    /// <summary>The value at no skill, 200 Trained and 400 Specialized, each against the doc's figure.</summary>
    private static void Triple(string name, int row, int rank, double none, double t200, double s400)
    {
        Check.Near(V(name, row, rank, None), none, Tol, $"{name} row {row} rank {rank}, no skill");
        Check.Near(V(name, row, rank, T200), t200, Tol, $"{name} row {row} rank {rank}, 200 Trained");
        Check.Near(V(name, row, rank, S400), s400, Tol, $"{name} row {row} rank {rank}, 400 Specialized");
    }

    /// <summary>The same figure at every standing: a row the skill does not touch.</summary>
    private static void Flat(string name, int row, int rank, double value)
        => Triple(name, row, rank, value, value, value);

    private static void Roster()
    {
        (string Name, GuideClass Class, int Tier, int Ranks, int Total, string? Skill)[] want =
        {
            ("Thorns", GuideClass.Vanguard, 1, 3, 3, "Shield"),
            ("Rallying Presence", GuideClass.Vanguard, 1, 5, 5, "Assess Person"),
            ("Kinetic Charge", GuideClass.Vanguard, 1, 3, 3, "Armor Tinkering"),
            ("Shield Block", GuideClass.Vanguard, 2, 3, 3, "Armor Tinkering"),
            ("Taunt", GuideClass.Vanguard, 2, 3, 3, null),
            ("Cloaked in Power", GuideClass.Vanguard, 2, 1, 1, "Armor Tinkering"),
            ("Battle Hardened", GuideClass.Vanguard, 3, 1, 3, null),
            ("Reflect", GuideClass.Vanguard, 3, 3, 3, "Magic Defense"),
            ("Frenzy", GuideClass.Berserker, 1, 3, 3, "Recklessness"),
            ("Bloodlust", GuideClass.Berserker, 1, 3, 3, "Salvaging"),
            ("Adrenaline", GuideClass.Berserker, 1, 5, 5, null),
            ("Executioner", GuideClass.Berserker, 2, 3, 3, "Recklessness"),
            ("Break Armor", GuideClass.Berserker, 2, 3, 3, "Weapon Tinkering"),
            ("Heavy Blows", GuideClass.Berserker, 2, 3, 3, "Weapon Tinkering"),
            ("Intimidate", GuideClass.Berserker, 2, 3, 3, "Recklessness"),
            ("Whirlwind", GuideClass.Berserker, 3, 3, 3, null),
            ("Berserk Rage", GuideClass.Berserker, 3, 3, 3, null),
        };
        Check.Eq(AbilityGuide.All.Count(a => a.Class is GuideClass.Vanguard or GuideClass.Berserker), want.Length, "17 abilities for the two classes");
        foreach (var w in want)
        {
            GuideAbility a = Get(w.Name);
            Check.Eq(a.Class, w.Class, w.Name + " class");
            Check.Eq(a.Tier, w.Tier, w.Name + " tier");
            Check.Eq(a.MaxRank, w.Ranks, w.Name + " ranks");
            Check.Eq(a.TotalCost, w.Total, w.Name + " total cost");
            Check.Eq(a.Skill, w.Skill, w.Name + " affinity skill");
            Check.True(a.Rows.Length > 0, w.Name + " has rows");
        }
        Check.Eq(Get("Battle Hardened").Cost[0], 3, "Battle Hardened costs 3");
        Check.Eq(Get("Cloaked in Power").Cost[0], 1, "Cloaked in Power costs 1");
    }

    private static void Texts()
    {
        foreach (GuideAbility a in AbilityGuide.All.Where(x => x.Class is GuideClass.Vanguard or GuideClass.Berserker))
        {
            Check.True(a.Summary.Length is > 0 and <= 260, a.Name + " summary length " + a.Summary.Length);
            string[] notes = a.Notes ?? Array.Empty<string>();
            Check.True(notes.Length is >= 2 and <= 5, a.Name + " has 2 to 5 notes, has " + notes.Length);
            foreach (string n in notes) Check.True(n.Length is > 0 and <= 200, a.Name + " note length " + n.Length);
            string all = a.Summary + string.Concat(notes) + string.Concat(a.Rows.Select(r => r.Label + r.Unit));
            Check.True(all.All(c => c < 128), a.Name + " is plain ASCII (no em dash)");
            foreach (GuideRow row in a.Rows)
                for (int k = 1; k <= a.MaxRank; k++)
                    Check.True(!double.IsNaN(row.At(k, S400)) && row.At(k, S400) >= row.At(k, None) - 1e-9,
                        $"{a.Name} / {row.Label} rank {k}: skill never lowers it");
        }
    }

    private static void Thorns()
    {
        // Rows: 0 the rank term, 1 the Shield-skill rider (divisor model), 2 the total, 3 the range.
        Triple("Thorns", 0, 3, 15, 15, 15);
        Triple("Thorns", 0, 1, 5, 5, 5);
        Triple("Thorns", 1, 3, 0, 4.0, 11.1);
        Triple("Thorns", 1, 1, 0, 4.0, 11.1);
        Triple("Thorns", 2, 3, 15, 19.0, 26.1);
        Triple("Thorns", 2, 1, 5, 9.0, 16.1);
        Flat("Thorns", 3, 1, 8);
        Check.True(Get("Thorns").Rows[1].Scales, "Thorns rider scales");
        Check.Near(V("Thorns", 1, 3, new GuideAffinity(100, true)), 100.0 / 36.0, 1e-9, "Specialized divisor is 36");
        Check.Near(V("Thorns", 1, 3, new GuideAffinity(100, false)), 2.0, 1e-9, "Trained divisor is 50");
    }

    private static void RallyingPresence()
    {
        Triple("Rallying Presence", 0, 5, 5, 5.9, 7.8);
        Triple("Rallying Presence", 0, 1, 1, 1.18, 1.56);
        Triple("Rallying Presence", 1, 5, 2.5, 2.95, 3.9);
        Triple("Rallying Presence", 1, 1, 0.5, 0.59, 0.78);
        Flat("Rallying Presence", 2, 3, 15);
    }

    private static void KineticCharge()
    {
        Triple("Kinetic Charge", 0, 1, 20, 23.6, 31.2);
        Triple("Kinetic Charge", 0, 2, 40, 47.2, 62.4);
        Triple("Kinetic Charge", 0, 3, 60, 70.8, 93.6);
        Flat("Kinetic Charge", 1, 1, 5);
        Flat("Kinetic Charge", 2, 1, 10);
        Flat("Kinetic Charge", 3, 1, 2);
    }

    private static void ShieldBlock()
    {
        Triple("Shield Block", 0, 3, 20, 23.6, 31.2);
        Triple("Shield Block", 0, 1, 8, 9.4, 12.5);
        Triple("Shield Block", 0, 2, 14, 16.5, 21.8);
        // the added amount is capped at +20 points: rank 3 at 1200 Trained (x2.08) and 800 Specialized (x2.12) would add 21.6 / 22.4
        Check.Near(V("Shield Block", 0, 3, new GuideAffinity(1200, false)), 40, 1e-9, "capped at +20 points (Trained)");
        Check.Near(V("Shield Block", 0, 3, new GuideAffinity(800, true)), 40, 1e-9, "capped at +20 points (Specialized)");
        Check.Near(V("Shield Block", 0, 3, new GuideAffinity(1000, false)), 38, 1e-9, "1000 Trained is below the cap (x1.9)");
        Flat("Shield Block", 1, 1, 50);
    }

    private static void Taunt()
    {
        Flat("Taunt", 0, 1, 15);
        Flat("Taunt", 0, 2, 30);
        Flat("Taunt", 0, 3, 65);
        Flat("Taunt", 1, 1, 11);
        Flat("Taunt", 1, 3, 11);
        Check.True(Get("Taunt").Rows.All(x => !x.Scales), "Taunt has no skill-scaled row");
    }

    private static void CloakedInPower()
    {
        Triple("Cloaked in Power", 0, 1, 10, 11.8, 15.6);
        // 0.10 + min(0.10 x (M - 1), 0.20): the cap bites above x3.0; 2500 Specialized is x4.5
        Check.Near(V("Cloaked in Power", 0, 1, new GuideAffinity(2500, true)), 30, 1e-9, "capped at 10 + 20 points");
        Check.Near(V("Cloaked in Power", 0, 1, new GuideAffinity(1000, true)), 10 + 10 * (1 + 10 * 0.14 - 1), 1e-9, "1000 Specialized is below the cap");
    }

    private static void BattleHardened()
    {
        Flat("Battle Hardened", 0, 1, 0.05);
        Flat("Battle Hardened", 1, 1, 15);
        Flat("Battle Hardened", 2, 1, 30);
        Flat("Battle Hardened", 3, 1, 50);
        Check.True(Get("Battle Hardened").Rows.All(x => !x.Scales), "Battle Hardened has no skill-scaled row");
    }

    private static void Reflect()
    {
        Triple("Reflect", 0, 3, 18, 21.2, 28.1);
        Triple("Reflect", 0, 1, 6, 7.1, 9.4);
        Triple("Reflect", 1, 3, 0.45, 0.53, 0.70);
        Triple("Reflect", 1, 1, 0.15, 0.18, 0.23);
        // the chance's added amount is capped at +20 points (18 x 2.8 would add 50 at 2000 Specialized, x3.8); the window is not capped
        GuideAffinity huge = new(2000, true);
        Check.Near(V("Reflect", 0, 3, huge), 38, 1e-9, "chance capped at +20 points");
        Check.Near(V("Reflect", 1, 3, huge), 0.45 * 3.8, 1e-9, "the immunity window is uncapped");
    }

    private static void Frenzy()
    {
        // Rows: 0 per stack (no rank factor), 1 the stack cap, 2 the peak at the cap, 3 the reset time.
        Triple("Frenzy", 0, 1, 2.5, 2.95, 3.9);
        Triple("Frenzy", 0, 3, 2.5, 2.95, 3.9);
        Flat("Frenzy", 1, 1, 6);
        Flat("Frenzy", 1, 2, 12);
        Flat("Frenzy", 1, 3, 20);
        Triple("Frenzy", 2, 1, 15, 17.7, 23.4);
        Triple("Frenzy", 2, 2, 30, 35.4, 46.8);
        Triple("Frenzy", 2, 3, 50, 59.0, 78.0);
        Flat("Frenzy", 3, 1, 15);
    }

    private static void Bloodlust()
    {
        Triple("Bloodlust", 0, 3, 9, 11.2, 13.3);
        Triple("Bloodlust", 0, 1, 3, 3.7, 4.4);
        Triple("Bloodlust", 0, 2, 6, 7.4, 8.9);
        // the same 0.12 rate Trained or Specialized (not 0.09 / 0.14)
        Check.Near(V("Bloodlust", 0, 3, new GuideAffinity(200, true)), 9 * 1.24, 1e-9, "200 Specialized uses 0.12 too");
        Check.Near(V("Bloodlust", 0, 3, new GuideAffinity(200, false)), 9 * 1.24, 1e-9, "200 Trained uses 0.12");
    }

    private static void Adrenaline()
    {
        Flat("Adrenaline", 0, 1, 4);
        Flat("Adrenaline", 0, 2, 8);
        Flat("Adrenaline", 0, 3, 12);
        Flat("Adrenaline", 0, 4, 16);
        Flat("Adrenaline", 0, 5, 20);
        Flat("Adrenaline", 1, 1, 6);
        Check.True(Get("Adrenaline").Rows.All(x => !x.Scales), "Adrenaline has no skill-scaled row");
    }

    private static void Executioner()
    {
        Triple("Executioner", 0, 3, 21, 24.8, 32.8);
        Triple("Executioner", 0, 2, 14, 16.52, 21.84);
        Triple("Executioner", 0, 1, 7, 8.26, 10.92);
        Flat("Executioner", 1, 1, 25);
    }

    private static void BreakArmor()
    {
        Flat("Break Armor", 0, 1, 3);
        Flat("Break Armor", 0, 2, 5);
        Flat("Break Armor", 0, 3, 7);
        Triple("Break Armor", 1, 1, 15, 17.7, 23.4);
        Triple("Break Armor", 1, 3, 15, 17.7, 23.4);
        // the added amount is capped at +20 points: 15 x (M - 1) passes 20 above x2.33; 1500 Trained is x2.35, 2000 Specialized x3.8
        Check.Near(V("Break Armor", 1, 1, new GuideAffinity(1500, false)), 35, 1e-9, "capped at +20 points (Trained)");
        Check.Near(V("Break Armor", 1, 1, new GuideAffinity(2000, true)), 35, 1e-9, "capped at +20 points (Specialized)");
        Check.Near(V("Break Armor", 1, 1, new GuideAffinity(900, true)), 15 + 15 * (9 * 0.14), 1e-9, "900 Specialized is below the cap");
    }

    private static void HeavyBlows()
    {
        // Rows: 0 the stretch, 1 the gain at full power, 2 the gain at half power.
        Triple("Heavy Blows", 0, 3, 75, 88.5, 117);
        Triple("Heavy Blows", 1, 1, 16.7, 19.7, 26.0);
        Triple("Heavy Blows", 1, 2, 33.3, 39.3, 52.0);
        Triple("Heavy Blows", 1, 3, 50.0, 59.0, 78.0);
        Triple("Heavy Blows", 2, 3, 37.5, 44.25, 58.5);
        // the skill multiplies the stretch, so the gain is not a flat x M of the +50%: 0.5 + 1 x (1 + 0.75 x 1.18) over 1.5
        Check.Near(V("Heavy Blows", 1, 3, T200), ((0.5 + 1 + 0.75 * 1.18) / 1.5 - 1) * 100, 1e-9, "stretch formula at 200 Trained");
    }

    private static void Intimidate()
    {
        Triple("Intimidate", 0, 1, 15, 17.7, 23.4);
        Triple("Intimidate", 0, 2, 30, 35.4, 46.8);
        Triple("Intimidate", 0, 3, 45, 53.1, 70.2);
    }

    private static void Whirlwind()
    {
        Flat("Whirlwind", 0, 1, 1);
        Flat("Whirlwind", 0, 2, 2);
        Flat("Whirlwind", 0, 3, 3);
        Flat("Whirlwind", 1, 1, 35);
        Flat("Whirlwind", 1, 2, 75);
        Flat("Whirlwind", 1, 3, 100);
        Check.True(Get("Whirlwind").Rows.All(x => !x.Scales), "Whirlwind has no skill-scaled row");
    }

    private static void BerserkRage()
    {
        Flat("Berserk Rage", 0, 1, 5);
        Flat("Berserk Rage", 1, 1, 1.5);
        Flat("Berserk Rage", 2, 1, 90);
        Flat("Berserk Rage", 2, 2, 60);
        Flat("Berserk Rage", 2, 3, 30);
        Check.True(Get("Berserk Rage").Rows.All(x => !x.Scales), "Berserk Rage has no skill-scaled row");
    }
}
