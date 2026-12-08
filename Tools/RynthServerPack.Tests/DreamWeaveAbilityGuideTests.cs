using System;
using System.Collections.Generic;
using System.Linq;
using RynthCore.Plugin.RynthDreamWeave;
using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// RynthDreamWeave's Ability Guide (Plugins\RynthCore.Plugin.RynthDreamWeave\DreamWeave\AbilityGuideModel.cs, the
// AbilityGuide.<Class>.cs data and AbilityGuideSupport.cs, 2026-12-06): the shared multiplier, every row builder, and
// the shape of the whole table (what is in the build, per class and tier, that no number is broken at any skill).
// The numbers of each class are checked ability by ability in DreamWeaveAbilityGuide<Classes>Tests.cs.
internal static class DreamWeaveAbilityGuideTests
{
    private static readonly GuideAffinity T200 = new(200, false), S400 = new(400, true);

    public static void Register(Runner r)
    {
        r.Add("dw guide: the shared multiplier is 1 + skill/100 x 0.09 Trained or 0.14 Specialized, and 1 with no skill", Multiplier);
        r.Add("dw guide: the row builders (fixed, multiplied, chance with a capped add, capped multiplier, capped total)", Builders);
        r.Add("dw guide: a skill reading is an affinity only when Trained or Specialized", Readings);
        r.Add("dw guide: the player's skill is found by name, ignoring case, spaces and punctuation", FindSkill);
        r.Add("dw guide: a cell reads \"value -> with your skill\"", Cells);
        r.Add("dw guide: every class ability of the build is here, by class and tier, once", Roster);
        r.Add("dw guide: every ability is well formed: ranks, costs, skills, rows", WellFormed);
        r.Add("dw guide: no number is negative, broken or smaller with a skill, at any rank", NoBrokenNumbers);
        r.Add("dw guide: Runic Ward, the one asked about: 3/6/9% of a hit into a ward of 10/20/30% of max health", RunicWard);
        r.Add("dw guide: the passive abilities are described", Passives);
    }

    private static void Multiplier()
    {
        Check.Near(GuideAffinity.None.M, 1.0, 1e-9, "no skill: x1");
        Check.Near(new GuideAffinity(0, true).M, 1.0, 1e-9, "skill 0: x1");
        Check.Near(T200.M, 1.18, 1e-9, "200 Trained = x1.18");
        Check.Near(S400.M, 1.56, 1e-9, "400 Specialized = x1.56");
        Check.Near(new GuideAffinity(100, false).M, 1.09, 1e-9, "100 Trained");
        Check.Near(new GuideAffinity(100, true).M, 1.14, 1e-9, "100 Specialized");
    }

    private static void Builders()
    {
        GuideRow fixedRow = Row.Fixed("a", "%", 3, 6, 9);
        Check.Near(fixedRow.At(2, S400), 6.0, 1e-9, "fixed: the skill changes nothing");
        Check.Near(fixedRow.At(5, T200), 9.0, 1e-9, "a rank past the list takes the last");
        Check.Near(fixedRow.At(0, T200), 3.0, 1e-9, "a rank before the first takes the first");
        Check.False(fixedRow.Scales, "fixed is not scaled");

        GuideRow mult = Row.Mult("b", "%", 3, 6, 9);
        Check.Near(mult.At(3, T200), 10.62, 1e-9, "multiplied: 9 x 1.18");
        Check.Near(mult.At(3, S400), 14.04, 1e-9, "9 x 1.56");
        Check.Near(mult.Base(3), 9.0, 1e-9, "the base is the value with no skill");
        Check.True(mult.Scales, "multiplied is scaled");

        GuideRow chance = Row.AddCap("c", "%", 20, 10, 20, 30);
        Check.Near(chance.At(3, T200), 35.4, 1e-9, "a chance: 30 x 1.18");
        Check.Near(chance.At(3, new GuideAffinity(1000, true)), 50.0, 1e-9, "its add is capped at 20 points (30 + 20)");
        Check.Near(chance.At(1, new GuideAffinity(1000, true)), 24.0, 1e-9, "a small chance is not capped (10 x 2.4)");

        GuideRow rend = Row.MultMax("d", "%", 1.25, 10, 20, 30);
        Check.Near(rend.At(3, T200), 35.4, 1e-9, "a capped multiplier below the cap");
        Check.Near(rend.At(3, S400), 37.5, 1e-9, "400 Specialized is held to x1.25");

        GuideRow total = Row.Capped("e", "%", 30, 6, 12, 18);
        Check.Near(total.At(3, S400), 28.08, 1e-9, "a capped total below the cap");
        Check.Near(total.At(3, new GuideAffinity(1000, true)), 30.0, 1e-9, "held to the total cap");

        GuideRow custom = Row.Custom("f", "s", true, (rank, a) => rank * a.M);
        Check.Near(custom.At(2, T200), 2.36, 1e-9, "a custom formula");
        GuideRow named = custom.WithSkill("Loyalty").WithNote("n");
        Check.Eq(named.Skill, "Loyalty", "a row can name its own skill");
        Check.Eq(named.Note, "n", "and carry a note");
    }

