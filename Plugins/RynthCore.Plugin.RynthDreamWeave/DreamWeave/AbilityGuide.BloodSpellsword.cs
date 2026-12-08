// AbilityGuide.BloodSpellsword.cs - the Ability Guide's Blood Mage and Spellsword abilities (2026-12-06): the numbers are
// the DreamWeave server's DEFAULT tunables (ClassAbilities/Abilities/*.cs and PropertyManager's class_ability_* keys,
// snapshot of 2026-11-02), as written up in Docs\DreamWeave-Class-Abilities.md. See AbilityGuideModel.cs for the model.
using System;
using System.Collections.Generic;

namespace RynthCore.Plugin.RynthDreamWeave;

internal static partial class AbilityGuide
{
    /// <summary>The value for a 1-based rank from a short list (the last repeats).</summary>
    private static double BloodSpellswordPick(int rank, params double[] byRank) => byRank[Math.Clamp(rank, 1, byRank.Length) - 1];

    private static IEnumerable<GuideAbility> BloodMage() => new GuideAbility[]
    {
        new GuideAbility("Hemomancy", GuideClass.BloodMage, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Healing",
            "Being healed arms a short damage buff. While it is up, your weapon hits, spell projectiles, Harm and damage-over-time ticks all hit harder.",
            new[] {
                Row.Mult("Extra damage while armed", "%", 2, 4, 6, 8, 10),
                Row.Fixed("A single heal of at least this (of max health) arms it", "%", 5),
                Row.Fixed("Buff lasts", "s", 8),
            },
            new[] {
                "Only the heal that is actually applied counts, so overheal arms nothing. Leech heals (Drain, Transfusion, Bloodlust) add up within 2 s.",
                "Re-arming refreshes the 8 s; it never stacks. Drain's own damage is not boosted.",
                "Monsters only. The skill multiplies the damage bonus, live on every hit.",
            }),

        new GuideAbility("Sanguine Reserve", GuideClass.BloodMage, 1, 3, new[] { 1, 1, 1 }, "Creature Enchantment",
            "Each harmful Life Magic spell you land on a monster adds a Blood Charge. Every charge you hold raises your Life Magic damage, up to a cap that grows with rank.",
            new[] {
                Row.Mult("Life Magic damage per charge", "%", 7, 7, 7),
                Row.Fixed("Charges you can hold", "", 3, 4, 5),
                Row.Custom("Life Magic damage with a full pool", "%", true, (r, a) => BloodSpellswordPick(r, 3, 4, 5) * 7.0 * a.M),
                Row.Fixed("Charges reset after this long without a new one", "s", 15),
            },
            new[] {
                "Monsters only. There is no cap on what the skill adds. Exsanguinate spends the pool.",
                "A landed charging spell refreshes the 15 s even when you are already at the cap.",
                "The in-game text says charges fade with no Life Magic cast; the code expires them 15 s after the last charge was added.",
            }),

        new GuideAbility("Transfusion", GuideClass.BloodMage, 1, 3, new[] { 1, 1, 1 }, "Healing",
            "Drain Health normally wastes whatever your own health cannot take. With this, the surplus heals your fellowship and your own summons nearby.",
            new[] {
                Row.Mult("Share of the Drain surplus delivered", "%", 40, 70, 100),
                Row.Fixed("Range to fellows and summons", "m", 10),
            },
            new[] {
                "No fellowship needed: a solo caster with a hurt summon in range still cascades. Monsters only.",
                "The skill is uncapped, so the share can go past 100% (healing more than was drained).",
                "Drain's own damage is the same at every rank.",
            }),

        new GuideAbility("Weakened Blood", GuideClass.BloodMage, 2, 3, new[] { 1, 1, 1 }, "Creature Enchantment",
            "Your damaging Life Magic spells can mark a monster as vulnerable to life damage and slow its attacks and casts for a while. Anyone's life spells benefit.",
            new[] {
                Row.Fixed("Chance per target per cast to mark it", "%", 25, 35, 50),
                Row.Fixed("Life resistance of the marked target", "x", 2.00, 2.50, 3.10),
                Row.Capped("Monster attack and cast slow", "%", 50, 10, 20, 30),
                Row.Fixed("Mark lasts", "s", 20),
            },
            new[] {
                "Rolls on Harm, every Drain strike and landed health projectiles (Hecatomb, Raven Fury, Bloodstone Bolt). DoT ticks never roll.",
                "The skill scales only the slow, which is floored so the monster is never slower than half speed. Chance and resistance are unscaled.",
                "Drain applies the mark but never benefits from it. The striking spell does not amplify itself.",
                "Resistance 2.00 / 2.50 / 3.10 is Vulnerability V / VI / the Incantation.",
            }),

        new GuideAbility("Crimson Harvest", GuideClass.BloodMage, 2, 3, new[] { 1, 1, 1 }, null,
            "Your Drain spells also strike extra creatures near the target, nearest first. Each extra strike heals you.",
            new[] {
                Row.Fixed("Extra creatures struck", "", 2, 3, 4),
                Row.Fixed("Creatures hit in all", "", 3, 4, 5),
                Row.Fixed("Reach around the first target", "m", 8),
            },
            new[] {
                "Each extra drain rolls its own resist, crit and transfer cap. All the healing comes back to you, uncapped.",
                "At most one Blood Charge per cast; Weakened Blood can apply to each target hit. Monsters only. No affinity skill.",
            }),

        new GuideAbility("Malediction", GuideClass.BloodMage, 2, 3, new[] { 2, 2, 2 }, "Creature Enchantment",
            "Vulnerability and Imperil spells you cast with Life Magic land stronger and last longer, for everyone attacking the target.",
            new[] {
                Row.Mult("Extra intensity of your Vulnerability / Imperil", "%", 10, 20, 30),
                Row.Fixed("Extra duration", "%", 25),
            },
            new[] {
                "Self-cast Vulnerabilities count too. Permanent enchantments keep their duration.",
                "A multiplicative Vulnerability gets the bonus on its debuff part only (Fire Vuln VI 2.5 at +30% becomes 2.95); an additive Imperil gets it on the whole value.",
                "The skill scales the intensity only, not the duration. It does nothing for your own Life damage.",
            }),

        new GuideAbility("Blood Price", GuideClass.BloodMage, 3, 3, new[] { 1, 1, 1 }, "Life Magic",
            "Each damaging cast costs you a slice of your current health and hits harder. Below a health floor the cast is free but gets no bonus.",
            new[] {
                Row.Fixed("Health spent per damaging cast (of current)", "%", 3, 4, 5),
                Row.Mult("Extra spell damage", "%", 10, 20, 30),
                Row.Fixed("Below this health (of max) the cast is free and unboosted", "%", 20),
            },
            new[] {
                "Applies to projectile and life-projectile spells, Harm and similar harmful boosts, any school. Drain is excluded. Monsters only.",
                "Charged once per cast; a fizzle costs nothing and the cost never drops you below 1 HP.",
                "The skill multiplies the damage bonus only, never the cost, and is uncapped.",
            }),

        new GuideAbility("Exsanguinate", GuideClass.BloodMage, 3, 3, new[] { 1, 1, 1 }, "Creature Enchantment",
            "Martyr's Hecatomb or Curse of Raven Fury cast with a full Blood Charge pool spends the whole pool at triple value for one big hit.",
            new[] {
                Row.Custom("Burst damage bonus, full pool of 3 charges (Sanguine Reserve rank 1)", "%", true, (r, a) => 3 * 7.0 * 3.0 * a.M),
                Row.Custom("Burst damage bonus, full pool of 4 charges (Sanguine Reserve rank 2)", "%", true, (r, a) => 4 * 7.0 * 3.0 * a.M),
                Row.Custom("Burst damage bonus, full pool of 5 charges (Sanguine Reserve rank 3)", "%", true, (r, a) => 5 * 7.0 * 3.0 * a.M),
                Row.Fixed("Multiplier on the per-charge value", "x", 3),
                Row.Fixed("Charges you keep after the burst", "", 2, 3, 4),
                Row.Fixed("Resist ignored on a Weakened Blood target (Drain resist)", "%", 25),
            },
            new[] {
                "The pool size is Sanguine Reserve's cap (3/4/5 charges), not this ability's rank. Exsanguinate's rank only sets the charges kept (never more than the cap minus 1).",
                "Skill: no affinity of its own; Creature Enchantment scales the per-charge value inside the triple, uncapped.",
                "Needs a full pool and a Hecatomb or Raven Fury cast (Harm never spends it). No cooldown. The bursting cast gains no charge.",
            }),

        new GuideAbility("Sanguine Ward", GuideClass.BloodMage, 3, 3, new[] { 1, 1, 1 }, "Cooking",
            "Martyr's Hecatomb and Curse of Raven Fury cost you less health, and the health you do lose comes back as a ward that absorbs monster damage.",
            new[] {
                Row.Fixed("Health you lose (of the spell's damage basis)", "%", 75, 55, 35),
                Row.Mult("Ward as a share of the health you lost", "%", 60, 90, 120),
                Row.Custom("Ward in all (of the spell's damage basis)", "%", true, (r, a) => BloodSpellswordPick(r, 75, 55, 35) * BloodSpellswordPick(r, 0.60, 0.90, 1.20) * a.M),
                Row.Fixed("Ward lasts", "s", 15),
                Row.Fixed("Shield level while the ward holds (frontal, monsters)", "", 100),
            },
            new[] {
                "The skill multiplies the ward fraction only, never the health you lose. No cap on it.",
                "A recast refreshes the ward; an unspent ward expires with no refund. It absorbs monsters only, not players.",
                "Sanguine Ward and Runic Ward do not stack their shield level; the larger applies.",
            }),
    };

