using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormStatus.GetFormSummaryQueryHandlerTestsSupport;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormStatus;

public sealed class GetFormSummaryQueryHandlerTests
{
    #region GetSummary Tests

    [Fact]
    public async Task HandleAsync_WithValues_ReturnsSummaryLines()
    {
        var result = await ReadSummaryAsync(new()
        {
            ["field1"] = ("Name", "John Doe"),
            ["field2"] = ("Email", "john@example.com")
        });

        Assert.Equal(2, result.Lines.Length);
        Assert.Contains(result.Lines, l => l.Label == "Name" && l.Value == "John Doe");
        Assert.Contains(result.Lines, l => l.Label == "Email" && l.Value == "john@example.com");
    }

    [Fact]
    public async Task HandleAsync_EmptyForm_ReturnsEmptyLines()
    {
        var result = await ReadSummaryAsync(new());

        Assert.Empty(result.Lines);
    }

    [Fact]
    public async Task HandleAsync_SkipsNullValues()
    {
        var result = await ReadSummaryAsync(new()
        {
            ["field1"] = ("Name", "John"),
            ["field2"] = ("Email", null),
            ["field3"] = ("Phone", "123456")
        });

        Assert.Equal(2, result.Lines.Length);
        Assert.DoesNotContain(result.Lines, l => l.Label == "Email");
    }

    [Fact]
    public async Task HandleAsync_SkipsEmptyValues()
    {
        var result = await ReadSummaryAsync(new()
        {
            ["field1"] = ("Name", "John"),
            ["field2"] = ("Email", ""),
            ["field3"] = ("Phone", "   ")
        });

        Assert.Single(result.Lines);
        Assert.Equal("Name", result.Lines[0].Label);
    }

    [Fact]
    public async Task HandleAsync_PreservesFieldOrder()
    {
        var result = await ReadSummaryAsync(
            new()
            {
                ["field1"] = ("First", "A"),
                ["field2"] = ("Second", "B"),
                ["field3"] = ("Third", "C")
            },
            orderedFieldIds: ["field3", "field1", "field2"]);

        Assert.Equal(3, result.Lines.Length);
        Assert.Equal("Third", result.Lines[0].Label);
        Assert.Equal("First", result.Lines[1].Label);
        Assert.Equal("Second", result.Lines[2].Label);
    }

    #endregion

    private static Task<FormSummaryResult> ReadSummaryAsync(
        Dictionary<string, (string Label, string? Value)> fields,
        string[]? orderedFieldIds = null)
    {
        var state = new TestFormState(fields, orderedFieldIds);
        var handler = new GetFormSummaryQueryHandler(state);
        return handler.HandleAsync(new GetFormSummaryQuery());
    }
}



