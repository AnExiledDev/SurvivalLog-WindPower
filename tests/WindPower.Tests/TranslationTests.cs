using System.Text.Json;
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;
using WindPower.Core;
using Xunit;

namespace WindPower.Tests;

public class TranslationTests
{
    [Fact]
    public void Every_line_is_translated_in_every_language_the_mod_comes_in()
    {
        var problems = TranslationCheck.Problems(typeof(TranslationTests).Assembly, "WindPower", typeof(Texts));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
    // Built from an upgrade's name, so a new wording in the mod or in Exiled's Toolkit has to be translated here again.
    [Fact]
    public void The_upgrade_settings_are_translated_in_every_language()
    {
        var assembly = typeof(TranslationTests).Assembly;
        var files = assembly.GetManifestResourceNames().Where(name => name.Contains(".translations.")).ToArray();

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            using var json = JsonDocument.Parse(assembly.GetManifestResourceStream(file)!);
            var entries = json.RootElement.GetProperty("entries");

            for (var i = 0; i < TurbineUpgrades.StepCount; i++)
            {
                var (id, name) = (TurbineUpgrades.StepIds[i], TurbineUpgrades.StepNames[i]);

                AssertTranslated($"{TurbineUpgrades.Section}.{id}Power", $"{UpgradeNotes.Power(name).En}\n{UpgradeNotes.Power(name).Zh}");

                foreach (var size in TurbineUpgrades.Sizes)
                {
                    AssertTranslated($"{TurbineUpgrades.CostSection(size)}.{id}Materials", UpgradeCostNotes.Materials(name));
                    AssertTranslated($"{TurbineUpgrades.CostSection(size)}.{id}Level", UpgradeCostNotes.Level(name, UpgradeNotes.LevelName));
                }
            }

            void AssertTranslated(string key, string description)
            {
                var entry = entries.GetProperty($"WindPower.config.{key}");

                Assert.Equal(description, entry.GetProperty("en").GetString() + "\n" + entry.GetProperty("zh").GetString());
                Assert.False(string.IsNullOrWhiteSpace(entry.GetProperty("text").GetString()), $"{file}: {key}");
            }
        }
    }
}
