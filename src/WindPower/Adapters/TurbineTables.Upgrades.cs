using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Upgrades;
using GameCore.HotUpdate;
using WindPower.Core;

namespace WindPower.Adapters;

/// <summary>The rows of upgraded turbines, and the Upgrade button on the ones with no upgrades.</summary>
internal sealed partial class TurbineTables
{
    private UpgradeSettings? _appliedUpgrades;

    /// <summary>What an upgraded row is written from. A later write makes a new one.</summary>
    private sealed record UpgradePlan(UpgradeTarget Target, UpgradeSettings Settings, UpgradeCosts Costs, int ReturnPercent, bool HasButton);

    /// <summary>
    /// Registers every turbine's upgrades and writes the rows the save uses. The upgrades are registered while they are
    /// turned off too, since a save can still hold upgraded turbines.
    /// </summary>
    private void WriteUpgrades(ConfigManager config, Tables tables, Dictionary<Table, ITableView> views, IReadOnlyList<TurbineSettings> settings, UpgradeSettings upgrades)
    {
        foreach (var target in TurbineUpgrades.All)
        {
            if (!tables.Furniture!.ContainsKey(target.Furniture) || !tables.Electrical!.ContainsKey(target.Electrical))
            {
                _log($"the {target.Name.En} is not in the game, so it cannot be upgraded");

                continue;
            }

            var costs = new UpgradeCosts(TurbineUpgrades.Options(target.Size), TurbineUpgrades.Costs(upgrades, target.Size), tables.Items!.ContainsKey);

            foreach (var (upgrade, problem) in costs.Problems) _log($"{target.Name.En}, {upgrade.Name.En}: {problem.Log}, so it takes its default materials");

            var rated = UpgradeSets.Rated(target, tables.Electrical[target.Electrical].BasePower);

            // The rows can be asked for while the set is being registered, so what they are made from comes first.
            var plan = new UpgradePlan(target, upgrades, costs, settings[0].ReturnPercent, upgrades.Enabled);
            var isAdded = UpgradeSets.Register(target, costs, upgrades, rated, levels => WriteUpgraded(plan, levels)) && FurnitureUpgrades.WriteButton(config);

            if (!isAdded) _log($"the Upgrade button could not be added, so the {target.Name.En} cannot be upgraded");

            ShowButton(tables, target, isAdded && upgrades.Enabled);

            if (!isAdded) continue;

            foreach (var levels in FurnitureUpgrades.RowsInUse(UpgradeSets.IdOf(target)).Skip(1))
                if (!WriteUpgraded(plan, levels, tables, views)) _log($"cannot add the {target.Name.En} with {levels[TurbineUpgrades.Track]} upgrades");
        }
    }

    /// <summary>Puts the Upgrade button in the menu of a turbine with no upgrades, or takes it out.</summary>
    private static void ShowButton(Tables tables, UpgradeTarget target, bool isShown)
    {
        var row = tables.Furniture![target.Furniture];

        row.FurnitureFunc = RowFields.ToList(TurbineUpgrades.Buttons(ToArray(row.FurnitureFunc), FurnitureUpgrades.ButtonId, isShown));

        if (target.Kind == null && isShown)
            Claims.AddedTo(Plugin.Guid, nameof(Config_Furniture), target.Furniture, nameof(Config_Furniture.FurnitureFunc), new[] { FurnitureUpgrades.ButtonId });
    }

    /// <summary>Exiled's Toolkit asks for a row when a turbine gets upgrades nobody in this save had yet.</summary>
    private bool WriteUpgraded(UpgradePlan plan, UpgradeLevels levels)
    {
        var config = GameSingleton.Existing<ConfigManager>();

        if (config == null) return false;

        var tables = new Tables(config);

        return tables.HasRows && WriteUpgraded(plan, levels, tables, ViewsOf(tables));
    }

    private bool WriteUpgraded(UpgradePlan plan, UpgradeLevels levels, Tables tables, Dictionary<Table, ITableView> views)
    {
        var target = plan.Target;
        var steps = levels[TurbineUpgrades.Track];

        // The row with no upgrades is the turbine's plain one, which is there already.
        if (steps == 0) return true;

        if (!tables.Furniture!.ContainsKey(target.Furniture) || !tables.Electrical!.ContainsKey(target.Electrical)) return false;

        var plain = tables.Furniture[target.Furniture];
        var givenBack = ToArray(plain.RemoveGet).Concat(plan.Costs.GivenBack(levels, plan.ReturnPercent)).ToArray();
        var buttons = TurbineUpgrades.Buttons(ToArray(plain.FurnitureFunc), FurnitureUpgrades.ButtonId, plan.HasButton);
        var rows = TurbineUpgrades.Rows(target, steps, plan.Settings.Percents, tables.Electrical[target.Electrical].BasePower, givenBack, buttons);

        if (rows.Any(row => views[row.Table].SlotAt(row.Id, _ours) == Slot.Stock)) return false;

        foreach (var row in rows)
        foreach (var reason in views[row.Table].Write(row, _ours))
            _log($"{target.Name.En} upgrade field not set: {reason}");

        return true;
    }
}
