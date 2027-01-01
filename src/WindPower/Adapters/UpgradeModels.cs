using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Show;
using UnityEngine;
using WindPower.Core;

namespace WindPower.Adapters;

/// <summary>
/// Puts each upgrade's equipment at the foot of a turbine in the world, the game's two generators included. The parts
/// hang on the placed model, so the game shows, hides and lights them with the turbine.
/// </summary>
internal static class UpgradeModels
{
    private const string IfMissed = "upgraded wind turbines work but look the same as before";
    private const string Prefix = "WindUpgrade";

    // Made the first time a turbine has the part, then shared by every turbine.
    private static readonly Dictionary<(string Turbine, int Step), GameObject> Templates = new();
    private static Material[]? _materials;
    private static GameObject? _holder;
    private static Action<string> _log = _ => { };
    private static bool _hasFailed;

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;
        hooks.Patch(typeof(UpgradeModels), typeof(AgentModel), "CollectRenderersForFloorVisibility", prefix: nameof(ShowParts), consequence: IfMissed);
    }

    /// <summary>Shows a turbine that just got an upgrade with its new part.</summary>
    public static void Refresh(long instanceId, int furnitureId) => Try(() =>
    {
        if (GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(instanceId) is not { } model) return;

        model.configId = furnitureId;

        // The game looks for the model's renderers again, and that call dresses it.
        model.CollectRenderersForFloorVisibility();
    });

    /// <summary>
    /// The game calls this for every model it puts up. It uses models again for other pieces, so parts left from the
    /// last piece are hidden here too.
    /// </summary>
    /// <remarks>A plain try, no lambda: this runs for every model, and a lambda over the model would make garbage each time.</remarks>
    private static void ShowParts(AgentModel __instance)
    {
        if (_hasFailed) return;

        try
        {
            Dress(__instance);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void Dress(AgentModel model)
    {
        if (TurbineUpgrades.TargetAt(model.configId) is not { } found) return;

        var obj = model.Obj;

        if (obj == null) return;

        var parent = obj.transform;

        for (var step = 0; step < TurbineUpgrades.StepCount; step++)
        {
            var name = $"{Prefix}_{found.Target.Id}_{step}";
            var part = parent.Find(name);
            var isBought = step < found.Steps;

            if (part != null)
            {
                part.gameObject.SetActive(isBought);
            }
            else if (isBought && Template(found.Target.Id, step, obj) is { } template)
            {
                var made = UnityEngine.Object.Instantiate(template, parent);

                made.name = name;
                made.transform.localPosition = Vector3.zero;
                made.transform.localRotation = Quaternion.identity;
                SetLayer(made.transform, obj.layer);
                made.SetActive(true);
            }
        }
    }

    private static GameObject? Template(string turbine, int step, GameObject obj)
    {
        if (Templates.TryGetValue((turbine, step), out var known) && !known.WasCollected && known != null) return known;

        // The game's shader and settings come from a material that is already on the turbine.
        var stock = obj.GetComponentsInChildren<Renderer>(true).Select(renderer => renderer.sharedMaterial).FirstOrDefault(material => material != null);

        if (stock == null) return null;

        _materials ??= UpgradeParts.Materials.Select(material => TurbineModel.MakeMaterial(stock, material, Array.Empty<byte[]>())).ToArray();

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("WindPower upgrades");
            _holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_holder);
        }

        var part = new GameObject($"{Prefix}_{turbine}_{step}");

        part.transform.SetParent(_holder.transform, false);

        foreach (var mesh in UpgradeParts.Meshes(step, UpgradeParts.Spots[turbine][step]))
            TurbineModel.MakeMesh(part.transform, UpgradeParts.Materials[mesh.Material].Name, mesh, _materials[mesh.Material], obj.layer);

        return Templates[(turbine, step)] = part;
    }

    private static void SetLayer(Transform part, int layer)
    {
        part.gameObject.layer = layer;

        for (var i = 0; i < part.childCount; i++) SetLayer(part.GetChild(i), layer);
    }

    private static void Try(Action work)
    {
        try
        {
            work();
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void Fail(Exception ex)
    {
        if (!_hasFailed) _log($"the upgrade parts on the turbines could not be shown, the upgrades still work: {ex}");

        _hasFailed = true;
    }
}
