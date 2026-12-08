// The page record of Plugins\Shared\ServerPack\ServerPackPages.cs, alone: that file drags in the whole server model.
namespace RynthCore.Plugin.ServerPack;

internal sealed record ServerPage(string Id, string Label, string Tooltip, Action Draw);
