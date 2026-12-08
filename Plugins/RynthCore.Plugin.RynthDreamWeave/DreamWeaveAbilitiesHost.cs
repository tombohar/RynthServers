// DreamWeaveAbilitiesHost.cs - RynthDreamWeave's class ability point calculator (2026-11-17), through the shared
// server plugin's hooks (Plugins/Shared/ServerPack/ServerPackPlugin.cs): the Abilities page of the DreamWeave window
// (DreamWeave/AbilitiesPage.cs) and "/rserver abilities", priced with DreamWeave's own curves
// (DreamWeave/AbilityPointPrices.cs) from where you stand in each lane (DreamWeave/DreamWeaveAbilityPoints.cs reads
// "/abilities points").
//
// "/abilities points" goes only when asked: the first time the page opens in a login, Read now, "/rserver abilities
// check", and after a purchase at a stone (to confirm the next price). It waits for a quiet moment, as the offline
// bonus read does (none of RynthDreamWeave's /b, /top or /offlinebonus within 5 s), and its reply is kept out of
// chat; one the player types shows as usual and is read the same way. The budgets are the bank check's banked
// luminance (DreamWeaveBank.cs) and the character's unassigned experience, read on the tick (twice a second while the
// page is drawn, every 30 s otherwise), with what each grows by this login (the bank's readings, the total experience).
//
// Buying from the page: experience with "/abilities buyxp N" (after the page's own Yes); luminance only at the
// Reckoning-Stone of Radiance. The stone is remembered once the player selects it (AC's selection, its name checked;
// a world object's id stays the same, so it is kept in the settings), and while the client has it in the same
// landblock within StoneNearM the page's Use button uses it (the server walks there; AC asks Yes or No with the price).
//
// The hooks it shares with the bank, the leaderboards, the offline bonus, the Skills panel and the web tools are
// implemented once (DreamWeavePlugin.cs, DreamWeaveSkills.cs) and call the Abilities* methods here.
// Threads: the chat bar note runs on AC's thread (interlocked fields only); the page draws on the render thread
// holding _abilities.Gate; everything else on the pump, taking one gate at a time (never around Send or Reply).
using System;
using System.Collections.Generic;
using System.Threading;
using RynthCore.Plugin.RynthDreamWeave;

namespace RynthCore.Plugin.ServerPack;

public sealed partial class ServerPackPlugin
{
    private const uint AbilitiesIntLevel = 25, AbilitiesQuadAvailableExperience = 2;
    private const long AbilitiesCharacterEveryMs = 500, AbilitiesCharacterIdleMs = 30_000;
    private const uint AbilitiesQuadTotalExperience = 1;
    private const string AbilitiesStoneSetting = "abilitiesLumStone";
    private const float StoneNearM = 60f;
    private uint _abilitiesStone;           // the Reckoning-Stone's id (0 unknown); pump thread
    private bool _abilitiesStoneLoaded;
    private uint _abilitiesLastSelection;
    private DateTime _abilitiesBankRead = DateTime.MinValue;
    private readonly DreamWeaveAbilityPoints _abilities = new();
    private long _abilitiesDrawnMs = long.MinValue / 2;   // render thread writes (Interlocked)
    private long _abilitiesCharacterDueMs;
    // A typed "/rserver abilities check": its answer (or that none came) is said in chat.
    private bool _abilitiesAnnounce;

    private void AddAbilitiesPage(List<ServerPage> pages)
    {
        var page = new AbilitiesPage(_abilities, () => Active, AbilitiesBankLuminance, RunOnTick,
            () => AbilitiesCheck(typed: false), CheckBankNow,
            () => Interlocked.Exchange(ref _abilitiesDrawnMs, Environment.TickCount64),
            AbilitiesBuyXp, AbilitiesUseStone, AbilitiesRecall);
        pages.Add(page.Page());
    }

    /// <summary>
    /// The Ability Guide page (DreamWeave/AbilityGuidePage.cs): what every class ability does by rank and what the player's
    /// skills add. It reads nothing but the skills, through the Skills panel's reader, and sends nothing.
    /// </summary>
    private void AddAbilityGuidePage(List<ServerPage> pages)
    {
        var page = new AbilityGuidePage(() => Active, () => _skillsReader.Sheet, () => _skillsReader.ReadDue(),
            () => _skillsReader.Read(Host), RunOnTick);
        pages.Add(page.Page());
    }

