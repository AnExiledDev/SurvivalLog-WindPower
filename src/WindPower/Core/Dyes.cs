using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace WindPower.Core;

/// <summary>One of the game's eight dyes: its color slot (1 to 8), the dye item, and its color as the packages name it.</summary>
public sealed record Dye(int Slot, int Item, Phrase Name)
{
    /// <summary>The color the dye shader draws, from <see cref="Paint.GameDyes"/>.</summary>
    public DyeColour Colour => Paint.GameDyes[Slot - 1];
}

/// <summary>
/// The colored turbine packages, made the way the game makes its colored solar panels (game 1.1.20719): for each dye
/// a recipe of the plain recipe's materials plus that dye, crafting a package of its own that unpacks into the same
/// turbine, dyed. The game pairs a colored recipe with its plain one by those materials and shows the dyes on the
/// plain recipe's card (<c>ConfigManager::EnsureDyedFurnitureMaps</c>). Each row is a copy of the solar panel's
/// colored row of the same size and slot.
/// </summary>
public static class Dyes
{
    public static readonly IReadOnlyList<Dye> All = new Dye[]
    {
        new(1, 20363, Texts.DyeColors.SageGreen),
        new(2, 20364, Texts.DyeColors.Terracotta),
        new(3, 20365, Texts.DyeColors.CreamYellow),
        new(4, 20366, Texts.DyeColors.DuskBlue),
        new(5, 20368, Texts.DyeColors.CherryBlossom),
        new(6, 20367, Texts.DyeColors.OatWhite),
        new(7, 20369, Texts.DyeColors.MistPurple),
        new(8, 20370, Texts.DyeColors.OchreRed),
    };

    public static bool IsDye(int item) => All.Any(dye => dye.Item == item);

    /// <summary>
    /// The ids of a turbine's colored rows for one dye: the package item 100 per slot above the plain one, the recipe
    /// the plain one's times ten plus the slot, and the action and effect 100000000 above the item, the same way the game numbers
    /// its colored rows. The furniture and power row are the plain turbine's.
    /// </summary>
    public static RowIds Ids(RowIds plain, Dye dye)
    {
        var item = plain.Item + 100 * dye.Slot;

        return new RowIds(item, plain.Furniture, plain.Electrical, plain.Recipe * 10 + dye.Slot, 100000000 + item, 100000000 + item);
    }

    /// <summary>The solar panel's colored rows for this dye, which the turbine's are copied from.</summary>
    public static RowIds StockIds(TurbineKind kind, Dye dye)
    {
        var item = kind.StockDyedItem + dye.Slot - 1;

        return new RowIds(item, kind.Stock.Furniture, kind.Stock.Electrical, kind.StockDyedRecipe + dye.Slot - 1, 100000000 + item, 100000000 + item);
    }

    /// <summary>The dye a colored package of any turbine is in, with that turbine, or null for any other item.</summary>
    public static (TurbineKind Kind, Dye Dye)? OfPackage(int item, IReadOnlyList<TurbineKind> kinds)
    {
        foreach (var kind in kinds)
        foreach (var dye in All)
            if (Ids(kind.Ids, dye).Item == item) return (kind, dye);

        return null;
    }

    public static string IconFile(TurbineKind kind, Dye dye) => kind.IconFile.Replace(".png", $"_D{dye.Slot}.png");

    public static string WebIcon(TurbineKind kind, Dye dye) => "../../" + TurbineRows.WebIconFolder + "/" + IconFile(kind, dye);

    public static string Key(TurbineKind kind, Dye dye, string part) => kind.Key($"{part}_D{dye.Slot}");

    /// <summary>The names the colored rows point at: "Sage Green Large Mast Turbine Package" and its unpack lines.</summary>
    public static IReadOnlyList<Text> Lines(TurbineKind kind, Dye dye)
    {
        var package = kind.DyedPackage.With(dye.Name);

        return new[]
        {
            new Text(Key(kind, dye, "Package"), package),
            new Text(Key(kind, dye, "Unpack"), Texts.Unpack.With(package)),
            new Text(Key(kind, dye, "Unpacking"), Texts.Unpacking.With(package)),
        };
    }

    /// <summary>The four rows of one colored package: its recipe, the package, and its unpack action and effect.</summary>
    /// <param name="isCraftable">False for a turned-off turbine: the game hides the colored recipe too.</param>
    public static IReadOnlyList<RowPlan> Rows(TurbineKind kind, Dye dye, IReadOnlyList<int> materials, bool isCraftable = true)
    {
        var ids = Ids(kind.Ids, dye);
        var stock = StockIds(kind, dye);
        var texts = Lines(kind, dye);
        var recipe = materials.Append(dye.Item).ToArray();

        return new[]
        {
            new RowPlan(Table.Recipe, ids.Recipe, stock.Recipe, new[]
            {
                new RowField("ID", ids.Recipe),
                new RowField("ShopName", texts[0].Key),
                new RowField("ShopName_Local", texts[0].Zh),
                new RowField("ProductID", new[] { ids.Item }),
                new RowField("MaterialList", recipe),
                new RowField("perfect_item_id", recipe),
                new RowField("IsUseable", isCraftable),
            }),
            new RowPlan(Table.Item, ids.Item, stock.Item, new[]
            {
                new RowField("ID", ids.Item),
                new RowField("ItemName", texts[0].Key),
                new RowField("ItemName_Local", texts[0].Zh),
                new RowField("TargetFurnitureID", ids.Furniture),
                new RowField("UseAction", ids.Action),
                new RowField("WebIcon", WebIcon(kind, dye)),
            }),
            new RowPlan(Table.Action, ids.Action, stock.Action, new[]
            {
                new RowField("ID", ids.Action),
                new RowField("Name", texts[1].Key),
                new RowField("Name_Local", texts[1].Zh),
                new RowField("NameDoing", texts[2].Key),
                new RowField("NameDoing_Local", texts[2].Zh),
                new RowField("WebIcon", WebIcon(kind, dye)),
                new RowField("EffectConfigID", ids.Effect),
            }),
            new RowPlan(Table.Effect, ids.Effect, stock.Effect, new[]
            {
                new RowField("ID", ids.Effect),
            }),
        };
    }
}
