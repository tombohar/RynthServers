// AbilityGuide.ArchmageVoid.cs - the Archmage and Void / Summon class abilities for the Ability Guide (2026-12-06): the
// DreamWeave server's default tunables (ClassAbilities/Abilities/*.cs and PropertyManager's class_ability_* keys,
// snapshot of 2026-11-02), by rank, with the affinity skill's effect worked out by the model in AbilityGuideModel.cs.
using System;
using System.Collections.Generic;

namespace RynthCore.Plugin.RynthDreamWeave;

internal static partial class AbilityGuide
{
    private static IEnumerable<GuideAbility> Archmage() => new GuideAbility[]
    {
        new GuideAbility("Spell AOE", GuideClass.Archmage, 1, 3, new[] { 1, 1, 1 }, "Mana Conversion",
            "When one of your arc spells damages a monster, the same spell splashes onto every other hostile monster near the target, for a share of the spell's damage. Arc casts cost extra mana.",
            new[] {
                Row.Capped("Splash damage (of the spell's damage)", "%", 75, 15, 30, 50),
                Row.Fixed("Splash radius around the target", "m", 5),
                Row.Fixed("Extra mana on a qualifying arc cast", "%", 100),
            },
            new[] {
                "No limit on how many monsters the splash reaches. It never hits players or combat pets, and a splash cannot splash again.",
                "The skill raises the splash share, but the total is capped at 75% of the spell's damage.",
                "The mana surcharge is the same at every rank, so rank 1 pays the full +100% for the smallest splash. It adds to Overchannel's surcharge.",
            }),

        new GuideAbility("Elemental Inversion", GuideClass.Archmage, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Arcane Lore",
            "Each elemental hit on a monster has a chance to treat the monster as if it had its weakest innate resistance, instead of the resistance to that hit's own type.",
            new[] {
                Row.Capped("Chance per elemental hit", "%", 100, 2, 4, 6, 8, 10),
            },
            new[] {
                "Counts war-magic spells and weapon hits of fire, cold, acid, lightning, pierce, slash and bludgeon. Nether, life, Drain and DoT ticks never roll.",
                "The hit keeps its own damage type, rends and vulnerabilities; only the innate resistance changes, so a proc can never lower damage.",
                "A monster immune to that type stays immune (no roll). Monsters only.",
            }),

        new GuideAbility("Overchannel", GuideClass.Archmage, 2, 3, new[] { 1, 1, 1 }, "Arcane Lore",
            "Your damaging projectile spells (war and void bolts, arcs and streaks) hit harder, and cost more mana to cast.",
            new[] {
                Row.Mult("Extra spell damage", "%", 9.5, 19, 28.5),
                Row.Fixed("Extra mana on a qualifying cast", "%", 100),
            },
            new[] {
                "Applies to Spell AOE splashes and Echo Cast recasts too. On an arc cast the surcharge stacks with Spell AOE's, for +200% mana.",
                "Not applied to life projectiles (Hecatomb, Raven Fury), Harm, buffs, debuffs or Drain, and those are not surcharged either.",
                "The damage bonus is monsters only. The in-game text says any damaging spell of any school; the code is narrower than that.",
            }),

        new GuideAbility("Arcane Hollow", GuideClass.Archmage, 2, 3, new[] { 1, 1, 1 }, "Magic Item Tinkering",
            "Your war-magic damage ignores part of the monster's innate resistance to that damage type.",
            new[] {
                Row.Capped("Innate resistance ignored", "%", 100, 10, 20, 30),
            },
            new[] {
                "Covers fire, cold, acid, lightning, pierce, slash and bludgeon war magic. Nether, life, Drain, DoT ticks and weapon hits are excluded.",
                "No effect on a monster that is already weak to the type or immune to it. Enchantment resistance is untouched.",
                "If Elemental Inversion procs on the same hit, the swap happens first and the ignore applies to the swapped value. Monsters only.",
            }),

        new GuideAbility("Mana Barrier", GuideClass.Archmage, 3, 3, new[] { 1, 1, 1 }, "Magic Defense",
            "A share of every hit you take is paid from your mana instead of your health, one mana for each point of health saved.",
            new[] {
                Row.Capped("Share of each hit paid from mana", "%", 30, 6, 12, 18),
                Row.Fixed("Mana kept in reserve (never spent below this)", "", 50),
                Row.Fixed("Mana spent per point of health saved", "", 1),
            },
            new[] {
                "Covers melee, missiles, hotspots, war, void and life bolts, Harm, Drain and DoT ticks. It does not cover hazard-library hits.",
                "Direct hits are absorbed only when a monster lands them (not players, not yourself). If mana runs short, only part of the share is paid.",
                "The skill raises the share, but the total is capped at 30%.",
            }),

        new GuideAbility("Echo Cast", GuideClass.Archmage, 3, 3, new[] { 1, 1, 1 }, "Magic Item Tinkering",
            "Each damaging spell projectile that lands has a chance to be cast again at the same target for free: no mana and no wind-up.",
            new[] {
                Row.Mult("Chance of a free recast", "%", 8, 16, 24),
            },
            new[] {
                "Any school's damaging projectile qualifies. The echo is a full second cast with its own resist and crit rolls.",
                "An echo never echoes, and Spell AOE splashes cannot echo. Spell AOE can splash off an echo. Nothing is echoed at a dead target.",
                "It also fires off Spellsword procs. The skill raises the chance with no cap.",
            }),

        new GuideAbility("Elemental Proficiency", GuideClass.Archmage, 3, 3, new[] { 1, 1, 1 }, "War Magic",
            "Every damaging spell you land on a monster applies an effect chosen by the spell's damage type, with no roll. Fire, lightning, acid and pierce are strengthened by War Magic, to at most x1.25.",
            new[] {
                Row.MultMax("Fire: extra spell damage", "%", 1.25, 10, 20, 30),
                Row.MultMax("Lightning: extra damage the target takes from all sources", "%", 1.25, 10, 20, 30),
                Row.Fixed("Frost: target's movement slowed", "%", 20, 40, 60),
                Row.MultMax("Acid: burn, total of the hit's damage over 6 s", "%", 1.25, 20, 40, 60),
                Row.MultMax("Pierce: resistance ignored, or extra damage if that is more", "%", 1.25, 10, 20, 30),
                Row.Fixed("Slash: added spell crit chance (points)", "%", 5, 10, 15),
                Row.Fixed("Bludgeon: target stunned", "s", 2, 3, 4),
            },
            new[] {
                "The skill's multiplier on Fire, Lightning, Acid and Pierce stops at x1.25 (reached near War Magic 278 Trained or 179 Specialized). Frost, Slash and Bludgeon are never scaled.",
                "Lightning and Frost last 10 s and are refreshed by a new hit. Acid burns in 3 ticks, one every 2 s. After a stun ends the target is immune to another for 8 s.",
                "Pierce does one thing per hit, whichever gives more: ignore the resistance (it stacks with Arcane Hollow) or add the damage. Immune targets get neither.",
                "Nether and life spells do nothing. Monsters only (never players or pets). Spell AOE, Cascade and Echo children apply it too.",
            }),

        new GuideAbility("Volatile Wall", GuideClass.Archmage, 3, 3, new[] { 1, 1, 1 }, "War Magic",
            "Within one wall spell, each projectile that lands after the first hits harder than the one before. The ramp resets with every new cast.",
            new[] {
                Row.Mult("Extra damage per earlier projectile that landed", "%", 3, 6, 10),
                Row.Custom("Damage of the 3rd projectile that lands (of normal)", "x", true,
                    (r, a) => 1.0 + 2.0 * new[] { 3.0, 6.0, 10.0 }[Math.Clamp(r, 1, 3) - 1] / 100.0 * a.M),
            },
            new[] {
                "The steps add up and never compound. A resisted projectile neither counts nor is boosted.",
                "Only the wall's own projectiles count: Spell AOE splashes and Cascade re-fires neither ramp nor advance the count. An Echo Cast recast starts its own count.",
                "No cap. Monsters only.",
            }),
    };

