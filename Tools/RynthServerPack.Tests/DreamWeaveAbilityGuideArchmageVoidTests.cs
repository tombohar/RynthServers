using System;
using System.Linq;
using RynthCore.Plugin.RynthDreamWeave;
using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// RynthDreamWeave's Ability Guide, the Archmage and Void / Summon pages (AbilityGuide.ArchmageVoid.cs, 2026-12-06): each
// ability's worked example in Docs\DreamWeave-Class-Abilities.md, computed by the model at no skill, at skill 200 Trained
// (x1.18) and at skill 400 Specialized (x1.56), and the caps that bite. The doc rounds to 0.1, so a check allows 0.06.
internal static class DreamWeaveAbilityGuideArchmageVoidTests
{
    private const double Tol = 0.06;
    private static readonly GuideAffinity None = GuideAffinity.None;
    private static readonly GuideAffinity T200 = new(200, false);
    private static readonly GuideAffinity S400 = new(400, true);

    public static void Register(Runner r)
    {
        r.Add("dw guide: the Archmage and Void / Summon pages carry all 17 abilities with their tier, ranks and cost", Shape);
        r.Add("dw guide: Spell AOE (Mana Conversion): 15/30/50% splash, capped at 75% in total", SpellAoe);
        r.Add("dw guide: Elemental Inversion (Arcane Lore): 2% a rank, 5 ranks", ElementalInversion);
        r.Add("dw guide: Overchannel (Arcane Lore): 9.5% a rank and +100% mana", Overchannel);
        r.Add("dw guide: Arcane Hollow (Magic Item Tinkering): 10% a rank of innate resistance ignored", ArcaneHollow);
        r.Add("dw guide: Mana Barrier (Magic Defense): 6/12/18%, total capped at 30%", ManaBarrier);
        r.Add("dw guide: Echo Cast (Magic Item Tinkering): 8/16/24%, no cap", EchoCast);
        r.Add("dw guide: Elemental Proficiency (War Magic): Fire, Lightning, Acid and Pierce capped at x1.25; Frost, Slash and Bludgeon never scaled", ElementalProficiency);
        r.Add("dw guide: Volatile Wall (War Magic): 3/6/10% a step, the 3rd projectile at x1.236 / x1.312", VolatileWall);
        r.Add("dw guide: Mana Rush (Loyalty): per stack, the cap and the peak all multiplied", ManaRush);
        r.Add("dw guide: Umbral Siphon (Loyalty): 2% a rank, 5 ranks", UmbralSiphon);
        r.Add("dw guide: Void Damage (Void Magic): 8% a rank", VoidDamage);
        r.Add("dw guide: Empowered Summons: Leadership on stats and leech, Loyalty's divisor model on duration", EmpoweredSummons);
        r.Add("dw guide: Nether Bloom: 1/2/3 jumps, no skill", NetherBloom);
        r.Add("dw guide: Withering (Leadership): 9.5% a rank", Withering);
        r.Add("dw guide: Soul Jump (Jump): 10% restore multiplied, the cooldown never", SoulJump);
        r.Add("dw guide: Soul Tether (Loyalty): 10.5/19/27.5%, total capped at 50%", SoulTether);
        r.Add("dw guide: Summon 2x: one rank costing 3 for two pets, no skill", Summon2x);
    }

    private static GuideAbility Ab(string name) => AbilityGuide.All.First(a => a.Name == name);

    private static double V(string name, int row, int rank, GuideAffinity aff) => Ab(name).Rows[row].At(rank, aff);

    private static void Near(string name, int row, int rank, GuideAffinity aff, double expected, string what)
        => Check.True(Math.Abs(V(name, row, rank, aff) - expected) <= Tol,
            $"{name} row {row} rank {rank} {what}: expected {expected}, got {V(name, row, rank, aff):0.###}");

