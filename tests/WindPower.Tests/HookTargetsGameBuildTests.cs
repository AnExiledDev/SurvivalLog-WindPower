using Xunit;

namespace WindPower.Tests;

/// <summary>
/// Every hook the mod places is on a game method the game still runs, and takes the arguments that method has now.
/// Two game updates broke hooks without an error: 1.2.24311 moved the power hover to a new method and kept the old one
/// with nothing calling it, and 1.2.25264 put a new argument in front of the one the power panel's hook changes.
/// Tagged GameBuild so update-check.py runs it after every game update.
/// </summary>
[Trait("Category", "GameBuild")]
public class HookTargetsGameBuildTests
{
    [Fact]
    public void EveryHookIsOnAMethodTheGameRunsAndTakesItsArguments()
    {
        var (hooks, unread) = ModHooks.InMod();

        Assert.Empty(unread);
        Assert.Contains(hooks, hook => hook.Method == "CalculateGeneration");
        Assert.Contains(hooks, hook => hook.Method == "BuildHoverFloatData");
        Assert.Contains(hooks, hook => hook.Method == "CollectFacilitiesJson");
        Assert.Empty(hooks.SelectMany(Problems));
    }

    [Fact]
    public void AHookOnAMethodNothingCallsIsCaught()
    {
        const string source = """
            hooks.Patch(typeof(Old), typeof(PowerManager), "BuildSolarFloatData", postfix: nameof(Show), consequence: IfMissed);
            private static void Show(Furniture __0, SolarFloatData __result)
            """;

        Assert.NotEmpty(Problems(Assert.Single(ModHooks.In(source).Hooks)));
    }

    [Theory]
    [InlineData("ref int __0")]
    [InlineData("int genRowSum")]
    [InlineData("ref float genRowSum")]
    [InlineData("ref int total")]
    [InlineData("ref int __5")]
    [InlineData("ref int __result")]
    public void AHookThatTakesTheWrongArgumentIsCaught(string argument)
    {
        var source = $"""
            hooks.Patch(typeof(Old), typeof(PowerManager), "CollectFacilitiesJson", postfix: nameof(Show), consequence: IfMissed);
            private static void Show({argument})
            """;

        Assert.NotEmpty(Problems(Assert.Single(ModHooks.In(source).Hooks)));
    }

    // Read in 1.2.25264: CalcWindOutput is called by the supply, the hover, an old hover nothing uses, the power panel,
    // the achievement in SettlePower, and three that turn the blades. BuildHoverFloatData has three callers, but the
    // interop DLL counts two and leaves out SendSolarHover. A different number means the game shows or counts wind
    // somewhere new: read the callers, see whether a hook must move, then change the number here.
    [Theory]
    [InlineData("CalcWindOutput", 8)]
    [InlineData("CalculateGeneration", 3)]
    [InlineData("BuildHoverFloatData", 2)]
    [InlineData("CollectFacilitiesJson", 1)]
    public void TheGameWorksOutWindInTheSamePlaces(string method, int callers)
    {
        Assert.Equal(callers, Assert.Single(GameTypes.Methods("PowerManager", method)).Callers);
    }

    private static IEnumerable<string> Problems(ModHook hook)
    {
        var name = hook.Type + "." + hook.Method;
        var methods = GameTypes.Methods(hook.Type, hook.Method).Where(method => hook.Overload == null || method.Parameters.Select(parameter => parameter.Type).SequenceEqual(hook.Overload)).ToList();

        if (methods.Count != 1) return new[] { $"{name}: the game has {methods.Count} methods like that, not 1" };

        var target = methods[0];
        var problems = hook.Parameters.Select(parameter => Problem(hook, target, parameter)).OfType<string>().Select(problem => $"{name}: {problem}").ToList();

        // Calls to a virtual method go through the base class, so they are not counted on it.
        if (target.Callers == 0 && !target.IsVirtual) problems.Add($"{name}: nothing in the game calls it");

        return problems;
    }

    private static string? Problem(ModHook hook, GameMethod target, HookParameter parameter)
    {
        if (parameter.Name == "__instance") return parameter.Type == hook.Type ? null : $"__instance is a {hook.Type}, not a {parameter.Type}";
        if (parameter.Name == "__result") return parameter.Type == target.Returns ? null : $"it returns {target.Returns}, not {parameter.Type}";

        var argument = parameter.Name.StartsWith("__")
            ? target.Parameters.ElementAtOrDefault(int.Parse(parameter.Name[2..]))
            : target.Parameters.FirstOrDefault(candidate => candidate.Name == parameter.Name);

        if (argument == null) return $"it has no argument {parameter.Name}";
        if (argument.Type != parameter.Type) return $"{parameter.Name} is a {argument.Type}, not a {parameter.Type}";

        return argument.IsByRef == parameter.IsByRef ? null : $"{parameter.Name} is {(argument.IsByRef ? "" : "not ")}passed by reference";
    }
}
