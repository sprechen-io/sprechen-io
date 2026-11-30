using Xunit;

namespace Sprechen.Contracts.Tests.ApiClient;

public sealed class MdaFormContractTypedClientTests
{
    [Fact]
    public async Task GetFormContractAsync_LoadsTypedContractAndCachesResolvedContract()
    {
        var handler = new EmbeddedContractsHttpMessageHandler();
        using var fixture = new ContractsApiTypedClientTestFixture(handler);
        var client = fixture.CreateFormContractClient();

        var first = await client.GetFormContractAsync(
            " sample.simple ",
            " two-groups ",
            " 1 ",
            CancellationToken.None);
        var second = await client.GetFormContractAsync(
            "sample.simple",
            "two-groups",
            "1",
            CancellationToken.None);

        Assert.Same(first, second);
        Assert.Equal("sample.simple", first.ApplicationId);
        Assert.Equal("two-groups", first.FormId);
        Assert.Equal(1, handler.GetCallCount("form-contract:sample.simple/two-groups/1"));
        Assert.Equal(1, handler.GetCallCount("field-definitions:sample.simple.fields.multilingual/1"));
        Assert.Equal(1, handler.GetCallCount("variable-definitions:sample.simple.variables.multilingual/1"));
    }
}
