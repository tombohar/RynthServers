// AbilityPointPrices.cs - what DreamWeave charges for a class ability point (2026-11-17), for the Abilities
// page's calculator (AbilitiesPage.cs). Two lanes, each with its own count of points bought and its own price:
//   Luminance  (the reckoning-stone by the Skillmaster in the Drift Network): 1,000,000 for the first point,
//              each next one x1.25 up to the 10th, x1.5 up to the 20th and x1.75 after that, with no cap.
//   Experience (the exchange stone, or /abilities buyxp, from level 275): 200,000,000,000 for the first point,
//              each next one x1.4, with no cap. It spends unassigned experience only (never a level).
// The math is the server's own (ACE-DreamWeave Source/ACE.Server/ClassAbilities/ClassAbilityLumCurve.cs, which both
// lanes use, with the defaults of class_ability_lum_* and class_ability_xp_* in PropertyManager.cs):
//   cost(n) = base * r1^(min(n, bp1) - 1) * r2^(clamp(n - bp1, 0, bp2 - bp1)) * r3^(max(n - bp2, 0))
// with n the 1-indexed point (the lane's 1st, 2nd... point bought). A range is the sum of the unrounded prices,
// rounded once, and a price past long.MaxValue stays there (as the server's CostForRange).
// The server's tunables can change without a new client; "/abilities points" quotes the next point's price in
// each lane, so the page checks the curve against it (Fit) and scales the curve to it when they differ.
// Pure: RynthServerPack.Tests covers it.
using System;

namespace RynthCore.Plugin.RynthDreamWeave;

/// <summary>One lane's price curve (DreamWeave's ClassAbilityLumCurve).</summary>
internal readonly record struct AbilityCurve(double BaseCost, double Ratio1, double Ratio2, double Ratio3, int Breakpoint1, int Breakpoint2)
{
    /// <summary>DreamWeave's luminance lane (class_ability_lum_*: 1M, x1.25 to the 10th, x1.5 to the 20th, x1.75 after).</summary>
    public static readonly AbilityCurve Luminance = new(1_000_000, 1.25, 1.5, 1.75, 10, 20);

    /// <summary>DreamWeave's experience lane (class_ability_xp_*: 200B, x1.4 each; its breakpoints are inert).</summary>
    public static readonly AbilityCurve Experience = new(200_000_000_000, 1.4, 1.4, 1.4, 1, 1);

    /// <summary>The level the experience lane opens at (class_ability_xp_min_level).</summary>
    public const int ExperienceMinLevel = 275;

    /// <summary>The unrounded price of the <paramref name="n"/>th point (1-indexed; 0 below 1).</summary>
    public double Raw(int n)
    {
        if (n < 1) return 0;
        int width = Math.Max(0, Breakpoint2 - Breakpoint1);
        int e1 = Math.Min(n, Breakpoint1) - 1;
        int e2 = Math.Clamp(n - Breakpoint1, 0, width);
        int e3 = Math.Max(n - Breakpoint2, 0);
        return BaseCost * Math.Pow(Ratio1, e1) * Math.Pow(Ratio2, e2) * Math.Pow(Ratio3, e3);
    }

    /// <summary>The price of the <paramref name="n"/>th point, as the server rounds it.</summary>
    public long Cost(int n) => ToLong(Raw(n));

    /// <summary>
    /// The price of <paramref name="count"/> more points when <paramref name="bought"/> have been bought (points
    /// bought+1 .. bought+count): the server's CostForRange, long.MaxValue when it gets there.
    /// </summary>
    public long CostOfRange(int bought, int count)
    {
        if (count < 1) return 0;
        double total = 0;
        for (int i = 1; i <= count; i++)
        {
            total += Raw(bought + i);
            if (total >= long.MaxValue) return long.MaxValue;
        }
        return ToLong(total);
    }

    /// <summary>
    /// How many more points <paramref name="budget"/> buys after <paramref name="bought"/>, bought one at a time
    /// (each price rounded, as the stone charges them), what they cost in all, and how much more the next one
    /// needs (<paramref name="next"/> its price).
    /// </summary>
    public int Affordable(int bought, long budget, out long spent, out long next, out long needMore)
    {
        int count = 0;
        spent = 0;
        next = Cost(bought + 1);
        while (count < MaxPoints && next <= budget - spent && next < long.MaxValue)
        {
            spent += next;
            count++;
            next = Cost(bought + count + 1);
        }
        needMore = next >= long.MaxValue ? long.MaxValue : next - (budget - spent);
        return count;
    }

    /// <summary>The most points the calculator walks over (a price past long.MaxValue stops it well before this).</summary>
    public const int MaxPoints = 10_000;

    /// <summary>
    /// The curve that gives <paramref name="quoted"/> for point <paramref name="bought"/>+1 (the price the server just
    /// quoted for the next one): this one when it already does, else this one with its base scaled to it. Its
    /// later prices are then estimates (a changed ratio can't be seen from one price).
    /// </summary>
    public AbilityCurve Fit(int bought, long quoted, out bool matches)
    {
        long mine = Cost(bought + 1);
        // The server rounds to the nearest whole point price; a price this curve can't reach stays as it is.
        matches = quoted <= 0 || mine == quoted || mine >= long.MaxValue || quoted >= long.MaxValue;
        if (matches) return this;
        double shape = Raw(bought + 1) / BaseCost;
        if (shape <= 0 || double.IsInfinity(shape) || double.IsNaN(shape)) { matches = true; return this; }
        return this with { BaseCost = quoted / shape };
    }

    private static long ToLong(double cost)
    {
        if (double.IsNaN(cost) || cost < 0) return 0;
        if (cost >= long.MaxValue) return long.MaxValue;
        return (long)Math.Round(cost);
    }
}

