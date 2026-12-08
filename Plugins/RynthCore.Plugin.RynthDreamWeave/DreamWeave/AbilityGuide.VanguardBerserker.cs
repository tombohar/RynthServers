// AbilityGuide.VanguardBerserker.cs - the Vanguard and Berserker class abilities of RynthDreamWeave's Ability Guide
// (2026-12-06). The numbers are the DreamWeave server's DEFAULT tunables (class_ability_* in PropertyManager, snapshot of
// 2026-11-02), read through Docs\DreamWeave-Class-Abilities.md and the ability sources. See AbilityGuideModel.cs for the
// affinity arithmetic (M = 1 + skill/100 x rate; rate 0.09 Trained, 0.14 Specialized).
using System;
using System.Collections.Generic;

namespace RynthCore.Plugin.RynthDreamWeave;

internal static partial class AbilityGuide
{
    /// <summary>Thorns' Shield-skill rider, in points of shield AL percent: skill / 50 Trained, skill / 36 Specialized (divisor model).</summary>
    private static double VbThornsRider(GuideAffinity a) => a.Skill <= 0 ? 0 : a.Skill / (a.Specialized ? 36.0 : 50.0);

    /// <summary>Bloodlust's own multiplier: 1 + skill/100 x 0.12 for Trained and Specialized alike.</summary>
    private static double VbBloodlustM(GuideAffinity a) => a.Skill <= 0 ? 1.0 : 1.0 + a.Skill / 100.0 * 0.12;

    /// <summary>Heavy Blows: the damage gain (percent) of a swing at the given power-bar level (0 to 1), for a rank and multiplier.</summary>
    private static double VbHeavyBlowsGain(int rank, double m, double powerLevel)
    {
        double retail = 0.5 + powerLevel;
        double stretched = 0.5 + powerLevel * (1.0 + 0.25 * rank * m);
        return (stretched / retail - 1.0) * 100.0;
    }