    private static IEnumerable<GuideAbility> VoidSummon() => new GuideAbility[]
    {
        new GuideAbility("Mana Rush", GuideClass.VoidSummon, 1, 3, new[] { 1, 1, 1 }, "Loyalty",
            "Every spell you cast, of any school, builds a stack that speeds up your following casts. Stacks fade if you stop casting.",
            new[] {
                Row.Mult("Cast speed per stack", "%", 5, 10, 15),
                Row.Mult("Cap on the total cast speed bonus", "%", 50, 50, 50),
                Row.Custom("Peak at 5 stacks (after the cap)", "%", true,
                    (r, a) => Math.Min(5.0 * 5.0 * r * a.M, 50.0 * a.M)),
                Row.Fixed("Most stacks", "", 5),
                Row.Fixed("Stacks reset after no casting for", "s", 20),
            },
            new[] {
                "A cast uses the stacks built before it, so the first cast gets nothing.",
                "Loyalty raises both the per-stack bonus and the cap. Without it, rank 3 is held at +50% (reached on the 4th stack); rank 2 just reaches 50% at 5 stacks; rank 1 peaks at 25%.",
                "Monsters only: a harmful spell at another player neither benefits nor builds stacks.",
            }),

        new GuideAbility("Umbral Siphon", GuideClass.VoidSummon, 1, 5, new[] { 1, 1, 1, 1, 1 }, "Loyalty",
            "Every hit one of your combat pets lands heals that pet for a share of the damage it dealt.",
            new[] {
                Row.Mult("Pet healed (of the damage it deals)", "%", 2, 4, 6, 8, 10),
            },
            new[] {
                "Heals the pet, never you. Works on melee, missile, spell, Boost/Harm and Transfer/Drain hits by the pet.",
                "Monsters only. No cap.",
            }),

        new GuideAbility("Void Damage", GuideClass.VoidSummon, 2, 3, new[] { 1, 1, 1 }, "Void Magic",
            "Your void spell projectiles deal extra damage.",
            new[] {
                Row.Mult("Extra void spell damage", "%", 8, 16, 24),
            },
            new[] {
                "Void damage-over-time ticks are not affected; that is Withering.",
                "No cap on the skill's bonus.",
            }),

        new GuideAbility("Empowered Summons", GuideClass.VoidSummon, 2, 3, new[] { 2, 2, 2 }, "Leadership",
            "Your combat pets are summoned stronger, with a leech that heals them, and last longer. Leadership strengthens the pet; Loyalty (not Leadership) stretches how long it lasts.",
            new[] {
                Row.Mult("Pet stats (health, armor, ratings, resists, skills)", "%", 8.33, 16.66, 24.99),
                Row.Mult("Pet leech (of the damage it lands, heals the pet)", "%", 3, 6, 9),
                Row.Custom("Pet lifespan bonus (+1% per 10 Loyalty, per 7.5 if Specialized)", "%", true,
                    (r, a) => a.Skill <= 0 ? 0.0 : Math.Min(100.0, a.Skill / (a.Specialized ? 7.5 : 10.0)), "Loyalty"),
                Row.Custom("Pet lifespan (a 43 s base)", "s", true,
                    (r, a) => 43.0 * (1.0 + (a.Skill <= 0 ? 0.0 : Math.Min(100.0, a.Skill / (a.Specialized ? 7.5 : 10.0)) / 100.0)), "Loyalty"),
            },
            new[] {
                "Set once when the pet is summoned (the leech is read live on each hit). A pet keeps the numbers it was summoned with.",
                "The lifespan bonus is the same at every rank: rank only unlocks it. It caps at +100%, which takes Loyalty 1000 Trained or 750 Specialized.",
                "Leadership multiplies the stats and the leech with no cap. The in-game text does not mention the armor, resists or leech.",
            }),

        new GuideAbility("Nether Bloom", GuideClass.VoidSummon, 2, 3, new[] { 1, 1, 1 }, null,
            "When you kill a monster that carries one of your void damage-over-time spells, the strongest one spreads to the nearest other monsters.",
            new[] {
                Row.Fixed("Other enemies the DoT spreads to", "", 1, 2, 3),
                Row.Fixed("Spread radius around where the victim fell", "m", 10),
                Row.Fixed("Remaining DoT duration each copy keeps", "%", 100),
            },
            new[] {
                "Each copy keeps the source's per-tick damage. A copy cannot bloom again.",
                "Needs the killing blow to be yours, on a non-player, non-pet creature that has a live void DoT of yours on it.",
                "No skill scaling: the power knob is the number of enemies it reaches.",
            }),

        new GuideAbility("Withering", GuideClass.VoidSummon, 3, 3, new[] { 1, 1, 1 }, "Leadership",
            "Your void damage-over-time spells tick harder.",
            new[] {
                Row.Mult("Extra damage per void DoT tick", "%", 9.5, 19, 28.5),
            },
            new[] {
                "Only void DoTs you cast (Corruption, Corrosion and the like). Direct void bolts are not affected; that is Void Damage.",
                "No cap on the skill's bonus.",
            }),

        new GuideAbility("Soul Jump", GuideClass.VoidSummon, 3, 3, new[] { 2, 2, 2 }, "Jump",
            "When a monster's blow would kill you and a combat pet is alive, the pet dies in your place and you are left at a share of your maximum health. It can fire only once per cooldown.",
            new[] {
                Row.Capped("Health you are left with (of maximum)", "%", 100, 10, 10, 10),
                Row.Fixed("Cooldown between saves", "s", 360, 240, 120),
            },
            new[] {
                "Rank buys a shorter cooldown (6, 4 and 2 minutes), not a bigger restore. Jump raises the restore only; it never shortens the cooldown.",
                "With no live pet there is no save. If your health is already above the restore line, the hit is simply reduced to leave you there.",
                "Costs 2 points per rank (6 in all).",
            }),

        new GuideAbility("Soul Tether", GuideClass.VoidSummon, 3, 3, new[] { 1, 1, 1 }, "Loyalty",
            "Your combat pets take less damage, and when a pet dies you can re-summon without waiting for the summoning device's cooldown.",
            new[] {
                Row.Capped("Damage your combat pets take is cut by", "%", 50, 10.5, 19, 27.5),
            },
            new[] {
                "Read live on every hit to the pet. The skill multiplies the rank value, and the total is capped at 50% (rank 3 reaches it near Loyalty 584 Specialized).",
                "The re-summon skips the device's use cooldown only when the previous pet died.",
            }),

        new GuideAbility("Summon 2x", GuideClass.VoidSummon, 3, 1, new[] { 3 }, null,
            "One use of a summoning essence summons two combat pets instead of one, for one charge and one cooldown.",
            new[] {
                Row.Fixed("Combat pets per essence use", "", 2),
            },
            new[] {
                "Only when the first summon is a combat pet (a passive pet gives no second). The cap is two pets, never three.",
                "If the second summon fails you keep the first for the one charge. No skill scaling and no other numbers.",
                "Costs 3 points for its single rank.",
            }),
    };
}