/// <summary>How the calculator says its numbers (the page and "/rserver abilities").</summary>
internal static class AbilityText
{
    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

    /// <summary>A price or an amount: "2,441,406", with words from a billion up ("392,000,000,000 (392 billion)").</summary>
    public static string Num(long v)
    {
        if (v >= long.MaxValue) return "more than 9.2 quintillion";
        string exact = v.ToString("N0", Inv);
        string words = Words(v);
        return words.Length == 0 ? exact : exact + " (" + words + ")";
    }

    /// <summary>A short form from a billion up ("1.23 trillion"), else "".</summary>
    public static string Words(long v)
    {
        double a = Math.Abs((double)v);
        (double div, string name) = a >= 1e18 ? (1e18, "quintillion") : a >= 1e15 ? (1e15, "quadrillion")
            : a >= 1e12 ? (1e12, "trillion") : a >= 1e9 ? (1e9, "billion") : (0, "");
        if (div == 0) return "";
        double x = v / div;
        string f = Math.Abs(x) >= 100 ? x.ToString("0", Inv) : Math.Abs(x) >= 10 ? x.ToString("0.#", Inv) : x.ToString("0.##", Inv);
        return f + " " + name;
    }

    /// <summary>
    /// How the price grows from point <paramref name="n"/> on: "each point costs x1.5 the last up to the 20th, then
    /// x1.75", or "each point costs x1.4 the last, with no end".
    /// </summary>
    public static string Stage(AbilityCurve c, int n)
    {
        string R(double r) => "x" + r.ToString("0.###", Inv);
        if (c.Ratio1 == c.Ratio2 && c.Ratio2 == c.Ratio3) return $"each point costs {R(c.Ratio1)} the last, with no end";
        if (n <= c.Breakpoint1)
            return $"each point costs {R(c.Ratio1)} the last up to the {Ordinal(c.Breakpoint1)}, then {R(c.Ratio2)} up to the "
                   + $"{Ordinal(c.Breakpoint2)}, then {R(c.Ratio3)}";
        if (n <= c.Breakpoint2)
            return $"each point costs {R(c.Ratio2)} the last up to the {Ordinal(c.Breakpoint2)}, then {R(c.Ratio3)}";
        return $"each point costs {R(c.Ratio3)} the last, with no end";
    }

    /// <summary>1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st...</summary>
    public static string Ordinal(int n)
    {
        int h = n % 100;
        string s = h is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return n.ToString("N0", Inv) + s;
    }