    private static void Readings()
    {
        Check.Near(AbilityGuide.AffinityOf(250, true, false).M, 1.0 + 2.5 * 0.09, 1e-9, "Trained");
        Check.Near(AbilityGuide.AffinityOf(250, false, true).M, 1.0 + 2.5 * 0.14, 1e-9, "Specialized");
        Check.Near(AbilityGuide.AffinityOf(250, false, false).M, 1.0, 1e-9, "untrained: x1 whatever the value");
        Check.Near(AbilityGuide.AffinityOf(-5, true, false).M, 1.0, 1e-9, "a negative reading is no skill");
    }

    private static SkillLine Skill(string name, SkillClass c, int buffed)
        => new(1, name, 0, c, true, buffed, buffed, 0, 0, 0, false, false, false);

    private static void FindSkill()
    {
        var skills = new[] { Skill("Magic Item Tinkering", SkillClass.Trained, 300), Skill("Item Tinkering", SkillClass.Specialized, 400) };
        Check.Eq(GuideSkills.Find(skills, "Item Tinkering")?.Buffed, 400, "Item Tinkering is not Magic Item Tinkering");
        Check.Eq(GuideSkills.Find(skills, "magic  item-tinkering")?.Buffed, 300, "case, spacing and punctuation are ignored");
        Check.Null(GuideSkills.Find(skills, "Cooking"), "a skill the character lacks");
    }

    private static void Cells()
    {
        GuideRow row = Row.Mult("ward", "%", 3, 6, 9);
        Check.Eq(GuideText.Pair(row, 9, 10.62), "9% -> 10.62%", "percent");
        Check.Eq(row.Text(3), "3%", "a plain value");
        Check.Eq(Row.Fixed("t", "s", 12).Text(12), "12 s", "seconds are spaced");
        Check.Eq(Row.Fixed("t", "", 100).Text(100), "100", "a count has no unit");
        Check.Eq(Row.Fixed("t", "x", 1.5).Text(1.5), "1.5x", "a multiplier");
    }

    private static readonly (GuideClass Class, int Count)[] Expected =
    {
        (GuideClass.Archer, 7), (GuideClass.Rogue, 8), (GuideClass.Vanguard, 8), (GuideClass.Berserker, 9),
        (GuideClass.Archmage, 8), (GuideClass.VoidSummon, 9), (GuideClass.BloodMage, 9), (GuideClass.Spellsword, 11),
    };

