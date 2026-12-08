// AbilityGuide.ArcherRogue.cs - the Archer and Rogue class abilities for the Ability Guide (2026-12-06): the DreamWeave
// server's default tunables (ClassAbilities/Abilities/*.cs and PropertyManager's class_ability_* keys, snapshot of
// 2026-11-02), by rank, with the affinity skill's effect worked out by the model in AbilityGuideModel.cs.
using System;
using System.Collections.Generic;

namespace RynthCore.Plugin.RynthDreamWeave;

internal static partial class AbilityGuide
{
    private static IEnumerable<GuideAbility> Archer() => new GuideAbility[]
    {
        new GuideAbility("Hunter's Mark", GuideClass.Archer, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Assess Creature",
            "Any weapon hit you land marks the target, and a marked creature takes extra damage from every source for a short while: you, your fellows and your pets.",
            new[] {
                Row.Mult("Extra damage a marked target takes", "%", 2, 4, 6, 8, 10),
                Row.Fixed("Mark lasts (refreshed by each hit)", "s", 10),
            },
            new[] {
                "Any damage type marks; the mark counts for every damage source, not just yours. It stacks with Vulnerability, Imperil and rending.",
                "Several archers on one target: the strongest mark applies, they do not add. A refresh takes the caster's current rank and skill.",
                "Monsters only; Drain does not mark. No cap on the skill's bonus.",
            }),

        new GuideAbility("Multishot", GuideClass.Archer, 1, 3, new[] { 1, 1, 1 }, "Assess Creature",
            "Each rank adds one extra arrow to your missile attacks, aimed at nearby targets. Rank buys more arrows, not harder-hitting ones; the skill makes each extra arrow hit harder.",
            new[] {
                Row.Fixed("Extra arrows per attack", "", 1, 2, 3),
                Row.Capped("Damage of each extra arrow (of a normal arrow)", "%", 100, 60),
                Row.Custom("Damage of a leftover arrow (no spare target, hits yours)", "%", true,
                    (r, a) => Math.Min(60.0 * a.M, 100.0) / 3.0),
            },
            new[] {
                "Arrows with no second target fall back on your own target at a third of the arrow's damage (lost if it is out of line of sight).",
                "The skill's gain stops at 100% of a normal arrow; it reaches that only at about Assess Creature 741 Trained or 476 Specialized.",
                "Stacks with a multishot weapon: the extra arrows are added together.",
            }),

        new GuideAbility("Deadeye", GuideClass.Archer, 2, 3, new[] { 1, 1, 1 }, "Fletching",
            "A flat boost to the damage of your missile hits. The skill multiplies the boost.",
            new[] {
                Row.Mult("Missile damage bonus", "%", 9.5, 19, 28.5),
            },
            new[] {
                "Missile weapon hits only, and only against monsters. The skill's gain has no cap.",
                "A Deadeye gear mod adds on top and is not multiplied by the skill.",
            }),

        new GuideAbility("Fast Aim", GuideClass.Archer, 2, 3, new[] { 1, 1, 1 }, "Run",
            "Raises the weak end of your missile accuracy so quick shots land nearly as well as careful ones. Accuracy at full aim does not change.",
            new[] {
                Row.Capped("Lift to the low end of the accuracy multiplier", "%", 100, 10, 20, 30),
                Row.Custom("Accuracy multiplier on the fastest shot (1.6x at full aim)", "x", true,
                    (r, a) => 0.6 + Math.Min(1.0, r * 0.10 * a.M)),
            },
            new[] {
                "Without it the fastest shot has a 0.6x accuracy multiplier. Full aim stays at 1.6x either way.",
                "Missile weapons only. The lift is clamped to +100 points, which only a very high Run reaches.",
                "A repurposed Eagle Eye gear mod adds to the lift before that clamp, and works even with no rank.",
            }),

        new GuideAbility("Pinning Shot", GuideClass.Archer, 2, 3, new[] { 1, 1, 1 }, "Assess Creature",
            "Missile volleys and spell hits have a chance to pin a monster in place for a few seconds. It can still attack and cast, and is slowed after the pin ends.",
            new[] {
                Row.AddCap("Chance to pin (once per volley)", "%", 20, 10, 20, 30),
                Row.Fixed("Pin holds the target", "s", 5),
                Row.Fixed("Immune to another pin for", "s", 8),
                Row.Fixed("Then movement speed is cut to (of normal)", "%", 20),
                Row.Fixed("Slow lasts", "s", 10),
            },
            new[] {
                "One roll per missile volley: every arrow of a winning volley pins. Each damaging spell projectile rolls on its own.",
                "The skill can add at most 20 points of chance (rank 3 reaches that around Assess Creature 476 Specialized or 741 Trained).",
                "Monsters only. The 8 s immunity and the 10 s slow start when the pin ends. The slow is not in the in-game description.",
            }),

        new GuideAbility("Long Draw", GuideClass.Archer, 3, 3, new[] { 1, 1, 1 }, "Missile Weapons",
            "Missile damage grows with distance: nothing at close range, the full bonus at long range.",
            new[] {
                Row.Mult("Bonus at full range (peak)", "%", 10, 20, 30),
                Row.Custom("Bonus half way, at 32.5 m", "%", true, (r, a) => r * 10.0 * a.M / 2.0),
                Row.Fixed("No bonus at or below", "m", 15),
                Row.Fixed("Full bonus at or beyond", "m", 50),
            },
            new[] {
                "The bonus rises in a straight line between 15 m and 50 m. The in-game text says only 'up to +10% per rank at long range'.",
                "Missile hits against monsters only. A Long Draw gear mod adds to the peak and is not multiplied by the skill. The skill's gain has no cap.",
            }),

        new GuideAbility("Double Volley", GuideClass.Archer, 3, 3, new[] { 1, 1, 1 }, "Run",
            "Each missile volley has a chance to fire a free second volley at the same targets, with no ammo and no stamina.",
            new[] {
                Row.Mult("Chance of a free second volley", "%", 10, 20, 30),
            },
            new[] {
                "Unlike most proc chances, the skill's gain here is NOT capped at +20 points, so the chance can run past the usual limit.",
                "The second volley is a full volley, with Multishot arrows too. A Double Volley gear mod adds points on top.",
            }),
    };