    /// <summary>The bank check's banked luminance (its own lock, taken alone).</summary>
    private long? AbilitiesBankLuminance()
    {
        lock (_bank.Gate) return _bank.Luminance;
    }

    private void AbilitiesLogin()
    {
        _abilitiesAnnounce = false;
        lock (_abilities.Gate) _abilities.Login();
    }

    private void AbilitiesLogout()
    {
        _abilitiesAnnounce = false;
        lock (_abilities.Gate) _abilities.Logout();
    }

    /// <summary>AC's thread: a line through the chat bar. Our own /abilities points, or one the player typed?</summary>
    private void AbilitiesChatBar(string text)
    {
        if (DreamWeaveAbilityPoints.IsCommand(text)) _abilities.NoteChatBar();
    }

    /// <summary>An incoming chat line on DreamWeave: true when it answers RynthDreamWeave's own /abilities points.</summary>
    private bool AbilitiesChatText(string text, int chatType)
    {
        bool ours, done;
        lock (_abilities.Gate)
        {
            ours = _abilities.OnChatText(text, chatType, Environment.TickCount64, DateTime.UtcNow);
            done = ours && !_abilities.Waiting(Environment.TickCount64);
        }
        if (done && _abilitiesAnnounce)
        {
            _abilitiesAnnounce = false;
            long? bank = AbilitiesBankLuminance();
            string summary;
            lock (_abilities.Gate) summary = _abilities.Summary(bank);
            Reply.Ok(summary + ".");
        }
        return ours;
    }

    /// <summary>
    /// The pump's tick: the character's level and unassigned experience while the page is open, and the read when one
    /// is wanted and it is a quiet moment.
    /// </summary>
    private void AbilitiesTick()
    {
        long now = Environment.TickCount64;
        uint player = Host.HasGetPlayerId ? Host.GetPlayerId() : 0;
        bool drawn = now - Interlocked.Read(ref _abilitiesDrawnMs) < 3000;
        if (player != 0) AbilitiesNoteSelection(player);
        if (player != 0 && now >= _abilitiesCharacterDueMs)
        {
            _abilitiesCharacterDueMs = now + (drawn || _abilitiesAnnounce ? AbilitiesCharacterEveryMs : AbilitiesCharacterIdleMs);
            int level = Host.HasGetObjectIntProperty && Host.TryGetObjectIntProperty(player, AbilitiesIntLevel, out int lv) ? lv : 0;
            long? unassigned = Host.HasGetObjectQuadProperty && Host.TryGetObjectQuadProperty(player, AbilitiesQuadAvailableExperience, out long xp)
                ? xp : null;
            long? total = Host.HasGetObjectQuadProperty && Host.TryGetObjectQuadProperty(player, AbilitiesQuadTotalExperience, out long tx) && tx > 0
                ? tx : null;
            bool known = false, near = false;
            if (drawn) (known, near) = AbilitiesStone(player);
            lock (_abilities.Gate)
            {
                _abilities.SetCharacter(level, unassigned);
                if (total is long t) _abilities.XpRate.Add(now, t);
                if (drawn) _abilities.SetStone(known, near);
            }
        }
        // The bank's readings, as they come, for what the bank grows by (deposits taken out: DreamWeaveBank.Published).
        long? published = null;
        lock (_bank.Gate)
        {
            if (_bank.ReadUtc != _abilitiesBankRead)
            {
                _abilitiesBankRead = _bank.ReadUtc;
                published = _bank.Published;
            }
        }
        if (published is long pub) lock (_abilities.Gate) _abilities.LumRate.Add(now, pub);
        bool canSend = player != 0 && Host.HasInvokeChatParser && !(Host.HasIsPortaling && Host.IsPortaling());
        bool wanted;
        lock (_abilities.Gate) wanted = _abilities.Wanted;
        bool quiet = wanted && AbilitiesQuiet(now);   // the other gates are taken one at a time, never nested
        string? command;
        bool missed;
        lock (_abilities.Gate)
        {
            missed = _abilities.Tick(now);
            command = _abilities.Due(now, canSend, quiet);
        }
        if (missed && _abilitiesAnnounce)
        {
            _abilitiesAnnounce = false;
            Reply.Fail($"No reply to {DreamWeaveAbilityPoints.Command}.");
        }
        if (command != null)
        {
            if (Send(command)) NoteServerSend();   // the offline bonus read keeps clear of it too
            else lock (_abilities.Gate) _abilities.NotSent();
        }
    }

