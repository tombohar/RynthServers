// AbilitiesPage.cs - RynthDreamWeave's Abilities page (2026-11-17): what class ability points cost on DreamWeave, in
// luminance and in experience, where you stand, and buying them. A tab of the DreamWeave window on RynthCore's bar
// (and of the /rserver window).
//
//   top          your points (available, earned), read from "/abilities points" when the page is first opened in a
//                login (its reply kept out of chat; Read now asks again), and what the last purchase came to;
//   each lane    how many you have bought with it and about what they cost, the next point's price and how the price
//                grows from there, what you have (banked luminance from the bank check, DreamWeaveBank.cs; unassigned
//                experience from the character) against it, how many that buys, and how long the next one takes at
//                what you are earning this login;
//   buying       experience: Buy the next point, or the number planned below ("/abilities buyxp N"; the page asks
//                Yes or No first, the server doesn't). Luminance: only at the Reckoning-Stone of Radiance in the
//                Drift Network (the command is the developers'); near it, Use the stone (AC then asks Yes or No with
//                the price); elsewhere, Recall to the Drift Network (/dn);
//   plan ahead   "Bought so far" (filled in from the reading; change it to plan), "Points to price", their total,
//                and the next points' prices with a running total and what each still needs;
//   footer       the curves the prices come from (AbilityPointPrices.cs), and a warning when the server's quoted
//                price for your next point isn't the published curve's (the prices are then scaled to it).
// Plain ImGui like the Bank page: it is a form, and the retail canvas (RetailCanvas.cs) has no number boxes.
// Render thread: draws holding the reader's lock (the bank's value is taken first, never inside it), and queues
// what it sends for the tick.
using System;
using System.Globalization;
using System.Numerics;
using ImGuiNET;
using RynthCore.Plugin.ServerPack;
using RynthCore.Plugin.Shared;

namespace RynthCore.Plugin.RynthDreamWeave;

internal sealed class AbilitiesPage
{
    private const int MaxRows = 50, MaxCount = 1000;
    private const long ConfirmMs = 15_000;
    private const long LumRateSpanMs = 10 * 60_000, XpRateSpanMs = 5 * 60_000;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Vector4 Good = new(0.55f, 0.85f, 0.55f, 1f);
    private static readonly Vector4 Warn = new(1f, 0.75f, 0.3f, 1f);
    private static readonly Vector4 Bad = new(1f, 0.45f, 0.4f, 1f);

    private sealed class Lane
    {
        public readonly string Id, Title, Unit;
        public int Bought, Count = 1;
        public bool Edited;   // the player changed "Bought so far": a new reading doesn't overwrite it
        public Lane(string id, string title, string unit) { Id = id; Title = title; Unit = unit; }
    }

    /// <summary>What one lane stands at, for the drawing.</summary>
    private readonly record struct LaneState(AbilityCurve Published, AbilityCurve Curve, bool Matches, int? ReadBought, long? Quoted,
        long? Have, string HaveName, double? PerHour, string? Locked);

    private readonly DreamWeaveAbilityPoints _p;
    private readonly Func<bool> _active;
    private readonly Func<long?> _bankLuminance;
    private readonly Action<Action> _runOnTick;
    private readonly Action _readNow;
    private readonly Action _checkBank;
    private readonly Action _drawn;
    private readonly Action<int> _buyXp;
    private readonly Action _useStone;
    private readonly Action _recall;
    private readonly Lane _lum = new("lum", "Luminance", "luminance");
    private readonly Lane _xp = new("xp", "Experience", "experience");
    private int _seen = -1;
    // The experience purchase waiting for the page's own Yes: how many, their price, until when, and from which count.
    private (int Count, long Price, long UntilMs, int From)? _confirm;

    /// <param name="bankLuminance">The bank check's reading (takes the bank's lock; null before one).</param>
    /// <param name="readNow">Asks for /abilities points at the next quiet moment (pump thread, queued with runOnTick).</param>
    /// <param name="checkBank">The Bank page's Check now (pump thread).</param>
    /// <param name="drawn">Render thread, every frame the page draws: the host keeps the character's numbers fresh.</param>
    /// <param name="buyXp">Sends "/abilities buyxp N" (pump thread).</param>
    /// <param name="useStone">Uses the remembered Reckoning-Stone (pump thread).</param>
    /// <param name="recall">Sends /dn (pump thread).</param>
    public AbilitiesPage(DreamWeaveAbilityPoints points, Func<bool> active, Func<long?> bankLuminance, Action<Action> runOnTick,
        Action readNow, Action checkBank, Action drawn, Action<int> buyXp, Action useStone, Action recall)
    {
        _p = points;
        _active = active;
        _bankLuminance = bankLuminance;
        _runOnTick = runOnTick;
        _readNow = readNow;
        _checkBank = checkBank;
        _drawn = drawn;
        _buyXp = buyXp;
        _useStone = useStone;
        _recall = recall;
    }

