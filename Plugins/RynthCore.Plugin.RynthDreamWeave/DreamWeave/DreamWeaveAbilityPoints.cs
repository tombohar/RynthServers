// DreamWeaveAbilityPoints.cs - your class ability points on DreamWeave (2026-11-17), for the Abilities page
// (AbilitiesPage.cs): how many you have, how many you have bought in each lane (where each lane's price curve stands,
// AbilityPointPrices.cs), what you are earning, and the purchases made from the page. The client is never sent the
// counts; "/abilities points" (ACE-DreamWeave Source/ACE.Server/Command/Handlers/ClassAbilityCommands.cs,
// HandlePoints) answers with Broadcast lines:
//     Points: 12 available, 30 lifetime earned.
//     Luminance purchases: 5 bought so far; the next point costs 3,051,758 Luminance. Exchange it at the ...
//     Experience purchases: 2 bought so far; the next point costs 392,000,000,000 experience and you have
//         1,234 unassigned. Prices rise with each point and there is no cap.
//   or Experience purchases: unlocked at level 275 (you are 200).
//   or (the feature off) Class abilities are not currently enabled on this server.
// RynthDreamWeave sends it when the Abilities page is first opened in a login (and on Read now), at a quiet moment
// (none of its other commands within GapMs), and keeps that reply out of chat. One the player types shows as usual
// and is read the same way. The "Points:" line also ends other /abilities replies, and every grant says
//     You gain 1 class ability point from spending 3,051,758 Luminance. Available: 13. Use /abilities to spend them.
// so a purchase moves its lane's count on at once (and a read follows to confirm the next price).
//
// Buying (2026-11-17: a button raises a lane where a command can buy it):
//   experience  "/abilities buyxp N" is a player command (no server prompt: the page asks first). Its refusals:
//                   Buying 1 point costs X experience; you have Y unassigned.
//                   You must be level 275 to exchange experience for class ability points. You are level 200.
//   luminance   only at the Reckoning-Stone of Radiance (the Drift Network): "/abilities buy" is developer-only.
//               Using the stone says "<stone>: this weighs your Luminance ..." and then either AC's Yes/No prompt with
//               the price (nothing is spent until the player says Yes) or
//                   Your next point would cost X Luminance; you have Y (A available + B banked).
//               A Yes the server can't honour answers "Buying 1 point costs X Luminance; you have Y (...)".
// Those answers, and the grant, are said on the page (BuyMessage); none is hidden.
//
// Every regex is anchored at the start of the line (after an optional chat timestamp), so a pasted copy in a tell
// or a channel can't set anything; player-authored chat is never read.
// Threads: everything here runs under Gate (pump; the page draws holding it), except NoteChatBar, which the chat
// bar calls on AC's thread (interlocked fields only). Pure: RynthServerPack.Tests covers it.
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using RynthCore.Plugin.ServerPack;
using RynthCore.Plugin.Shared;

namespace RynthCore.Plugin.RynthDreamWeave;

internal sealed class DreamWeaveAbilityPoints
{
    public const string Command = "/abilities points";
    /// <summary>None of RynthDreamWeave's other server commands this close before the read (as the offline bonus read).</summary>
    public const long GapMs = DreamWeaveXpBonus.GapMs;
    /// <summary>An experience purchase's answer comes within this.</summary>
    public const long BuyWindowMs = 6_000;
    /// <summary>A stone's use: the walk there and AC's Yes/No take longer.</summary>
    public const long StoneWindowMs = 45_000;
    /// <summary>The luminance stone's name (DreamWeave's Drift Network).</summary>
    public const string LumStoneName = "Reckoning-Stone of Radiance";