    private static IEnumerable<GuideAbility> Rogue() => new GuideAbility[]
    {
        new GuideAbility("Poison Weapon", GuideClass.Rogue, 1, 3, new[] { 1, 1, 1 }, "Alchemy",
            "Every weapon hit on a monster adds a separate tick of flat poison damage a moment after the strike.",
            new[] {
                Row.Mult("Flat poison damage per hit", "", 12, 24, 36),
            },
            new[] {
                "The tick is multiplied by the strike's own multiplier (damage and crit ratings, resistance, crit damage, Killer Instinct). Extra Multishot arrows and Riposte counters carry less.",
                "Acid Proc, if you own it, multiplies this figure by up to +75% (plus its skill rider), and each acid tick is this flat figure too.",
                "A Venom gear mod adds to the flat amount before the strike multiplier. Monsters only; the skill's gain has no cap.",
            }),

        new GuideAbility("Opportunist", GuideClass.Rogue, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Sneak Attack",
            "You and your fellowship deal extra damage to a target carrying a debuff or crowd-control effect that one of you applied.",
            new[] {
                Row.Mult("Extra damage against a debuffed target", "%", 2, 4, 6, 8, 10),
            },
            new[] {
                "Counts Weakened Blood, a taunt, Pocket Sand blindness, Hunter's Mark, Imperil and any elemental Vulnerability.",
                "The debuff can be yours or a fellowship member's. Monsters only; no cap on the skill's gain.",
            }),

        new GuideAbility("Parry", GuideClass.Rogue, 2, 3, new[] { 1, 1, 1 }, "Deception",
            "A chance to fully negate an incoming melee hit. A parry skips the evade roll and sets up Riposte and Pocket Sand.",
            new[] {
                Row.Mult("Chance to negate a melee hit (before pooling)", "%", 8, 16, 24),
                Row.Fixed("Cap on Parry + Shield Block together", "%", 50),
            },
            new[] {
                "Melee only, and only against monsters. A parry does not trigger Thorns.",
                "Pooled with Shield Block: if the two together pass 50%, both are scaled down in proportion until they total 50%.",
                "The skill's gain on Parry has no cap of its own; the pooled 50% is the only ceiling.",
            }),

        new GuideAbility("Riposte", GuideClass.Rogue, 2, 3, new[] { 1, 1, 1 }, null,
            "After you parry a melee attack you counter with a free strike of your melee weapon a moment later.",
            new[] {
                Row.Fixed("Counter damage (of a normal weapon hit)", "%", 40, 70, 100),
            },
            new[] {
                "Only a parry triggers it, not a block or an evade, so it is useless without Parry. Monsters only.",
                "The counter is a real hit: Poison Weapon and Acid Proc apply (Poison Weapon at a reduced amount). It does not change your current target.",
                "No affinity skill: the numbers are the same at any skill.",
            }),

        new GuideAbility("Acid Proc", GuideClass.Rogue, 2, 3, new[] { 2, 2, 2 }, "Alchemy",
            "Weapon hits can start an acid damage-over-time, and every rank raises all of your poison damage. Needs Poison Weapon.",
            new[] {
                Row.Fixed("Chance per hit to start the acid DoT (any rank)", "%", 30),
                Row.Fixed("Acid ticks (one every 4 s)", "", 3),
                Row.Fixed("Each tick (of your Poison Weapon flat damage)", "%", 100),
                Row.AddCap("Bonus to ALL your poison damage", "%", 20, 25, 50, 75),
            },
            new[] {
                "Rank does not change the 30% proc chance; it raises the poison bonus. A new proc refreshes the DoT to three full ticks, no stacking.",
                "The skill can add at most 20 points to the poison bonus (rank 3 hits that around Alchemy 297 Trained or 191 Specialized). The in-game text does not say so.",
                "The bonus applies to Poison Weapon hits and to the acid ticks. An Acid Proc gear mod adds to the proc chance.",
            }),

        new GuideAbility("Attack Speed", GuideClass.Rogue, 3, 3, new[] { 2, 2, 2 }, "Lockpick",
            "A permanent boost to your attack speed with any weapon.",
            new[] {
                Row.Mult("Attack speed bonus", "%", 6, 12, 18),
            },
            new[] {
                "Combines multiplicatively with Frenzy, and the combined animation speed is clipped at 4.5.",
                "The skill's gain has no cap. An Attack Speed gear mod adds on top and is not multiplied by the skill.",
            }),

        new GuideAbility("Killer Instinct", GuideClass.Rogue, 3, 3, new[] { 2, 2, 2 }, "Sneak Attack",
            "Critical hits, and landed Sneak Attacks, build Openings. Each Opening makes your critical hits hit harder and crit more often.",
            new[] {
                Row.Mult("Crit damage per Opening", "%", 4, 7, 10),
                Row.Mult("Crit damage at 3 Openings", "%", 12, 21, 30),
                Row.Fixed("Crit chance per Opening (not scaled)", "%", 2),
                Row.Fixed("Most Openings held", "", 3),
                Row.Fixed("Openings last (one shared timer)", "s", 8),
            },
            new[] {
                "The skill multiplies the crit damage only; the +2% crit chance per Opening is the same at every rank and skill.",
                "A crit uses the Openings you held BEFORE that hit, then adds one. Any new Opening refreshes the whole pool's 8 s.",
                "Monsters only; no cap on the skill's gain.",
            }),

        new GuideAbility("Pocket Sand", GuideClass.Rogue, 3, 3, new[] { 1, 1, 1 }, "Deception",
            "When you avoid a monster's attack, you may fling sand in its eyes, lowering all of its attack skills for a while.",
            new[] {
                Row.AddCap("Chance when you avoid an attack", "%", 20, 15, 30, 45),
                Row.Fixed("All of its attack skills drop by", "", 40),
                Row.Fixed("Blind lasts", "s", 20),
            },
            new[] {
                "Triggers on an evade, a parry, a block or a resisted spell. Monsters only. A re-proc refreshes the timer and does not stack.",
                "The skill can add at most 20 points to the chance, so rank 3 tops out at 65% (reached at about Deception 317 Specialized).",
                "A blinded monster counts as attacked from behind for Sneak Attack, and Opportunist counts the blind as a debuff.",
            }),
    };
}
