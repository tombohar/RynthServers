// AbilityGuidePage.cs - RynthDreamWeave's Ability Guide page (2026-12-06): every DreamWeave class ability, what it does by
// rank, and what its affinity skill adds, worked out from YOUR skills (read the way the Skills panel reads them) or from
// an example skill you type. A tab of the DreamWeave window on RynthCore's bar (and of the /rserver window), beside
// the Abilities page, which prices class ability points; this one says what they buy.
//
//   top        who the numbers are for (My skills / an example skill and whether it is Specialized), a search box and
//              a class filter, and the rule: skill / 100 x 0.09 (Trained) or 0.14 (Specialized) of the ability's own bonus;
//   each class its abilities by tier; each ability opens to what it does, a table with a column per rank (the value,
//              and where the skill changes it, "value -> with your skill"), and short notes;
//   footer     the passive abilities (Training bundles, Enhanced stats, Ratings) and where the numbers come from.
// The numbers are in AbilityGuide.<Class>.cs, the arithmetic in AbilityGuideModel.cs. No game state is read but the
// player's skills, and nothing is sent. Render thread: it asks the Skills reader for a read the way the Skills panel does.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using ImGuiNET;
using RynthCore.Plugin.ServerPack;
using RynthCore.Plugin.Shared;

namespace RynthCore.Plugin.RynthDreamWeave;