    public ServerPage Page() => new("abilities", "Abilities",
        "Class ability points: what you've bought, what the next ones cost in luminance and experience, and buying them (RynthDreamWeave).", Draw);

    private void Draw()
    {
        if (!_active())
        {
            SafeImGui.TextWrapped("This page is for DreamWeave. RynthCore doesn't see this world as DreamWeave "
                                  + "(check RynthCore Options > Diagnostics, or /rserver info).");
            return;
        }
        _drawn();
        long? bank = _bankLuminance();
        long now = Environment.TickCount64;
        lock (_p.Gate)
        {
            _p.PageOpened();
            if (_p.Revision != _seen)
            {
                _seen = _p.Revision;
                if (!_lum.Edited && _p.LumBought is int lb) _lum.Bought = lb;
                if (!_xp.Edited && _p.XpBought is int xb) _xp.Bought = xb;
            }
            Header(now);

            // The luminance the stone spends: on you first, then the bank. The client sees the bank only (the bank
            // check); the stone's own count, when it has given one, is newer than nothing.
            long? lumHave = bank is long b ? b + (_p.StoneOnYou ?? 0) : _p.StoneSpendable;
            ImGui.SeparatorText("Luminance");
            var lum = new LaneState(AbilityCurve.Luminance, _p.LumCurve, _p.LumMatches, _p.LumBought, _p.LumNext,
                lumHave, "banked luminance", _p.LumRate.PerHour(LumRateSpanMs), null);
            Standing(_lum, lum);
            if (bank == null)
            {
                SafeImGui.TextDisabled("Your banked luminance isn't read yet.");
                ImGui.SameLine();
                if (ImGui.SmallButton("Check the bank##dw_ab_bank")) _runOnTick(_checkBank);
                Tooltip("Sends /b now (the Bank page's Check now). With the Bank page's every-minute check on, this fills in by itself.");
            }
            BuyLum(lum, now);
            Plan(_lum, lum);

            ImGui.Spacing();
            ImGui.SeparatorText("Experience");
            string? locked = null;
            if (_p.XpUnlockLevel is int lv)
                locked = $"Opens at level {lv.ToString("N0", Inv)}" + (_p.Level > 0 ? $" (you are {_p.Level.ToString("N0", Inv)})." : ".");
            else if (!_p.HasReading && _p.Level > 0 && _p.Level < AbilityCurve.ExperienceMinLevel)
                locked = $"Opens at level {AbilityCurve.ExperienceMinLevel} (you are {_p.Level.ToString("N0", Inv)}).";
            var xp = new LaneState(AbilityCurve.Experience, _p.XpCurve, _p.XpMatches, _p.XpBought, _p.XpNext,
                _p.UnassignedXp, "unassigned experience", _p.XpRate.PerHour(XpRateSpanMs), locked);
            Standing(_xp, xp);
            if (_p.UnassignedXp == null) SafeImGui.TextDisabled("Your unassigned experience isn't known yet.");
            BuyXp(xp, now);
            Plan(_xp, xp);

            ImGui.Spacing();
            ImGui.Separator();
            SafeImGui.TextWrapped("Prices are DreamWeave's own curves (its published server code). Luminance: 1,000,000 for the "
                                  + "first point, then each one x1.25 the last to the 10th, x1.5 to the 20th and x1.75 after. "
                                  + "Experience (from level 275, unassigned experience only, never a level): 200,000,000,000 for "
                                  + "the first, then each one x1.4. Each lane counts its own points, and neither has a cap.");
        }
    }

