using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

[Collection(nameof(SpeechProxyServiceTests))]
public sealed class SpeechProxyServiceTests
{
    [Fact]
    public async Task GetSupportedLanguages_ForwardsRequestToBackend()
    {
        Empty? forwardedRequest = null;
        var forwardedCancellationToken = CancellationToken.None;
        var backendResponse = new SprechenProto.SupportedLanguagesResponse
        {
            DefaultIsoCode = "de",
            Languages =
            {
                new SprechenProto.SupportedLanguage
                {
                    IsoCode = "de",
                    DisplayName = "Deutsch"
                },
                new SprechenProto.SupportedLanguage
                {
                    IsoCode = "en",
                    DisplayName = "English"
                }
            }
        };

        var backend = new FakeSupportedLanguagesClient((request, cancellationToken) =>
        {
            forwardedRequest = request;
            forwardedCancellationToken = cancellationToken;
            return backendResponse;
        });

        using var cancellationSource = new CancellationTokenSource();
        var proxy = new SpeechProxyService(backend, NullLogger<SpeechProxyService>.Instance);
        var request = new Empty();

        var response = await proxy.GetSupportedLanguages(
            request,
            CreateContext("GetSupportedLanguages", cancellationSource.Token));

        Assert.Same(backendResponse, response);
        Assert.Same(request, forwardedRequest);
        Assert.Equal(cancellationSource.Token, forwardedCancellationToken);
        Assert.Equal("de", response.DefaultIsoCode);
        Assert.Equal(["de", "en"], response.Languages.Select(language => language.IsoCode));
    }
}
