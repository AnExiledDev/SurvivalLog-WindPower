using System;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using ExiledToolkit.Game;
using WindPower.Core;
using Il2CppAgentSaves = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.AgentSave>;

namespace WindPower.Adapters;

/// <summary>
/// Saves each turbine as the stock solar panel it copies and turns it back on load (see <see cref="SaveTwin"/>). The
/// furniture and packed-furniture saves are hooked after they write their ids; the load is hooked where the game
/// gathers a chapter's saves before creating them; moving furniture between chapters clones a save without its name,
/// so the clone gets the marker back. Every target was checked in GameAssembly.dll: no relative jump or call in its
/// first 14 bytes.
/// </summary>
internal static class SavePatches
{
    private const string IfMissed = "turbines may not save as solar panels";

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SavePatches), typeof(Furniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(BagFurniture), "SaveGame", postfix: nameof(SaveAsStock), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "DeduplicateAgentSavesForLoad", prefix: nameof(LoadAsTurbine), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(GameSaveManager), "CloneAgentSave", postfix: nameof(KeepMarkerOnClone), consequence: IfMissed);
        hooks.Patch(typeof(SavePatches), typeof(AgentManager), "SaveGame", new[] { typeof(SaveChildData), typeof(int) }, postfix: nameof(ChapterAsStock), consequence: IfMissed);
    }

    private static void SaveAsStock(AgentSave __0)
    {
        try
        {
            if (__0 == null) return;

            // This runs for every furniture on every save, so anything that is not a turbine stops here, before the name
            // and the rest are read.
            if (!TurbineRows.HasTurbine(__0.AgentConfigId, __0.IsBagFurniture, __0.BagFurnitureConfigId)) return;

            var fields = Read(__0);

            if (SaveTwin.ToStock(ref fields, TurbineRows.All)) Write(__0, fields);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a turbine as its solar panel", ex);
        }
    }

    /// <summary>
    /// After a normal save every entry is a fresh one that is already a solar panel, so nothing changes. When SaveGame
    /// kept the list from the last load instead, its turbines become solar panels here.
    /// </summary>
    private static void ChapterAsStock(SaveChildData __0, int __1)
    {
        try
        {
            Il2CppAgentSaves? list = null;

            if (__0?._ChapterAgentMap_k__BackingField?.TryGetValue(__1, out list) != true || list == null) return;

            for (var i = 0; i < list.Count; i++)
                if (list[i] is { } save) SaveAsStock(save);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("saving a turbine as its solar panel", ex);
        }
    }

    private static void LoadAsTurbine(Il2CppAgentSaves __0)
    {
        try
        {
            if (__0 == null) return;

            var kinds = TurbineTables.Written;

            for (var i = 0; i < __0.Count; i++)
            {
                var save = __0[i];

                if (save == null) continue;

                var fields = Read(save);

                if (SaveTwin.FromStock(ref fields, kinds)) Write(save, fields);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("loading a solar panel back as a turbine", ex);
        }
    }

    private static void KeepMarkerOnClone(AgentSave __0, AgentSave __result)
    {
        try
        {
            if (__0?.Name != null && __result != null && __0.Name.StartsWith(SaveTwin.MarkerStart, StringComparison.Ordinal)) __result.Name = __0.Name;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping a turbine through a chapter move", ex);
        }
    }

    private static SaveTwin.Fields Read(AgentSave save) => new()
    {
        AgentConfigId = save.AgentConfigId,
        IsBagFurniture = save.IsBagFurniture,
        BagFurnitureConfigId = save.BagFurnitureConfigId,
        Name = save.Name,
    };

    private static void Write(AgentSave save, SaveTwin.Fields fields)
    {
        save.AgentConfigId = fields.AgentConfigId;
        save.BagFurnitureConfigId = fields.BagFurnitureConfigId;
        save.Name = fields.Name;
    }
}
