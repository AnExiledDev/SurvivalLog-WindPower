using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public class UnlocksTests
{
    [Fact]
    public void TwoTurbinesThatShareAQuestBothListTheirLineUnderIt()
    {
        var lines = Unlocks.QuestLines(new[] { TurbineRows.Small, TurbineRows.Medium, TurbineRows.Large });

        Assert.Equal(new[] { TurbineRows.Small.QuestLine.Zh, TurbineRows.Medium.QuestLine.Zh }, lines[40421]);
        Assert.Equal(new[] { TurbineRows.Large.QuestLine.Zh }, lines[40422]);
    }

    // A quest whose turbines are all off still gets an entry, an empty one, so what was reported before is taken back.
    [Fact]
    public void ATurnedOffTurbinesQuestLineIsLeftOut()
    {
        var lines = Unlocks.QuestLines(new[] { TurbineRows.Small, TurbineRows.Medium, TurbineRows.Large }, kind => kind == TurbineRows.Large);

        Assert.Empty(lines[40421]);
        Assert.Equal(new[] { TurbineRows.Large.QuestLine.Zh }, lines[40422]);
    }

    [Fact]
    public void TurningATurbineOffTakesItsRecipeOutOfTheReward()
    {
        Assert.Equal(new[] { 309, 9101 }, Unlocks.Recipes(new[] { 309, 9102, 9101 }, new[] { 9101, 9102 }, new[] { 9101 }));
    }

    [Fact]
    public void TurningATurbineOnAddsItsRecipeOnceAtTheEnd()
    {
        Assert.Equal(new[] { 309, 9102 }, Unlocks.Recipes(new[] { 309 }, new[] { 9102 }, new[] { 9102, 9102 }));
        Assert.Null(Unlocks.Recipes(new[] { 309, 9102 }, new[] { 9102 }, new[] { 9102 }));
    }

    [Fact]
    public void TurningOffTakesTheQuestLineAndItsBreakBackOut()
    {
        Assert.Equal("Build a solar panel.", Unlocks.WithoutLine("Build a solar panel.\nAlso a turbine.", "Also a turbine.", "\n"));
        Assert.Equal("", Unlocks.WithoutLine("Also a turbine.", "Also a turbine.", "\n"));
        Assert.Null(Unlocks.WithoutLine("Build a solar panel.", "Also a turbine.", "\n"));
    }

    [Fact]
    public void AQuestLineTakenOutAndPutBackReadsAsBefore()
    {
        const string text = "Build a solar panel.";
        var with = Unlocks.WithLine(text, "Also a turbine.", "\n")!;

        Assert.Equal(text, Unlocks.WithoutLine(with, "Also a turbine.", "\n"));
    }

    [Fact]
    public void AShopListsOnlyTheTurbinesWithStock()
    {
        Assert.Equal(new[] { (910003, 1), (910001, 2) }, Unlocks.Stocked(new[] { (910003, 1), (910002, 0), (910001, 2) }));
    }

    [Fact]
    public void AQuestRewardGainsTheTurbinesRecipeAtTheEnd()
    {
        Assert.Equal(new[] { 309, 310, 9102 }, Unlocks.WithRecipes(new[] { 309, 310 }, new[] { 9102 }));
    }

    [Fact]
    public void ARewardThatAlreadyHasTheRecipeIsLeftAlone()
    {
        Assert.Null(Unlocks.WithRecipes(new[] { 309, 9102 }, new[] { 9102 }));
    }

    [Fact]
    public void OnlyTheMissingRecipesAreAddedAndEachOnce()
    {
        Assert.Equal(new[] { 9101, 9102 }, Unlocks.WithRecipes(new[] { 9101 }, new[] { 9101, 9102, 9102 }));
    }

    private static readonly int[] Ours = { 910001, 910002 };

    [Fact]
    public void AShopGainsEachTurbineWithItsStockAndKeepsItsOwnGoods()
    {
        var shop = Unlocks.Shop(new[] { 40001, 40002 }, new[] { 3, 1 }, Ours, new[] { (910002, 2), (910001, 2) });

        Assert.Equal(new[] { 40001, 40002, 910002, 910001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 1, 2, 2 }, shop.Value.Counts);
    }

    [Fact]
    public void AShopAlreadyStockedAsSetIsLeftAlone()
    {
        Assert.Null(Unlocks.Shop(new[] { 40001, 910002 }, new[] { 3, 2 }, Ours, new[] { (910002, 2) }));
    }

    [Fact]
    public void ANewStockSettingReplacesTheTurbinesCount()
    {
        var shop = Unlocks.Shop(new[] { 910002, 40001 }, new[] { 2, 3 }, Ours, new[] { (910002, 5) });

        Assert.Equal(new[] { 40001, 910002 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3, 5 }, shop.Value.Counts);
    }

    [Fact]
    public void AStockOfNoneTakesTheTurbineOffTheShelves()
    {
        var shop = Unlocks.Shop(new[] { 40001, 910002 }, new[] { 3, 2 }, Ours, new[] { (910002, 0) });

        Assert.Equal(new[] { 40001 }, shop!.Value.Ids);
        Assert.Equal(new[] { 3 }, shop.Value.Counts);
    }

    [Fact]
    public void TheQuestTextGainsTheWindLineAsItsOwnParagraph()
    {
        Assert.Equal("Build panels.\n\nWind too.", Unlocks.WithLine("Build panels.", "Wind too.", "\n\n"));
    }

    [Fact]
    public void TheWindLineIsNeverAddedTwice()
    {
        Assert.Null(Unlocks.WithLine("Build panels.\\n\\nWind too.", "Wind too.", "\\n\\n"));
    }

    [Fact]
    public void AnEmptyQuestTextBecomesJustTheLine()
    {
        Assert.Equal("Wind too.", Unlocks.WithLine(null, "Wind too.", "\n\n"));
    }

    // A live shop moves by the change in the setting, so turbines already bought stay bought.
    [Theory]
    [InlineData(2, 2, 3, 3)]   // nothing bought: the shop fills to the new setting
    [InlineData(1, 2, 3, 2)]   // one bought: one more than before
    [InlineData(2, 2, 0, 0)]   // off the shelves
    [InlineData(0, 2, 1, 0)]   // sold out and lowered: never below none
    [InlineData(5, 2, 3, 3)]   // more than the setting somehow: never above a full shop
    public void ALiveShopsCountMovesByTheChangeInTheSetting(int current, int before, int after, int expected)
    {
        Assert.Equal(expected, Unlocks.NewStock(current, before, after));
    }
}
