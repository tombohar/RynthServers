// Pictures of RynthDreamWeave's Ability Guide (see the csproj). Each picture is a fresh ImGui context sized like the
// DreamWeave window, the page drawn inside one window, rasterized in software. The skills are made up: a Specialized
// Item Tinkering, a Trained Magic Item Tinkering and Shield, an untrained Jump.
using System.Numerics;
using System.Runtime.InteropServices;
using ImGuiNET;
using RynthCore.Plugin.RynthDreamWeave;

namespace AbilityGuideShots;

internal static unsafe class Program
{
    private static int Main(string[] args)
    {
        string output = Path.GetFullPath(args.Length > 0 ? args[0] : "shots");
        Directory.CreateDirectory(output);

        var atlas = new ImFontAtlasPtr(ImGuiNative.ImFontAtlas_ImFontAtlas());
        atlas.AddFontDefault();
        atlas.GetTexDataAsRGBA32(out byte* pixels, out int aw, out int ah, out int _);
        atlas.SetTexID(1);

        SkillsSheet sheet = Sheet();
        bool read = false;
        var page = new AbilityGuidePage(() => true, () => sheet, () => false, () => read = true, a => a());

        Shot(output, "1-mine-collapsed", 560, 520, atlas, pixels, aw, ah, page, p => { });
        Shot(output, "2-mine-open-all", 560, 2600, atlas, pixels, aw, ah, page, p => p._openAll = true);
        Shot(output, "3-spellsword-runic-ward", 560, 520, atlas, pixels, aw, ah, page, p => { p._classFilter = (int)GuideClass.Spellsword; p._search = "Runic"; });
        Shot(output, "4-example-skill-400-spec", 560, 520, atlas, pixels, aw, ah, page, p => { p._example = true; p._exampleSkill = 400; p._exampleSpecialized = true; p._search = "Runic"; });
        Shot(output, "5-search-shield", 560, 700, atlas, pixels, aw, ah, page, p => { p._example = false; p._search = "shield"; p._openAll = true; });
        Shot(output, "6-archmage-open", 560, 1500, atlas, pixels, aw, ah, page, p => { p._search = ""; p._classFilter = (int)GuideClass.Archmage; p._openAll = true; });
        Console.WriteLine("pictures in " + output);
        return 0;
    }

    private static SkillLine Skill(string name, SkillClass c, int value)
        => new(1, name, 0, c, true, value, value, 0, 0, 0, false, false, false);

    private static SkillsSheet Sheet()
    {
        var skills = new List<SkillLine>
        {
            Skill("Item Tinkering", SkillClass.Specialized, 412), Skill("Magic Item Tinkering", SkillClass.Trained, 288),
            Skill("Shield", SkillClass.Trained, 240), Skill("Jump", SkillClass.Untrained, 0), Skill("War Magic", SkillClass.Specialized, 355),
            Skill("Item Enchantment", SkillClass.Trained, 301), Skill("Magic Defense", SkillClass.Trained, 260), Skill("Arcane Lore", SkillClass.Trained, 200),
            Skill("Mana Conversion", SkillClass.Specialized, 330), Skill("Armor Tinkering", SkillClass.Trained, 190),
        };
        return new SkillsSheet("Test", "", "", 285, 1, 1, 0, null, null, skills, false, 1);
    }

    private static void Shot(string output, string name, int width, int height, ImFontAtlasPtr atlas, byte* pixels, int aw, int ah,
        AbilityGuidePage page, Action<AbilityGuidePage> set)
    {
        page._example = false; page._exampleSkill = 200; page._exampleSpecialized = false; page._search = ""; page._classFilter = -1; page._openAll = false;
        set(page);
        IntPtr context = ImGui.CreateContext(atlas);
        ImGui.SetCurrentContext(context);
        ImGuiIOPtr io = ImGui.GetIO();
        io.NativePtr->IniFilename = null;
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.DisplaySize = new Vector2(width, height);
        io.DeltaTime = 1f / 60f;
        ImGui.StyleColorsDark();
        ImGui.GetStyle().WindowRounding = 0;

        // Two frames: the first lays the window out, the second is the picture (tables size on their second).
        for (int frame = 0; frame < 3; frame++)
        {
            ImGui.NewFrame();
            ImGui.SetNextWindowPos(Vector2.Zero);
            ImGui.SetNextWindowSize(new Vector2(width, height));
            ImGui.Begin("Ability Guide", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove);
            page.Page().Draw();
            ImGui.End();
            ImGui.Render();
            if (frame < 2) continue;
            var raster = new SoftRaster(width, height, 20, 20, 24);
            raster.SetAtlas(pixels, aw, ah);
            raster.Draw(ImGui.GetDrawData());
            raster.SavePng(Path.Combine(output, name + ".png"));
        }
        ImGui.DestroyContext(context);
    }
}
