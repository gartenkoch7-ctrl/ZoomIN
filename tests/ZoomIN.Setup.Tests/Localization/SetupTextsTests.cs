using ZoomIN.Setup.Localization;

namespace ZoomIN.Setup.Tests.Localization;

/// <summary>
/// The wizard builds its step keys at run time ("Step{n}.Title"/"Step{n}.Text"), so a missing entry
/// only shows up as the raw key on screen (found on a fresh Windows 11, 0.9.2: "Step3.Text").
/// </summary>
public sealed class SetupTextsTests
{
    public static TheoryData<int> Steps => new() { 0, 1, 2, 3, 4 };

    [Theory]
    [MemberData(nameof(Steps))]
    public void EveryStep_HasTitleAndText_InBothLanguages(int step)
    {
        foreach (var key in new[] { $"Step{step}.Title", $"Step{step}.Text" })
        {
            Assert.True(SetupTextsGerman.All.ContainsKey(key), $"German text missing: {key}");
            Assert.True(SetupTextsEnglish.All.ContainsKey(key), $"English text missing: {key}");
        }
    }

    [Fact]
    public void BothLanguages_HaveTheSameKeys()
    {
        var onlyGerman = SetupTextsGerman.All.Keys.Except(SetupTextsEnglish.All.Keys).Order();
        var onlyEnglish = SetupTextsEnglish.All.Keys.Except(SetupTextsGerman.All.Keys).Order();

        Assert.Empty(onlyGerman);
        Assert.Empty(onlyEnglish);
    }
}