    private const string Ts = @"^\s*(?:\[[^\]]*\][\s:]*)?";
    private const string N = @"([\d,]+)";
    private static readonly Regex PointsLine = new(Ts + @"Points:\s*" + N + @" available,\s*" + N + @" lifetime earned\.\s*$");
    // Learning or unlearning an ability ends its line with the same summary.
    private static readonly Regex LearnLine = new(Ts + @"You have (?:learned|unlearned) .*\bPoints:\s*" + N + @" available,\s*" + N + @" lifetime earned\.\s*$");
    private static readonly Regex LumLine = new(Ts + @"Luminance purchases:\s*" + N + @" bought so far; the next point costs " + N + @" Luminance\.");
    private static readonly Regex XpLine = new(Ts + @"Experience purchases:\s*" + N + @" bought so far; the next point costs " + N
                                               + @" experience and you have " + N + @" unassigned\.");
    private static readonly Regex XpLockedLine = new(Ts + @"Experience purchases:\s*unlocked at level " + N + @" \(you are " + N + @"\)\.");
    private static readonly Regex OffLine = new(Ts + @"Class abilities are not currently enabled on this server\.\s*$");
    private static readonly Regex GainLine = new(Ts + @"You gain " + N + @" class ability points? from (.+?)\. Available: " + N + @"\.");
    private static readonly Regex SpentLum = new(@"^spending ([\d,]+) Luminance$", RegexOptions.IgnoreCase);
    private static readonly Regex SpentXp = new(@"^spending ([\d,]+) experience$", RegexOptions.IgnoreCase);
    private static readonly Regex XpShortLine = new(Ts + @"(?:Buying " + N + @" points? costs|Your next point would cost) " + N
                                                    + @" experience; you have " + N + @" unassigned\.\s*$");
    private static readonly Regex XpLevelLine = new(Ts + @"You must be level " + N + @" to exchange experience for class ability points\. You are level " + N + @"\.\s*$");
    private static readonly Regex LumShortLine = new(Ts + @"(?:Buying " + N + @" points? costs|Your next point would cost) " + N
                                                     + @" Luminance; you have " + N + @"(?: \(" + N + @" available \+ " + N + @" banked\))?\.\s*$");

    /// <summary>Held for everything below (pump and render thread).</summary>
    public readonly object Gate = new();

    // ── The reading (null before one this login) ─────────────────────────

    public int? Available { get; private set; }
    public int? Earned { get; private set; }
    /// <summary>Points bought with luminance: where the luminance curve stands.</summary>
    public int? LumBought { get; private set; }
    /// <summary>The server's price for the next luminance point (null when a purchase since made it stale).</summary>
    public long? LumNext { get; private set; }
    /// <summary>Points bought with experience (0 while the lane is locked: it can't have been used).</summary>
    public int? XpBought { get; private set; }
    public long? XpNext { get; private set; }
    /// <summary>The experience lane's level, when the server said it is still locked (else null).</summary>
    public int? XpUnlockLevel { get; private set; }
    /// <summary>Class abilities are off on this server (the server said so).</summary>
    public bool Off { get; private set; }
    public DateTime ReadUtc { get; private set; } = DateTime.MinValue;
    public bool HasReading => ReadUtc != DateTime.MinValue;
    /// <summary>Why the last read gave nothing ("" when it didn't fail).</summary>
    public string LastMiss { get; private set; } = "";
    /// <summary>Moves on whenever the reading changes (the page refills its boxes from it).</summary>
    public int Revision { get; private set; }
    /// <summary>The luminance the stone last counted for you (on you + banked), and the part on you; null before one.</summary>
    public long? StoneSpendable { get; private set; }
    public long? StoneOnYou { get; private set; }

    // ── Live from the character (the host's tick) ────────────────────────

    public int Level { get; private set; }
    /// <summary>Unassigned experience (AvailableExperience), null when the client doesn't know it.</summary>
    public long? UnassignedXp { get; private set; }
    /// <summary>The banked luminance (deposits taken out) and the total experience, as they rise this login.</summary>
    public EarnRate LumRate { get; } = new();
    public EarnRate XpRate { get; } = new();

    public void SetCharacter(int level, long? unassignedXp)
    {
        if (level > 0) Level = level;
        if (unassignedXp != null) UnassignedXp = unassignedXp;
    }

    /// <summary>The luminance stone: remembered (selected once), and in sight now (the page's Use button).</summary>
    public bool StoneKnown { get; private set; }
    public bool StoneNear { get; private set; }

    public void SetStone(bool known, bool near)
    {
        StoneKnown = known;
        StoneNear = known && near;
    }

    // ── The price curves, fitted to the server's quotes ──────────────────

    /// <summary>The luminance curve: the published one, or scaled to the server's last quote (LumMatches false).</summary>
    public AbilityCurve LumCurve { get; private set; } = AbilityCurve.Luminance;
    public bool LumMatches { get; private set; } = true;
    public AbilityCurve XpCurve { get; private set; } = AbilityCurve.Experience;
    public bool XpMatches { get; private set; } = true;

    /// <summary>Everything in a few sentences ("/rserver abilities"); <paramref name="bankLum"/> the bank check's reading.</summary>
    public string Summary(long? bankLum)
    {
        if (Off) return "Class abilities are off on DreamWeave right now";
        if (!HasReading) return "Your class ability points aren't read yet";
        var inv = CultureInfo.InvariantCulture;
        string head = $"Class ability points: {Available?.ToString("N0", inv) ?? "?"} available, {Earned?.ToString("N0", inv) ?? "?"} earned";
        string lum = AbilityText.Lane("Luminance", LumCurve, LumBought ?? 0, bankLum, "banked");
        string xp = XpUnlockLevel is int lv
            ? $"Experience: opens at level {lv.ToString("N0", inv)}" + (Level > 0 ? $" (you are {Level.ToString("N0", inv)})" : "")
            : AbilityText.Lane("Experience", XpCurve, XpBought ?? 0, UnassignedXp, "unassigned");
        return head + ". " + lum + ". " + xp;
    }

