// AbilityGuideSupport.cs - the Ability Guide's pure parts: the text of a cell, finding the player's skill for an affinity
// name, and the passive abilities' text (Training bundles, Enhanced stats, Ratings). The page that draws them is
// AbilityGuidePage.cs; the abilities are in AbilityGuide.<Class>.cs.
using System.Collections.Generic;
using System.Linq;

namespace RynthCore.Plugin.RynthDreamWeave;

/// <summary>Text for the guide's cells.</summary>
internal static class GuideText
{
    /// <summary>"9% -> 10.62%": the value with no skill, then with it.</summary>
    public static string Pair(GuideRow row, double bas, double with) => row.Text(bas) + " -> " + row.Text(with);
}

/// <summary>Finding the player's skill for an affinity name.</summary>
internal static class GuideSkills
{
    /// <summary>The player's skill whose name matches (case, spaces and punctuation ignored), or null.</summary>
    public static SkillLine? Find(IReadOnlyList<SkillLine> skills, string name)
    {
        string key = Key(name);
        foreach (SkillLine s in skills)
            if (Key(s.Name) == key) return s;
        return null;
    }

    private static string Key(string s) => new string(s.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
}

/// <summary>The generated passive abilities (no combat hook: they add to stats and ratings).</summary>
internal static class GuidePassives
{
    public static readonly string[] Text =
    {
        "Training bundles (Tier 1 of each class, 1 point per rank): +10, then +25, then +50 at ranks 1-3 to EACH skill in the "
        + "bundle (the value at that rank, not cumulative). Archer: Fletching, Assess Creature, Run, Missile Defense. "
        + "Rogue: Lockpick, Alchemy, Sneak Attack, Deception. Vanguard: Armor Tinkering, Shield, Assess Person. "
        + "Berserker: Dual Wield, Recklessness, Weapon Tinkering, Salvaging. Archmage: Mana Conversion, Arcane Lore, Magic Item Tinkering. "
        + "Void / Summon: Loyalty, Leadership. Blood Mage: Healing, Creature Enchantment, Cooking. "
        + "Spellsword: Item Enchantment, Dirty Fighting, Jump, Item Tinkering. These raise the very skills the affinities above read.",

        "Enhanced skills, attributes and vitals (1 point per rank, Enhanced Health 2): +10, then +25, then +50 to one skill, "
        + "attribute or maximum vital. It is a base-value increase: it counts toward wield requirements, and an attribute "
        + "cascades into the skills and vitals it governs. Offered per class - Archer: Missile Weapons (T1), Coordination (T2). "
        + "Rogue: Finesse Weapons (T1), Quickness (T2), Melee Defense (T2). Vanguard: Heavy Weapons (T1), Endurance (T2), Health (T3). "
        + "Berserker: Two-Handed Combat (T1), Strength (T2). Archmage: War Magic (T1), Mana (T1), Focus (T2), Magic Defense (T2). "
        + "Void / Summon: Void Magic (T1), Self (T2), Summoning (T2). Blood Mage: Life Magic (T1). Spellsword: Light Weapons (T1).",

        "Ratings (1 point per rank, Crit Resist Rating 2): +3, then +6, then +10 to a rating pool, the same pool gear and luminance "
        + "auras feed. Crit Rating (Archer T3), Crit Damage Rating (Rogue T3), Crit Resist Rating (Vanguard T2), Damage Resist Rating "
        + "(Vanguard T3), Damage Rating (Berserker T3), Heal Boost Rating (Blood Mage T2). Damage Rating also adds 30/60/100% of your "
        + "total Critical Damage Rating to your Damage Rating. Heal Boost Rating (healing you receive is stronger) also adds +1/+4/+10 "
        + "Damage Rating. Ratings are not scaled by any skill. The game's character panel does not show Crit Rating, Crit Resist "
        + "Rating or Heal Boost Rating, but they work.",
    };
}
