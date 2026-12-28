using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

// A shop keeps its own counts in the save, so a stock setting changed while the shop was not loaded has to reach it
// through the setting the shop last took, without handing back turbines the player already bought.
public class ShopMarksTests
{
    // A player who can't find a turbine in the shop sends the log, so it has to say when the shop has sold out.
    [Fact]
    public void ASoldOutTurbineGetsALogLine()
    {
        var note = ShopMarks.SoldOutNote("Large Mast Turbine", 1, count: 0, listed: 2);

        Assert.NotNull(note);
        Assert.Contains("shop 1 has no Large Mast Turbine left of the 2 it stocks", note);
    }

    [Fact]
    public void ATurbineInStockOrTurnedOffGetsNoLogLine()
    {
        Assert.Null(ShopMarks.SoldOutNote("Large Mast Turbine", 1, count: 1, listed: 2));
        Assert.Null(ShopMarks.SoldOutNote("Medium Drum Turbine", 1, count: 0, listed: 0));
        Assert.Null(ShopMarks.SoldOutNote("Medium Drum Turbine", 1, count: null, listed: 0));
    }

    [Fact]
    public void ASettingRaisedWhileTheShopWasAwayAddsTheDifference()
    {
        // The shop took 2, the player bought one, then the setting went to 4.
        Assert.Equal(3, ShopMarks.Count(current: 1, applied: 2, listed: 4));
    }

    [Fact]
    public void ASettingLoweredTakesTheDifferenceOffButNeverBelowNone()
    {
        Assert.Equal(1, ShopMarks.Count(current: 2, applied: 2, listed: 1));
        Assert.Equal(0, ShopMarks.Count(current: 0, applied: 2, listed: 1));
    }

    [Fact]
    public void AnUnchangedSettingLeavesBoughtTurbinesBought()
    {
        Assert.Equal(0, ShopMarks.Count(current: 0, applied: 2, listed: 2));
    }

    [Fact]
    public void AShopFromBeforeTheMarksCanOnlyComeDownToTheSetting()
    {
        Assert.Equal(1, ShopMarks.Count(current: 2, applied: null, listed: 1));
        Assert.Equal(2, ShopMarks.Count(current: 2, applied: null, listed: 5));
    }

    [Fact]
    public void AShopWithoutTheTurbineGetsTheFullStockOrStillNone()
    {
        Assert.Equal(3, ShopMarks.Count(current: null, applied: 1, listed: 3));
        Assert.Null(ShopMarks.Count(current: null, applied: null, listed: 0));
    }

    [Fact]
    public void TurningATurbineOffAndOnDoesNotRestockWhatWasBought()
    {
        // The shop took 2 and the player bought one. Turning the turbine off sets the stock to 0.
        var off = ShopMarks.Count(current: 1, applied: 2, listed: 0);
        var remembered = ShopMarks.Applied(current: 1, applied: 2, listed: 0);
        Assert.Equal(0, off);

        // Turned back on at 2: one left, the same as before it was turned off.
        Assert.Equal(1, ShopMarks.Count(current: off, applied: remembered, listed: 2));
    }

    [Fact]
    public void AnOrdinarySettingChangeRemembersTheSetting()
    {
        Assert.Equal(4, ShopMarks.Applied(current: 1, applied: 2, listed: 4));
        Assert.Equal(3, ShopMarks.Applied(current: null, applied: null, listed: 3));
        Assert.Equal(0, ShopMarks.Applied(current: null, applied: null, listed: -1));
    }

    // The game's sell-out event changes every count above 0, so a mark must never be one.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(99)]
    public void AMarkIsNegativeAndReadsBack(int setting)
    {
        var mark = ShopMarks.Encode(setting);

        Assert.True(mark < 0);
        Assert.Equal(setting, ShopMarks.Decode(mark));
    }

    [Fact]
    public void ACountIsNotAMarkAndNoFurnitureSharesAMarkKey()
    {
        Assert.Null(ShopMarks.Decode(3));

        foreach (var kind in TurbineRows.All) Assert.True(ShopMarks.Key(kind.Ids.Furniture) < 0);
    }
}
