namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormConstraintValidatorTestCollection.Name)]
public sealed class FormConstraintValidatorSeverityTests
{
    [Fact]
    public void SeverityRank_Error_Returns3()
    {
        Assert.Equal(3, FormConstraintValidator.SeverityRank(SeverityLevels.Error));
    }

    [Fact]
    public void SeverityRank_Warning_Returns2()
    {
        Assert.Equal(2, FormConstraintValidator.SeverityRank(SeverityLevels.Warning));
    }

    [Fact]
    public void SeverityRank_Info_Returns1()
    {
        Assert.Equal(1, FormConstraintValidator.SeverityRank(SeverityLevels.Info));
    }

    [Fact]
    public void SeverityRank_Unknown_Returns0()
    {
        Assert.Equal(0, FormConstraintValidator.SeverityRank("unknown"));
    }

    [Fact]
    public void SeverityRank_CaseInsensitive()
    {
        Assert.Equal(3, FormConstraintValidator.SeverityRank("ERROR"));
        Assert.Equal(2, FormConstraintValidator.SeverityRank("Warning"));
        Assert.Equal(1, FormConstraintValidator.SeverityRank("INFO"));
    }
}