    private static void Roster()
    {
        IReadOnlyList<GuideAbility> all = AbilityGuide.All;
        Check.Eq(all.Count, Expected.Sum(e => e.Count), "the server registers 69 class abilities of its own");
        foreach (var (cls, count) in Expected)
            Check.Eq(all.Count(a => a.Class == cls), count, AbilityGuide.ClassName(cls) + " has " + count);
        Check.Eq(all.Select(a => a.Name).Distinct(StringComparer.Ordinal).Count(), all.Count, "no name twice");
        foreach (GuideClass cls in Enum.GetValues<GuideClass>())
            foreach (int tier in new[] { 1, 2, 3 })
                Check.True(all.Any(a => a.Class == cls && a.Tier == tier), AbilityGuide.ClassName(cls) + " has a Tier " + tier);
        // The server's own list (ClassAbilities/Abilities, 2026-11-02), by name.
        string[] names =
        {
            "Hunter's Mark", "Multishot", "Deadeye", "Fast Aim", "Pinning Shot", "Long Draw", "Double Volley",
            "Poison Weapon", "Opportunist", "Parry", "Riposte", "Acid Proc", "Attack Speed", "Killer Instinct", "Pocket Sand",
            "Thorns", "Rallying Presence", "Kinetic Charge", "Shield Block", "Taunt", "Cloaked in Power", "Battle Hardened", "Reflect",
            "Frenzy", "Bloodlust", "Adrenaline", "Executioner", "Break Armor", "Heavy Blows", "Intimidate", "Whirlwind", "Berserk Rage",
            "Spell AOE", "Elemental Inversion", "Overchannel", "Arcane Hollow", "Mana Barrier", "Echo Cast", "Elemental Proficiency", "Volatile Wall",
            "Mana Rush", "Umbral Siphon", "Void Damage", "Empowered Summons", "Nether Bloom", "Withering", "Soul Jump", "Soul Tether", "Summon 2x",
            "Hemomancy", "Sanguine Reserve", "Transfusion", "Weakened Blood", "Crimson Harvest", "Malediction", "Blood Price", "Exsanguinate", "Sanguine Ward",
            "Spellblade", "Spellweave", "Resonance", "Runeblade", "Runic Ward", "Sundermark", "Spellsurge", "Volatile Elements", "Spellstorm", "Cascade", "Dispelling Dance",
        };
        foreach (string n in names) Check.True(all.Any(a => a.Name == n), "in the guide: " + n);
        Check.Eq(names.Length, all.Count, "and nothing else");
    }

    private static void WellFormed()
    {
        foreach (GuideAbility a in AbilityGuide.All)
        {
            string who = a.Name + ": ";
            Check.True(a.MaxRank is >= 1 and <= 5, who + "1 to 5 ranks");
            Check.True(a.Tier is >= 1 and <= 3, who + "tier 1 to 3");
            Check.True(a.Cost.Length is 1 || a.Cost.Length == a.MaxRank, who + "one cost or one per rank");
            Check.True(a.Cost.All(c => c is >= 1 and <= 3), who + "costs 1 to 3");
            Check.True(a.Summary.Length is >= 20 and <= 300, who + "a summary of a sentence or two (" + a.Summary.Length + ")");
            Check.True(a.Rows.Length >= 1, who + "has rows");
            Check.True(a.Notes == null || a.Notes.All(n => n.Length is >= 5 and <= 260), who + "notes are short");
            Check.True(!a.Summary.Contains('—') && a.Rows.All(x => !x.Label.Contains('—')), who + "no em dashes");
            Check.True(a.Rows.All(x => x.Label.Length > 0), who + "every row is labelled");
            if (a.Skill != null)
                Check.True(a.Rows.Any(x => x.Scales && (x.Skill == null || x.Skill == a.Skill)), who + "names " + a.Skill + " and a row it scales");
            else
                Check.True(a.Rows.All(x => !x.Scales || x.Skill != null), who + "names no skill, so scales nothing of its own");
        }
        string[] skillNames =
        {
            "Alchemy", "Armor Tinkering", "Arcane Lore", "Assess Creature", "Assess Person", "Cooking", "Creature Enchantment", "Deception",
            "Fletching", "Healing", "Item Enchantment", "Item Tinkering", "Jump", "Leadership", "Life Magic", "Lockpick", "Loyalty",
            "Magic Defense", "Magic Item Tinkering", "Mana Conversion", "Missile Weapons", "Recklessness", "Run", "Salvaging", "Shield",
            "Sneak Attack", "Void Magic", "War Magic", "Weapon Tinkering",
        };
        foreach (GuideAbility a in AbilityGuide.All)
            foreach (string s in a.Skills())
                Check.True(skillNames.Contains(s), a.Name + ": a skill the character sheet has: " + s);
    }