    private static IEnumerable<GuideAbility> Vanguard() => new GuideAbility[]
    {
        new GuideAbility("Thorns", GuideClass.Vanguard, 1, 3, new[]{1,1,1}, "Shield",
            "While you wear a shield, a monster that hits you from close range takes damage reflected back, a share of your shield's armor level. A better shield and a higher Shield skill both make it hit harder.",
            new[] {
                Row.Fixed("Damage reflected (of your shield's armor level)", "%", 5, 10, 15),
                Row.Custom("Shield-skill bonus on top (same at every rank)", "%", true, (r, a) => VbThornsRider(a), "Shield"),
                Row.Custom("Total reflected (of your shield's armor level)", "%", true, (r, a) => r * 5.0 + VbThornsRider(a), "Shield"),
                Row.Fixed("Reflects only when the attacker is within", "m", 8),
            },
            new[] {
                "Needs an equipped shield. Melee, missile, direct spell hits and blocked hits all reflect; DoT ticks, other players and procs do not.",
                "The Shield-skill bonus is added, not multiplied: +1 point per 50 skill Trained or per 36 Specialized, with no cap.",
                "It fires even when the hit is mitigated to 0. Reflected damage is credited to you. The in-game text omits the skill bonus.",
            }),
        new GuideAbility("Rallying Presence", GuideClass.Vanguard, 1, 5, new[]{1,1,1,1,1}, "Assess Person",
            "Fellows and combat pets near you take less damage from monsters. You get half of that reduction yourself.",
            new[] {
                Row.Capped("Damage cut for fellows and pets", "%", 100, 1, 2, 3, 4, 5),
                Row.Capped("Damage cut for you (half share)", "%", 100, 0.5, 1, 1.5, 2, 2.5),
                Row.Fixed("Radius around you", "m", 15),
            },
            new[] {
                "Several Vanguards do not stack: the best single reduction wins.",
                "Monsters only (PvE). The skill multiplies the whole reduction; nothing caps it below 100%.",
            }),
        new GuideAbility("Kinetic Charge", GuideClass.Vanguard, 1, 3, new[]{1,1,1}, "Armor Tinkering",
            "Every attack that reaches you builds a charge. At 5 charges your next melee, missile or multishot attack spends them all for bonus damage.",
            new[] {
                Row.Mult("Bonus damage on the spending attack", "%", 20, 40, 60),
                Row.Fixed("Hits taken to fill the charge", "", 5),
                Row.Fixed("Charges fade after this long without a hit", "s", 10),
                Row.Fixed("Extra enemies a melee spend also cleaves", "", 2),
            },
            new[] {
                "Blocked and parried attacks count; DoT ticks and players do not. Spells neither spend nor are boosted.",
                "A melee spend cleaves two extra targets even on a non-cleaving weapon, and each takes the same bonus.",
                "A missed primary attack spends nothing. Monsters only (PvE).",
            }),
        new GuideAbility("Shield Block", GuideClass.Vanguard, 2, 3, new[]{1,1,1}, "Armor Tinkering",
            "While a shield is equipped, a share of incoming monster hits is blocked outright and reduced to nothing.",
            new[] {
                Row.AddCap("Chance to block a hit", "%", 20, 8, 14, 20),
                Row.Fixed("Block plus Parry together cannot exceed", "%", 50),
            },
            new[] {
                "The skill can add at most +20 points of chance; that bites for rank 3 only at about skill 1111 Trained or 714 Specialized.",
                "A blocked hit still triggers Thorns at full strength and Pocket Sand. Monsters only (PvE).",
                "Shares the 50% avoidance cap with Parry. A Shield Wall gear mod is added outside the skill cap.",
            }),
        new GuideAbility("Taunt", GuideClass.Vanguard, 2, 3, new[]{1,1,1}, null,
            "When an equipped Aetheria surges or your cloak's spell proc rolls, nearby monsters are forced to attack you for a while. Rank buys a wider radius.",
            new[] {
                Row.Fixed("Taunt radius", "m", 15, 30, 65),
                Row.Fixed("Monsters held on you for", "s", 11),
            },
            new[] {
                "Only an Aetheria surge or a cloak spell-proc roll triggers it (the roll counts even if the spell then resists).",
                "No cooldown of its own: it follows the proc source, for example a cloak's 5 second cooldown.",
                "Monsters in direct line of sight only. At rank 3 it also wakes idle monsters and their friends.",
                "Bellow and Provoke gear mods add radius and hold time. The skill does not scale it.",
            }),
        new GuideAbility("Cloaked in Power", GuideClass.Vanguard, 2, 1, new[]{1}, "Armor Tinkering",
            "Gives your cloak's spell proc a minimum chance, so it keeps firing on small hits. Your cloak must be a leveled one.",
            new[] {
                Row.AddCap("Minimum cloak spell-proc chance", "%", 20, 10),
            },
            new[] {
                "It only ever raises a chance: the cloak's normal chance still applies when it is higher.",
                "Keeps the cloak's 5 second cooldown and its item-level 1 requirement (an unleveled cloak never procs).",
                "Does not apply to the cloak's damage-reduction roll or to DoT ticks.",
            }),
        new GuideAbility("Battle Hardened", GuideClass.Vanguard, 3, 1, new[]{3}, null,
            "Quietly cuts all damage you take, a little for every point of your current Strength. It has no rank and no skill bonus.",
            new[] {
                Row.Fixed("Less damage taken, per point of Strength", "%", 0.05),
                Row.Fixed("Less damage taken at 300 Strength", "%", 15),
                Row.Fixed("Less damage taken at 600 Strength", "%", 30),
                Row.Fixed("Less damage taken at 1000 Strength or more (cap)", "%", 50),
            },
            new[] {
                "Uses your current, buffed Strength. Covers melee, missile, spells and DoT, from monsters and unattributed sources.",
                "Players are excluded (PvE only). The Bulwark gear mod adds to it; the sum is capped at 50% together.",
            }),
        new GuideAbility("Reflect", GuideClass.Vanguard, 3, 3, new[]{1,1,1}, "Magic Defense",
            "Incoming missile and magic projectiles may bounce back at whoever fired them. After a monster's spell hurts you, you are briefly immune to its spell damage.",
            new[] {
                Row.AddCap("Chance to bounce a projectile back", "%", 20, 6, 12, 18),
                Row.Mult("Spell-damage immunity after a monster spell hits you", "s", 0.15, 0.30, 0.45),
            },
            new[] {
                "A bounced projectile does nothing to you. Thorns still answers a bounced direct hit. Monsters only, not players.",
                "The skill can add at most +20 points of bounce chance. The immunity window has no cap.",
                "The hit that starts the immunity window is not itself blocked.",
            }),
    };

