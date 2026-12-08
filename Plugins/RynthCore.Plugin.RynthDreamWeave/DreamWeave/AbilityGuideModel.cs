// AbilityGuideModel.cs - RynthDreamWeave's Ability Guide (2026-12-06): what every DreamWeave class ability does by
// rank, and how its affinity skill changes it. The model and the arithmetic; the numbers are in AbilityGuide.<Class>.cs
// (one file per class) and the page that draws them is AbilityGuidePage.cs.
//
// The numbers are the DreamWeave server's DEFAULT tunables (its ClassAbilities code and PropertyManager's
// class_ability_* keys, the snapshot of 2026-11-02): a server that overrides a tunable differs from them, and so does
// one that has changed the abilities since. The page says so.
//
// Affinity (ClassAbilityAffinity.Multiplier): an ability's own rank bonus is multiplied by 1 + (skill / 100) x rate,
// rate 0.09 for a Trained affinity skill and 0.14 for a Specialized one, on the skill's current (buffed) value; an
// untrained skill is exactly x1. Abilities that depart from it (a cap on what it adds, a cap on the multiplier, a cap
// on the total, the divisor model of Thorns) say so in their rows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RynthCore.Plugin.RynthDreamWeave;

internal enum GuideClass { Archer, Rogue, Vanguard, Berserker, Archmage, VoidSummon, BloodMage, Spellsword }

/// <summary>An affinity skill's standing: its current value and whether it is Specialized (0 = not Trained, so x1).</summary>
internal readonly record struct GuideAffinity(double Skill, bool Specialized)
{
    public const double RateTrained = 0.09, RateSpecialized = 0.14;

    public double Rate => Specialized ? RateSpecialized : RateTrained;

    /// <summary>The shared multiplier: 1 + skill/100 x rate; exactly 1 for no skill.</summary>
    public double M => Skill <= 0 ? 1.0 : 1.0 + Skill / 100.0 * Rate;

    public static GuideAffinity None => default;
}

/// <summary>
/// One line of an ability's effect: a value for each rank, as it is with no skill and as the given skill makes it.
/// <see cref="At"/> takes the rank (1 to MaxRank) and the skill's standing and returns the value in <see cref="Unit"/>.
/// </summary>
internal sealed record GuideRow(string Label, string Unit, Func<int, GuideAffinity, double> At, bool Scales = false,
    string? Skill = null, string? Note = null)
{
    /// <summary>The value at a rank with no skill.</summary>
    public double Base(int rank) => At(rank, GuideAffinity.None);

    /// <summary>"9" or "10.62": at most two decimals, none when whole.</summary>
    public static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>The value and its unit: "9%", "12 s", "100".</summary>
    public string Text(double v) => Unit.Length == 0 ? Num(v) : Unit is "%" or "x" ? Num(v) + Unit : Num(v) + " " + Unit;
}

/// <summary>Builders for the common shapes of a row. Ranks are 1-based; a rank past the list takes its last value.</summary>
internal static class Row
{
    private static double Pick(double[] byRank, int rank) => byRank[Math.Clamp(rank, 1, byRank.Length) - 1];

    /// <summary>A number the skill does not change.</summary>
    public static GuideRow Fixed(string label, string unit, params double[] byRank)
        => new(label, unit, (r, _) => Pick(byRank, r));

    /// <summary>The skill multiplies it: value x M. The common case.</summary>
    public static GuideRow Mult(string label, string unit, params double[] byRank)
        => new(label, unit, (r, a) => Pick(byRank, r) * a.M, true);

    /// <summary>A proc chance: the skill multiplies it, but what it ADDS is capped (class_ability_affinity_chance_cap, 20 points).</summary>
    public static GuideRow AddCap(string label, string unit, double capAdd, params double[] byRank)
        => new(label, unit, (r, a) => { double v = Pick(byRank, r); return v + Math.Min(v * (a.M - 1.0), capAdd); }, true);

