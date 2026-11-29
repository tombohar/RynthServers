// IltWikiUi.cs - The "Leaftide wiki quest guide" part of the ILT settings (2026-11-27).
//
// In /ilt settings (and the settings section RynthCore's Mini Remote shows): what the guide does, the
// wiki's address, the login name and the bot password (masked), Sign in / Sign out, the status line,
// Refresh guide and the once-a-day switch. Buttons only queue requests (IltWikiGuide runs them on the
// tick). The password box is emptied as soon as Sign in is pressed. Render thread only.
using System.Numerics;
using ImGuiNET;
using RynthCore.Plugin.Shared;

namespace RynthCore.Plugin.RynthILT.IltWiki;

internal sealed class IltWikiUi
{
    private static readonly Vector4 Teal = new(0.30f, 0.85f, 0.80f, 1f);
    private static readonly Vector4 Mute = new(0.60f, 0.62f, 0.66f, 1f);

    private readonly IltWikiGuide _guide;
    private string _address = string.Empty;
    private string _user = string.Empty;
    private string _password = string.Empty;
    private bool _addressTaken;

    public IltWikiUi(IltWikiGuide guide) => _guide = guide;

    public void Render()
    {
        if (!_addressTaken)
        {
            _address = _guide.Address;
            _addressTaken = true;
        }
        // Open at first: the opt-in is what RynthOracle's "Its settings" brings the player here for.
        if (!ImGui.CollapsingHeader("Leaftide wiki quest guide##iltwiki", ImGuiTreeNodeFlags.DefaultOpen)) return;

        ImGui.PushStyleColor(ImGuiCol.Text, Mute);
        ImGui.TextWrapped("Off until you sign in. With your own Leaftide wiki login, RynthILT reads the wiki's quest pages for "
                          + "RynthOracle's Guide tab. Every wiki page needs a login, so use a bot password: on the wiki, open "
                          + "Special:BotPasswords, make one with only \"Basic rights\", and type the login name it shows "
                          + "(YourName@botname) and its password here. The login stays on this PC, encrypted for your Windows "
                          + "user; Sign out deletes it and the saved guide. The wiki is read gently (seconds between requests, "
                          + "only pages edited since the last read).");
        ImGui.PopStyleColor();

        bool signedIn = _guide.SignedIn;
        bool running = _guide.Running;
        if (signedIn) _address = _guide.Address;

        ImGui.BeginDisabled(signedIn);
        ImGui.SetNextItemWidth(320);
        ImGui.InputTextWithHint("Wiki address##iltwikiaddr", "https://... (the wiki's address)", ref _address, (uint)WikiAddress.MaxLength);
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(signedIn ? "Sign out to change the address." : "The wiki's address (its home page, index.php or api.php). RynthILT has none built in.");
        if (!signedIn)
        {
            ImGui.SetNextItemWidth(220);
            ImGui.InputTextWithHint("Login name##iltwikiuser", "YourName@botname", ref _user, (uint)IltWikiGuide.MaxUserLength);
            ImGui.SetNextItemWidth(220);
            ImGui.InputTextWithHint("Bot password##iltwikipw", "the bot password", ref _password, (uint)IltWikiGuide.MaxPasswordLength,
                ImGuiInputTextFlags.Password);
        }
        ImGui.EndDisabled();

        if (!signedIn)
        {
            ImGui.BeginDisabled(running);
            if (ImGui.Button("Sign in##iltwikisignin"))
            {
                _guide.RequestSignIn(_address, _user, _password);
                _password = string.Empty;
            }
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("Tries the login on the wiki first; only a login that works is saved, then the guide is read.");
        }
        else
        {
            SafeImGui.TextColored(Teal, "Signed in as " + _guide.User);
            ImGui.SameLine();
            if (ImGui.Button("Sign out##iltwikisignout")) _guide.RequestSignOut();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Stops a read and deletes the saved login and the saved guide from this PC.");
        }

        SafeImGui.TextWrapped("Status: " + _guide.Status);

        ImGui.BeginDisabled(!signedIn || running);
        if (ImGui.Button("Refresh guide##iltwikirefresh")) _guide.RequestRefresh();
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Reads the wiki again now (only pages edited since the last read; at most every 5 minutes).");
        ImGui.SameLine();
        bool daily = _guide.Daily;
        if (ImGui.Checkbox("Read again at login once a day##iltwikidaily", ref daily)) _guide.RequestDaily(daily);
    }
}
