using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;

namespace WindPower.Core;

/// <summary>What the player sets for the upgrades. A change replaces the whole record.</summary>
/// <param name="Enabled">Whether the Upgrade button is there. Turbines that already have upgrades keep them either way.</param>
/// <param name="Percents">How much each upgrade adds, in percent of the turbine's power with no upgrades.</param>
/// <param name="Costs">What the upgrades cost for each size, in the order of <see cref="TurbineUpgrades.Sizes"/>.</param>
public sealed record UpgradeSettings(bool Enabled, IReadOnlyList<int> Percents, IReadOnlyList<IReadOnlyList<UpgradeChoice>> Costs)
{
    public static readonly UpgradeSettings Defaults = new(
        true,
        Enumerable.Repeat(TurbineUpgrades.DefaultPercent, TurbineUpgrades.StepCount).ToArray(),
        TurbineUpgrades.Sizes.Select(size => (IReadOnlyList<UpgradeChoice>)TurbineUpgrades.Options(size).Select(option => new UpgradeChoice(option.Materials, option.Level)).ToArray()).ToArray());
}

/// <summary>One turbine that takes upgrades: one of the mod's three, or one of the game's two Wind Generators.</summary>
/// <param name="Id">Saved with every upgraded turbine, so it never changes.</param>
/// <param name="FirstRow">Its upgraded rows are the three after this one, in the furniture table and in the power table. Never changes either.</param>
/// <param name="Furniture">The furniture row with no upgrades.</param>
/// <param name="Electrical">The power row with no upgrades.</param>
/// <param name="SavedAs">The game's furniture an upgraded one is saved as, so a save still loads without the mod.</param>
/// <param name="Kind">The mod's turbine, or null for the game's.</param>
public sealed record UpgradeTarget(string Id, Phrase Name, string Size, int FirstRow, int Furniture, int Electrical, int SavedAs, TurbineKind? Kind)
{
    public IEnumerable<int> UpgradedRows => Enumerable.Range(FirstRow + 1, TurbineUpgrades.StepCount);

    /// <summary>How many upgrades the furniture or power row stands for, or -1 when it isn't one of this turbine's upgraded rows.</summary>
    public int StepsOf(int row) => row > FirstRow && row <= FirstRow + TurbineUpgrades.StepCount ? row - FirstRow : -1;
}

/// <summary>
/// The upgrades every wind turbine takes, one after the other, each adding a share of the power it makes with none.
/// The game reads a turbine's power from its furniture row, so an upgraded turbine is the same furniture on a row of its own.
/// </summary>
public static class TurbineUpgrades
{
    public const string Track = "power";
    public const int StepCount = 3;
    public const int DefaultPercent = 15;
    public const int MostPercent = 200;
    public const string Section = "Upgrades";

    /// <summary>The game's skills stop at this level.</summary>
    public const int TopLevel = 5;

    /// <summary>The setting names of the three, in the order they are built.</summary>
    public static readonly IReadOnlyList<string> StepIds = new[] { "ChargeController", "Transformer", "Flywheel" };

    public static readonly IReadOnlyList<Phrase> StepNames = new[] { Texts.Upgrades.Controller, Texts.Upgrades.Transformer, Texts.Upgrades.Flywheel };

    private static readonly Phrase[] StepTexts = { Texts.Upgrades.ControllerText, Texts.Upgrades.TransformerText, Texts.Upgrades.FlywheelText };

    public static readonly IReadOnlyList<string> Sizes = new[] { "Small", "Medium", "Large" };

    private static readonly Dictionary<string, string[]> Materials = new()
    {
        ["Small"] = new[] { "20104:2, 20210:1", "20004:3, 20104:3, 20210:1", "20004:4, 20103:2, 20373:1" },
        ["Medium"] = new[] { "20004:1, 20104:2, 20210:2", "20004:4, 20104:4, 20210:2", "20004:5, 20103:2, 20373:2" },
        ["Large"] = new[] { "20004:2, 20104:3, 20210:3", "20004:5, 20104:5, 20210:3", "20004:6, 20103:3, 20373:4" },
    };

    private static readonly int[] Levels = { 2, 3, 4 };

    /// <summary>The Wind Generators the game has: their furniture rows and power rows.</summary>
    public const int GameMediumFurniture = 40003;
    public const int GameSmallFurniture = 40004;
    public const int GameMediumElectrical = 20;
    public const int GameSmallElectrical = 21;

    public static readonly IReadOnlyList<UpgradeTarget> All = new[]
    {
        Ours(TurbineRows.Large, 910110),
        Ours(TurbineRows.Medium, 910120),
        Ours(TurbineRows.Small, 910130),
        new UpgradeTarget("game-medium", Texts.Upgrades.GameMedium, "Medium", 910140, GameMediumFurniture, GameMediumElectrical, GameMediumFurniture, null),
        new UpgradeTarget("game-small", Texts.Upgrades.GameSmall, "Small", 910150, GameSmallFurniture, GameSmallElectrical, GameSmallFurniture, null),
    };

    private static UpgradeTarget Ours(TurbineKind kind, int firstRow) =>
        new(kind.Size.ToLowerInvariant(), kind.DisplayName, kind.Size, firstRow, kind.Ids.Furniture, kind.Ids.Electrical, kind.Stock.Furniture, kind);

