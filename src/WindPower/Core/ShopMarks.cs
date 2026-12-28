using System;

namespace WindPower.Core;

/// <summary>
/// How a shop remembers the stock setting it last took for each turbine, so a setting changed while the shop was not
/// loaded still reaches it. The shop's own stock dictionary is saved with the run, so the setting goes in there too,
/// under the turbine's furniture id made negative, which no furniture has. The value is negative as well: the game's
/// sell-out event only touches counts above 0, and the shop lists only the furniture its config row names, so the
/// game never shows or changes the mark.
/// </summary>
public static class ShopMarks
{
    /// <summary>The stock key that holds the setting for this turbine's furniture id.</summary>
    public static int Key(int furniture) => -furniture;

    public static int Encode(int setting) => -Math.Max(0, setting) - 1;

    /// <summary>The setting a mark holds, or null for a value that is not a mark.</summary>
    public static int? Decode(int value) => value < 0 ? -value - 1 : null;

    /// <summary>
    /// A shop's count of one turbine once the stock setting is <paramref name="listed"/>. <paramref name="current"/> is
    /// its count now (null when the shop has none listed) and <paramref name="applied"/> the setting it last took (null
    /// in a save from before the marks). A count moves by the change in the setting, so turbines already bought stay
    /// bought; with no mark it can only come down to the setting. Null means the shop still does not list it.
    /// </summary>
    public static int? Count(int? current, int? applied, int listed)
    {
        if (current is not int count) return listed > 0 ? listed : null;

        if (applied is not int before) return Math.Min(count, Math.Max(0, listed));

        return Unlocks.NewStock(count, before, listed);
    }

    /// <summary>
    /// The setting to remember after <see cref="Count"/>. Usually the setting itself, but when the shop has sold more
    /// than the setting now allows (a turbine turned off sets it to 0), it remembers what was sold, so turning the
    /// turbine back on doesn't restock the ones already bought.
    /// </summary>
    public static int Applied(int? current, int? applied, int listed)
    {
        var setting = Math.Max(0, listed);

        return current is int count && applied is int before ? Math.Max(setting, before - count) : setting;
    }

    /// <summary>
    /// A log line for a shop that has none of a turbine left while its stock setting offers some, so a report of a
    /// missing turbine shows why. The shop still lists it as sold out. Null when the shop has some, or the setting is 0.
    /// </summary>
    public static string? SoldOutNote(string turbine, int shop, int? count, int listed) =>
        listed > 0 && count is not > 0
            ? $"shop {shop} has no {turbine} left of the {listed} it stocks, so it shows as sold out: bought already, or sold off as the disaster got close"
            : null;
}
