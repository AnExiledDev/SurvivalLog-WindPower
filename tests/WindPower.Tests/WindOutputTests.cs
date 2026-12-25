using System;
using System.Linq;
using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public class WindOutputTests
{
    // A round rating so each weather's share reads easily; the turbines' own ratings are settings.
    private const float Rated = 48f;

    // Weather ids from Config_Weather. This is the mod's own table, used while UseGameWind is off.
    [Theory]
    [InlineData(12, 0)]   // Heavy Smog: still air
    [InlineData(1, 6)]    // Clear
    [InlineData(8, 5)]    // frost-clear
    [InlineData(2, 10)]   // Cloudy
    [InlineData(3, 17)]   // Rainy
    [InlineData(11, 22)]  // Continuous Rain
    [InlineData(10, 36)]  // Heavy Rain, tail furled
    [InlineData(4, 26)]   // Mild Cold
    [InlineData(16, 38)]  // Moderate Cold Rain
    [InlineData(6, 48)]   // Severe Cold: the full rating
    public void EachWeatherGivesItsShareOfTheRatingInTheYard(int weatherId, int power)
    {
        Assert.Equal(power, WindOutput.Shown(WindOutput.Power(Rated, WindOutput.Share(weatherId), isOnTerrace: false, terracePercent: 0)));
    }

    // With TerraceBonus at 20, Severe Cold on the terrace is 48 x 1.2, more than the rating.
    [Theory]
    [InlineData(6, 58)]
    [InlineData(3, 20)]
    [InlineData(12, 0)]
    public void TheTerraceBonusSettingAddsItsShare(int weatherId, int power)
    {
        Assert.Equal(power, WindOutput.Shown(WindOutput.Power(Rated, WindOutput.Share(weatherId), isOnTerrace: true, terracePercent: 20)));
    }

    // The default is 0: the game's wind generators get nothing extra there either.
    [Fact]
    public void WithNoTerraceBonusTheTerraceMatchesTheYard()
    {
        Assert.Equal(WindOutput.Power(Rated, 0.75f, isOnTerrace: false, terracePercent: 0), WindOutput.Power(Rated, 0.75f, isOnTerrace: true, terracePercent: 0));
    }

    [Fact]
    public void ATerraceBonusPastTheMostCountsAsTheMost()
    {
        Assert.Equal(2f * Rated, WindOutput.Power(Rated, 1f, isOnTerrace: true, terracePercent: 500));
        Assert.Equal(Rated, WindOutput.Power(Rated, 1f, isOnTerrace: true, terracePercent: -50));
    }

    // The game's wind values: 0 clear, 1 cloudy, 1.5 rain and the milder cold, 2 Severe Cold and Heavy Rain.
    // A turbine rated like the game's Medium generator at full wind makes what that generator makes in every weather.
    [Theory]
    [InlineData(0f, 0)]
    [InlineData(1f, 50)]
    [InlineData(1.5f, 75)]
    [InlineData(2f, 100)]
    public void TheGamesWindGivesHalfItsValueAsAPercent(float windValue, int percent)
    {
        Assert.Equal(percent, WindOutput.Percent(WindOutput.GameShare(windValue)));
        Assert.Equal(windValue * 10f, WindOutput.Power(20f, WindOutput.GameShare(windValue), isOnTerrace: false, terracePercent: 0), 4);
    }

    [Fact]
    public void ABrokenGameWindValueCountsAsStill()
    {
        Assert.Equal(0f, WindOutput.GameShare(float.NaN));
        Assert.Equal(0f, WindOutput.GameShare(-3f));
    }

    // Power Manager's smog setting gives Heavy Smog a share of a clear day's wind, from whichever table is in use.
    // In the game's table a clear day is still, so it gives nothing there.
    [Fact]
    public void SmogWindBorrowsFromWhicheverClearDayWindIsInUse()
    {
        float Game(int id) => id == 2 ? 0.5f : 0f;
        float Breezy(int id) => id == 1 ? 0.4f : 0f;

        Assert.Equal(0f, WindOutput.Share(12, Game, 1f));
        Assert.Equal(0.2f, WindOutput.Share(12, Breezy, 0.5f), 4);
        Assert.Equal(0.5f, WindOutput.Share(2, Game, 1f));
    }

    [Fact]
    public void AWeatherAGameUpdateAddsGetsACloudyDaysWind()
    {
        Assert.Equal(WindOutput.Share(2), WindOutput.Share(99));
    }

    [Fact]
    public void ABadShareCountsAsStill()
    {
        Assert.Equal(0f, WindOutput.Power(Rated, -1f, isOnTerrace: true, terracePercent: 20));
        Assert.Equal(0, WindOutput.Percent(-1f));
    }

    // The medium turbine is rated at half the large one, so in any weather it makes half as much.
    [Fact]
    public void OutputScalesWithTheTurbinesRating()
    {
        var share = WindOutput.Share(3);

        Assert.Equal(WindOutput.Power(36f, share, isOnTerrace: false, terracePercent: 0) / 2f, WindOutput.Power(18f, share, isOnTerrace: false, terracePercent: 0), 4);
        Assert.Equal(0f, WindOutput.Power(-5f, share, isOnTerrace: false, terracePercent: 0));
    }

    private static int[] With(string key, int percent)
    {
        var percents = WeatherWinds.Defaults.ToArray();

        percents[Array.FindIndex(WeatherWinds.All.ToArray(), weather => weather.Key == key)] = percent;

        return percents;
    }

    // Each weather's wind is the player's setting: Rainy at 70 makes twice its default, and leaves the others alone.
    [Fact]
    public void AWeathersSettingSetsItsWind()
    {
        var percents = With("Rainy", 70);

        Assert.Equal(0.70f, WindOutput.Share(3, percents), 4);
        Assert.Equal(WindOutput.Share(2), WindOutput.Share(2, percents));
        Assert.Equal(0.70f, WindOutput.Share(6, With("SevereCold", 70)), 4);
    }

    // Weathers that differ only in rain share one setting.
    [Fact]
    public void ASettingCoversEveryWeatherInItsGroup()
    {
        var percents = With("ModerateCold", 90);

        Assert.Equal(0.90f, WindOutput.Share(5, percents), 4);
        Assert.Equal(0.90f, WindOutput.Share(16, percents), 4);
    }

    [Fact]
    public void AWeatherAGameUpdateAddsFollowsTheCloudySetting()
    {
        Assert.Equal(0.50f, WindOutput.Share(99, With("Cloudy", 50)), 4);
    }

    // A setting past the range BepInEx enforces (a hand-edited table) is held to it.
    [Fact]
    public void ASettingOutsideItsRangeIsHeldToIt()
    {
        Assert.Equal(0f, WindOutput.Share(3, With("Rainy", -20)));
        Assert.Equal(2f, WindOutput.Share(3, With("Rainy", 500)), 4);
    }

    // Heavy Smog given its own wind no longer counts as still air, so another mod's calm share leaves it alone.
    [Fact]
    public void ASmogSettingAboveZeroTakesOverFromCalmWind()
    {
        Assert.Equal(0.30f, WindOutput.Share(12, With("HeavySmog", 30), 1f), 4);
    }

    // Calm wind is a share of the Clear setting, not of the default: Clear at 40 and half calm give 20.
    [Fact]
    public void CalmWindFollowsTheClearSetting()
    {
        Assert.Equal(0.20f, WindOutput.Share(12, With("Clear", 40), 0.5f), 4);
    }

    // A smog share that is not a number counts as none, so a bad value from another mod cannot break the power total.
    [Fact]
    public void ASmogShareThatIsNotANumberGivesNoWind()
    {
        Assert.Equal(0f, WindOutput.Share(12, float.NaN));
    }

    // Power Manager's setting is for Heavy Smog only: another weather the player sets to 0 stays still.
    [Fact]
    public void AnotherWeatherSetToZeroStaysStillWithSmogWind()
    {
        var percents = With("Cloudy", 0);

        Assert.Equal(0f, WindOutput.Share(2, percents, 1f));
        Assert.Equal(WindOutput.Share(1, percents), WindOutput.Share(12, percents, 1f), 4);
    }

    // The defaults are the table the earlier versions shipped, so no player's wind changes on update.
    [Fact]
    public void TheDefaultsKeepTheOldTable()
    {
        Assert.Equal(new[] { 0, 10, 12, 20, 35, 45, 55, 75, 80, 100 }, WeatherWinds.Defaults);
    }

    // Every weather id 1 to 17 belongs to exactly one setting.
    [Fact]
    public void EveryKnownWeatherHasOneSetting()
    {
        for (var id = 1; id <= 17; id++)
            Assert.Single(WeatherWinds.All, weather => Array.IndexOf(weather.Ids, id) >= 0);
    }

    private static string Note(float rated, float windValue, bool isOnTerrace, int terracePercent) =>
        WindOutput.Note("Rated {0}", "2F terrace +{0}%", "Rainy", rated, WindOutput.GameShare(windValue), isOnTerrace, terracePercent);

    // The game writes "Rated 20 x Rainy 1.5" for a generator with BasePower 20. A setting must not change what Rated means.
    [Theory]
    [InlineData(40f, 1.5f, "Rated 20 \u00d7 Rainy 1.5")]
    [InlineData(40f, 2f, "Rated 20 \u00d7 Rainy 2")]
    [InlineData(25f, 1f, "Rated 12.5 \u00d7 Rainy 1")]
    [InlineData(10f, 0.35f, "Rated 5 \u00d7 Rainy 0.35")]
    public void TheNoteReadsLikeTheGamesWindGenerators(float rated, float windValue, string note)
    {
        Assert.Equal(note, Note(rated, windValue, isOnTerrace: false, terracePercent: 20));
    }

    [Fact]
    public void ATerraceTurbinesNoteAddsTheTerracesBonus()
    {
        Assert.Equal("Rated 20 \u00d7 Rainy 1, 2F terrace +20%", Note(40f, 1f, isOnTerrace: true, terracePercent: 20));
    }

    [Fact]
    public void ATerraceTurbinesNoteSaysNothingExtraWithNoBonus()
    {
        Assert.Equal("Rated 20 \u00d7 Rainy 1", Note(40f, 1f, isOnTerrace: true, terracePercent: 0));
    }

    // A player read a bare "30" as a wind speed and asked whether 30 was the most. The word says how strong the wind
    // is, and the "/100%" says 100% is full wind, so a gust past it reads as one.
    [Theory]
    [InlineData(0f, "Calm")]       // clear days and Heavy Smog
    [InlineData(1f, "Moderate")]   // Cloudy
    [InlineData(1.5f, "Strong")]   // rain and the milder cold snaps
    [InlineData(2f, "Gale")]       // Severe Cold and Heavy Rain: the full rating
    public void EachOfTheGamesWindsHasItsWord(float windValue, string word)
    {
        Assert.Equal(word, WindOutput.Strength(WindOutput.Percent(WindOutput.GameShare(windValue))).En);
    }

    [Theory]
    [InlineData(0, "Calm")]
    [InlineData(1, "Light")]
    [InlineData(39, "Light")]
    [InlineData(40, "Moderate")]
    [InlineData(69, "Moderate")]
    [InlineData(70, "Strong")]
    [InlineData(94, "Strong")]
    [InlineData(95, "Gale")]
    [InlineData(130, "Gale")]
    public void TheWordChangesAtEachBandsStart(int percent, string word)
    {
        Assert.Equal(word, WindOutput.Strength(percent).En);
    }

    [Fact]
    public void TheReadingGivesTheWordAndThePercentOutOfFullWind()
    {
        Assert.Equal("Light (30%/100%)", WindOutput.Reading("Light", 30));
        Assert.Equal("Gale (130%/100%)", WindOutput.Reading("Gale", 130));
    }

    [Fact]
    public void EveryStrengthWordHasChinese()
    {
        Assert.All(WindOutput.Strengths, strength => Assert.False(string.IsNullOrWhiteSpace(strength.Word.Zh)));
        Assert.All(WindOutput.Strengths, strength => Assert.Contains(strength.Word, TurbineRows.SharedLines));
    }

    private const string Panel =
        "[{\"id\":\"11\",\"name\":\"Large Solar Panel\",\"status\":\"gen\",\"power\":24}," +
        "{\"id\":\"22\",\"name\":\"Large \\\"Wind\\\" Turbine, {big}\",\"status\":\"idle\",\"reason\":\"Night\",\"power\":0}," +
        "{\"id\":\"33\",\"name\":\"Lamp\",\"status\":\"on\",\"power\":3}]";

    [Fact]
    public void ATurbineRowGeneratesItsWindPowerAndKeepsItsName()
    {
        var (json, added) = WindOutput.Rewrite(Panel, new Dictionary<string, int> { ["22"] = 12 }, isStill: false);

        Assert.Contains("{\"id\":\"22\",\"name\":\"Large \\\"Wind\\\" Turbine, {big}\",\"status\":\"gen\",\"power\":12}", json);
        Assert.DoesNotContain("Night", json);
        Assert.Equal(12, added);
    }

    [Fact]
    public void OtherRowsAreLeftExactlyAsTheGameWroteThem()
    {
        var (json, _) = WindOutput.Rewrite(Panel, new Dictionary<string, int> { ["22"] = 12 }, isStill: false);

        Assert.StartsWith("[{\"id\":\"11\",\"name\":\"Large Solar Panel\",\"status\":\"gen\",\"power\":24},", json);
        Assert.EndsWith(",{\"id\":\"33\",\"name\":\"Lamp\",\"status\":\"on\",\"power\":3}]", json);
    }

    // The game already counted whatever power it gave the row, so only the difference is added to the panel's total.
    [Fact]
    public void TheTotalGrowsOnlyByWhatTheGameDidNotAlreadyCount()
    {
        var gave = Panel.Replace("\"power\":0}", "\"power\":5}");

        Assert.Equal(7, WindOutput.Rewrite(gave, new Dictionary<string, int> { ["22"] = 12 }, isStill: false).Added);
    }

    [Fact]
    public void AnIdThatIsOnlyThePrefixOfAnotherIsNotRewritten()
    {
        var (json, added) = WindOutput.Rewrite(Panel, new Dictionary<string, int> { ["2"] = 12, ["3"] = 9 }, isStill: false);

        Assert.Equal(Panel, json);
        Assert.Equal(0, added);
    }

    // The game's wind generators say "No wind" in the panel, and a turbine that said "Generating" at 0 looked broken.
    [Fact]
    public void ATurbineWithNoWindSaysSoInsteadOfGenerating()
    {
        var (json, added) = WindOutput.Rewrite(Panel, new Dictionary<string, int> { ["22"] = 0 }, isStill: true);

        Assert.Contains("Turbine, {big}\",\"status\":\"idle\",\"reason\":\"no_wind\",\"power\":0}", json);
        Assert.Equal(0, added);
    }

    // RatedPower at 0. The game only looks at the wind to pick the status, so its own generators say "gen" here too.
    [Fact]
    public void ATurbineThatMakesNothingInWindStillSaysItIsGenerating()
    {
        var (json, _) = WindOutput.Rewrite(Panel, new Dictionary<string, int> { ["22"] = 0 }, isStill: false);

        Assert.Contains("Turbine, {big}\",\"status\":\"gen\",\"power\":0}", json);
    }

    // The game's sum stands only when nothing asks for different power. Any one of these must switch the hooks on.
    [Theory]
    [InlineData(true, 0, 1f, 0f, true)]
    [InlineData(false, 0, 1f, 0f, false)]
    [InlineData(true, 20, 1f, 0f, false)]
    [InlineData(true, 0, 1.5f, 0f, false)]
    [InlineData(true, 0, 0f, 0f, false)]
    [InlineData(true, 0, 1f, 0.5f, false)]
    public void TheGamesSumIsLeftAloneOnlyWithNothingChangingIt(bool useGameWind, int terracePercent, float boost, float calm, bool isGamePower) =>
        Assert.Equal(isGamePower, WindOutput.IsGamePower(useGameWind, terracePercent, boost, calm));

    // The game's wind is steady for as long as a weather lasts, so a saved Variation must not move it.
    [Fact]
    public void VariationOnlyMovesTheWindWithTheModsOwnWeatherSettings()
    {
        Assert.Equal(0, WindVariation.InUse(useGameWind: true, percent: 30));
        Assert.Equal(30, WindVariation.InUse(useGameWind: false, percent: 30));
    }
}