    private static IEnumerable<GuideAbility> Spellsword() => new GuideAbility[]
    {
        new GuideAbility("Spellblade", GuideClass.Spellsword, 1, 3, new[] { 1, 1, 1 }, "Item Enchantment",
            "A landed light-weapon hit can cast a Streak war spell of the swing's damage type. Rank does not change the chance, only how high a spell level you can throw.",
            new[] {
                Row.AddCap("Chance per landed light-weapon hit", "%", 20, 25, 25, 25),
                Row.Fixed("Highest spell level thrown (Streak)", "", 3, 5, 7),
                Row.Fixed("Proc damage on a full-power swing (a swing's power adds 0.78 x)", "x", 1.78),
            },
            new[] {
                "The skill adds at most 20 points to the chance. Spellsurge and the Spellblade gear mod add on top of that cap.",
                "The in-game text says up to level 8 (the Incantation), but the code stops at level 7.",
                "The level you throw is also limited by your Item Enchantment: level 3 needs 100, 5 needs 200, 7 needs 300.",
                "A Nether weapon casts a Void streak; a full-power swing casts a Bolt instead. Monsters only.",
            }),

        new GuideAbility("Spellweave", GuideClass.Spellsword, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Item Enchantment",
            "Casting a spell arms your next weapon hit, and landing a weapon hit arms your next spell. Each armed charge adds damage once.",
            new[] {
                Row.Mult("Extra damage on the armed hit or cast", "%", 3, 6, 9, 12, 15),
            },
            new[] {
                "Any committed spell, procs included, arms the next weapon hit. A weapon hit on a non-player arms the next spell cast.",
                "One-shot: no ramp and no timer. A cast cannot boost the charge it is about to grant.",
                "The skill multiplies the bonus with no cap. The weapon-hit half is monsters only.",
            }),

        new GuideAbility("Resonance", GuideClass.Spellsword, 1, 3, new[] { 1, 1, 1 }, null,
            "Every hit of magic damage you land builds a stack that raises all your magic damage. The stacks lapse if you stop landing hits.",
            new[] {
                Row.Fixed("Magic damage per stack", "%", 1.2, 2.4, 3.6),
                Row.Fixed("Stacks you can hold", "", 5),
                Row.Fixed("Full ramp (all stacks)", "%", 6, 12, 18),
                Row.Fixed("Stacks lapse after this long without a hit", "s", 6),
            },
            new[] {
                "A hit never boosts itself: the stack is added after that hit's damage is fixed.",
                "No affinity skill, so nothing changes with skill. The Harmonics gear mod adds more per stack.",
            }),

        new GuideAbility("Runeblade", GuideClass.Spellsword, 2, 3, new[] { 1, 1, 1 }, "Magic Item Tinkering",
            "A landed light-weapon hit can cast a Blast war spell of the swing's damage type. Rank does not change the chance, only how high a spell level you can throw.",
            new[] {
                Row.AddCap("Chance per landed light-weapon hit", "%", 20, 22, 22, 22),
                Row.Fixed("Highest spell level thrown (Blast)", "", 3, 5, 7),
                Row.Fixed("Proc damage on a full-power swing (a swing's power adds 0.78 x)", "x", 1.78),
            },
            new[] {
                "The skill adds at most 20 points to the chance. Spellsurge and the Runeblade gear mod add on top of that cap.",
                "The in-game text says up to level 8 (the Incantation), but the code stops at level 7. The Blast ladder starts at level 3.",
                "The level you throw is also limited by your Item Enchantment: level 3 needs 100, 5 needs 200, 7 needs 300.",
                "A full-power swing casts a Wall once your Blast reaches the Wall's level. A Nether weapon casts a Void blast.",
            }),

        new GuideAbility("Runic Ward", GuideClass.Spellsword, 2, 3, new[] { 1, 1, 1 }, "Item Tinkering",
            "Each landed weapon hit builds a ward that absorbs monster damage. It only grows while you keep hitting, and lapses 12 seconds after your last hit.",
            new[] {
                Row.Mult("Ward added per hit (of the hit's damage)", "%", 3, 6, 9),
                Row.Fixed("Ward pool cap (of your max health)", "%", 10, 20, 30),
                Row.Fixed("Lapses after your last weapon hit", "s", 12),
                Row.Fixed("Shield level while it holds (frontal, monsters)", "", 100),
                Row.Custom("Damage dealt to fill the pool (x your max health)", "x", true, (r, a) => BloodSpellswordPick(r, 10, 20, 30) / BloodSpellswordPick(r, 3, 6, 9) / a.M),
            },
            new[] {
                "The skill speeds up how fast the pool fills; it never raises the cap.",
                "Absorbs monster damage only: not other players, not hazards. Every landed hit refreshes the 12 s, even at the cap.",
                "A lapsed ward starts again from zero. Runic Ward and Sanguine Ward do not stack their shield level; the larger applies.",
            }),

        new GuideAbility("Sundermark", GuideClass.Spellsword, 2, 3, new[] { 1, 1, 1 }, "Life Magic",
            "Landed weapon hits (any weapon) and damaging spell projectiles can put the Vulnerability for the damage type they dealt on the monster.",
            new[] {
                Row.AddCap("Chance per landed hit or spell projectile", "%", 20, 7, 13, 19),
            },
            new[] {
                "The skill adds at most 20 points to the chance (gear adds on top). It also sets the Vulnerability level, not your rank.",
                "Level by Life Magic skill: 1 at 1, 2 at 50, 3 at 100, 4 at 150, 5 at 200, 6 at 250, 7 at 300, 8 (the Incantation) at 400.",
                "A hit that dealt Nether applies a random void curse instead (Corruption, Corrosion or Destructive Curse), same level ladder.",
                "Does not feed Spellsurge. Only the strongest of this, Weakened Blood and Elemental Proficiency's rend applies.",
            }),

        new GuideAbility("Spellsurge", GuideClass.Spellsword, 2, 3, new[] { 1, 1, 1 }, null,
            "Each landed war proc (Spellblade, Runeblade, Spellstorm) builds a stack that raises the chance of those procs. The stacks decay when procs stop.",
            new[] {
                Row.Fixed("Proc chance added per stack (percentage points)", "%", 0.67, 1.33, 2.0),
                Row.Fixed("Stacks you can hold", "", 5),
                Row.Fixed("Full ramp (percentage points)", "%", 3.35, 6.65, 10),
                Row.Fixed("Stacks decay after this long without a proc", "s", 10),
            },
            new[] {
                "Added outside the affinity cap of Spellblade and Runeblade, and to Spellstorm. The Surge gear mod adds per stack.",
                "Sundermark procs do not build stacks. No affinity skill. The in-game text rounds the ramp to 3.3 / 6.7 / 10.",
            }),

        new GuideAbility("Volatile Elements", GuideClass.Spellsword, 2, 3, new[] { 1, 1, 1 }, "Item Tinkering",
            "Every landed melee or missile weapon hit is re-typed. Often it becomes the monster's weakest resist; otherwise it is a random one of eight types.",
            new[] {
                Row.AddCap("Chance the hit takes the monster's weakest-resist type", "%", 20, 8, 16, 24),
            },
            new[] {
                "Always on and monsters only. The eight types: slash, pierce, bludgeon, fire, cold, acid, electric, nether.",
                "When the roll fails the type is a uniform pick of all eight, so it can still land on the weakest by luck. Immune types are not skipped.",
                "One roll per hit (each cleave target and Multishot arrow rolls separately). Not spells, PvP or the launcher's elemental bonus.",
                "The new type carries into armor, vulnerabilities, resists, Spellblade, Runeblade, Spellstorm and Sundermark.",
            }),

        new GuideAbility("Spellstorm", GuideClass.Spellsword, 3, 3, new[] { 1, 1, 1 }, null,
            "A landed light-weapon hit can unleash a ring of war projectiles in every direction around you.",
            new[] {
                Row.Fixed("Chance per landed light-weapon hit", "%", 5, 10, 15),
                Row.Fixed("Projectiles in the ring", "", 9),
                Row.Fixed("Proc damage on a full-power swing (a swing's power adds 0.78 x)", "x", 1.78),
            },
            new[] {
                "No affinity: the chance is the same at any skill. A full Spellsurge adds up to 3.3 / 6.7 / 10 points, gear adds more, and there is no cap.",
                "A Nether weapon fires void projectiles. A full-power swing fires the greater Ring II. Monsters only.",
            }),

        new GuideAbility("Cascade", GuideClass.Spellsword, 3, 3, new[] { 1, 1, 1 }, "Item Enchantment",
            "When one of your Spellsword procs lands, it can fire again at the nearest other monster close to the target.",
            new[] {
                Row.AddCap("Chance a landed proc fires again", "%", 20, 5, 10, 15),
                Row.Fixed("Reach from the struck monster", "m", 8),
            },
            new[] {
                "Only your own class procs cascade (Spellblade, Runeblade, Sundermark); ordinary casts never do.",
                "One extra hop only: the second shot cannot cascade again. Never players or pets. The same launcher is used, so rend, slayer and crit carry over.",
                "The skill adds at most 20 points to the chance (gear adds on top).",
            }),

        new GuideAbility("Dispelling Dance", GuideClass.Spellsword, 3, 3, new[] { 1, 1, 1 }, "Item Tinkering",
            "A landed weapon hit or damaging spell projectile can strip one beneficial enchantment from the monster and cleanse one harmful enchantment from you.",
            new[] {
                Row.AddCap("Chance per landed hit or spell projectile", "%", 20, 10, 16, 22),
            },
            new[] {
                "Strips one random beneficial enchantment (all casters' layers of it); item-sourced and pseudo-spell ones are immune. Does no damage.",
                "Each half acts only if it has something to act on. The weapon-hit half is monsters only.",
                "The skill adds at most 20 points to the chance (the DispellingEdge gear mod adds on top).",
            }),
    };
}
