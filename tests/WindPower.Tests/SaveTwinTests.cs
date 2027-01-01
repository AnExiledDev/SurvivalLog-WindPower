using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public class SaveTwinTests
{
    private static readonly IReadOnlyList<TurbineKind> Kinds = TurbineRows.All;

    private static TurbineKind Kind(string size) => TurbineRows.All.Single(kind => kind.Size == size);

    private static SaveTwin.Fields Placed(TurbineKind kind) => new() { AgentConfigId = kind.Ids.Furniture };

    // A turbine whose rows were not added has an id the game cannot create, so its save must stay a solar panel and
    // keep its marker for a later load.
    [Fact]
    public void ATurbineThatWasNotAddedStaysASolarPanelAndKeepsItsMarker()
    {
        var small = Kind("Small");
        var save = Placed(small);

        SaveTwin.ToStock(ref save, Kinds);
        var marker = save.Name;

        Assert.False(SaveTwin.FromStock(ref save, Kinds.Where(kind => kind != small).ToList()));
        Assert.Equal(small.Stock.Furniture, save.AgentConfigId);
        Assert.Equal(marker, save.Name);
        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(marker, save.Name);
    }

    // Without the mod the game must find an id it knows, or the save does not load.
    [Theory]
    [InlineData("Medium", 40001)]
    [InlineData("Large", 40002)]
    [InlineData("Small", 40000)]
    public void APlacedTurbineIsSavedAsTheSolarPanelOfItsSize(string size, int solarPanel)
    {
        var kind = Kind(size);
        var save = Placed(kind);

        Assert.True(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(solarPanel, save.AgentConfigId);
        Assert.StartsWith(kind.SaveMarker, save.Name);
        Assert.StartsWith(SaveTwin.MarkerStart, save.Name);
    }

    [Theory]
    [InlineData("Medium")]
    [InlineData("Large")]
    [InlineData("Small")]
    public void LoadingWithTheModTurnsItBackIntoTheSameTurbine(string size)
    {
        var kind = Kind(size);
        var save = Placed(kind);

        SaveTwin.ToStock(ref save, Kinds);

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(kind.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    [Theory]
    [InlineData("Medium")]
    [InlineData("Large")]
    [InlineData("Small")]
    public void APackedTurbineSwapsItsPackedIdToo(string size)
    {
        var kind = Kind(size);
        var save = new SaveTwin.Fields { AgentConfigId = 7, IsBagFurniture = true, BagFurnitureConfigId = kind.Ids.Furniture };

        SaveTwin.ToStock(ref save, Kinds);

        Assert.Equal((7, kind.Stock.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((7, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    // Saves from before the medium turbine carry this exact marker, and must still load as large turbines.
    [Fact]
    public void AnOlderSavesTurbineLoadsAsTheLargeTurbine()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 40002, Name = "WindPower.Turbine:a" };

        Assert.True(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(TurbineRows.Large.Ids.Furniture, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // The large marker is the start of the medium's text up to "Turbine", so a loose match would read one as the other.
    [Fact]
    public void ASmallTurbinesMarkerIsNeverReadAsAnotherOne()
    {
        foreach (var kinds in new[] { Kinds, Kinds.Reverse().ToList() })
        {
            var save = new SaveTwin.Fields { AgentConfigId = TurbineRows.Small.Stock.Furniture, Name = TurbineRows.Small.SaveMarker + "a" };

            Assert.True(SaveTwin.FromStock(ref save, kinds));
            Assert.Equal(TurbineRows.Small.Ids.Furniture, save.AgentConfigId);
        }
    }

    [Fact]
    public void AMediumTurbinesMarkerIsNeverReadAsALargeOne()
    {
        foreach (var kinds in new[] { Kinds, Kinds.Reverse().ToList() })
        {
            var save = new SaveTwin.Fields { AgentConfigId = TurbineRows.Medium.Stock.Furniture, Name = TurbineRows.Medium.SaveMarker + "a" };

            Assert.True(SaveTwin.FromStock(ref save, kinds));
            Assert.Equal(TurbineRows.Medium.Ids.Furniture, save.AgentConfigId);
        }
    }

    // A real solar panel has no marker, so loading must never turn it into a turbine.
    [Theory]
    [InlineData(40000)]
    [InlineData(40001)]
    [InlineData(40002)]
    public void ARealSolarPanelStaysASolarPanel(int solarPanel)
    {
        var save = new SaveTwin.Fields { AgentConfigId = solarPanel };

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.False(SaveTwin.FromStock(ref save, Kinds));
        Assert.Equal(solarPanel, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // Only the ids the marker names turn back: a marked packed id never changes the placed one.
    [Fact]
    public void OnlyTheIdsTheMarkerNamesAreTurnedBack()
    {
        var kind = TurbineRows.Large;
        var save = new SaveTwin.Fields { AgentConfigId = kind.Stock.Furniture, IsBagFurniture = true, BagFurnitureConfigId = kind.Stock.Furniture, Name = kind.SaveMarker + "b" };

        SaveTwin.FromStock(ref save, Kinds);

        Assert.Equal((kind.Stock.Furniture, kind.Ids.Furniture), (save.AgentConfigId, save.BagFurnitureConfigId));
    }

    [Fact]
    public void ASaveThatAlreadyHasANameIsLeftAlone()
    {
        var save = Placed(TurbineRows.Medium);

        save.Name = "Kitchen";

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal((TurbineRows.Medium.Ids.Furniture, "Kitchen"), (save.AgentConfigId, save.Name));
    }

    [Fact]
    public void OtherFurnitureIsNotTouched()
    {
        var save = new SaveTwin.Fields { AgentConfigId = 40003, Name = "Kitchen" };

        Assert.False(SaveTwin.FromStock(ref save, Kinds));

        save.Name = null;

        Assert.False(SaveTwin.ToStock(ref save, Kinds));
        Assert.Equal(40003, save.AgentConfigId);
        Assert.Null(save.Name);
    }

    // The save hook skips a save on the ids alone, so every turbine must still be found, standing or packed.
    [Theory]
    [InlineData("Small")]
    [InlineData("Medium")]
    [InlineData("Large")]
    public void TheIdCheckFindsEveryTurbineStandingOrPacked(string size)
    {
        var kind = Kind(size);

        Assert.True(TurbineRows.HasTurbine(kind.Ids.Furniture, false, 0));
        Assert.True(TurbineRows.HasTurbine(7, true, kind.Ids.Furniture));
    }

    // Whatever the id check skips must be something the swap would have left alone anyway.
    [Fact]
    public void WhatTheIdCheckSkipsTheSwapLeavesAlone()
    {
        var ids = new List<int> { 0, 7, 40003 };

        foreach (var kind in Kinds) ids.AddRange(new[] { kind.Ids.Furniture, kind.Stock.Furniture, kind.Ids.Item, kind.Ids.Recipe });

        foreach (var agent in ids)
            foreach (var isBag in new[] { false, true })
                foreach (var bag in ids)
                {
                    if (TurbineRows.HasTurbine(agent, isBag, bag)) continue;

                    var save = new SaveTwin.Fields { AgentConfigId = agent, IsBagFurniture = isBag, BagFurnitureConfigId = bag };

                    Assert.False(SaveTwin.ToStock(ref save, Kinds));
                }
    }

    // A turbine id sitting in the packed field of a save that is not packed is not a turbine.
    [Fact]
    public void APackedIdOnAnUnpackedSaveIsNotATurbine()
    {
        Assert.False(TurbineRows.HasTurbine(Kind("Small").Stock.Furniture, false, Kind("Small").Ids.Furniture));
    }
}