    /// <summary>The multiplier itself is capped (Elemental Proficiency: x1.25).</summary>
    public static GuideRow MultMax(string label, string unit, double maxM, params double[] byRank)
        => new(label, unit, (r, a) => Pick(byRank, r) * Math.Min(a.M, maxM), true);

    /// <summary>The skill multiplies it, and the total is capped (Mana Barrier 30, Soul Tether 50, Spell AOE 75).</summary>
    public static GuideRow Capped(string label, string unit, double totalCap, params double[] byRank)
        => new(label, unit, (r, a) => Math.Min(Pick(byRank, r) * a.M, totalCap), true);

    /// <summary>Anything else: a formula over the rank and the skill.</summary>
    public static GuideRow Custom(string label, string unit, bool scales, Func<int, GuideAffinity, double> at, string? skill = null)
        => new(label, unit, at, scales, skill);

    /// <summary>The same row, naming the skill that scales it when it is not the ability's own (Empowered Summons' Loyalty).</summary>
    public static GuideRow WithSkill(this GuideRow row, string skill) => row with { Skill = skill };

    /// <summary>The same row with a short note under its label.</summary>
    public static GuideRow WithNote(this GuideRow row, string note) => row with { Note = note };
}

/// <summary>One class ability: where it sits, what it costs, what it does, and the numbers by rank.</summary>
internal sealed record GuideAbility(string Name, GuideClass Class, int Tier, int MaxRank, int[] Cost, string? Skill,
    string Summary, GuideRow[] Rows, string[]? Notes = null)
{
    public int TotalCost => Enumerable.Range(0, MaxRank).Sum(i => Cost[Math.Min(i, Cost.Length - 1)]);

    /// <summary>"1 point each", "2 points each", "3 points" (one rank), or "1/2/3 points".</summary>
    public string CostText
    {
        get
        {
            string n = Cost.Distinct().Count() == 1 ? Cost[0].ToString(CultureInfo.InvariantCulture)
                : string.Join("/", Cost.Select(c => c.ToString(CultureInfo.InvariantCulture)));
            bool one = Cost.Distinct().Count() == 1 && Cost[0] == 1;
            return n + (one ? " point" : " points") + (Cost.Distinct().Count() == 1 && MaxRank > 1 ? " each" : "");
        }
    }

    /// <summary>The skills this ability reads: its own and any a row names (in order, each once).</summary>
    public IEnumerable<string> Skills()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Skill != null && seen.Add(Skill)) yield return Skill;
        foreach (GuideRow r in Rows)
            if (r.Skill != null && seen.Add(r.Skill)) yield return r.Skill;
    }
}

/// <summary>The whole guide: every ability by class (the class files add to <see cref="All"/> through Build).</summary>
internal static partial class AbilityGuide
{
    private static IReadOnlyList<GuideAbility>? _all;

    /// <summary>Every hand-written class ability, by class then tier then name.</summary>
    public static IReadOnlyList<GuideAbility> All => _all ??= Build();

    private static List<GuideAbility> Build()
    {
        var list = new List<GuideAbility>(80);
        list.AddRange(Archer());
        list.AddRange(Rogue());
        list.AddRange(Vanguard());
        list.AddRange(Berserker());
        list.AddRange(Archmage());
        list.AddRange(VoidSummon());
        list.AddRange(BloodMage());
        list.AddRange(Spellsword());
        return list.OrderBy(a => a.Class).ThenBy(a => a.Tier).ThenBy(a => a.Name, StringComparer.Ordinal).ToList();
    }

    public static string ClassName(GuideClass c) => c switch
    {
        GuideClass.VoidSummon => "Void / Summon",
        GuideClass.BloodMage => "Blood Mage",
        _ => c.ToString(),
    };

    /// <summary>The affinity a skill reading gives: Trained or Specialized with its current value, else none.</summary>
    public static GuideAffinity AffinityOf(int current, bool trained, bool specialized)
        => trained || specialized ? new GuideAffinity(Math.Max(0, current), specialized) : GuideAffinity.None;
}
