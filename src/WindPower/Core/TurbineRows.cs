using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExiledToolkit.Kit;

namespace WindPower.Core;

public enum Table
{
    Item,
    Furniture,
    Electrical,
    Recipe,
    Action,
    Effect,
}

/// <summary>One field to set on a row, by the name the table gives it: an int, a float, a string, a bool or an int[] list.</summary>
public sealed record RowField(string Name, object Value);

/// <summary>A row to add: a copy of the stock row <paramref name="CopyFrom"/> under <paramref name="Id"/>, with these fields changed.</summary>
public sealed record RowPlan(Table Table, int Id, int CopyFrom, IReadOnlyList<RowField> Fields);

/// <summary>A line the mod writes into the game's text tables under <paramref name="Key"/>.</summary>
public sealed record Text(string Key, FilledPhrase Line)
{
    public Text(string key, Phrase phrase)
        : this(key, phrase.With())
    {
    }

    public string En => Line.En;

    public string Zh => Line.Zh;
}

public sealed record TurbinePlan(IReadOnlyList<RowPlan> Rows, IReadOnlyList<Text> Lines);

/// <summary>What the game's tables hold at one id, as far as writing our rows is concerned.</summary>
public enum Slot
{
    Empty,
    Ours,
    Stock,
}

/// <summary>
/// The three turbines and the table rows that make each one: the recipe, the package it crafts, the unpack action and
/// its effect, the furniture, and its power row. Each is a copy of the solar panel of its size's row with its links,
/// text and parts given back changed, and its power row turned into a wind generator's, so everything the panel does that is not named here (install time, slot size)
/// the turbine does too.
/// </summary>
public static class TurbineRows
{
    /// <summary>Config_MapSlot rooms: 4 is the 2F terrace, 8 the yard outside. The same pair as the Transceiver.</summary>
    public static readonly IReadOnlyList<int> OutdoorRooms = new[] { 4, 8 };

    /// <summary>Config_MapSlot room id of the 2F terrace.</summary>
    public const int TerraceRoom = 4;

    /// <summary>The pre-disaster furniture shops (Config_ShopFurniture), which sell both solar panels.</summary>
    public static readonly IReadOnlyList<int> Shops = new[] { 1, 14, 15 };

    public const string WebIconFolder = "Res/Mods/WindPower";

    /// <summary>Added to the power hover's note for a turbine on the 2F terrace.</summary>
    public const string TerraceNoteKey = "WindPower_TerraceNote";

    /// <summary>
    /// The wind row's label in the HUD's weather tooltip. Since 1.2 the tooltip has a Wind Force row (风力) for the game's
    /// wind generators, so ours says whose wind it is.
    /// </summary>
    public const string WindLabelKey = "WindPower_WindLabel";

    public static readonly IReadOnlyList<Text> SharedLines = WindOutput.Strengths.Select(strength => strength.Word).Concat(new[]
    {
        new Text(TerraceNoteKey, Texts.TerraceNote),
        new Text(WindLabelKey, Texts.WindLabel),
    }).ToList();

    /// <summary>
    /// A Savonius rotor: two half drums on an upright shaft. It is revealed with the Medium Solar Panel, from the
    /// solar quest on, and makes half the large turbine's power.
    /// </summary>
    public static readonly TurbineKind Medium = new()
    {
        DisplayName = Texts.Medium.Name,
        Size = "Medium",
        // Far above the game's ids (1.1.20151: item 70152, furniture 90291, recipe 1703, power row 19), so an
        // update is unlikely to reach them.
        Ids = new RowIds(Item: 910002, Furniture: 910002, Electrical: 911, Recipe: 9102, Action: 100910002, Effect: 100910002),
        Stock = new RowIds(Item: 14010, Furniture: 40001, Electrical: 5, Recipe: 309, Action: 100014010, Effect: 100014010),
        StockDyedItem = 14756,
        StockDyedRecipe = 1656,
        ResName = "Mod_WindTurbine_M",
        StockPrefab = "P_RoofEquipment_009_S1_M01_Middle",
        ModelFile = "WindTurbineMedium.glb",
        IconFile = "UI_Item_Icon_WindTurbine_M.png",
        Movers = new Dictionary<string, Vector3> { ["Rotor"] = Vector3.UnitY },
        TurnsIntoGusts = false,
        SpinScale = 0.6f,
        RevealedWith = 309,
        RewardSets = new[] { 6237, 66011, 48000 },
        Quest = 40421,
        QuestKey = "Event_EventDes_40421",
        QuestLine = Texts.Medium.QuestLine,
        SaveMarker = "WindPower.Turbine.Medium:",
        Defaults = new TurbineSettings(RatedPower: 20f, Materials: "20004:4, 20104:2, 20210:2", ShopPrice: 100, ShopStock: 2, Enabled: false),
        Package = Texts.Medium.Package,
        Description = Texts.Medium.Description,
        DyedPackage = Texts.Medium.DyedPackage,
    };

