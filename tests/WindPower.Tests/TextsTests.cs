using ExiledToolkit.Kit;
using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public sealed class TextsTests
{
    // A line with its Chinese missing, or a {0} only one language has, shows the player a broken sentence.
    [Fact]
    public void EveryLineHasBothLanguagesWithTheSameSlots()
    {
        Assert.NotEmpty(TextsCheck.Collect(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Texts)));
    }

    // The dyed package name is built from two lines, so each language has to get its own half.
    [Fact]
    public void ADyedPackageIsNamedInEachLanguage()
    {
        var package = TurbineRows.Large.DyedPackage.With(Dyes.All[3].Name);

        Assert.Equal("Dusk Blue Large Mast Turbine Package", package.Pick(false));
        Assert.Equal("暮蓝大型桅杆风机包裹", package.Pick(true));
    }
}