    private static void Shape()
    {
        string[] archmage = { "Spell AOE", "Elemental Inversion", "Overchannel", "Arcane Hollow", "Mana Barrier", "Echo Cast", "Elemental Proficiency", "Volatile Wall" };
        string[] voidSummon = { "Mana Rush", "Umbral Siphon", "Void Damage", "Empowered Summons", "Nether Bloom", "Withering", "Soul Jump", "Soul Tether", "Summon 2x" };
        foreach (string n in archmage) Check.Eq(Ab(n).Class, GuideClass.Archmage, n + " class");
        foreach (string n in voidSummon) Check.Eq(Ab(n).Class, GuideClass.VoidSummon, n + " class");
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.Archmage), 8, "eight Archmage abilities");
        Check.Eq(AbilityGuide.All.Count(a => a.Class == GuideClass.VoidSummon), 9, "nine Void / Summon abilities");

        // Tier, max rank, total cost, affinity skill.
        (string Name, int Tier, int Ranks, int Cost, string? Skill)[] expect =
        {
            ("Spell AOE", 1, 3, 3, "Mana Conversion"), ("Elemental Inversion", 1, 5, 5, "Arcane Lore"),
            ("Overchannel", 2, 3, 3, "Arcane Lore"), ("Arcane Hollow", 2, 3, 3, "Magic Item Tinkering"),
            ("Mana Barrier", 3, 3, 3, "Magic Defense"), ("Echo Cast", 3, 3, 3, "Magic Item Tinkering"),
            ("Elemental Proficiency", 3, 3, 3, "War Magic"), ("Volatile Wall", 3, 3, 3, "War Magic"),
            ("Mana Rush", 1, 3, 3, "Loyalty"), ("Umbral Siphon", 1, 5, 5, "Loyalty"),
            ("Void Damage", 2, 3, 3, "Void Magic"), ("Empowered Summons", 2, 3, 6, "Leadership"),
            ("Nether Bloom", 2, 3, 3, null), ("Withering", 3, 3, 3, "Leadership"),
            ("Soul Jump", 3, 3, 6, "Jump"), ("Soul Tether", 3, 3, 3, "Loyalty"), ("Summon 2x", 3, 1, 3, null),
        };
        foreach (var e in expect)
        {
            GuideAbility a = Ab(e.Name);
            Check.Eq(a.Tier, e.Tier, e.Name + " tier");
            Check.Eq(a.MaxRank, e.Ranks, e.Name + " max rank");
            Check.Eq(a.TotalCost, e.Cost, e.Name + " total cost");
            Check.Eq(a.Skill, e.Skill, e.Name + " affinity skill");
            Check.True(a.Summary.Length is > 0 and <= 260, e.Name + " summary length");
            Check.True(a.Rows.Length > 0, e.Name + " has rows");
            Check.True(a.Notes is { Length: >= 2 and <= 5 }, e.Name + " has 2 to 5 notes");
        }
        Check.Eq(Ab("Empowered Summons").CostText, "2 points each", "Empowered Summons costs 2 a rank");
        Check.Eq(Ab("Soul Jump").CostText, "2 points each", "Soul Jump costs 2 a rank");
        Check.Eq(Ab("Summon 2x").CostText, "3 points", "Summon 2x costs 3");
        Check.True(Ab("Empowered Summons").Skills().SequenceEqual(new[] { "Leadership", "Loyalty" }), "Empowered Summons reads Leadership then Loyalty");
        Check.True(Archmage_NoDashes(), "no em dashes in the Archmage / Void text");
    }

    private static bool Archmage_NoDashes()
        => AbilityGuide.All.Where(a => a.Class is GuideClass.Archmage or GuideClass.VoidSummon).All(a =>
            !a.Summary.Contains('—') && (a.Notes ?? Array.Empty<string>()).All(n => !n.Contains('—') && n.Length <= 200)
            && a.Rows.All(w => !w.Label.Contains('—')));

    private static void SpellAoe()
    {
        const string n = "Spell AOE";
        Near(n, 0, 3, None, 50, "no skill");
        Near(n, 0, 3, T200, 59, "200 Trained");
        Near(n, 0, 3, S400, 75, "400 Specialized: 78 raw, clamped to the 75% cap");
        Near(n, 0, 1, None, 15, "rank 1 no skill");
        Near(n, 0, 1, T200, 17.7, "rank 1 200 Trained");
        Near(n, 0, 1, S400, 23.4, "rank 1 400 Specialized");
        Near(n, 0, 2, None, 30, "rank 2 no skill");
        Near(n, 0, 2, T200, 35.4, "rank 2 200 Trained");
        Near(n, 0, 2, S400, 46.8, "rank 2 400 Specialized");
        Near(n, 1, 1, S400, 5, "radius is 5 m and unscaled");
        Near(n, 2, 3, S400, 100, "mana surcharge is flat 100%");
    }

    private static void ElementalInversion()
    {
        const string n = "Elemental Inversion";
        Near(n, 0, 5, None, 10, "rank 5 no skill");
        Near(n, 0, 5, T200, 11.8, "rank 5 200 Trained");
        Near(n, 0, 5, S400, 15.6, "rank 5 400 Specialized");
        Near(n, 0, 1, None, 2, "rank 1 no skill");
        Near(n, 0, 1, T200, 2.4, "rank 1 200 Trained");
        Near(n, 0, 1, S400, 3.1, "rank 1 400 Specialized");
        Near(n, 0, 3, None, 6, "rank 3 no skill");
    }

    private static void Overchannel()
    {
        const string n = "Overchannel";
        Near(n, 0, 3, None, 28.5, "rank 3 no skill");
        Near(n, 0, 3, T200, 33.6, "rank 3 200 Trained");
        Near(n, 0, 3, S400, 44.5, "rank 3 400 Specialized");
        Near(n, 0, 1, T200, 11.2, "rank 1 200 Trained");
        Near(n, 0, 2, T200, 22.4, "rank 2 200 Trained");
        Near(n, 0, 1, S400, 14.8, "rank 1 400 Specialized");
        Near(n, 0, 2, S400, 29.6, "rank 2 400 Specialized");
        Near(n, 1, 2, S400, 100, "mana surcharge is flat 100%");
    }

    private static void ArcaneHollow()
    {
        const string n = "Arcane Hollow";
        Near(n, 0, 3, None, 30, "rank 3 no skill");
        Near(n, 0, 3, T200, 35.4, "rank 3 200 Trained");
        Near(n, 0, 3, S400, 46.8, "rank 3 400 Specialized");
        Near(n, 0, 1, None, 10, "rank 1 no skill");
        Near(n, 0, 1, T200, 11.8, "rank 1 200 Trained");
        Near(n, 0, 1, S400, 15.6, "rank 1 400 Specialized");
        Near(n, 0, 3, new GuideAffinity(2000, true), 100, "a huge skill is clamped to all of it");
    }

    private static void ManaBarrier()
    {
        const string n = "Mana Barrier";
        Near(n, 0, 1, None, 6, "rank 1 no skill");
        Near(n, 0, 2, None, 12, "rank 2 no skill");
        Near(n, 0, 3, None, 18, "rank 3 no skill");
        Near(n, 0, 1, T200, 7.08, "rank 1 200 Trained");
        Near(n, 0, 2, T200, 14.16, "rank 2 200 Trained");
        Near(n, 0, 3, T200, 21.24, "rank 3 200 Trained");
        Near(n, 0, 1, S400, 9.36, "rank 1 400 Specialized");
        Near(n, 0, 2, S400, 18.72, "rank 2 400 Specialized");
        Near(n, 0, 3, S400, 28.08, "rank 3 400 Specialized (under the cap)");
        // The cap binds at rank 3 once M >= 1.667 (about Magic Defense 476 Specialized): 800 Specialized is x2.12.
        Near(n, 0, 3, new GuideAffinity(800, true), 30, "rank 3 800 Specialized is held at the 30% cap");
        Near(n, 0, 3, new GuideAffinity(800, false), 30, "rank 3 800 Trained (x1.72) is held at the 30% cap");
        Near(n, 1, 1, S400, 50, "mana floor is 50");
    }

    private static void EchoCast()
    {
        const string n = "Echo Cast";
        Near(n, 0, 3, None, 24, "rank 3 no skill");
        Near(n, 0, 3, T200, 28.3, "rank 3 200 Trained");
        Near(n, 0, 3, S400, 37.4, "rank 3 400 Specialized");
        Near(n, 0, 1, None, 8, "rank 1 no skill");
        Near(n, 0, 1, T200, 9.4, "rank 1 200 Trained");
        Near(n, 0, 1, S400, 12.5, "rank 1 400 Specialized");
        Near(n, 0, 3, new GuideAffinity(1000, true), 24 * (1 + 10 * 0.14), "no cap on the skill's gain");
    }

    private static void ElementalProficiency()
    {
        const string n = "Elemental Proficiency";
        // Rows: 0 Fire, 1 Lightning, 2 Frost, 3 Acid, 4 Pierce, 5 Slash, 6 Bludgeon.
        Check.Eq(Ab(n).Rows.Length, 7, "one row per element");
        Near(n, 0, 3, None, 30, "Fire rank 3 no skill");
        Near(n, 0, 3, T200, 35.4, "Fire rank 3 200 Trained (not capped)");
        Near(n, 0, 3, S400, 37.5, "Fire rank 3 400 Specialized (x1.56 held to x1.25)");
        Near(n, 0, 1, T200, 11.8, "Fire rank 1 200 Trained");
        Near(n, 0, 1, S400, 12.5, "Fire rank 1 400 Specialized");
        Near(n, 1, 3, None, 30, "Lightning rank 3 no skill");
        Near(n, 1, 3, T200, 35.4, "Lightning rank 3 200 Trained");
        Near(n, 1, 3, S400, 37.5, "Lightning rank 3 400 Specialized");
        Near(n, 2, 3, None, 60, "Frost rank 3 no skill");
        Near(n, 2, 3, T200, 60, "Frost rank 3 200 Trained is unscaled");
        Near(n, 2, 3, S400, 60, "Frost rank 3 400 Specialized is unscaled");
        Near(n, 2, 1, S400, 20, "Frost rank 1 is 20% slow");
        Near(n, 3, 3, None, 60, "Acid rank 3 no skill");
        Near(n, 3, 3, T200, 70.8, "Acid rank 3 200 Trained");
        Near(n, 3, 3, S400, 75, "Acid rank 3 400 Specialized");
        Near(n, 4, 3, None, 30, "Pierce rank 3 no skill");
        Near(n, 4, 3, T200, 35.4, "Pierce rank 3 200 Trained");
        Near(n, 4, 3, S400, 37.5, "Pierce rank 3 400 Specialized");
        Near(n, 5, 3, None, 15, "Slash rank 3 no skill");
        Near(n, 5, 3, T200, 15, "Slash rank 3 200 Trained is unscaled");
        Near(n, 5, 3, S400, 15, "Slash rank 3 400 Specialized is unscaled");
        Near(n, 6, 1, S400, 2, "Bludgeon rank 1 stuns 2 s");
        Near(n, 6, 3, None, 4, "Bludgeon rank 3 no skill");
        Near(n, 6, 3, T200, 4, "Bludgeon rank 3 200 Trained is unscaled");
        Near(n, 6, 3, S400, 4, "Bludgeon rank 3 400 Specialized is unscaled");
        // The scaled elements say so, the others do not.
        Check.True(Ab(n).Rows[0].Scales && Ab(n).Rows[1].Scales && Ab(n).Rows[3].Scales && Ab(n).Rows[4].Scales, "Fire, Lightning, Acid and Pierce are marked as skill-scaled");
        Check.True(!Ab(n).Rows[2].Scales && !Ab(n).Rows[5].Scales && !Ab(n).Rows[6].Scales, "Frost, Slash and Bludgeon are not");
    }

    private static void VolatileWall()
    {
        const string n = "Volatile Wall";
        Near(n, 0, 3, None, 10, "rank 3 step no skill");
        Near(n, 0, 3, T200, 11.8, "rank 3 step 200 Trained");
        Near(n, 0, 3, S400, 15.6, "rank 3 step 400 Specialized");
        Near(n, 0, 1, None, 3, "rank 1 step no skill");
        Near(n, 0, 2, None, 6, "rank 2 step no skill");
        Near(n, 1, 3, None, 1.2, "3rd projectile at rank 3, no skill (x1.0, x1.1, x1.2)");
        Near(n, 1, 3, T200, 1.236, "3rd projectile at rank 3, 200 Trained");
        Near(n, 1, 3, S400, 1.312, "3rd projectile at rank 3, 400 Specialized");
    }

    private static void ManaRush()
    {
        const string n = "Mana Rush";
        // Rows: 0 per stack, 1 cap, 2 peak at 5 stacks, 3 most stacks, 4 reset seconds.
        Near(n, 0, 1, None, 5, "rank 1 per stack, no skill");
        Near(n, 0, 3, None, 15, "rank 3 per stack, no skill");
        Near(n, 1, 3, None, 50, "cap no skill");
        Near(n, 2, 1, None, 25, "rank 1 peak no skill");
        Near(n, 2, 2, None, 50, "rank 2 peak no skill reaches exactly 50");
        Near(n, 2, 3, None, 50, "rank 3 peak no skill is held at 50 (75 raw)");
        Near(n, 0, 1, T200, 5.9, "rank 1 per stack 200 Trained");
        Near(n, 0, 2, T200, 11.8, "rank 2 per stack 200 Trained");
        Near(n, 0, 3, T200, 17.7, "rank 3 per stack 200 Trained");
        Near(n, 1, 3, T200, 59, "cap 200 Trained");
        Near(n, 2, 1, T200, 29.5, "rank 1 peak 200 Trained");
        Near(n, 2, 2, T200, 59, "rank 2 peak 200 Trained");
        Near(n, 2, 3, T200, 59, "rank 3 peak 200 Trained");
        Near(n, 0, 1, S400, 7.8, "rank 1 per stack 400 Specialized");
        Near(n, 0, 2, S400, 15.6, "rank 2 per stack 400 Specialized");
        Near(n, 0, 3, S400, 23.4, "rank 3 per stack 400 Specialized");
        Near(n, 1, 3, S400, 78, "cap 400 Specialized");
        Near(n, 2, 1, S400, 39, "rank 1 peak 400 Specialized");
        Near(n, 2, 2, S400, 78, "rank 2 peak 400 Specialized");
        Near(n, 2, 3, S400, 78, "rank 3 peak 400 Specialized");
        Near(n, 3, 3, S400, 5, "five stacks at most");
        Near(n, 4, 3, S400, 20, "stacks reset after 20 s");
    }

    private static void UmbralSiphon()
    {
        const string n = "Umbral Siphon";
        Near(n, 0, 5, None, 10, "rank 5 no skill");
        Near(n, 0, 5, T200, 11.8, "rank 5 200 Trained");
        Near(n, 0, 5, S400, 15.6, "rank 5 400 Specialized");
        Near(n, 0, 3, None, 6, "rank 3 no skill");
        Near(n, 0, 3, T200, 7.1, "rank 3 200 Trained");
        Near(n, 0, 3, S400, 9.4, "rank 3 400 Specialized");
        Near(n, 0, 1, None, 2, "rank 1 no skill");
    }

    private static void VoidDamage()
    {
        const string n = "Void Damage";
        Near(n, 0, 3, None, 24, "rank 3 no skill");
        Near(n, 0, 3, T200, 28.3, "rank 3 200 Trained (24 x 1.18)");
        Near(n, 0, 3, S400, 37.4, "rank 3 400 Specialized (24 x 1.56)");
        Near(n, 0, 1, None, 8, "rank 1 no skill");
        Near(n, 0, 2, None, 16, "rank 2 no skill");
    }

    private static void EmpoweredSummons()
    {
        const string n = "Empowered Summons";
        // Rows: 0 stats (Leadership), 1 leech (Leadership), 2 lifespan bonus (Loyalty), 3 lifespan seconds (Loyalty).
        Check.Eq(Ab(n).Rows[0].Skill, null, "stats follow the ability's own skill, Leadership");
        Check.Eq(Ab(n).Rows[1].Skill, null, "leech follows the ability's own skill, Leadership");
        Check.Eq(Ab(n).Rows[2].Skill, "Loyalty", "duration bonus is Loyalty's");
        Check.Eq(Ab(n).Rows[3].Skill, "Loyalty", "lifespan is Loyalty's");

        Near(n, 0, 1, None, 8.33, "stats rank 1 no skill");
        Near(n, 0, 2, None, 16.66, "stats rank 2 no skill");
        Near(n, 0, 3, None, 24.99, "stats rank 3 no skill");
        Near(n, 0, 1, T200, 9.83, "stats rank 1 Leadership 200 Trained");
        Near(n, 0, 2, T200, 19.66, "stats rank 2 Leadership 200 Trained");
        Near(n, 0, 3, T200, 29.49, "stats rank 3 Leadership 200 Trained");
        Near(n, 0, 1, S400, 13.0, "stats rank 1 Leadership 400 Specialized");
        Near(n, 0, 2, S400, 26.0, "stats rank 2 Leadership 400 Specialized");
        Near(n, 0, 3, S400, 39.0, "stats rank 3 Leadership 400 Specialized");

        Near(n, 1, 1, None, 3, "leech rank 1 no skill");
        Near(n, 1, 2, None, 6, "leech rank 2 no skill");
        Near(n, 1, 3, None, 9, "leech rank 3 no skill");
        Near(n, 1, 1, T200, 3.54, "leech rank 1 200 Trained");
        Near(n, 1, 2, T200, 7.08, "leech rank 2 200 Trained");
        Near(n, 1, 3, T200, 10.62, "leech rank 3 200 Trained");
        Near(n, 1, 1, S400, 4.68, "leech rank 1 400 Specialized");
        Near(n, 1, 2, S400, 9.36, "leech rank 2 400 Specialized");
        Near(n, 1, 3, S400, 14.04, "leech rank 3 400 Specialized");

        // Loyalty duration: +1% per 10 Trained / 7.5 Specialized, the same at every rank, capped at +100%.
        Near(n, 2, 1, None, 0, "no Loyalty, no duration bonus");
        Near(n, 2, 1, T200, 20, "Loyalty 200 Trained is +20%");
        Near(n, 2, 3, T200, 20, "the duration bonus is the same at rank 3");
        Near(n, 2, 1, S400, 53.3, "Loyalty 400 Specialized is +53.3%");
        Near(n, 2, 2, new GuideAffinity(1000, false), 100, "Loyalty 1000 Trained reaches the +100% cap");
        Near(n, 2, 2, new GuideAffinity(750, true), 100, "Loyalty 750 Specialized reaches the +100% cap");
        Near(n, 2, 2, new GuideAffinity(3000, false), 100, "more Loyalty stays at +100%");
        Near(n, 3, 1, None, 43, "a 43 s pet with no Loyalty");
        Near(n, 3, 1, T200, 52, "about 52 s at Loyalty 200 Trained", 0.5);
        Near(n, 3, 1, S400, 66, "about 66 s at Loyalty 400 Specialized", 0.5);
        Near(n, 3, 3, new GuideAffinity(1000, false), 86, "86 s at the cap");
    }

    private static void Near(string name, int row, int rank, GuideAffinity aff, double expected, string what, double tol)
        => Check.True(Math.Abs(V(name, row, rank, aff) - expected) <= tol,
            $"{name} row {row} rank {rank} {what}: expected {expected}, got {V(name, row, rank, aff):0.###}");

    private static void NetherBloom()
    {
        const string n = "Nether Bloom";
        Near(n, 0, 1, None, 1, "rank 1 jumps");
        Near(n, 0, 2, None, 2, "rank 2 jumps");
        Near(n, 0, 3, None, 3, "rank 3 jumps");
        Near(n, 0, 3, S400, 3, "jumps do not scale with a skill");
        Near(n, 1, 1, None, 10, "10 m radius");
        Near(n, 2, 1, None, 100, "all the remaining duration is kept");
        Check.Null(Ab(n).Skill, "no affinity skill");
        Check.True(Ab(n).Rows.All(w => !w.Scales), "no row scales");
    }

    private static void Withering()
    {
        const string n = "Withering";
        Near(n, 0, 3, None, 28.5, "rank 3 no skill");
        Near(n, 0, 3, T200, 33.6, "rank 3 200 Trained (28.5 x 1.18)");
        Near(n, 0, 3, S400, 44.5, "rank 3 400 Specialized (28.5 x 1.56)");
        Near(n, 0, 1, None, 9.5, "rank 1 no skill");
        Near(n, 0, 2, None, 19, "rank 2 no skill");
    }

    private static void SoulJump()
    {
        const string n = "Soul Jump";
        Near(n, 0, 1, None, 10, "restore no skill");
        Near(n, 0, 3, None, 10, "restore is the same at rank 3");
        Near(n, 0, 1, T200, 11.8, "restore 200 Trained");
        Near(n, 0, 3, T200, 11.8, "restore 200 Trained at rank 3");
        Near(n, 0, 1, S400, 15.6, "restore 400 Specialized");
        Near(n, 0, 3, S400, 15.6, "restore 400 Specialized at rank 3");
        Near(n, 1, 1, None, 360, "rank 1 cooldown is 6 minutes");
        Near(n, 1, 2, None, 240, "rank 2 cooldown is 4 minutes");
        Near(n, 1, 3, None, 120, "rank 3 cooldown is 2 minutes");
        Near(n, 1, 1, S400, 360, "the skill does not shorten the cooldown");
        Near(n, 1, 3, S400, 120, "the skill does not shorten the cooldown at rank 3");
    }

    private static void SoulTether()
    {
        const string n = "Soul Tether";
        Near(n, 0, 1, None, 10.5, "rank 1 no skill");
        Near(n, 0, 2, None, 19, "rank 2 no skill");
        Near(n, 0, 3, None, 27.5, "rank 3 no skill");
        Near(n, 0, 3, T200, 32.5, "rank 3 200 Trained");
        Near(n, 0, 3, S400, 42.9, "rank 3 400 Specialized");
        Near(n, 0, 1, T200, 12.4, "rank 1 200 Trained");
        Near(n, 0, 1, S400, 16.4, "rank 1 400 Specialized");
        // The cap binds for rank 3 at about Loyalty 584 Specialized: 700 Specialized is x1.98, 54.5 raw.
        Near(n, 0, 3, new GuideAffinity(700, true), 50, "rank 3 700 Specialized is held at the 50% cap");
        Near(n, 0, 3, new GuideAffinity(1000, false), 50, "rank 3 1000 Trained (x1.9) is held at the 50% cap");
    }

    private static void Summon2x()
    {
        const string n = "Summon 2x";
        Check.Eq(Ab(n).MaxRank, 1, "one rank");
        Check.Eq(Ab(n).TotalCost, 3, "it costs 3");
        Near(n, 0, 1, None, 2, "two pets, no skill");
        Near(n, 0, 1, T200, 2, "two pets, 200 Trained");
        Near(n, 0, 1, S400, 2, "two pets, 400 Specialized");
        Check.Null(Ab(n).Skill, "no affinity skill");
    }
}
