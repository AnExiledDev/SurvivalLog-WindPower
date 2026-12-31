using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using ExiledToolkit.Game;
using WindPower.Core;
using Il2CppFurnitures = Il2CppSystem.Collections.Generic.List<GameCore.HotUpdate.Battle.Logic.Furniture>;

namespace WindPower.Adapters;

/// <summary>
/// The turbines are wind generators to the game (see <see cref="TurbineRows"/>), so the game works out their
/// power, counts it and shows it by itself, exactly as it does for its own. These hooks only step in when a setting or
/// another mod asks for different power (see <see cref="IsGamePower"/>): they add the difference to the city's supply
/// and correct the power panel and the power hover. The hover is always moved down to the turbine's foot, since the
/// game puts it over the top, which is off screen when zoomed in on a tall turbine. Every target was checked in
/// GameAssembly.dll: no relative jump or call in its first 14 bytes. A hook that fails reports once and lets the
/// game's answer through.
/// </summary>
internal static class WindPatches
{
    private const float WindCheckSeconds = 1f;
    private const string RatedKey = "ConstantText_Text_SR_Web_GeneratorFloatPopup_1";
    private const string NoWindKey = "ConstantText_Text_SR_Web_CoreUI1_131";

    /// <summary>How far above the turbine's foot the power hover points: about a person's chest.</summary>
    private const float HoverAboveFoot = 1.2f;

    private const string IfMissed = "a turbine's power may not count or may not show";

    /// <summary>Whether each turbine stands on the 2F terrace, by instance id; emptied with every weather read.</summary>
    private static readonly Dictionary<long, bool> OnTerrace = new();