    /// <summary>
    /// The Reckoning-Stone (pump thread, while the page is drawn): remembered when the player has it selected, and
    /// whether the client has it near now (same landblock, within StoneNearM).
    /// </summary>
    private (bool Known, bool Near) AbilitiesStone(uint player)
    {
        if (!_abilitiesStoneLoaded)
        {
            _abilitiesStoneLoaded = true;
            string saved = Settings.GetString(AbilitiesStoneSetting, "");
            if (uint.TryParse(saved, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out uint id))
                _abilitiesStone = id;
        }
        uint stone = _abilitiesStone;
        if (stone == 0) return (false, false);
        if (!Host.HasGetObjectPosition || !Host.TryGetObjectPosition(stone, out uint cell, out float x, out float y, out float z)) return (true, false);
        if (!Host.TryGetObjectName(stone, out string seen) || !seen.Trim().Equals(DreamWeaveAbilityPoints.LumStoneName, StringComparison.OrdinalIgnoreCase))
            return (true, false);
        if (!Host.TryGetPlayerPose(out uint pcell, out float px, out float py, out float pz, out _, out _, out _, out _)) return (true, false);
        if (cell >> 16 != pcell >> 16) return (true, false);
        float dx = x - px, dy = y - py, dz = z - pz;
        return (true, dx * dx + dy * dy + dz * dz <= StoneNearM * StoneNearM);
    }

    /// <summary>
    /// Every tick (pump thread): a newly selected object named as the Reckoning-Stone is remembered (its id kept in
    /// the settings). Only a change of selection costs a name lookup.
    /// </summary>
    private void AbilitiesNoteSelection(uint player)
    {
        if (!Host.HasGetSelectedItemId || !Host.HasGetObjectName) return;
        uint sel = Host.GetSelectedItemId();
        if (sel == _abilitiesLastSelection) return;
        _abilitiesLastSelection = sel;
        if (sel == 0 || sel == player || sel == _abilitiesStone) return;
        if (!Host.TryGetObjectName(sel, out string name)
            || !name.Trim().Equals(DreamWeaveAbilityPoints.LumStoneName, StringComparison.OrdinalIgnoreCase)) return;
        _abilitiesStone = sel;
        _abilitiesStoneLoaded = true;   // newer than anything saved
        if (Settings.SetString(AbilitiesStoneSetting, sel.ToString("X8", System.Globalization.CultureInfo.InvariantCulture))) Settings.Save();
        LogTagged($"Abilities: the Reckoning-Stone is 0x{sel:X8}.");
    }

    /// <summary>The page's Yes on an experience purchase (pump thread): "/abilities buyxp N".</summary>
    private void AbilitiesBuyXp(int count)
    {
        if (!Active) return;
        string? command;
        lock (_abilities.Gate) command = _abilities.BuyXp(count, Environment.TickCount64);
        if (command == null) return;
        if (Send(command)) NoteServerSend();
        else lock (_abilities.Gate) _abilities.BuyNotSent($"Couldn't send {command}.");
    }

    /// <summary>The page's Use the Reckoning-Stone (pump thread): the server walks there, and AC asks Yes or No.</summary>
    private void AbilitiesUseStone()
    {
        if (!Active) return;
        uint stone = _abilitiesStone;
        bool used = stone != 0 && Host.HasUseObject && Host.UseObject(stone);
        lock (_abilities.Gate)
        {
            if (used) _abilities.StoneUsed(Environment.TickCount64);
            else _abilities.BuyNotSent("Couldn't use the Reckoning-Stone (is it still in sight?).");
        }
    }

