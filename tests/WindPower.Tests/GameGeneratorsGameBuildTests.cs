using System.Text.Json;
using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

/// <summary>
/// The turbines against the game's wind generators, read from the game's tables. Tagged GameBuild so
/// update-check.py runs it after every game update.
/// </summary>
[Trait("Category", "GameBuild")]
public class GameGeneratorsGameBuildTests
{
    private const int GameMedium = 20;
    private const int GameSmall = 21;

    // The game multiplies the weather's wind by the row's BasePower, so an equal row makes equal power in every weather.
    [Theory]
    [InlineData("Medium", GameMedium, 1f)]
    [InlineData("Small", GameSmall, 1f)]
    [InlineData("Large", GameMedium, 2f)]
    public void ATurbinesPowerRowIsTheGameGeneratorsRow(string size, int gameId, float times)
    {
        var fields = Fields(size, Table.Electrical);
        var game = Rows("Config_FurnitureElectrical").Single(row => row.GetProperty("ID").GetInt32() == gameId);

        Assert.Equal(game.GetProperty("ElectricalType").GetInt32(), fields["ElectricalType"]);
        Assert.Equal(game.GetProperty("BasePower").GetSingle() * times, fields["BasePower"]);
        Assert.Equal(game.GetProperty("AllowedRooms").EnumerateArray().Select(room => room.GetInt32()), (int[])fields["AllowedRooms"]);
    }

    // The furniture row says its type a second time, and other parts of the game read that one.
    [Theory]
    [InlineData("Medium")]
    [InlineData("Small")]
    [InlineData("Large")]
    public void ATurbinesFurnitureRowHasTheGameGeneratorsType(string size)
    {
        var game = Rows("Config_Furniture").Where(row => row.GetProperty("ElectricalFurnitureID").GetInt32() is GameMedium or GameSmall).Select(row => row.GetProperty("ElectricalType").GetInt32()).Distinct();

        Assert.Equal(Assert.Single(game), Fields(size, Table.Furniture)["ElectricalType"]);
    }

    // The mod's own sum runs when a setting changes the power, and has to start from the same number as the game's.
    [Fact]
    public void TheModsSumMatchesTheGamesInEveryWeather()
    {
        var weathers = Rows("Config_Weather").ToList();

        Assert.NotEmpty(weathers);

        foreach (var kind in TurbineRows.All)
        {
            var basePower = (float)Fields(kind.Size, Table.Electrical)["BasePower"];

            foreach (var wind in weathers.Select(row => row.GetProperty("WindValue").GetSingle()))
                Assert.Equal(wind * basePower, WindOutput.Power(kind.Defaults.RatedPower, WindOutput.GameShare(wind), isOnTerrace: false, terracePercent: 0), 4);
        }
    }

    // RatedPower is what a turbine makes in full wind, and the texts name Severe Cold and Heavy Rain as full wind.
    [Fact]
    public void FullWindIsTheStrongestWindInTheGame() =>
        Assert.Equal(WindOutput.GameFullWind, Rows("Config_Weather").Max(row => row.GetProperty("WindValue").GetSingle()));

    [Fact]
    public void AChangedRatingReachesThePowerRow()
    {
        var kind = TurbineRows.All.Single(kind => kind.Size == "Large");
        var plan = TurbineRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults.ShopPrice, ratedPower: 100f);

        Assert.Equal(50f, plan.Rows.Single(row => row.Table == Table.Electrical).Fields.Single(field => field.Name == "BasePower").Value);
    }

    private static Dictionary<string, object> Fields(string size, Table table)
    {
        var kind = TurbineRows.All.Single(kind => kind.Size == size);
        var plan = TurbineRows.Plan(kind, MaterialList.Standard(kind.Defaults.Materials), kind.Defaults.ShopPrice);

        return plan.Rows.Single(row => row.Table == table).Fields.ToDictionary(field => field.Name, field => field.Value);
    }

    private static IEnumerable<JsonElement> Rows(string table) =>
        File.ReadLines(Repo.Above("game-ref", "BepInEx", "data-dump", table + ".jsonl")).Where(line => line.Length > 0).Select(line => JsonDocument.Parse(line).RootElement);
}