    private static PatchKit? _hooks;
    private static readonly Dictionary<string, int> PowerById = new();
    private static int _weatherId = -1;
    private static string _weatherName = "";
    private static float _windReadAt = float.MinValue;
    private static int _gameSeconds;
    private static float _boost = 1f;
    private static float _calm;

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(WindPatches), typeof(PowerManager), "CalculateGeneration", postfix: nameof(AddWindPower), consequence: IfMissed);
        hooks.Patch(typeof(WindPatches), typeof(PowerManager), "BuildHoverFloatData", postfix: nameof(ShowWindInPowerHover), consequence: IfMissed);
        hooks.Patch(typeof(WindPatches), typeof(PowerManager), "CollectFacilitiesJson", postfix: nameof(ShowWindInPowerPanel), consequence: IfMissed);
    }

    /// <summary>
    /// The wind's share of the rating now: the game's wind as it is, or the Weather settings' average, risen or fallen
    /// with the hour (see <see cref="WindVariation"/>). With no weather (the main menu) it is still.
    /// </summary>
    public static float Wind()
    {
        var id = WeatherId();

        return id < 0 ? 0f : WindVariation.Share(WeatherShare(id), WindSettings.SwingPercent, _gameSeconds);
    }

    /// <summary>
    /// The weather's average share, from the game's wind or from the Weather settings (UseGameWind), with any
    /// calm wind another mod gives (see <see cref="WindBoosts.AddCalm"/>).
    /// </summary>
    internal static float WeatherShare(int weatherId)
    {
        WeatherId();

        return WindSettings.UseGameWind
            ? WindOutput.Share(weatherId, GameShare, _calm)
            : WindOutput.Share(weatherId, WindSettings.WeatherPercents, _calm);
    }

    private static float GameShare(int weatherId) => WindOutput.GameShare(GameWindValue(weatherId));

    /// <summary>The game's wind value for a weather; a weather the table lacks is still air.</summary>
    private static float GameWindValue(int weatherId)
    {
        var table = GameSingleton.Existing<ConfigManager>()?._Config_Weather_Dict;

        return table != null && table.TryGetValue(weatherId, out var row) && row != null ? row.WindValue : 0f;
    }

    /// <summary>The weather's Config_Weather id and the game clock, read at most once a second; -1 when there is no weather.</summary>
    private static int WeatherId()
    {
        var now = WindTicker.Now;

        if (now - _windReadAt < WindCheckSeconds && now >= _windReadAt) return _weatherId;

        _windReadAt = now;
        _weatherId = -1;
        _weatherName = "";
        OnTerrace.Clear();
        _boost = WindBoosts.Factor();
        _calm = WindBoosts.CalmShare();

        var weather = GameSingleton.Existing<BattleLogicWorld>()?._WeatherManager;

        if (weather == null) return _weatherId;

        _weatherId = weather.GetWeatherConfigId();
        _gameSeconds = GameSingleton.Existing<BattleLogicWorld>()?._GameTimeManager?.GetTotalSeconds() ?? 0;

        // Read the table directly: Get_Config_Weather logs an error for an id it does not have, and the id is 0
        // until the game picks a weather (and after GmResetWeather), so asking it once a second filled the console.
        var table = GameSingleton.Existing<ConfigManager>()?._Config_Weather_Dict;

        if (table != null && table.TryGetValue(_weatherId, out var row) && row != null) _weatherName = Local(row.Name, row.Name_Local ?? "");

        return _weatherId;
    }

    /// <summary>The weather now, for the test buttons: its id (-1 when there is none) and its name.</summary>
    internal static (int Id, string Name) Weather() => (WeatherId(), _weatherName);

    /// <summary>The game clock the wind follows, in game seconds, for the test buttons' forecast.</summary>
    internal static double GameSeconds()
    {
        WeatherId();

        return _gameSeconds;
    }

    /// <summary>The wind as a whole percent of the rating, for the weather tooltip; -1 when there is no weather.</summary>
    public static int WindPercent() => WeatherId() < 0 ? -1 : WindOutput.Percent(Wind());

    /// <summary>
    /// The turbine's rating with every other mod's multiplier on it (see <see cref="WindBoosts"/>), read with the
    /// weather once a second.
    /// </summary>
    internal static float Rated(TurbineKind kind)
    {
        WeatherId();

        return WindSettings.Of(kind).RatedPower * _boost;
    }

    /// <summary>Whether the turbines make just what the game works out for them, so there is nothing to add or correct.</summary>
    private static bool IsGamePower()
    {
        WeatherId();

        return WindOutput.IsGamePower(WindSettings.UseGameWind, WindSettings.TerracePercent, _boost, _calm);
    }

    /// <summary>A turbine's rating with its upgrades on it.</summary>
    private static float Rated((TurbineKind Kind, int Steps) turbine) => Rated(turbine.Kind) * TurbineUpgrades.Factor(turbine.Steps, WindSettings.Upgrades.Percents);

    private static float Power(Furniture furniture, (TurbineKind Kind, int Steps) turbine) => WindOutput.Power(Rated(turbine), Wind(), IsOnTerrace(furniture), WindSettings.TerracePercent);

    /// <summary>The power row the game reads for a turbine's furniture row, or null while the tables are not there.</summary>
    private static Config_FurnitureElectrical? RowOf(int furnitureId)
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var (pieces, table) = (config?._Config_Furniture_Dict, config?._Config_FurnitureElectrical_Dict);

        if (pieces == null || table == null || !pieces.TryGetValue(furnitureId, out var piece) || piece == null) return null;

        return table.TryGetValue(piece.ElectricalFurnitureID, out var row) ? row : null;
    }

    /// <summary>
    /// The wind the game uses this moment. Not the once-a-second reading: what the game already counted is taken off
    /// again, and an old reading would take off the wrong amount when the weather changes.
    /// </summary>
    private static float GameWindNow() => GameSingleton.Existing<BattleLogicWorld>()?._WeatherManager is { } weather ? GameWindValue(weather.GetWeatherConfigId()) : 0f;

    /// <summary>Whether the turbine's furniture spot is on the 2F terrace, asked once a second at most per turbine.</summary>
    private static bool IsOnTerrace(Furniture furniture)
    {
        var id = furniture.InstanceId;

        if (OnTerrace.TryGetValue(id, out var isOnTerrace)) return isOnTerrace;

        var slot = AgentTools.GetAgentComponent<SlotComponent>(furniture)?.SlotName;
        var config = GameSingleton.Existing<ConfigManager>();

        isOnTerrace = !string.IsNullOrEmpty(slot) && config != null && config.GetMapSlotRoomByName(slot) == TurbineRows.TerraceRoom;
        OnTerrace[id] = isOnTerrace;

        return isOnTerrace;
    }

    private static void AddWindPower(Il2CppFurnitures __0, ref float __result)
    {
        try
        {
            if (__0 == null || IsGamePower()) return;

            var gameWind = GameWindNow();

            for (var i = 0; i < __0.Count; i++)
                if (__0[i] is { } furniture && TurbineUpgrades.OursAt(furniture.AgentConfigId) is { } turbine && RowOf(furniture.AgentConfigId) is { } row && PowerManager.IsWindExposed(furniture, row))
                    __result += Power(furniture, turbine) - gameWind * row.BasePower;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("adding the turbines' wind power to the power supply", ex);
        }
    }

    private static void ShowWindInPowerHover(Furniture __0, Config_FurnitureElectrical __2, SolarFloatData __result)
    {
        (TurbineKind Kind, int Steps)? found;

        try
        {
            found = __2 == null ? null : TurbineUpgrades.OursByPower(__2.ID);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("showing a turbine's wind power in the power hover", ex);
            return;
        }

        try
        {
            if (found is not { } turbine || __result == null || __0 == null) return;

            if (!IsGamePower() && PowerManager.IsWindExposed(__0, __2)) ShowPowerInHover(__0, turbine, __result);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("showing a turbine's wind power in the power hover", ex);
        }

        try
        {
            if (found != null && __result != null && __0 != null) PointHoverAtFoot(__0, __result);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving the power hover to a turbine's foot", ex);
        }
    }

    private static void ShowPowerInHover(Furniture furniture, (TurbineKind Kind, int Steps) turbine, SolarFloatData hover)
    {
        var rated = Rated(turbine);
        var share = Wind();
        var isOnTerrace = IsOnTerrace(furniture);
        var power = WindOutput.Power(rated, share, isOnTerrace, WindSettings.TerracePercent);

        hover.PowerCur = WindOutput.Shown(power);
        hover.NoteText = share <= 0f
            ? Local(NoWindKey, "No wind")
            : WindOutput.Note(Local(RatedKey, "Rated {0}"), Local(TurbineRows.TerraceNoteKey, Texts.TerraceNote.En), _weatherName, rated, share, isOnTerrace, WindSettings.TerracePercent);
        hover.IsIdle = power <= 0f;
    }

    /// <summary>Where the game's sum puts the hover, measured from the turbine's foot instead of its head bar.</summary>
    private static void PointHoverAtFoot(Furniture furniture, SolarFloatData hover)
    {
        var model = GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager?.GetAgentModelByLogicInstanceId(furniture.InstanceId);
        var foot = model?.Obj;
        var camera = UnityEngine.Camera.main;

        if (foot == null || camera == null) return;

        var point = camera.WorldToViewportPoint(foot.transform.position + UnityEngine.Vector3.up * HoverAboveFoot);

        if (point.z <= 0f) return;

        hover.ScreenX = Math.Clamp(point.x, 0f, 1f);
        hover.ScreenY = Math.Clamp(1f - point.y, 0f, 1f);
    }

    /// <summary>Every furniture row of the mod's turbines, with upgrades and without.</summary>
    private static readonly int[] OurFurniture = TurbineUpgrades.All.Where(target => target.Kind != null).SelectMany(target => target.UpgradedRows.Prepend(target.Furniture)).ToArray();

    /// <summary>The total is taken by its name, so an argument the game adds in front of it cannot take its place.</summary>
    private static void ShowWindInPowerPanel(ref int genRowSum, ref string __result)
    {
        try
        {
            if (string.IsNullOrEmpty(__result) || IsGamePower()) return;

            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;

            if (agents == null) return;

            var powerById = PowerById;

            powerById.Clear();

            foreach (var id in OurFurniture)
            {
                var turbines = agents.GetFurnituresByConfigId(id);

                if (turbines == null || turbines.Count == 0 || TurbineUpgrades.OursAt(id) is not { } found || RowOf(id) is not { } row) continue;

                for (var i = 0; i < turbines.Count; i++)
                    if (turbines[i] is { } turbine && PowerManager.IsWindExposed(turbine, row)) powerById[turbine.InstanceId.ToString()] = WindOutput.Shown(Power(turbine, found));
            }

            if (powerById.Count == 0) return;

            var (json, added) = WindOutput.Rewrite(__result, powerById, Wind() <= 0f);

            __result = json;
            genRowSum += added;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("showing the turbines' wind power in the power panel", ex);
        }
    }

    /// <summary>The word for a wind of this percent, in the player's language.</summary>
    internal static string StrengthWord(int percent)
    {
        var word = WindOutput.Strength(percent);

        return Local(word.Key, word.En);
    }

    /// <summary>The game's text for <paramref name="key"/> in the player's language, or <paramref name="fallback"/> when it has none.</summary>
    internal static string Local(string key, string fallback)
    {
        var text = string.IsNullOrEmpty(key) ? null : ConstantTextTools.GetLocalText(key);

        return string.IsNullOrEmpty(text) || text == key ? fallback : text;
    }
}