    /// <summary>
    /// One lane in a sentence: where it stands, the next point's price, and what <paramref name="budget"/> buys
    /// ("Luminance: 5 bought; the 6th costs 3,051,758; your 8,904,758 banked buys 2 more (6,866,455), the 8th
    /// needs 2,730,069 more").
    /// </summary>
    public static string Lane(string title, AbilityCurve curve, int bought, long? budget, string budgetWord)
    {
        long next = curve.Cost(bought + 1);
        string s = $"{title}: {bought.ToString("N0", Inv)} bought; the {Ordinal(bought + 1)} costs {Num(next)}";
        if (budget is not long have) return s;
        int k = curve.Affordable(bought, have, out long spent, out _, out long need);
        if (k == 0) return s + $"; your {Num(have)} {budgetWord} is {Num(need)} short of it";
        return s + $"; your {Num(have)} {budgetWord} buys {k.ToString("N0", Inv)} more ({Num(spent)}), "
                 + $"the {Ordinal(bought + k + 1)} needs {Num(need)} more";
    }

    /// <summary>
    /// <paramref name="count"/> more points in one lane: "Luminance: points 6 to 10 cost 25,045,872 in all (3,051,758,
    /// 3,814,697, ...)", at most ten prices listed.
    /// </summary>
    public static string Range(string title, AbilityCurve curve, int bought, int count)
    {
        count = Math.Clamp(count, 1, AbilityCurve.MaxPoints);
        long total = curve.CostOfRange(bought, count);
        if (count == 1) return $"{title}: the {Ordinal(bought + 1)} point costs {Num(total)}";
        string s = $"{title}: points {(bought + 1).ToString("N0", Inv)} to {(bought + count).ToString("N0", Inv)} cost {Num(total)} in all";
        var each = new System.Collections.Generic.List<string>();
        for (int i = 1; i <= Math.Min(count, 10); i++) each.Add(curve.Cost(bought + i).ToString("N0", Inv));
        return s + " (" + string.Join(", ", each) + (count > 10 ? ", ..." : "") + ")";
    }
}

/// <summary>
/// How fast a number grows this login (the banked luminance, the total experience), for "the next point in about
/// N h". Readings come as they come; a purchase's price is added back (Spent), so buying a point doesn't read as
/// a loss. A drop nothing explains (luminance spent on something else) starts the count again from there.
/// </summary>
internal sealed class EarnRate
{
    private bool _has;
    private long _firstMs, _lastMs, _first, _last, _spent;

    public void Clear()
    {
        _has = false;
        _spent = 0;
    }

    /// <summary>A reading of the number at <paramref name="nowMs"/> (Environment.TickCount64).</summary>
    public void Add(long nowMs, long value)
    {
        long counted = value + _spent;
        if (!_has || counted < _last)
        {
            _has = true;
            _spent = 0;
            _firstMs = _lastMs = nowMs;
            _first = _last = value;
            return;
        }
        _lastMs = nowMs;
        _last = counted;
    }

    /// <summary>Some of the number went on a point (it comes back into the count).</summary>
    public void Spent(long amount)
    {
        if (_has && amount > 0) _spent += amount;
    }

    /// <summary>Per hour, once the readings span <paramref name="minSpanMs"/>; else null.</summary>
    public double? PerHour(long minSpanMs)
    {
        if (!_has || _lastMs - _firstMs < Math.Max(1, minSpanMs)) return null;
        return (_last - _first) / ((_lastMs - _firstMs) / 3_600_000.0);
    }

    /// <summary>How long <paramref name="need"/> more takes at <paramref name="perHour"/>: "about 25 min", "about 3.5 h",
    /// "about 6 days"; "" when it never comes at that rate.</summary>
    public static string Time(long need, double perHour)
    {
        if (need <= 0) return "now";
        if (perHour <= 0 || double.IsNaN(perHour)) return "";
        double h = need / perHour;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (h < 1) return $"about {Math.Max(1, Math.Round(h * 60)).ToString("0", inv)} min";
        if (h < 10) return $"about {h.ToString("0.#", inv)} h";
        if (h < 72) return $"about {Math.Round(h).ToString("0", inv)} h";
        double d = h / 24;
        return d < 1000 ? $"about {Math.Round(d).ToString("0", inv)} days" : "more than 1,000 days";
    }
}