internal sealed class AbilityGuidePage
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Vector4 Good = new(0.55f, 0.85f, 0.55f, 1f);
    private static readonly Vector4 Warn = new(1f, 0.75f, 0.3f, 1f);

    private readonly Func<bool> _active;
    private readonly Func<SkillsSheet> _sheet;
    private readonly Func<bool> _readDue;
    private readonly Action _readSkills;
    private readonly Action<Action> _runOnTick;

    // The page's state (internal: the offline pictures, tools\AbilityGuideShots, set it).
    internal bool _example;            // false: the character's own skills
    internal int _exampleSkill = 200;
    internal bool _exampleSpecialized;
    internal string _search = "";
    internal int _classFilter = -1;    // -1: all
    internal bool _openAll;            // every class and ability open

    /// <param name="sheet">The Skills reader's newest snapshot.</param>
    /// <param name="readDue">Render thread, each frame: a skills read is due (ReadGate allows about four a second).</param>
    /// <param name="readSkills">Reads the skills (pump thread; queued with runOnTick).</param>
    public AbilityGuidePage(Func<bool> active, Func<SkillsSheet> sheet, Func<bool> readDue, Action readSkills, Action<Action> runOnTick)
    {
        _active = active;
        _sheet = sheet;
        _readDue = readDue;
        _readSkills = readSkills;
        _runOnTick = runOnTick;
    }

    public ServerPage Page() => new("abilityguide", "Ability Guide",
        "Every class ability: what it does by rank and what your skills add to it (RynthDreamWeave).", Draw);

    private void Draw()
    {
        if (!_active())
        {
            SafeImGui.TextWrapped("This page is for DreamWeave. RynthCore doesn't see this world as DreamWeave "
                                  + "(check RynthCore Options > Diagnostics, or /rserver info).");
            return;
        }
        if (!_example && _readDue()) _runOnTick(_readSkills);
        SkillsSheet sheet = _sheet();

        Header(sheet);
        string needle = _search.Trim();
        int shown = 0;
        foreach (GuideClass cls in Enum.GetValues<GuideClass>())
        {
            if (_classFilter >= 0 && (int)cls != _classFilter) continue;
            var list = AbilityGuide.All.Where(a => a.Class == cls && Matches(a, needle)).ToList();
            if (list.Count == 0) continue;
            shown += list.Count;
            if (_openAll) ImGui.SetNextItemOpen(true, ImGuiCond.Always);
            else ImGui.SetNextItemOpen(needle.Length > 0 || _classFilter >= 0, ImGuiCond.Appearing);
            if (!ImGui.CollapsingHeader($"{AbilityGuide.ClassName(cls)}  ({list.Count})##dw_ag_c_{(int)cls}")) continue;
            int tier = 0;
            foreach (GuideAbility a in list)
            {
                if (a.Tier != tier)
                {
                    tier = a.Tier;
                    SafeImGui.TextDisabled($"Tier {tier}" + (tier == 1 ? " (open)" : tier == 2 ? " (3 points earned, 5 spent in the class)" : " (8 points earned, 15 spent in the class)"));
                }
                Ability(a, sheet);
            }
        }
        if (shown == 0) SafeImGui.TextDisabled("No ability matches that.");

        ImGui.Spacing();
        if (needle.Length == 0 && _classFilter < 0) Passives();
        ImGui.Separator();
        SafeImGui.TextWrapped("These are DreamWeave's default numbers from its class ability code (the server snapshot of "
                              + "2026-11-02). If the server changes an ability or tunes a number, it differs from this page. "
                              + "Every ability here works against monsters only, never other players.");
    }

    // ── Top: whose numbers, search, class filter ────────────────────────

    private void Header(SkillsSheet sheet)
    {
        SafeImGui.TextWrapped("Each class ability has a skill that makes it stronger: its own bonus is multiplied by "
                              + "1 + (your skill / 100 x 0.09 if Trained, or x 0.14 if Specialized). An untrained skill adds nothing.");
        if (ImGui.RadioButton("My skills##dw_ag_mine", !_example)) _example = false;
        Tooltip("Reads your skill values (buffs included) and whether each is Trained or Specialized, as the Skills panel does.");
        ImGui.SameLine();
        if (ImGui.RadioButton("An example skill##dw_ag_ex", _example)) _example = true;
        if (_example)
        {
            ImGui.SameLine();
            ImGui.SetNextItemWidth(ImGui.GetFontSize() * 6f);
            int s = _exampleSkill;
            if (ImGui.InputInt("##dw_ag_exskill", ref s, 10, 50)) _exampleSkill = Math.Clamp(s, 0, 5000);
            Tooltip("The affinity skill's value for every ability on this page (its current, buffed value).");
            ImGui.SameLine();
            ImGui.Checkbox("Specialized##dw_ag_exspec", ref _exampleSpecialized);
        }
        else if (!sheet.HasNumbers)
            SafeImGui.TextDisabled("Your skills aren't read yet (they are read while this page is open).");

        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 14f);
        ImGui.InputText("Search##dw_ag_search", ref _search, 40);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 9f);
        string current = _classFilter < 0 ? "All classes" : AbilityGuide.ClassName((GuideClass)_classFilter);
        if (ImGui.BeginCombo("##dw_ag_class", current))
        {
            if (ImGui.Selectable("All classes", _classFilter < 0)) _classFilter = -1;
            foreach (GuideClass c in Enum.GetValues<GuideClass>())
                if (ImGui.Selectable(AbilityGuide.ClassName(c), (int)c == _classFilter)) _classFilter = (int)c;
            ImGui.EndCombo();
        }
        Tooltip("Searches names, what they do, and their skills (try \"Item Tinkering\", \"shield\" or \"heal\").");
        ImGui.SameLine();
        ImGui.Checkbox("Open all##dw_ag_openall", ref _openAll);
        Tooltip("Opens every class and every ability at once.");
        ImGui.Spacing();
    }

    private static bool Matches(GuideAbility a, string needle)
    {
        if (needle.Length == 0) return true;
        return a.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)
               || a.Summary.Contains(needle, StringComparison.OrdinalIgnoreCase)
               || (a.Skill?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false)
               || a.Rows.Any(r => r.Label.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    // ── One ability ────────────────────────────────────────────────────

    private void Ability(GuideAbility a, SkillsSheet sheet)
    {
        string skills = string.Join(" + ", a.Skills());
        string head = $"{a.Name}  -  {a.MaxRank} rank{(a.MaxRank == 1 ? "" : "s")}, {a.CostText}"
                      + (skills.Length > 0 ? $"  -  {skills}" : "") + $"##dw_ag_a_{a.Class}_{a.Name}";
        if (_openAll) ImGui.SetNextItemOpen(true, ImGuiCond.Always);
        if (!ImGui.TreeNode(head)) return;
        SafeImGui.TextWrapped(a.Summary);

        // One standing per skill the ability reads (its own, and any a row names).
        var standing = new Dictionary<string, GuideAffinity>(StringComparer.OrdinalIgnoreCase);
        foreach (string skill in a.Skills())
        {
            GuideAffinity aff = Standing(skill, sheet, out string line);
            standing[skill] = aff;
            if (line.Length > 0) SafeImGui.TextColored(aff.Skill > 0 ? Good : Warn, line);
        }
        if (a.Skill == null) SafeImGui.TextDisabled("No skill changes this ability.");

        if (a.Rows.Length > 0 && ImGui.BeginTable($"##dw_ag_t_{a.Class}_{a.Name}", a.MaxRank + 1,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch, 2.2f);
            for (int r = 1; r <= a.MaxRank; r++) ImGui.TableSetupColumn("Rank " + r.ToString(Inv));
            ImGui.TableHeadersRow();
            foreach (GuideRow row in a.Rows)
            {
                GuideAffinity aff = row.Scales ? standing.GetValueOrDefault(row.Skill ?? a.Skill ?? "", GuideAffinity.None) : GuideAffinity.None;
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                SafeImGui.TextWrapped(row.Label);
                if (row.Note != null && ImGui.IsItemHovered()) SafeImGui.SetTooltip(row.Note);
                for (int r = 1; r <= a.MaxRank; r++)
                {
                    ImGui.TableNextColumn();
                    double bas = row.Base(r), with = row.At(r, aff);
                    if (row.Scales && aff.Skill > 0 && Math.Abs(with - bas) >= 0.005)
                        Wrapped(Good, row.Text(bas) + "\n-> " + row.Text(with));
                    else SafeImGui.TextWrapped(row.Text(bas));
                }
            }
            ImGui.EndTable();
        }
        if (a.Notes != null)
            foreach (string n in a.Notes) Wrapped(ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled], "- " + n);
        ImGui.TreePop();
    }

    /// <summary>The player's (or the example) standing in a skill, and the line that says it.</summary>
    private GuideAffinity Standing(string skill, SkillsSheet sheet, out string line)
    {
        if (_example)
        {
            var aff = new GuideAffinity(_exampleSkill, _exampleSpecialized);
            line = _exampleSkill > 0
                ? $"{skill} {_exampleSkill.ToString(Inv)} {(_exampleSpecialized ? "Specialized" : "Trained")}: x{aff.M.ToString("0.00", Inv)} on this ability's own bonus."
                : $"{skill} 0: no bonus.";
            return aff;
        }
        if (!sheet.HasNumbers) { line = $"{skill}: your skills aren't read yet."; return GuideAffinity.None; }
        SkillLine? s = GuideSkills.Find(sheet.Skills, skill);
        if (s == null) { line = $"{skill}: not found in your skills."; return GuideAffinity.None; }
        var mine = AbilityGuide.AffinityOf(s.Buffed, s.Class == SkillClass.Trained, s.Class == SkillClass.Specialized);
        line = mine.Skill > 0
            ? $"Your {skill}: {s.Buffed.ToString(Inv)} {(mine.Specialized ? "Specialized" : "Trained")}: x{mine.M.ToString("0.00", Inv)} on this ability's own bonus."
            : $"Your {skill} is {(s.Class == SkillClass.Untrained ? "untrained" : "not usable")}: no bonus (train it to scale this ability).";
        return mine;
    }

    // ── The generated passives ─────────────────────────────────────────

    private static void Passives()
    {
        if (!ImGui.CollapsingHeader("Passive abilities: Training, Enhanced stats and Ratings##dw_ag_passive")) return;
        foreach (string para in GuidePassives.Text)
            SafeImGui.TextWrapped(para);
    }

    /// <summary>Wrapped text in a colour (SafeImGui has TextWrapped and TextColored, not both).</summary>
    private static void Wrapped(Vector4 colour, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, colour);
        SafeImGui.TextWrapped(text);
        ImGui.PopStyleColor();
    }

    private static void Tooltip(string text)
    {
        if (ImGui.IsItemHovered()) SafeImGui.SetTooltip(text);
    }
}