    // ── Requests ──────────────────────────────────────────────────────────

    private readonly ServerChatRequest _request = new();
    private bool _asked;            // an own request went out and hasn't been answered or given up
    private bool _wanted;           // a read waits for a quiet moment
    private bool _openedThisLogin;  // the page asked for its first read already
    private int _selfSends;         // our /abilities points not yet seen by the chat bar (0 or 1)
    private int _typed;             // the player typed /abilities points (AC's thread sets it)

    public void Login() => Clear();

    public void Logout() => Clear();

    private void Clear()
    {
        Available = Earned = null;
        LumBought = XpBought = XpUnlockLevel = null;
        LumNext = XpNext = null;
        StoneSpendable = StoneOnYou = null;
        Off = false;
        ReadUtc = DateTime.MinValue;
        LastMiss = "";
        Level = 0;
        UnassignedXp = null;
        LumCurve = AbilityCurve.Luminance;
        XpCurve = AbilityCurve.Experience;
        LumMatches = XpMatches = true;
        LumRate.Clear();
        XpRate.Clear();
        _buy = BuyKind.None;
        _buyUntilMs = 0;
        BuyMessage = "";
        BuyFailed = false;
        _request.Clear();
        _asked = _wanted = _openedThisLogin = false;
        Interlocked.Exchange(ref _selfSends, 0);
        Interlocked.Exchange(ref _typed, 0);
        Revision++;
    }

    /// <summary>The page is being drawn: the first time in a login with nothing read, a read is wanted.</summary>
    public void PageOpened()
    {
        if (_openedThisLogin) return;
        _openedThisLogin = true;
        if (!HasReading) _wanted = true;
    }

    /// <summary>Read now (the page's button, "/rserver abilities check"): at the next quiet moment.</summary>
    public void CheckSoon()
    {
        _wanted = true;
        LastMiss = "";
        Revision++;
    }

    /// <summary>An own request waits for its reply, or a read waits to go.</summary>
    public bool Waiting(long nowMs) => _wanted || (_asked && _request.Awaiting(nowMs));

    /// <summary>A read wants to go (the host then looks whether it is a quiet moment).</summary>
    public bool Wanted => _wanted;

    /// <summary>
    /// The pump's tick: the command when a read is wanted and may go now, else null. <paramref name="canSend"/> is
    /// false outside the world and in portal space; <paramref name="quiet"/> false while another of
    /// RynthDreamWeave's commands is within <see cref="GapMs"/>, or a purchase waits for its answer.
    /// </summary>
    public string? Due(long nowMs, bool canSend, bool quiet)
    {
        if (!_wanted || !canSend || !quiet || Buying(nowMs) || (_asked && _request.Awaiting(nowMs))) return null;
        _wanted = false;
        return Request(nowMs);
    }

    /// <summary>Marks a request as RynthDreamWeave's own (its reply is hidden) and returns the command to send.</summary>
    public string Request(long nowMs)
    {
        _request.Sent(nowMs);
        _asked = true;
        LastMiss = "";
        // One at a time: if the engine's chat bar never sees our sends, the count still can't grow.
        Interlocked.Exchange(ref _selfSends, 1);
        return Command;
    }

    /// <summary>The request didn't go out (not in the world, no chat parser).</summary>
    public void NotSent()
    {
        _request.Clear();
        _asked = false;
        Interlocked.Exchange(ref _selfSends, 0);
    }

