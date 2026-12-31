using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExiledToolkit.Kit;

namespace WindPower.Core;

/// <summary>The ids of one turbine's six rows: the recipe crafts the package item, which unpacks into the furniture.</summary>
public sealed record RowIds(int Item, int Furniture, int Electrical, int Recipe, int Action, int Effect);

/// <summary>
/// What the player sets for one turbine. Materials and Returns are written as id:count pairs, "20004:4, 20104:2";
/// a blank Returns gives back ReturnPercent of the materials, and "none" gives nothing back. A turbine that is not
/// Enabled can't be crafted or bought, but ones already placed or packed keep working.
/// </summary>
public sealed record TurbineSettings(float RatedPower, string Materials, int ShopPrice, int ShopStock, int ReturnPercent = MaterialList.DefaultReturnPercent, string Returns = "", bool Enabled = true);

/// <summary>
/// One turbine the mod adds: the solar panel it copies (its rows, its prefab and the slot it fits), its own ids, model
/// and text, how it is unlocked, and the settings it starts with.
/// </summary>
public sealed record TurbineKind
{
    /// <summary>The name players see.</summary>
    public Phrase DisplayName { get; init; }

    /// <summary>The English name, for the log.</summary>
    public string Name => DisplayName.En;

    /// <summary>"Small", "Medium" or "Large": the middle of each text key, WindPower_Medium_Name.</summary>
    public string Size { get; init; } = "";

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0, 0);

    /// <summary>The solar panel's rows each of ours is copied from.</summary>
    public RowIds Stock { get; init; } = new(0, 0, 0, 0, 0, 0);

    /// <summary>The solar panel's first colored package (slot 1); the other seven follow it in slot order.</summary>
    public int StockDyedItem { get; init; }

    /// <summary>The recipe of the solar panel's first colored package; the other seven follow it in slot order.</summary>
    public int StockDyedRecipe { get; init; }

    /// <summary>The prefab name the furniture row gives. The game has no such prefab: the mod builds it.</summary>
    public string ResName { get; init; } = "";

    /// <summary>The solar panel's prefab the model is built on, so it takes the same spot and size.</summary>
    public string StockPrefab { get; init; } = "";

    public string ModelFile { get; init; } = "";

    /// <summary>What the Toolkit puts on the model for its Christmas look.</summary>
    public string ChristmasFile => ModelFile.Replace(".glb", "_Xmas.glb");

    public string IconFile { get; init; } = "";

    /// <summary>The moving parts by name, each with the axis in its own space it turns about.</summary>
    public IReadOnlyDictionary<string, Vector3> Movers { get; init; } = new Dictionary<string, Vector3>();

    /// <summary>
    /// Whether the top swings round into gusts. A vertical-axis rotor takes the wind from every side, so it never
    /// turns to face one.
    /// </summary>
    public bool TurnsIntoGusts { get; init; }

    /// <summary>The rotor's top speed as a share of the large turbine's.</summary>
    public float SpinScale { get; init; } = 1f;

    /// <summary>The stock recipe that reveals this one: anyone shown that solar panel or battery is shown the turbine too.</summary>
    public int RevealedWith { get; init; }

    /// <summary>The reward sets that show recipes and show this one as well.</summary>
    public IReadOnlyList<int> RewardSets { get; init; } = Array.Empty<int>();

    /// <summary>The quest whose text gets <see cref="QuestLine"/> added at the end.</summary>
    public int Quest { get; init; }

    public Phrase QuestLine { get; init; }

    /// <summary>The text key of <see cref="Quest"/>'s description, for a quest row that names none.</summary>
    public string QuestKey { get; init; } = "";

    /// <summary>What the save's name field starts with while this turbine is saved as its solar panel.</summary>
    public string SaveMarker { get; init; } = "";

    public TurbineSettings Defaults { get; init; } = new(0f, "", 0, 0);

    public Phrase Package { get; init; }

    public Phrase Description { get; init; }

    /// <summary>The name of a colored package, with the dye's color as {0}.</summary>
    public Phrase DyedPackage { get; init; }

    /// <summary>The names and descriptions its rows point at, by their text keys.</summary>
    public IReadOnlyList<Text> Lines => new[]
    {
        new Text(Key("Package"), Package),
        new Text(Key("Name"), DisplayName),
        new Text(Key("Des"), Description),
        new Text(Key("Unpack"), Texts.Unpack.With(Package)),
        new Text(Key("Unpacking"), Texts.Unpacking.With(Package)),
    };

    /// <summary>Where the web UI finds the icon, written the way the game writes the paths to its icons (from a page two folders below WebUI).</summary>
    public string WebIcon => "../../" + TurbineRows.WebIconFolder + "/" + IconFile;

    public string Key(string part) => $"WindPower_{Size}_{part}";

    /// <summary>The config section of its settings, "MediumTurbine".</summary>
    public string Section => Size + "Turbine";
}
