using ExiledToolkit.Kit;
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
}