    private static void NoBrokenNumbers()
    {
        foreach (GuideAbility a in AbilityGuide.All)
            foreach (GuideRow row in a.Rows)
                for (int rank = 1; rank <= a.MaxRank; rank++)
                {
                    string where = $"{a.Name} / {row.Label} / rank {rank}: ";
                    double none = row.At(rank, GuideAffinity.None);
                    Check.True(double.IsFinite(none) && none >= 0, where + "a finite number >= 0 with no skill (" + none + ")");
                    foreach (var aff in new[] { T200, S400, new GuideAffinity(1000, true), new GuideAffinity(50, false) })
                    {
                        double v = row.At(rank, aff);
                        Check.True(double.IsFinite(v) && v >= 0, where + "finite and >= 0 at skill " + aff.Skill);
                        // A row that counts what a skill SAVES (the damage it takes to fill Runic Ward's pool) shrinks with it.
                        bool saves = row.Label.Contains("to fill", StringComparison.OrdinalIgnoreCase);
                        Check.True(saves ? v <= none + 1e-9 : v >= none - 1e-9, where + "the skill never makes it worse (" + v + " vs " + none + ")");
                        if (!row.Scales) Check.Near(v, none, 1e-9, where + "an unscaled row ignores the skill");
                    }
                    if (rank > 1)
                        Check.True(row.Base(rank) >= row.Base(rank - 1) - 1e-9 || row.Label.Contains("cooldown", StringComparison.OrdinalIgnoreCase)
                                   || row.Label.Contains("self", StringComparison.OrdinalIgnoreCase) || row.Label.Contains("lose", StringComparison.OrdinalIgnoreCase)
                                   || row.Label.Contains("cost", StringComparison.OrdinalIgnoreCase) || row.Label.Contains("slower", StringComparison.OrdinalIgnoreCase)
                                   || row.Label.Contains("keep", StringComparison.OrdinalIgnoreCase)
                                   || row.Label.Contains("damage basis", StringComparison.OrdinalIgnoreCase),   // Sanguine Ward: its cost falls faster than the ward grows
                            where + "a higher rank is not weaker (" + row.Base(rank - 1) + " then " + row.Base(rank) + ")");
                }
    }

    private static void RunicWard()
    {
        GuideAbility w = AbilityGuide.All.First(a => a.Name == "Runic Ward");
        Check.Eq(w.Class, GuideClass.Spellsword, "Spellsword");
        Check.Eq(w.Tier, 2, "tier 2");
        Check.Eq(w.MaxRank, 3, "3 ranks");
        Check.Eq(w.Skill, "Item Tinkering", "scaled by Item Tinkering");
        GuideRow gain = w.Rows.First(x => x.Scales);
        GuideRow cap = w.Rows.First(x => x.Label.Contains("cap", StringComparison.OrdinalIgnoreCase));
        for (int rank = 1; rank <= 3; rank++)
        {
            Check.Near(gain.Base(rank), 3.0 * rank, 1e-9, "3/6/9% of the hit, rank " + rank);
            Check.Near(cap.At(rank, S400), 10.0 * rank, 1e-9, "a ward of 10/20/30% of max health, however high the skill, rank " + rank);
        }
        Check.Near(gain.At(3, T200), 10.62, 0.005, "9% x 1.18");
        Check.Near(gain.At(3, S400), 14.04, 0.005, "9% x 1.56");
        Check.True(!cap.Scales, "the skill never raises the cap");
    }

    private static void Passives()
    {
        Check.Eq(GuidePassives.Text.Length, 3, "bundles, Enhanced stats, ratings");
        Check.True(GuidePassives.Text[0].Contains("Item Enchantment, Dirty Fighting, Jump, Item Tinkering"), "Spellsword Training's four skills");
        Check.True(GuidePassives.Text[1].Contains("+10, then +25, then +50"), "Enhanced: 10/25/50");
        Check.True(GuidePassives.Text[2].Contains("+3, then +6, then +10"), "ratings: 3/6/10");
    }
}