    /// <summary>A three-blade turbine on a mast, whose top swings round into gusts. It is revealed with the batteries, from the storage quest on.</summary>
    public static readonly TurbineKind Large = new()
    {
        DisplayName = Texts.Large.Name,
        Size = "Large",
        Ids = new RowIds(Item: 910001, Furniture: 910001, Electrical: 910, Recipe: 9101, Action: 100910001, Effect: 100910001),
        Stock = new RowIds(Item: 14011, Furniture: 40002, Electrical: 6, Recipe: 310, Action: 100014011, Effect: 100014011),
        StockDyedItem = 14764,
        StockDyedRecipe = 1664,
        ResName = "Mod_WindTurbine_L",
        StockPrefab = "P_RoofEquipment_009_S1_M02_Large",
        ModelFile = "WindTurbineLarge.glb",
        IconFile = "UI_Item_Icon_WindTurbine_L.png",
        // three.js spins a rotor about X.
        Movers = new Dictionary<string, Vector3> { ["Head"] = Vector3.UnitY, ["Rotor"] = Vector3.UnitX },
        TurnsIntoGusts = true,
        SpinScale = 1f,
        RevealedWith = 311,
        RewardSets = new[] { 6238, 66011, 48000 },
        Quest = 40422,
        QuestKey = "Event_EventDes_40422",
        QuestLine = Texts.Large.QuestLine,
        // The marker 0.1 to 0.3 wrote, kept so their saves still load as turbines.
        SaveMarker = "WindPower.Turbine:",
        Defaults = new TurbineSettings(RatedPower: 40f, Materials: "20004:5, 20104:3, 20210:3, 20373:1", ShopPrice: 200, ShopStock: 2),
        Package = Texts.Large.Package,
        Description = Texts.Large.Description,
        DyedPackage = Texts.Large.DyedPackage,
    };

    /// <summary>
    /// A small three-blade rotor on a guyed pole, with a tail that turns it into the wind. It fits the yard's Small
    /// spots (the terrace has none) and is revealed with the Small Solar Panel, from the solar quest on.
    /// </summary>
    public static readonly TurbineKind Small = new()
    {
        DisplayName = Texts.Small.Name,
        Size = "Small",
        Ids = new RowIds(Item: 910003, Furniture: 910003, Electrical: 912, Recipe: 9103, Action: 100910003, Effect: 100910003),
        Stock = new RowIds(Item: 14009, Furniture: 40000, Electrical: 1, Recipe: 308, Action: 100014009, Effect: 100014009),
        StockDyedItem = 14748,
        StockDyedRecipe = 1648,
        ResName = "Mod_WindTurbine_S",
        StockPrefab = "P_RoofEquipment_009_S1_M03",
        ModelFile = "WindTurbineSmall.glb",
        IconFile = "UI_Item_Icon_WindTurbine_S.png",
        Movers = new Dictionary<string, Vector3> { ["Head"] = Vector3.UnitY, ["Rotor"] = Vector3.UnitX },
        TurnsIntoGusts = true,
        // A small rotor turns faster than a big one in the same wind.
        SpinScale = 1.4f,
        RevealedWith = 308,
        RewardSets = new[] { 6237, 66011, 48000 },
        Quest = 40421,
        QuestKey = "Event_EventDes_40421",
        QuestLine = Texts.Small.QuestLine,
        SaveMarker = "WindPower.Turbine.Small:",
        Defaults = new TurbineSettings(RatedPower: 10f, Materials: "20004:3, 20104:1, 20210:1", ShopPrice: 50, ShopStock: 2, Enabled: false),
        Package = Texts.Small.Package,
        Description = Texts.Small.Description,
        DyedPackage = Texts.Small.DyedPackage,
    };

    /// <summary>The ElectricalType of the game's wind generators.</summary>
    public const int WindGenerator = 8;

    // The small one last, so its line in the solar quest comes after the medium one's and older settings keep their place.
    public static readonly IReadOnlyList<TurbineKind> All = new[] { Medium, Large, Small };

    private const string ChristmasEnding = "_Xmas";

    /// <summary>The turbine whose prefab is at <paramref name="path"/> in <paramref name="folder"/>, in its normal look or its Christmas one, or null.</summary>
    public static TurbineKind? ShownAt(string? path, string folder)
    {
        if (path == null || !path.StartsWith(folder, StringComparison.Ordinal)) return null;

        foreach (var kind in All)
        {
            var rest = path.Length - folder.Length - kind.ResName.Length;

            if (rest != 0 && rest != ChristmasEnding.Length) continue;
            if (string.CompareOrdinal(path, folder.Length, kind.ResName, 0, kind.ResName.Length) != 0) continue;
            if (rest == 0 || path.EndsWith(ChristmasEnding, StringComparison.Ordinal)) return kind;
        }

        return null;
    }