    private static IEnumerable<GuideAbility> Berserker() => new GuideAbility[]
    {
        new GuideAbility("Frenzy", GuideClass.Berserker, 1, 3, new[]{1,1,1}, "Recklessness",
            "Each melee hit you land on a monster adds a stack of attack speed. Rank raises how many stacks you can hold; the stacks reset if you stop hitting.",
            new[] {
                Row.Mult("Attack speed per stack (same at every rank)", "%", 2.5),
                Row.Fixed("Stack cap", "", 6, 12, 20),
                Row.Custom("Attack speed at the stack cap", "%", true, (r, a) => (r == 1 ? 6 : r == 2 ? 12 : 20) * 2.5 * a.M, "Recklessness"),
                Row.Fixed("Stacks reset after this long without a landed hit", "s", 15),
            },
            new[] {
                "Melee only (any melee stance, unarmed too); not missile, magic or players. Holding a missile or magic stance pauses the stacks.",
                "Stacks multiply with Attack Speed and weapon mods, and the result is bounded by the attack-speed ceiling of 4.5.",
                "Frenzied Pace gear is added per stack, outside the skill multiplier.",
            }),
        new GuideAbility("Bloodlust", GuideClass.Berserker, 1, 3, new[]{1,1,1}, "Salvaging",
            "Your melee hits heal you for a share of the damage they deal.",
            new[] {
                Row.Custom("Melee damage returned as health", "%", true, (r, a) => 3.0 * r * VbBloodlustM(a), "Salvaging"),
            },
            new[] {
                "Uses its own skill rate, 0.12 per 100 Salvaging for Trained and Specialized alike (the usual rates are 0.09 and 0.14). No cap.",
                "Monsters only (PvE); healing is rounded per hit and cannot pass your maximum health.",
                "A Bloodlust gear mod is a separate, additive lifesteal.",
            }),
        new GuideAbility("Adrenaline", GuideClass.Berserker, 1, 5, new[]{1,1,1,1,1}, null,
            "Taking damage from a monster arms your next strike. The next weapon hit or damaging war or void spell within a few seconds deals extra damage.",
            new[] {
                Row.Fixed("Extra damage on the next hit or spell", "%", 4, 8, 12, 16, 20),
                Row.Fixed("Window after taking damage", "s", 6),
            },
            new[] {
                "Armed only by a live monster attacker; DoT ticks, players and your own damage do not arm it.",
                "The first qualifying strike spends it; on a multi-bolt cast only the first bolt gets the bonus.",
                "Applies to monsters only. No skill bonus.",
            }),
        new GuideAbility("Executioner", GuideClass.Berserker, 2, 3, new[]{1,1,1}, "Recklessness",
            "Your melee hits deal extra damage to a monster that is nearly dead.",
            new[] {
                Row.Mult("Extra melee damage", "%", 7, 14, 21),
                Row.Fixed("Applies while the target's health is below (of its maximum)", "%", 25),
            },
            new[] {
                "Melee only, monsters only. The target must be strictly below 25% of its maximum health.",
                "The Executioner gear mod is added outside the skill multiplier, and works even at rank 0.",
                "The class text in the source says +4/8/12%; the server's actual numbers are 7/14/21%.",
            }),
        new GuideAbility("Break Armor", GuideClass.Berserker, 2, 3, new[]{1,1,1}, "Weapon Tinkering",
            "A landed melee or missile hit may Imperil the target, with no resist check. Rank raises the strength of the Imperil, not the chance.",
            new[] {
                Row.Fixed("Imperil level applied", "", 3, 5, 7),
                Row.AddCap("Chance per landed hit", "%", 20, 15),
            },
            new[] {
                "Melee and missile hits only, not spells. Refreshes an equal or weaker Imperil; it never overrides a stronger one.",
                "The skill can add at most +20 points of chance; that needs about skill 1478 Trained or 951 Specialized. The BreakArmor gear mod adds on top.",
                "Monsters only (PvE).",
            }),
        new GuideAbility("Heavy Blows", GuideClass.Berserker, 2, 3, new[]{1,1,1}, "Weapon Tinkering",
            "Stretches your melee power bar, so a strong swing hits harder than the retail bar allows. The gain is biggest at full power and shrinks as the bar drops.",
            new[] {
                Row.Mult("Power-bar stretch", "%", 25, 50, 75),
                Row.Custom("Damage gain at full power", "%", true, (r, a) => VbHeavyBlowsGain(r, a.M, 1.0), "Weapon Tinkering"),
                Row.Custom("Damage gain at half power", "%", true, (r, a) => VbHeavyBlowsGain(r, a.M, 0.5), "Weapon Tinkering"),
            },
            new[] {
                "The skill multiplies the stretch, not the final percentage. A zero-power swing is unchanged. No cap.",
                "Melee only, monsters only. The Savage Blows gear mod multiplies on top of the result, outside the skill.",
            }),
        new GuideAbility("Intimidate", GuideClass.Berserker, 2, 3, new[]{1,1,1}, "Recklessness",
            "While you swing reckless (a power or accuracy bar between 10% and 90%), the monster's defense is cut for that one swing's evade roll, so you hit it more often.",
            new[] {
                Row.Mult("Monster defense skill removed for that roll", "", 15, 30, 45),
            },
            new[] {
                "Needs Recklessness Trained or Specialized, and a melee or missile attack with the bar between 10% and 90%.",
                "Monsters only; the reduction cannot take the defense below 0. No cap on the skill bonus.",
            }),
        new GuideAbility("Whirlwind", GuideClass.Berserker, 3, 3, new[]{1,1,1}, null,
            "Your melee swings in any stance become a full 360 degree arc that also strikes extra targets, at the price of extra stamina per swing. No damage bonus.",
            new[] {
                Row.Fixed("Extra targets struck (on top of the weapon's cleave)", "", 1, 2, 3),
                Row.Fixed("Extra stamina per swing (of its base cost)", "%", 35, 75, 100),
            },
            new[] {
                "Works with any weapon, even one with no cleave, and unarmed.",
                "If you lack the stamina for base plus surcharge the swing falls back to a normal one: no arc, no extra targets.",
                "No skill bonus. The surcharge is a per-swing cost, not a cooldown.",
            }),
        new GuideAbility("Berserk Rage", GuideClass.Berserker, 3, 3, new[]{1,1,1}, null,
            "A death save: a blow that would kill you leaves you at 1 health instead, and you rage, immune to damage and hitting harder for a few seconds.",
            new[] {
                Row.Fixed("Immune to all incoming damage for", "s", 5),
                Row.Fixed("Damage dealt while raging", "x", 1.5),
                Row.Fixed("Cooldown before it can save you again", "s", 90, 60, 30),
            },
            new[] {
                "Triggers on enemy attacks, spells and enemy DoT. Hazards neither trigger it nor are blocked by it.",
                "The cooldown survives relog but not a server restart. A Soul Jump save is used first and prevents this one.",
                "Monsters only (PvE). Rank changes only the cooldown; no skill bonus.",
            }),
    };
}