    /// <summary>True for "/abilities points" (any case, any spacing).</summary>
    public static bool IsCommand(string? text)
    {
        string[] words = (text ?? "").Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 2 && words[0].Equals("/abilities", StringComparison.OrdinalIgnoreCase)
               && words[1].Equals("points", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>AC's thread (chat bar): a /abilities points went through it. Ours, or typed by the player?</summary>
    public void NoteChatBar()
    {
        if (Interlocked.Decrement(ref _selfSends) >= 0) return;
        Interlocked.Exchange(ref _selfSends, 0);
        Interlocked.Exchange(ref _typed, 1);
    }

    /// <summary>
    /// The pump's tick: a typed /abilities points makes the reply the player's; an own request with no reply in time
    /// is given up, and so is a purchase. True when the read was given up just now.
    /// </summary>
    public bool Tick(long nowMs)
    {
        TakeTyped();
        if (_buy != BuyKind.None && nowMs >= _buyUntilMs)
        {
            if (_buy == BuyKind.Xp) Said("No answer to the experience purchase; Read now shows whether it went through.", failed: true);
            _buy = BuyKind.None;
        }
        if (!_request.Awaiting(nowMs)) Interlocked.Exchange(ref _selfSends, 0);
        if (!_asked || _request.Awaiting(nowMs)) return false;
        _asked = false;
        LastMiss = "No reply to " + Command + ".";
        Revision++;
        return true;
    }

    private void TakeTyped()
    {
        if (Interlocked.Exchange(ref _typed, 0) == 0) return;
        _request.Clear();
        _asked = false;
    }

    // ── Buying ────────────────────────────────────────────────────────────

    private enum BuyKind { None, Xp, Stone }
    private BuyKind _buy;
    private long _buyUntilMs;

    /// <summary>What the last purchase came to ("" when none this login); BuyFailed when it was a refusal.</summary>
    public string BuyMessage { get; private set; } = "";
    public bool BuyFailed { get; private set; }

    /// <summary>A purchase (or a stone's use) waits for its answer.</summary>
    public bool Buying(long nowMs) => _buy != BuyKind.None && nowMs < _buyUntilMs;

    /// <summary>
    /// The command that buys <paramref name="count"/> points with experience ("/abilities buyxp N"), now marked as
    /// waiting for its answer; null while another purchase waits or the count is out of range.
    /// </summary>
    public string? BuyXp(int count, long nowMs)
    {
        if (count < 1 || count > AbilityCurve.MaxPoints || Buying(nowMs)) return null;
        _buy = BuyKind.Xp;
        _buyUntilMs = nowMs + BuyWindowMs;
        Said($"Buying {Points(count)} with experience...", failed: false);
        return "/abilities buyxp " + count.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The luminance stone was used from the page: the walk there and AC's Yes/No follow.</summary>
    public void StoneUsed(long nowMs)
    {
        _buy = BuyKind.Stone;
        _buyUntilMs = nowMs + StoneWindowMs;
        Said("Using the Reckoning-Stone: AC asks Yes or No with the price; nothing is spent until you say Yes.", failed: false);
    }

    /// <summary>The purchase didn't go out.</summary>
    public void BuyNotSent(string why)
    {
        _buy = BuyKind.None;
        _buyUntilMs = 0;
        Said(why, failed: true);
    }

    private void Said(string message, bool failed)
    {
        BuyMessage = message;
        BuyFailed = failed;
        Revision++;
    }

    private static string Points(int n) => n == 1 ? "1 point" : n.ToString("N0", CultureInfo.InvariantCulture) + " points";

    // ── Reading the server's lines ────────────────────────────────────────

    /// <summary>
    /// An incoming chat message on DreamWeave. True when it should be kept out of the chat window: the reply to
    /// RynthDreamWeave's own /abilities points.
    /// </summary>
    public bool OnChatText(string? text, int chatType, long nowMs, DateTime utcNow)
    {
        if (string.IsNullOrEmpty(text) || ChatSource.IsPlayerAuthored(chatType)) return false;
        TakeTyped();
        bool hide = false;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r', ' ', '\t');
            if (line.Length == 0) continue;
            Kind kind = ReadLine(line, nowMs, utcNow);
            if (kind == Kind.None || kind == Kind.Aside) continue;
            bool ours = _asked && _request.Awaiting(nowMs);
            if (!ours) continue;
            hide = true;
            _request.Extend(nowMs);
            if (kind == Kind.Last)
            {
                _asked = false;
                _request.Clear();
            }
        }
        return hide;
    }

    private enum Kind { None, Part, Last, Aside }

    private Kind ReadLine(string line, long nowMs, DateTime utcNow)
    {
        Match m;
        if ((m = PointsLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int a) && TryInt(m.Groups[2].Value, out int e)) { Available = a; Earned = e; Revision++; }
            return Kind.Part;
        }
        if ((m = LumLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int b) && TryLong(m.Groups[2].Value, out long next))
            {
                LumBought = b;
                LumNext = next;
                LumCurve = AbilityCurve.Luminance.Fit(b, next, out bool same);
                LumMatches = same;
                Off = false;
                ReadUtc = utcNow;
                Revision++;
            }
            return Kind.Part;
        }
        if ((m = XpLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int b) && TryLong(m.Groups[2].Value, out long next))
            {
                XpBought = b;
                XpNext = next;
                XpCurve = AbilityCurve.Experience.Fit(b, next, out bool same);
                XpMatches = same;
                XpUnlockLevel = null;
                if (TryLong(m.Groups[3].Value, out long un)) UnassignedXp = un;
                Revision++;
            }
            return Kind.Last;
        }
        if ((m = XpLockedLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int lv))
            {
                XpUnlockLevel = lv;
                if (TryInt(m.Groups[2].Value, out int now) && now > 0) Level = now;
                // The lane can't be used below its level, so none were bought with it; its next price is the first.
                XpBought = 0;
                XpNext = null;
                Revision++;
            }
            return Kind.Last;
        }
        if (OffLine.IsMatch(line))
        {
            Off = true;
            ReadUtc = utcNow;
            if (Buying(nowMs)) EndBuy("DreamWeave says class abilities are off right now.", failed: true);
            Revision++;
            return Kind.Last;
        }
        if ((m = LearnLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int a) && TryInt(m.Groups[2].Value, out int e)) { Available = a; Earned = e; Revision++; }
            return Kind.Aside;   // not part of a /abilities points reply
        }
        if ((m = GainLine.Match(line)).Success)
        {
            if (!TryInt(m.Groups[1].Value, out int got)) return Kind.Aside;
            string from = m.Groups[2].Value.Trim();
            if (TryInt(m.Groups[3].Value, out int avail)) Available = avail;
            if (Earned is int e) Earned = e + got;
            Match spent;
            if ((spent = SpentLum.Match(from)).Success)
            {
                if (TryLong(spent.Groups[1].Value, out long lum)) LumRate.Spent(lum);
                if (LumBought is int lb)
                {
                    LumBought = lb + got;
                    LumNext = null;      // the curve's price until the read below confirms the server's
                    _wanted = true;
                }
                if (_buy == BuyKind.Stone) EndBuy($"Bought {Points(got)} with luminance ({spent.Groups[1].Value}). Available now: {avail}.", failed: false);
            }
            else if ((spent = SpentXp.Match(from)).Success)
            {
                if (XpBought is int xb)
                {
                    XpBought = xb + got;
                    XpNext = null;
                    _wanted = true;
                }
                if (_buy == BuyKind.Xp) EndBuy($"Bought {Points(got)} with experience ({spent.Groups[1].Value}). Available now: {avail}.", failed: false);
            }
            Revision++;
            return Kind.Aside;
        }
        if ((m = XpShortLine.Match(line)).Success)
        {
            // "Buying N points costs X experience; you have Y unassigned." (the command) or the XP stone's "Your next
            // point would cost X experience; you have Y unassigned."
            if (TryLong(m.Groups[3].Value, out long un)) UnassignedXp = un;
            if (Buying(nowMs)) EndBuy("Not enough unassigned experience: " + Clean(line), failed: true);
            Revision++;
            return Kind.Aside;
        }
        if ((m = XpLevelLine.Match(line)).Success)
        {
            if (TryInt(m.Groups[1].Value, out int lv)) XpUnlockLevel = lv;
            if (TryInt(m.Groups[2].Value, out int now) && now > 0) Level = now;
            if (Buying(nowMs)) EndBuy(Clean(line), failed: true);
            Revision++;
            return Kind.Aside;
        }
        if ((m = LumShortLine.Match(line)).Success)
        {
            // The stone (or a Yes it couldn't honour): what it counted, the luminance on you included.
            bool single = m.Groups[1].Value.Length == 0 || m.Groups[1].Value == "1";
            if (single && TryLong(m.Groups[2].Value, out long cost) && LumBought is int lb)
            {
                LumNext = cost;
                LumCurve = AbilityCurve.Luminance.Fit(lb, cost, out bool same);
                LumMatches = same;
            }
            if (TryLong(m.Groups[3].Value, out long have)) StoneSpendable = have;
            if (m.Groups[4].Success && TryLong(m.Groups[4].Value, out long onYou)) StoneOnYou = onYou;
            if (Buying(nowMs)) EndBuy("Not enough luminance: " + Clean(line), failed: true);
            Revision++;
            return Kind.Aside;
        }
        return Kind.None;
    }

    private void EndBuy(string message, bool failed)
    {
        _buy = BuyKind.None;
        _buyUntilMs = 0;
        Said(message, failed);
    }

    // A server line for the page: without a chat timestamp.
    private static string Clean(string line) => Regex.Replace(line, Ts, "").Trim();

    private static bool TryInt(string text, out int value)
        => int.TryParse(text.Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out value);

    private static bool TryLong(string text, out long value)
        => long.TryParse(text.Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
