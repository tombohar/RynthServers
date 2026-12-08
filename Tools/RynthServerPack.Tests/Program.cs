using RynthCore.RynthAiTests.Harness;

namespace RynthServerPack.Tests;

// Offline tests for the server plugins: the shared model and every server plugin's detection data.
//
// Run: dotnet run -c Release                 (all tests)
//      dotnet run -c Release -- host         (tests whose name contains "host")
internal static class Program
{
    private static int Main(string[] args)
    {
        var runner = new Runner();
        ServerPackModelTests.Register(runner);
        ServerProjectsTests.Register(runner);
        ServerPackHooksTests.Register(runner);
        ConquestTests.Register(runner);
        AelrynthTests.Register(runner);
        VaultTests.Register(runner);
        QuestPackTests.Register(runner);
        LevistrasTests.Register(runner);
        ServerPackCommandsTests.Register(runner);
        DreamWeaveSkillsTests.Register(runner);
        DreamWeaveTests.Register(runner);
        DreamWeaveBoardsTests.Register(runner);
        DreamWeaveXpBonusTests.Register(runner);
        DreamWeaveAbilitiesTests.Register(runner);
        DreamWeaveAbilityGuideTests.Register(runner);
        DreamWeaveAbilityGuideArcherRogueTests.Register(runner);
        DreamWeaveAbilityGuideVanguardBerserkerTests.Register(runner);
        DreamWeaveAbilityGuideArchmageVoidTests.Register(runner);
        DreamWeaveAbilityGuideBloodSpellswordTests.Register(runner);
        ServerWebOpenTests.Register(runner);
        ServerWebPanelTests.Register(runner);
        DreamWeaveWebTests.Register(runner);
        return runner.Run("RynthServerPack tests", args.Length > 0 ? args[0] : null);
    }
}