    private void Header(long now)
    {
        if (_p.HasReading && !_p.Off)
        {
            SafeImGui.Text($"Class ability points: {_p.Available?.ToString("N0", Inv) ?? "?"} available, "
                           + $"{_p.Earned?.ToString("N0", Inv) ?? "?"} earned in all");
            ImGui.SameLine();
            SafeImGui.TextDisabled($"(read at {_p.ReadUtc.ToLocalTime():HH:mm})");
        }
        else if (_p.Waiting(now)) SafeImGui.TextDisabled("Asking DreamWeave (/abilities points)...");
        else SafeImGui.TextDisabled("Your points aren't read yet.");
        ImGui.SameLine();
        if (ImGui.SmallButton("Read now##dw_ab_read")) _runOnTick(_readNow);
        Tooltip("Sends /abilities points at the next quiet moment and keeps its reply out of chat. It goes by itself the "
                + "first time this page opens in a login, and after each purchase.");
        if (_p.LastMiss.Length > 0) SafeImGui.TextColored(Warn, _p.LastMiss);
        if (_p.Off) SafeImGui.TextColored(Warn, "DreamWeave says class abilities are off on this server right now.");
        if (_p.BuyMessage.Length > 0) SafeImGui.TextColored(_p.BuyFailed ? Bad : Good, _p.BuyMessage);
        ImGui.Spacing();
    }

    // ── Where you stand in a lane ────────────────────────────────────────

    private void Standing(Lane l, LaneState s)
    {
        if (s.Locked != null) SafeImGui.TextDisabled(s.Locked);
        int bought = s.ReadBought ?? l.Bought;
        long next = s.Curve.Cost(bought + 1);
        if (!ImGui.BeginTable($"##dw_ab_s_{l.Id}", 2, ImGuiTableFlags.SizingStretchProp)) return;
        ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 11f);
        ImGui.TableSetupColumn("");

        Row($"Bought with {l.Unit}", s.ReadBought is int rb ? Count(rb) : "not read yet");
        if (s.ReadBought is int r2 && r2 > 0)
        {
            Row("Spent on them", "about " + AbilityText.Num(s.Curve.CostOfRange(0, r2)));
            Tooltip("The curve's prices for those points, as the server charges them today.");
        }
        Row($"The {AbilityText.Ordinal(bought + 1)} point costs", AbilityText.Num(next));
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.TableNextColumn();
        SafeImGui.TextDisabled("Then " + AbilityText.Stage(s.Curve, bought + 2) + ".");