    /// <summary>The three upgrades with what they cost at first for turbines of one size.</summary>
    public static IReadOnlyList<UpgradeOption> Options(string size) =>
        StepIds.Select((id, i) => new UpgradeOption(Track, id, StepNames[i], StepTexts[i], Materials[size][i], Levels[i])).ToArray();

    /// <summary>The config section with the costs for one size, "SmallUpgrades".</summary>
    public static string CostSection(string size) => size + "Upgrades";

    public static IReadOnlyList<UpgradeChoice> Costs(UpgradeSettings settings, string size)
    {
        for (var i = 0; i < Sizes.Count; i++)
            if (Sizes[i] == size) return settings.Costs[i];

        throw new ArgumentException(size + " is not a turbine size", nameof(size));
    }

    public static IReadOnlyList<UpgradeTrack> Tracks(UpgradeCosts costs) => new[] { new UpgradeTrack(Track, Texts.Upgrades.Power, Icon, costs.Steps(Track)) };

    private const string Icon =
        "<svg viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M13 2L5 13h6l-1 9 8-12h-6z\"/></svg>";

    /// <summary>What a turbine's power is multiplied by: 1 with no upgrades, 1.45 with all three at 15%.</summary>
    public static float Factor(int steps, IReadOnlyList<int> percents) => 1f + percents.Take(Math.Max(0, steps)).Sum() / 100f;

    /// <summary>
    /// The mod's turbine a furniture row belongs to and how many upgrades it has, or null for any other furniture. The
    /// game's generators are left out, since the game counts their power itself.
    /// </summary>
    public static (TurbineKind Kind, int Steps)? OursAt(int furniture) => Find(furniture, target => target.Furniture);

    /// <summary>The same, by the power row.</summary>
    public static (TurbineKind Kind, int Steps)? OursByPower(int electrical) => Find(electrical, target => target.Electrical);

    private static (TurbineKind Kind, int Steps)? Find(int row, Func<UpgradeTarget, int> plain)
    {
        for (var i = 0; i < All.Count; i++)
        {
            if (All[i].Kind is not { } kind) continue;

            if (plain(All[i]) == row) return (kind, 0);

            if (All[i].StepsOf(row) is var steps and > 0) return (kind, steps);
        }

        return null;
    }

    /// <summary>The turbine a furniture row belongs to, the game's two included, and how many upgrades it has.</summary>
    public static (UpgradeTarget Target, int Steps)? TargetAt(int furniture)
    {
        for (var i = 0; i < All.Count; i++)
        {
            if (All[i].Furniture == furniture) return (All[i], 0);

            if (All[i].StepsOf(furniture) is var steps and > 0) return (All[i], steps);
        }

        return null;
    }

    /// <summary>The numbers on the upgrade screen.</summary>
    /// <param name="rated">The turbine's power in full wind with no upgrades.</param>
    public static IReadOnlyList<UpgradeStat> Stats(int steps, float rated, IReadOnlyList<int> percents)
    {
        var factor = Factor(steps, percents);
        var power = rated * factor;
        var boost = (int)Math.Round((factor - 1f) * 100f);

        return new[]
        {
            new UpgradeStat("power", Texts.Upgrades.FullWind, Texts.Upgrades.Number.With(Math.Round(power, 1).ToString("0.#", CultureInfo.InvariantCulture)), power),
            new UpgradeStat("boost", Texts.Upgrades.Boost, Texts.Upgrades.Percent.With(boost), boost),
        };
    }

    /// <summary>
    /// The power row and the furniture row of an upgraded turbine. Both copy the turbine with no upgrades. The power row
    /// comes first, since the furniture row points at it.
    /// </summary>
    /// <param name="basePower">BasePower in the power row with no upgrades.</param>
    /// <param name="givenBack">What taking it down gives back in all.</param>
    /// <param name="buttons">What its menu shows.</param>
    public static IReadOnlyList<RowPlan> Rows(UpgradeTarget target, int steps, IReadOnlyList<int> percents, float basePower, IReadOnlyList<int> givenBack, IReadOnlyList<int> buttons)
    {
        var id = target.FirstRow + steps;

        return new[]
        {
            new RowPlan(Table.Electrical, id, target.Electrical, new[]
            {
                new RowField("ID", id),
                new RowField("BasePower", basePower * Factor(steps, percents)),
            }),
            new RowPlan(Table.Furniture, id, target.Furniture, new[]
            {
                new RowField("ID", id),
                new RowField("ElectricalFurnitureID", id),
                new RowField("RemoveGet", givenBack.ToArray()),
                new RowField("FurnitureFunc", buttons.ToArray()),
                // One entry in the encyclopedia is enough, for the turbine with no upgrades.
                new RowField("InCodex", false),
            }),
        };
    }

    /// <summary>A menu's buttons with ours at the end, or without it.</summary>
    public static int[] Buttons(IReadOnlyList<int> buttons, int button, bool isShown)
    {
        var others = buttons.Where(id => id != button);

        return (isShown ? others.Append(button) : others).ToArray();
    }
}

/// <summary>The settings page's words for the upgrades. Mod Manager translates a whole description at once, so these aren't lines of their own.</summary>
public static class UpgradeNotes
{
    public static readonly Phrase LevelName = new("Production level", "生产等级");

    public static Phrase Power(Phrase upgrade) => new(
        $"How much power the {upgrade.En} upgrade adds, in percent of what the turbine makes with no upgrades. 0 adds nothing.",
        $"「{upgrade.Zh}」升级增加多少发电量，按风机未升级时发电量的百分比计。0 表示不增加。");
}
