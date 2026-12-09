using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry.EvaluationTelemetryTaskOutboxFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

[Collection(CollectionName)]
public sealed class EvaluationTelemetryOutboxCompositionTests
{
    [Fact]
    public async Task RegisteredOutbox_LogsTaskStartUnderTheEvaluationTelemetryCategory()
    {
        const string category = "Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry";
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var provider = new Mock<ILoggerProvider>();
        provider.Setup(value => value.CreateLogger(It.IsAny<string>())).Returns(logger);
        var services = new ServiceCollection();
        services.AddLogging(logging => logging
            .AddProvider(provider.Object)
            .AddFilter(static (name, level) => name == category && level == LogLevel.Information));
        services.AddScoped<IEvaluationTelemetryOutboxStore, InMemoryEvaluationTelemetryOutboxStore>();
        services.AddScoped<IEvaluationTelemetryDeliveryTransport, RecordingEvaluationTelemetryDeliveryTransport>();
        services.AddScoped<IEvaluationTelemetryExclusiveLease, ImmediateEvaluationTelemetryExclusiveLease>();
        services.AddScoped<IStudyTelemetryContext, StudyTelemetryContext>();
        services.AddScoped<IOperationalProbeSession, OperationalProbeSession>();
        services.AddWebSprechenSpeechAssistantTelemetry();
        services.Configure<EvaluationTelemetryOptions>(options => options.RequireStudyContext = false);

        using var root = services.BuildServiceProvider(validateScopes: true);
        using var scope = root.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<EvaluationTelemetryTaskOutbox>();

        await StartTaskAsync(outbox);

        provider.Verify(value => value.CreateLogger(category), Times.Once);
        var entry = Assert.Single(logger.Entries, entry =>
            entry.Values["{OriginalFormat}"] is string template
                && template.StartsWith("evaluation_delivery_enqueued ", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal(TelemetryEventNames.TaskStart, entry.Values[TelemetryEnvelopeFieldNames.Event]);
        Assert.Equal(Identity().ParticipantId, entry.Values[TelemetryEnvelopeFieldNames.ParticipantId]);
    }
}