    /// <summary>
    /// Whether a furniture save is one of the turbines, standing or packed, from its ids alone. The save hooks run for
    /// every furniture in the game, so they check this before reading the rest of the save. It says yes to exactly the
    /// saves <see cref="SaveTwin.ToStock"/> can change.
    /// </summary>
    public static bool HasTurbine(int agentConfigId, bool isBagFurniture, int bagFurnitureConfigId)
    {
        for (var i = 0; i < All.Count; i++)
        {
            var furniture = All[i].Ids.Furniture;

            if (agentConfigId == furniture || (isBagFurniture && bagFurnitureConfigId == furniture)) return true;
        }

        return false;
    }

    /// <summary>The key the game files a recipe under: its materials, sorted.</summary>
    public static string MaterialKey(IEnumerable<int> materials) => string.Join(",", materials.OrderBy(id => id));

    /// <param name="materials">The recipe's materials, each id once per piece.</param>
    /// <param name="price">What the pre-disaster shop asks for it, in gold.</param>
    /// <param name="givenBack">What taking it down gives back, each id once per piece; by default half the materials.</param>
    /// <param name="ratedPower">What it makes in full wind; by default its default rating.</param>
    /// <param name="isCraftable">False for a turned-off turbine: the game hides its recipe and won't craft it.</param>
    public static TurbinePlan Plan(TurbineKind kind, IReadOnlyList<int> materials, int price, IReadOnlyList<int>? givenBack = null, bool isCraftable = true, float? ratedPower = null)
    {
        var ids = kind.Ids;
        var package = kind.Key("Package");
        var name = kind.Key("Name");
        var des = kind.Key("Des");
        var unpack = kind.Key("Unpack");
        var unpacking = kind.Key("Unpacking");

        var lines = kind.Lines;

        string Zh(string key) => lines.First(text => text.Key == key).Zh;

        var rows = new[]
        {
            new RowPlan(Table.Recipe, ids.Recipe, kind.Stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", package),
                new RowField("ShopName_Local", Zh(package)),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", materials.ToArray()),
                new RowField("perfect_item_id", materials.ToArray()),
                // Hidden until a quest reward or the mod's check shows it, then craftable from Production 1 on, like
                // the solar panels.
                new RowField("show_level", 0),
                new RowField("craft_level", 1),
                new RowField("IsUseable", isCraftable),
            }),
            new RowPlan(Table.Item, ids.Item, kind.Stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", package),
                new RowField("ItemName_Local", Zh(package)),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", kind.WebIcon),
            }),
            new RowPlan(Table.Action, ids.Action, kind.Stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", unpack),
                new RowField("Name_Local", Zh(unpack)),
                new RowField("NameDoing", unpacking),
                new RowField("NameDoing_Local", Zh(unpacking)),
                new RowField("EffectConfigID", ids.Effect),
            }),
            new RowPlan(Table.Effect, ids.Effect, kind.Stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
            new RowPlan(Table.Furniture, ids.Furniture, kind.Stock.Furniture, new[]
            {
                new RowField("ID", ids.Furniture),
                new RowField("Name", name),
                new RowField("Name_Local", Zh(name)),
                new RowField("Des", des),
                new RowField("Des_Local", Zh(des)),
                new RowField("ElectricalFurnitureID", ids.Electrical),
                new RowField("ElectricalType", WindGenerator),
                new RowField("ResName", kind.ResName),
                new RowField("ICON", kind.WebIcon),
                new RowField("FurniturePrice", price),
                // What taking it down gives back. The copied row would give the solar panel's parts.
                new RowField("RemoveGet", (givenBack ?? MaterialList.GivenBack(materials)).ToArray()),
            }),
            new RowPlan(Table.Electrical, ids.Electrical, kind.Stock.Electrical, new[]
            {
                new RowField("ID", ids.Electrical),
                new RowField("AllowedRooms", OutdoorRooms.ToArray()),
                // The type the game gives its wind generators, so it works out, counts and shows the power itself.
                new RowField("ElectricalType", WindGenerator),
                new RowField("BasePower", WindOutput.BasePower(ratedPower ?? kind.Defaults.RatedPower)),
            }),
        };

        return new TurbinePlan(rows, lines);
    }

    /// <summary>
    /// Why the plan cannot be written, or nothing if it can. Writing is all or nothing: a turbine missing its recipe or
    /// its power row is worse than no turbine, and a stock row at one of our ids must never be replaced.
    /// </summary>
    /// <param name="recipeUsing">The id of another recipe made of these materials in any order, or null.</param>
    public static List<string> Problems(TurbinePlan plan, Func<Table, int, Slot> slotAt, Func<IReadOnlyList<int>, int?> recipeUsing)
    {
        var problems = new List<string>();

        foreach (var row in plan.Rows)
        {
            if (slotAt(row.Table, row.CopyFrom) == Slot.Empty) problems.Add($"{row.Table} {row.CopyFrom}, the row to copy, is missing");

            if (slotAt(row.Table, row.Id) == Slot.Stock) problems.Add($"{row.Table} {row.Id} is already used by the game");

            if (row.Fields.FirstOrDefault(field => field.Name == "MaterialList")?.Value is int[] materials && recipeUsing(materials) is int other)
                problems.Add($"Recipe {other} already uses the same materials, so only one of the two could be crafted");
        }

        return problems;
    }
}
