using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using WindPower.Core;

namespace WindPower.Adapters;

/// <summary>Hands the turbines' upgrades to Exiled's Toolkit, which has the button, the screen and the saves.</summary>
internal static class UpgradeSets
{
    /// <summary>A name for each set that no other mod uses. Saved, so it never changes.</summary>
    public static string IdOf(UpgradeTarget target) => "windpower." + target.Id;

    /// <summary>A turbine's power in full wind with no upgrades. The game's generators have it in their power rows.</summary>
    /// <param name="basePower">BasePower in the game's row.</param>
    public static float Rated(UpgradeTarget target, float basePower) => target.Kind is { } kind ? WindSettings.Of(kind).RatedPower : WindOutput.Rated(basePower);

    public static bool Register(UpgradeTarget target, UpgradeCosts costs, UpgradeSettings settings, float rated, Func<UpgradeLevels, bool> writeRows) => FurnitureUpgrades.Register(new UpgradeSet
    {
        Guid = Plugin.Guid,
        Id = IdOf(target),
        Title = target.Name,
        FirstFurnitureId = target.FirstRow,
        BaseFurnitureId = target.Furniture,
        StockFurnitureId = target.SavedAs,
        Tracks = TurbineUpgrades.Tracks(costs),
        Level = Level,
        LevelText = Texts.Upgrades.Level,
        Yours = Texts.Upgrades.Yours,
        Stats = levels => TurbineUpgrades.Stats(levels[TurbineUpgrades.Track], rated, settings.Percents),
        WriteRows = writeRows,
        Changed = (instanceId, _, after) => UpgradeModels.Refresh(instanceId, after.FurnitureId),
        SavesAsStock = () => UninstallPrep.IsOn,
    });

    private static int Level() => GameSingleton.Existing<BattleLogicWorld>()?._ProficiencyManager?.GetLevel(ProficiencyType.Production) ?? 0;
}