        if (s.Have is long have)
        {
            int k = s.Curve.Affordable(bought, have, out long spent, out _, out long need);
            Row($"You have ({s.HaveName})", AbilityText.Num(have));
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            if (k == 0)
            {
                float frac = next > 0 ? (float)Math.Clamp((double)have / next, 0, 1) : 0f;
                ImGui.ProgressBar(frac, new Vector2(-1f, 0f), $"{frac * 100:0.#}% of the {AbilityText.Ordinal(bought + 1)}");
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                SafeImGui.Text("Still needed");
                ImGui.TableNextColumn();
                SafeImGui.Text(AbilityText.Num(need));
            }
            else
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                SafeImGui.Text("Enough for");
                ImGui.TableNextColumn();
                SafeImGui.TextColored(Good, $"{Count(k)} more (to the {AbilityText.Ordinal(bought + k)}), {AbilityText.Num(spent)} in all");
                Row($"Then the {AbilityText.Ordinal(bought + k + 1)} needs", AbilityText.Num(need) + " more");
            }
            if (s.PerHour is double rate)
            {
                string when = rate > 0 ? EarnRate.Time(need, rate) : "";
                Row("Earning this login", (rate > 0 ? $"about {AbilityText.Num((long)rate)} an hour" : "nothing yet")
                                          + (when.Length > 0 ? $": the {AbilityText.Ordinal(bought + k + 1)} in {when}" : ""));
                Tooltip($"What your {s.HaveName} grew by since this login's first reading (purchases added back).");
            }
        }
        ImGui.EndTable();
    }

    private static void Row(string label, string value)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        SafeImGui.TextDisabled(label);
        ImGui.TableNextColumn();
        SafeImGui.Text(value);
    }

    private static string Count(int n) => n == 1 ? "1 point" : n.ToString("N0", Inv) + " points";

    // ── Buying ───────────────────────────────────────────────────────────

    private void BuyLum(LaneState s, long now)
    {
        int bought = s.ReadBought ?? _lum.Bought;
        long next = s.Curve.Cost(bought + 1);
        if (_p.StoneNear)
        {
            bool shortKnown = s.Have is long have && have < next;
            ImGui.BeginDisabled(_p.Buying(now) || _p.Off || shortKnown);
            if (ImGui.Button($"Use the Reckoning-Stone (the {AbilityText.Ordinal(bought + 1)} point, {AbilityText.Num(next)})##dw_ab_stone"))
                _runOnTick(_useStone);
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                SafeImGui.SetTooltip(shortKnown
                    ? "Not enough luminance for the next point yet."
                    : "Walks to the stone and uses it. AC then asks Yes or No with the price: nothing is spent until you say Yes. "
                      + "The stone takes the luminance on you first, then the bank.");
            return;
        }
        SafeImGui.TextWrapped(_p.StoneKnown
            ? "Luminance points are bought at the Reckoning-Stone of Radiance, by the Skillmaster in the Drift Network. "
              + "When you're near it, a button here uses it."
            : "Luminance points are bought at the Reckoning-Stone of Radiance, by the Skillmaster in the Drift Network "
              + "(DreamWeave has no command for it). Select the stone once and this page remembers it: when you're near it, "
              + "a button here uses it.");
        ImGui.BeginDisabled(_p.Buying(now));
        if (ImGui.SmallButton("Recall to the Drift Network (/dn)##dw_ab_dn")) _runOnTick(_recall);
        ImGui.EndDisabled();
        Tooltip("Sends /dn, DreamWeave's recall to the Drift Network.");
    }

    private void BuyXp(LaneState s, long now)
    {
        if (_confirm is { } c && (now >= c.UntilMs || _p.XpBought != c.From)) _confirm = null;
        if (_confirm is { } ask)
        {
            SafeImGui.TextColored(Warn, $"Spend {(s.Matches ? "" : "about ")}{AbilityText.Num(ask.Price)} unassigned experience on "
                                        + (ask.Count == 1 ? $"the {AbilityText.Ordinal(ask.From + 1)} point" : $"{Count(ask.Count)} (the "
                                           + $"{AbilityText.Ordinal(ask.From + 1)} to the {AbilityText.Ordinal(ask.From + ask.Count)})")
                                        + "? It can't be undone; your level and total experience stay as they are.");
            if (ImGui.Button("Yes, buy##dw_ab_yes"))
            {
                int count = ask.Count;
                _confirm = null;
                _runOnTick(() => _buyXp(count));
            }
            ImGui.SameLine();
            if (ImGui.Button("No##dw_ab_no")) _confirm = null;
            return;
        }

        bool open = s.Locked == null && _p.XpUnlockLevel == null;
        int? from = s.ReadBought;
        string why = !open ? "The experience lane isn't open yet."
            : from == null ? "Read your points first (Read now): the price depends on how many you have bought."
            : _p.Off ? "Class abilities are off on this server right now."
            : _p.Buying(now) ? "Waiting for the last purchase's answer."
            : s.Have == null ? "Your unassigned experience isn't known yet."
            : "";
        int bought = from ?? _xp.Bought;
        long one = s.Curve.Cost(bought + 1);
        bool canOne = why.Length == 0 && s.Have >= one;
        ImGui.BeginDisabled(!canOne);
        if (ImGui.Button($"Buy the {AbilityText.Ordinal(bought + 1)} point ({AbilityText.Num(one)} experience)##dw_ab_buy1"))
            _confirm = (1, one, now + ConfirmMs, bought);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            SafeImGui.SetTooltip(why.Length > 0 ? why
                : canOne ? "Sends /abilities buyxp 1 after you say Yes. Unassigned experience only: never a level."
                : "Not enough unassigned experience for the next point yet.");
        int n = _xp.Count;
        if (n > 1 && from is int f && _xp.Bought == f)
        {
            long all = s.Curve.CostOfRange(f, n);
            bool canAll = why.Length == 0 && s.Have >= all;
            ImGui.SameLine();
            ImGui.BeginDisabled(!canAll);
            if (ImGui.Button($"Buy {Count(n)} ({AbilityText.Num(all)})##dw_ab_buyn"))
                _confirm = (n, all, now + ConfirmMs, f);
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                SafeImGui.SetTooltip(why.Length > 0 ? why
                    : canAll ? $"Sends /abilities buyxp {n} after you say Yes: all of them or none."
                    : $"Not enough unassigned experience for {n} yet.");
        }
    }

    // ── Plan ahead: other counts, and the next points' prices ───────────

    private void Plan(Lane l, LaneState s)
    {
        if (!ImGui.TreeNodeEx($"Plan ahead and the next prices##dw_ab_plan_{l.Id}", ImGuiTreeNodeFlags.DefaultOpen)) return;
        float box = ImGui.GetFontSize() * 7f;
        ImGui.SetNextItemWidth(box);
        int b = l.Bought;
        if (ImGui.InputInt($"Bought so far##dw_ab_b_{l.Id}", ref b))
        {
            l.Bought = Math.Clamp(b, 0, AbilityCurve.MaxPoints);
            l.Edited = s.ReadBought != l.Bought;
        }
        Tooltip($"How many points have been bought with {l.Unit}: where its price stands. Filled in from /abilities points; "
                + "change it to plan ahead.");
        if (s.ReadBought is int mine && mine != l.Bought)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton($"Mine ({mine.ToString("N0", Inv)})##dw_ab_m_{l.Id}")) { l.Bought = mine; l.Edited = false; }
        }
        ImGui.SetNextItemWidth(box);
        int c = l.Count;
        if (ImGui.InputInt($"Points to price##dw_ab_c_{l.Id}", ref c)) l.Count = Math.Clamp(c, 1, MaxCount);

        long total = s.Curve.CostOfRange(l.Bought, l.Count);
        SafeImGui.Text(l.Count == 1
            ? $"The {AbilityText.Ordinal(l.Bought + 1)} point: {AbilityText.Num(total)} {l.Unit}"
            : $"{Count(l.Count)} (the {AbilityText.Ordinal(l.Bought + 1)} to the {AbilityText.Ordinal(l.Bought + l.Count)}): "
              + $"{AbilityText.Num(total)} {l.Unit} in all");
        if (s.Have is long have && total > have && total < long.MaxValue)
            SafeImGui.TextDisabled($"That is {AbilityText.Num(total - have)} more than you have.");

        if (!s.Matches && s.ReadBought is int rb && s.Quoted is long q)
            SafeImGui.TextColored(Warn, $"DreamWeave quoted {q.ToString("N0", Inv)} for your {AbilityText.Ordinal(rb + 1)} point, not the "
                                        + $"published curve's {s.Published.Cost(rb + 1).ToString("N0", Inv)}: prices here are "
                                        + "scaled to the server's, and past that point they're estimates.");

        Table(l, s);
        ImGui.TreePop();
    }

    private static void Table(Lane l, LaneState s)
    {
        int rows = Math.Clamp(Math.Max(10, l.Count), 1, MaxRows);
        if (!ImGui.BeginTable($"##dw_ab_t_{l.Id}", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp)) return;
        ImGui.TableSetupColumn("Point", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 4f);
        ImGui.TableSetupColumn("Price");
        ImGui.TableSetupColumn("Total from now");
        ImGui.TableSetupColumn(s.Have != null ? "Still needed" : "");
        ImGui.TableHeadersRow();
        for (int i = 1; i <= rows; i++)
        {
            int n = l.Bought + i;
            long price = s.Curve.Cost(n);
            long running = s.Curve.CostOfRange(l.Bought, i);
            bool can = s.Have is long have && running <= have;
            bool asked = i <= l.Count;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            Cell(AbilityText.Ordinal(n), can, asked);
            ImGui.TableNextColumn();
            Cell(AbilityText.Num(price), can, asked);
            ImGui.TableNextColumn();
            Cell(AbilityText.Num(running), can, asked);
            ImGui.TableNextColumn();
            if (s.Have is long h) Cell(can ? "you have it" : running < long.MaxValue ? AbilityText.Num(running - h) : "", can, asked);
            if (price >= long.MaxValue) break;
        }
        ImGui.EndTable();
        if (s.Have != null) SafeImGui.TextDisabled("Green: within what you have now.");
    }

    // Green when it's within what you have; dim past the points asked about.
    private static void Cell(string text, bool affordable, bool asked)
    {
        if (affordable) SafeImGui.TextColored(Good, text);
        else if (asked) SafeImGui.Text(text);
        else SafeImGui.TextDisabled(text);
    }

    private static void Tooltip(string text)
    {
        if (ImGui.IsItemHovered()) SafeImGui.SetTooltip(text);
    }
}
