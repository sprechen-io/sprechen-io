using Grpc.Core;
using Grpc.Core.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Monstertacle.SharpQrs;
using Sprechen.Service.Application;
using Sprechen.Service.Application.Cqrs.LanguageCatalog;
using Sprechen.Service.Application.Cqrs.SpeechSynthesis;
using Sprechen.Service.Grpc;

namespace Sprechen.Service.Tests.Grpc.Endpoints;

internal static class GrpcEndpointTestFactory
{
    public static Mock<ISupportedLanguagesService> CreateSupportedLanguages()
        => CreateSupportedLanguages(includeEnglish: true);

    public static Mock<ISupportedLanguagesService> CreateSupportedLanguages(bool includeEnglish)
    {
        var supportedLanguages = new Mock<ISupportedLanguagesService>(MockBehavior.Strict);
        SupportedLanguage[] languages = includeEnglish
            ? [new SupportedLanguage("de", "Deutsch"), new SupportedLanguage("en", "English")]
            : [new SupportedLanguage("de", "Deutsch")];
        supportedLanguages.SetupGet(service => service.DefaultIsoCode).Returns("de");
        supportedLanguages
            .SetupGet(service => service.Languages)
            .Returns(languages);
        supportedLanguages
            .Setup(service => service.IsSupportedIsoCode(It.IsAny<string>()))
            .Returns((string code) => string.Equals(code, "de", StringComparison.OrdinalIgnoreCase)
                                     || (includeEnglish && string.Equals(code, "en", StringComparison.OrdinalIgnoreCase)));

        return supportedLanguages;
    }

    public static SpeechRequestValidator CreateRequestValidator(ISupportedLanguagesService supportedLanguages)
        => new(new LanguageResolver(supportedLanguages));

    public static ProviderExceptionToRpcMapper CreateExceptionMapper()
        => CreateExceptionMapper(NullLogger<SpeechGrpcService>.Instance);

    public static ProviderExceptionToRpcMapper CreateExceptionMapper(ILogger<SpeechGrpcService> logger)
        => new(logger);

    public static ICommandDispatcher CreateSynthesizeSpeechDispatcher(ITextToSpeechService textToSpeech)
    {
        var dispatcher = new CommandDispatcher();
        dispatcher.Register<SynthesizeSpeechCommand, IAsyncEnumerable<AudioSynthesisChunk>>(
            new SynthesizeSpeechCommandHandler(textToSpeech));
        return dispatcher;
    }

    public static IQueryDispatcher CreateListSupportedLanguagesDispatcher(ISupportedLanguagesService supportedLanguages)
    {
        var dispatcher = new QueryDispatcher();
        dispatcher.Register<ListSupportedLanguagesQuery, SupportedLanguagesResult>(
            new ListSupportedLanguagesQueryHandler(supportedLanguages));
        return dispatcher;
    }

    public static ServerCallContext CreateContext(string method)
        => CreateContext(method, CancellationToken.None);

    public static ServerCallContext CreateContext(string method, CancellationToken cancellationToken)
        => CreateContext(method, cancellationToken, new Metadata());

    public static ServerCallContext CreateContext(string method, CancellationToken cancellationToken, Metadata requestHeaders)
    {
        return TestServerCallContext.Create(
            method,
            null,
            DateTime.UtcNow.AddMinutes(1),
            requestHeaders,
            cancellationToken,
            "127.0.0.1",
            null,
            null,
            _ => Task.CompletedTask,
            static () => new WriteOptions(),
            static _ => { });
    }
}
