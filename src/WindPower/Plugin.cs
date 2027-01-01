using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Upgrades;
using ExiledToolkit.Game;
using HarmonyLib;
using WindPower.Adapters;
using WindPower.Core;

namespace WindPower;

[BepInPlugin(Guid, "Wind Power", Version)]
[BepInDependency("com.dev.survivallog.exiledtoolkit", ">=0.55.0")]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.windpower";
    private const string Version = "0.13.1";

    public override void Load()
    {
        _uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Wind Power, then load your save. Every turbine package in the save, whether it's in a bag, in storage or on the floor, becomes the Solar Panel Package of its size and color, and the shops stop selling the turbines. Turbines you have placed, or packed back up where they stood, are already saved as solar panels, so they need nothing. The game's Wind Generators stay, without their upgrades. Then save the game, quit, and remove WindPower.dll. LogOutput.log lists what was changed. Turning this off again does not turn the packages back.\n" +
            "移除风力发电模组之前请先打开此项，然后读取存档。存档里的每个风机包裹，不管在背包、储物里还是地上，都会变成同尺寸、同颜色的太阳能板包裹，商店也不再出售风机。已安装的风机，和原地打包起来的风机，本来就按太阳能板保存，不受影响。游戏的风力发电机会留下，但没有升级。然后存档、退出游戏，再删除 WindPower.dll。改了哪些东西写在 LogOutput.log 里。再关掉此项，包裹也不会变回来。");

        var variation = Config.Bind("Wind", "Variation", WindVariation.DefaultPercent, new ConfigDescription(
            "How far the wind rises and falls within one weather, as a percent of that weather's average. Only used while UseGameWind is off, since the game's wind stays the same for as long as a weather lasts. The wind picks up and dies down over the hours, the same for every turbine, and over a few days it averages out to that weather's setting under Weather. 0 keeps the wind steady.\n" +
            "同一种天气里风力上下起伏的幅度，按该天气平均风力的百分比计。只在「UseGameWind」关闭时使用，因为游戏的风力在同一种天气里不会变。风会随时间时强时弱，所有风机都一样，几天下来平均仍是 Weather 下该天气设置的风力。0 表示风力不变。",
            new AcceptableValueRange<int>(0, WindVariation.MostPercent)));

        LiveSettings.Watch(variation, percent => WindSettings.VariationPercent = percent);

        var useGameWind = Config.Bind("Wind", "UseGameWind", true,
            "Turbines feel the same wind as the game's Wind Generators: still on clear days and in Heavy Smog, 50% when it's cloudy, 75% in rain and the milder cold snaps, and 100% in Severe Cold and Heavy Rain. Turn this off to set each weather's wind yourself under Weather.\n" +
            "风机和游戏的风力发电机吹同样的风：晴天和「大雾霾天」无风，「阴天」50%，下雨和较轻的寒潮 75%，「重度寒潮」和「暴雨」100%。关掉此项后，可以在 Weather 下自己设置每种天气的风力。");
        var terrace = Config.Bind("Wind", "TerraceBonus", 0, new ConfigDescription(
            $"How much more power a turbine makes when it stands on the 2F terrace, in percent. 0 means the terrace is no different from the yard. Up to {WindOutput.MostTerracePercent}.\n" +
            $"风机装在二楼露台时多发多少电，按百分比计。0 表示露台和屋外空地一样。最多 {WindOutput.MostTerracePercent}。",
            new AcceptableValueRange<int>(0, WindOutput.MostTerracePercent)));

        LiveSettings.Watch(useGameWind, isOn => WindSettings.UseGameWind = isOn);
        LiveSettings.Watch(terrace, percent => WindSettings.TerracePercent = percent);
        BindWeathers();
        _returnPercent = Config.Bind("Dismantle", "ReturnPercent", MaterialList.DefaultReturnPercent, new ConfigDescription(
            "How much of a turbine's materials taking it down gives back, as a percent of its recipe. 50 is about half, like the game's furniture. 0 gives nothing back and 100 gives back everything. A turbine whose Returns list is filled in gives back that list instead.\n" +
            "拆除风机时返还多少材料，按配方的百分比计。50 约为一半，和游戏里的家具一样。0 什么都不返还，100 全部返还。填了 Returns 清单的风机按清单返还。",
            new AcceptableValueRange<int>(0, 100)));
        BindSettings(TurbineRows.Small, "Small Solar Panel", "小型太阳能电板", 20);
        BindSettings(TurbineRows.Medium, "Medium Solar Panel", "中型太阳能发电板", 40);
        BindSettings(TurbineRows.Large, "Large Solar Panel", "大型太阳能发电板", 80);
        BindUpgrades();
        ModManagerAnswers.Settings = () => TurbineRows.All.Select(kind => _reads[kind]()).ToList();
        LiveSettings.Watch(_uninstallPrep, isOn =>
        {
            UninstallPrep.Set(isOn);
            if (isOn) Log.LogInfo("Uninstall prep is on: load a save to turn the turbine packages into solar panel packages");
        });

        var tables = new TurbineTables(message => Log.LogInfo(message));
        var weatherPage = new WeatherPage(message => Log.LogInfo(message));
        var hooks = new PatchKit(new Harmony(Guid), Warn);
        var iconPlaced = false;

        // Made once: the icon report below runs every frame, and a new lambda there would be new garbage each frame.
        Action<string> logIcon = message => Log.LogInfo(message);

        WindPatches.Apply(hooks);
        WindBoosts.OnFailed = source => Log.LogWarning($"{source}'s wind multiplier failed, so it no longer counts");
        SavePatches.Apply(hooks);
        RecipeWakes.Apply(hooks);
        ShopStock.Apply(hooks, message => Log.LogInfo(message));
        TurbineModel.Apply(hooks, message => Log.LogInfo(message));
        UpgradeModels.Apply(hooks, message => Log.LogWarning(message));

        WindTicker.Log = message => Log.LogError(message);
        UninstallPrep.Log = message => Log.LogInfo(message);
        WindTicker.Check = now =>
        {
            if (!iconPlaced)
            {
                iconPlaced = true;
                TurbineIcon.Place();
            }

            TurbineIcon.Report(logIcon);

            tables.Tick(now);
            UninstallPrep.Tick(now);
            TurbineModel.Animate();
            weatherPage.Tick(now);
        };
        AddComponent<WindTicker>();
        Log.LogInfo($"Wind Power {Version} loaded");
    }

    /// <summary>A hook that could not be placed is an error, so the Mod Manager can show the mod may need an update.</summary>
    private void Warn(string message)
    {
        if (HookFailure.Is(message)) Log.LogError(message);
        else Log.LogWarning(message);
    }

    /// <summary>Each weather's wind, one setting per weather in its own section. Every one applies live, within a second.</summary>
    private void BindWeathers()
    {
        for (var i = 0; i < WeatherWinds.All.Count; i++)
        {
            var index = i;
            var weather = WeatherWinds.All[i];
            var (note, chineseNote) = i == WeatherWinds.SmogIndex
                ? (" While this is 0, Power Manager's SmogOutput setting can give Heavy Smog some of Clear's wind.", "此项为 0 时，Power Manager 的「SmogOutput」设置可以让「大雾霾天」有一部分「Clear」的风力。")
                : i == WeatherWinds.UnknownIndex
                    ? (" Any weather a game update adds uses this too.", "游戏更新新增的天气也使用此项。")
                    : ("", "");
            var entry = Config.Bind("Weather", weather.Key, weather.DefaultPercent, new ConfigDescription(
                $"How hard the wind blows in {weather.Name}, as a percent of full wind. Only used while UseGameWind (under Wind) is off. A turbine makes its RatedPower times this. 100 is full wind, and 0 is still air, where the turbines stand still. Variation moves the wind up and down over the hours.{note}\n" +
                $"{weather.Chinese}的风力，按满风力的百分比计。只在 Wind 下的「UseGameWind」关闭时使用。风机的发电量为「RatedPower」乘以这个数。100 为满风力，0 为无风，风机不转。「Variation」会让风力随时间上下浮动。{chineseNote}",
                new AcceptableValueRange<int>(0, WeatherWinds.MostPercent)));

            LiveSettings.Watch(entry, percent => WindSettings.SetWeather(index, percent));
        }
    }

    /// <summary>
    /// What each upgrade adds and costs. Every one applies live: the turbines' rows are rewritten when one changes, the
    /// upgraded ones already placed too.
    /// </summary>
    private void BindUpgrades()
    {
        var enabled = Config.Bind(TurbineUpgrades.Section, "Enabled", true,
            "Adds an Upgrade button to every wind turbine, the game's Small and Medium Wind Generators too. Each has three upgrades that make it produce more power, one after the other. Turning this off takes the button away. Turbines you already upgraded keep their upgrades.\n" +
            "给每台风机加上「升级」按钮，游戏的「小型风力发电机」和「中型风力发电机」也有。每台可以依次升级三次，发电更多。关掉后按钮消失，已经升级的风机保留升级。");
        var percents = TurbineUpgrades.StepIds.Select((id, i) => Config.Bind(TurbineUpgrades.Section, id + "Power", TurbineUpgrades.DefaultPercent, new ConfigDescription(
            UpgradeNotes.Power(TurbineUpgrades.StepNames[i]).En + "\n" + UpgradeNotes.Power(TurbineUpgrades.StepNames[i]).Zh,
            new AcceptableValueRange<int>(0, TurbineUpgrades.MostPercent)))).ToArray();
        var costs = TurbineUpgrades.Sizes.Select(size => new UpgradeCostSettings(Config, TurbineUpgrades.CostSection(size), TurbineUpgrades.Options(size), UpgradeNotes.LevelName, TurbineUpgrades.TopLevel)).ToArray();

        LiveSettings.Watch(
            () => WindSettings.Upgrades = new UpgradeSettings(enabled.Value, percents.Select(percent => percent.Value).ToArray(), costs.Select(cost => cost.Read()).ToArray()),
            costs.SelectMany(cost => cost.Entries).Concat(percents).Prepend(enabled).ToArray());
        ModManagerAnswers.UpgradeProblem = (section, key) => costs.Select(cost => cost.Problem(section, key)).FirstOrDefault(problem => problem != null);
    }

    /// <summary>One section of settings per turbine. Every one applies live: the turbine's rows are rewritten when one changes.</summary>
    private void BindSettings(TurbineKind kind, string solar, string solarChinese, int solarPrice)
    {
        var section = kind.Section;
        var name = kind.Name;
        var chinese = kind.DisplayName.Zh;
        var defaults = kind.Defaults;
        var (match, matchChinese) = kind == TurbineRows.Small ? (" The game's Small Wind Generator makes 10 in the same wind.", "游戏的「小型风力发电机」在同样的风里发 10。")
            : kind == TurbineRows.Medium ? (" The game's Medium Wind Generator makes 20 in the same wind.", "游戏的「中型风力发电机」在同样的风里发 20。")
            : ("", "");
        var (enabledNote, enabledChinese) = kind == TurbineRows.Large
            ? ($"Whether the {name} can be crafted and bought. The game has no wind generator this big.", $"是否可以制作和购买{chinese}。游戏里没有这么大的风力发电机。")
            : ($"Whether the {name} can be crafted and bought. It's off at first because the game now has its own Wind Generator in this size.", $"是否可以制作和购买{chinese}。默认关闭，因为游戏现在有同尺寸的风力发电机。");
        var listTags = new[] { "ModManager.Control=ItemCounts", $"ModManager.MaxKinds={MaterialList.MostKinds}", $"ModManager.MaxCount={MaterialList.MostOfOne}" };

        var rated = Config.Bind(section, "RatedPower", defaults.RatedPower, new ConfigDescription(
            $"The power the {name} makes in full wind (100%, the wind in Severe Cold and Heavy Rain). In calmer weather it makes a share of this, and none when there's no wind.{match}\n" +
            $"{chinese}在满风力（100%，也就是「重度寒潮」和「暴雨」的风力）时的发电量。风小的天气只发出其中一部分，无风时不发电。{matchChinese}",
            new AcceptableValueRange<float>(1f, 200f)));
        var materials = Config.Bind(section, TurbineChoices.MaterialsKey, defaults.Materials, new ConfigDescription(
            $"What crafting a {name} Package takes, written as item id:count pairs split by commas. 20004 is Scrap Metal, 20104 Wire, 20210 Electronic Components and 20373 Stainless Steel Plate. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item, a dye, or the same materials as another recipe) falls back to the default, and LogOutput.log says why.\n" +
            $"制作{chinese}包裹所需的材料，写成「物品id:数量」，用逗号隔开。20004 是铁皮，20104 是铁丝，20210 是电器元件，20373 是不锈钢板。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在、含有染料，或和别的配方材料相同）会改用默认值，原因写在 LogOutput.log 里。",
            null, listTags.Append($"ModManager.Makes={kind.Ids.Item}").ToArray<object>()));
        var returns = Config.Bind(section, TurbineChoices.ReturnsKey, defaults.Returns, new ConfigDescription(
            $"What taking a {name} down gives back, written like Materials. Leave it blank to give back the ReturnPercent share of its materials (under Dismantle), or write {MaterialList.NoItems} to give nothing back. A list gives back exactly those items, and they can be any items in the game. Up to {MaterialList.MostKinds} different items, up to {MaterialList.MostOfOne} of each. A list the game cannot use (an unknown item) gives back the ReturnPercent share instead, and LogOutput.log says why.\n" +
            $"拆除{chinese}时返还的物品，写法和 Materials 一样。留空时按 Dismantle 下的 ReturnPercent 返还一部分材料，写 {MaterialList.NoItems} 就什么都不返还。写清单就照清单返还，可以是游戏里的任何物品。最多 {MaterialList.MostKinds} 种物品，每种最多 {MaterialList.MostOfOne} 个。游戏用不了的清单（物品不存在）会改按 ReturnPercent 返还，原因写在 LogOutput.log 里。",
            null, listTags.Concat(new[] { "ModManager.AutoWhenBlank", $"ModManager.ReturnsOf={TurbineChoices.MaterialsKey}" }).ToArray<object>()));
        var price = Config.Bind(section, "ShopPrice", defaults.ShopPrice, new ConfigDescription(
            $"What the Classic Furniture shop asks for a {name} before the disaster. The {solar} costs {solarPrice} there.\n" +
            $"灾难前「经典家具综合」商店卖{chinese}的价格。{solarChinese}在那里卖 {solarPrice}。",
            new AcceptableValueRange<int>(0, 9999)));
        var stock = Config.Bind(section, "ShopStock", defaults.ShopStock, new ConfigDescription(
            $"How many {name}s the Classic Furniture shop has for sale before the disaster. 0 takes them off the shelves. A shop that already has more than this is brought down to it. Turbines you already bought stay yours.\n" +
            $"灾难前「经典家具综合」商店有几台{chinese}出售。0 表示不卖。已有更多存货时会减到这个数。已经买下的不受影响。",
            new AcceptableValueRange<int>(0, 20)));

        // Uninstall prep holds the stock at 0, so the shops stop listing the turbine.
        var enabled = Config.Bind(section, "Enabled", defaults.Enabled,
            $"{enabledNote} When this is off, its recipe is hidden and the shops stop selling it. Turbines you already placed or packed up keep working.\n" +
            $"{enabledChinese}关闭时，它的配方会隐藏，商店也不再出售。已经安装或打包的风机照常使用。");

        TurbineSettings Read() => new(rated.Value, materials.Value, price.Value, _uninstallPrep!.Value ? 0 : stock.Value, _returnPercent!.Value, returns.Value, enabled.Value);

        _reads[kind] = Read;
        LiveSettings.Watch(() => WindSettings.Set(kind, Read()), rated, materials, returns, price, stock, enabled, _uninstallPrep!, _returnPercent!);
    }

    private ConfigEntry<bool>? _uninstallPrep;
    private ConfigEntry<int>? _returnPercent;
    private readonly Dictionary<TurbineKind, Func<TurbineSettings>> _reads = new();
}