    /// <summary>The page's Recall to the Drift Network (pump thread): DreamWeave's /dn.</summary>
    private void AbilitiesRecall()
    {
        if (!Active) return;
        if (Send("/dn")) NoteServerSend();
        else lock (_abilities.Gate) _abilities.BuyNotSent("Couldn't send /dn.");
    }

    /// <summary>The offline bonus read's quiet moment (no /b, /top or /offlinebonus near), and no /offlinebonus on its way.</summary>
    private bool AbilitiesQuiet(long now)
    {
        if (!XpBonusQuiet(now)) return false;
        lock (_xpBonus.Gate) return !_xpBonus.Waiting(now);
    }

    // ── What Read now and "/rserver abilities" do (pump thread) ──

    private const string AbilitiesNotDreamWeave = "Class ability points are DreamWeave's; RynthCore doesn't see this world as DreamWeave.";

    private void AbilitiesCheck(bool typed)
    {
        if (!Active) { Reply.Fail(AbilitiesNotDreamWeave); return; }
        if (!Host.HasInvokeChatParser) { Reply.Fail($"This RynthCore can't send {DreamWeaveAbilityPoints.Command} for a plugin."); return; }
        lock (_abilities.Gate)
        {
            if (_abilities.Waiting(Environment.TickCount64) && !_abilities.Wanted)
            {
                if (typed) Reply.Fail("Still waiting for the last /abilities points reply; try again in a few seconds.");
                return;
            }
            _abilities.CheckSoon();
        }
        if (!typed) return;
        _abilitiesAnnounce = true;
        Reply.Ok($"Asking DreamWeave ({DreamWeaveAbilityPoints.Command}, at the next quiet moment); the answer follows here.");
    }

    private void AbilitiesCommandVerbs(List<string> verbs) => verbs.Add("abilities");

    private const string AbilitiesUsage = "/rserver abilities [check | lum [count] | xp [count]]: what class ability points cost "
                                          + "in luminance and experience (also the DreamWeave window's Abilities tab)";

    private void AbilitiesChatCommand(string[] parts, ref bool handled)
    {
        if (parts.Length < 2 || !parts[1].Equals("abilities", StringComparison.OrdinalIgnoreCase)) return;
        handled = true;
        if (!Active) { Reply.Fail(AbilitiesNotDreamWeave); return; }
        string verb = parts.Length > 2 ? parts[2].ToLowerInvariant() : "";
        switch (verb)
        {
            case "":
            case "status":
            {
                long? bank = AbilitiesBankLuminance();
                string summary;
                bool have;
                lock (_abilities.Gate)
                {
                    summary = _abilities.Summary(bank);
                    have = _abilities.HasReading;
                }
                if (have) Reply.Ok(summary + ".");
                else Reply.Fail(summary + ": /rserver abilities check asks DreamWeave.");
                return;
            }
            case "check":
            case "refresh":
                AbilitiesCheck(typed: true);
                return;
            case "lum":
            case "luminance":
            case "xp":
            case "experience":
            {
                int count = 1;
                if (parts.Length > 3 && (!int.TryParse(parts[3], out count) || count < 1 || count > AbilityCurve.MaxPoints))
                {
                    Reply.Fail("Usage: " + AbilitiesUsage);
                    return;
                }
                bool lum = verb.StartsWith("l", StringComparison.Ordinal);
                string line;
                lock (_abilities.Gate)
                {
                    int? bought = lum ? _abilities.LumBought : _abilities.XpBought;
                    AbilityCurve curve = lum ? _abilities.LumCurve : _abilities.XpCurve;
                    line = AbilityText.Range(lum ? "Luminance" : "Experience", curve, bought ?? 0, count)
                           + (bought == null ? " (from 0 bought: your count isn't read yet, /rserver abilities check)" : "");
                }
                Reply.Ok(line + ".");
                return;
            }
        }
        Reply.Fail("Usage: " + AbilitiesUsage);
    }

    private void AbilitiesInfoLines(Action<string> line)
    {
        long? bank = AbilitiesBankLuminance();
        lock (_abilities.Gate) line(_abilities.Summary(bank) + " (/rserver abilities).");
    }
}
