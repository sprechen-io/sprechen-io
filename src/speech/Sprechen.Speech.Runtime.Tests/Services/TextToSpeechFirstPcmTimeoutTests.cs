using System.Reflection;
using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Proto;
using Sprechen.Speech.App.GrpcInfrastructure.Extensions;
using SpeechGrpcClient = Sprechen.Proto.Speech.SpeechClient;
using static Sprechen.Speech.Runtime.Tests.Services.TextToSpeechFirstPcmTimeoutFixture;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(TextToSpeechFirstPcmTimeoutTests))]
public sealed class TextToSpeechFirstPcmTimeoutTests
{
    private readonly TextToSpeechFirstPcmTimeoutFixture _fixture = new();

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public async Task SpeakAsync_WhenNoAlignedPcmArrives_EndsWithProviderFailureAndLocalCue(int prefixBytes)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.SetupGet(r => r.Current).Returns(new AudioResponse
        {
            MimeType = AudioMimeType.AudioPcm,
            SampleRateHz = PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ,
            Data = ByteString.CopyFrom(new byte[Math.Max(0, prefixBytes)])
        });
        var prefixPending = prefixBytes >= 0;
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(async (CancellationToken token) =>
        {
            if (prefixPending)
            {
                prefixPending = false;
                return true;
            }

            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return false;
        });
        _fixture.Transport.SetReader(reader.Object);
        var runner = _fixture.CreateRunner();
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var task = runner.SpeakAsync("Synthetic prompt", "de", 1, SpokenAnnouncementKind.Prompt, watchdog.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(1, _fixture.Transport.Calls);
        Assert.Equal(1, _fixture.Transport.Disposed);
        _fixture.Pcm.Verify(p => p.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        _fixture.Pcm.Verify(p => p.ResetAsync(It.IsAny<CancellationToken>()), Times.AtLeast(2));
        _fixture.Earcon.Verify(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()), Times.Once);
        _fixture.PlaybackState.Verify(p => p.NotifyPlaybackStarted(), Times.Once);
        _fixture.PlaybackState.Verify(p => p.NotifyPlaybackCompleted(), Times.Once);
        Assert.Equal(1, _fixture.Clock.Disposed);
    }

    [Fact]
    public async Task SpeakAsync_WhenFirstEnqueueWins_LaterExpiryDoesNotCancelLongStream()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0;
        var streamToken = CancellationToken.None;
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.SetupGet(r => r.Current).Returns(Chunk());
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(async (CancellationToken token) =>
        {
            if (++reads == 1) return true;
            streamToken = token;
            entered.TrySetResult();
            await finish.Task.WaitAsync(token);
            return false;
        });
        _fixture.Transport.SetReader(reader.Object);
        var task = SpeakAsync(_fixture.CreateRunner());
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        _fixture.Clock.ExpireFirst();
        Assert.False(streamToken.IsCancellationRequested);
        Assert.False(task.IsCompleted);
        finish.SetResult();
        await task.WaitAsync(TimeSpan.FromSeconds(2));

        _fixture.Pcm.Verify(p => p.DrainAsync(It.IsAny<CancellationToken>()), Times.Once);
        _fixture.Earcon.Verify(p => p.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(1, _fixture.Clock.Disposed);
    }

    [Fact]
    public async Task SpeakAsync_WhenExpiryWins_LateEnqueueCannotRevivePlayback()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Pcm.Setup(p => p.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .Returns((byte[] _, CancellationToken _) => new ValueTask(EnqueueAsync()));
        async Task EnqueueAsync()
        {
            entered.TrySetResult();
            await finish.Task;
        }
        _fixture.Transport.SetReader(OneChunkReader());
        var task = SpeakAsync(_fixture.CreateRunner());
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();
        finish.SetResult();

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(1, _fixture.Transport.Calls);
        Assert.Equal(1, _fixture.Transport.Disposed);
        _fixture.Pcm.Verify(p => p.DrainAsync(It.IsAny<CancellationToken>()), Times.Never);
        _fixture.Pcm.Verify(p => p.ResetAsync(It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SpeakAsync_WhenPreparationExpires_DoesNotOpenTransport(bool duringInitialize)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (duringInitialize)
            _fixture.Pcm.Setup(p => p.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns((int _, CancellationToken token) => StallAsync(token));
        else
            _fixture.Pcm.Setup(p => p.ResetAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) => token.CanBeCanceled ? new ValueTask(StallAsync(token)) : ValueTask.CompletedTask);
        async Task StallAsync(CancellationToken token)
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
        }
        var task = SpeakAsync(_fixture.CreateRunner());
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(0, _fixture.Transport.Calls);
        _fixture.Earcon.Verify(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()), Times.Once);
        _fixture.PlaybackState.Verify(p => p.NotifyPlaybackCompleted(), Times.Once);
    }
}

[Collection(nameof(TextToSpeechFirstPcmTimeoutTests))]
public sealed class TextToSpeechFirstPcmRetryTests
{
    private readonly TextToSpeechFirstPcmTimeoutFixture _fixture = new();

    [Fact]
    public async Task SpeakAsync_WhenExpiryAndRetryEligibleFailureCoincide_DoesNotRetry()
    {
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(() =>
        {
            _fixture.Clock.ExpireFirst();
            throw NetworkFailure();
        });
        _fixture.Transport.SetReader(reader.Object);

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => SpeakAsync(_fixture.CreateRunner()));

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(1, _fixture.Transport.Calls);
        Assert.Equal(1, _fixture.Transport.Disposed);
        Assert.Single(_fixture.Clock.DueTimes);
    }

    [Fact]
    public async Task SpeakAsync_WhenSecondAttemptStalls_UsesOriginalBudget()
    {
        var first = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        first.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Throws(NetworkFailure());
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = StallingReader(entered);
        _fixture.Transport.SetReaders(call => call == 1 ? first.Object : second);
        var task = SpeakAsync(_fixture.CreateRunner());
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Single(_fixture.Clock.Callbacks);
        _fixture.Clock.ExpireFirst();
        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(2, _fixture.Transport.Calls);
        Assert.Equal(2, _fixture.Transport.Disposed);
        _fixture.Earcon.Verify(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenGrpcReportsDeadlineAsCancelled_ReturnsProviderFailure()
    {
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(() =>
        {
            _fixture.Clock.ExpireFirst();
            throw new RpcException(new Status(StatusCode.Cancelled, "synthetic transport cancellation"));
        });
        _fixture.Transport.SetReader(reader.Object);

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => SpeakAsync(_fixture.CreateRunner()));

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(1, _fixture.Transport.Calls);
        Assert.Equal(1, _fixture.Transport.Disposed);
    }

    private static RpcException NetworkFailure() => new(new Status(StatusCode.Internal,
        "Error reading next message. HttpRequestException: TypeError: network error JSException: TypeError: network error"));
}

[Collection(nameof(TextToSpeechFirstPcmTimeoutTests))]
public sealed class TextToSpeechPlaybackTimeoutTests
{
    private readonly TextToSpeechFirstPcmTimeoutFixture _fixture = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SpeakAsync_WhenTimeoutCleanupFinishes_FollowingCallCanPlay(bool cueFails)
    {
        if (cueFails)
            _fixture.Earcon.Setup(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()))
                .Throws(new InvalidOperationException("synthetic audio device failure"));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Transport.SetReaders(call => call == 1 ? StallingReader(entered) : OneChunkReader());
        var runner = _fixture.CreateRunner();
        var first = SpeakAsync(runner);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();
        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => first);
        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);

        await SpeakAsync(runner).WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(2, _fixture.Transport.Calls);
        Assert.Equal(2, _fixture.Transport.Disposed);
        Assert.Equal(2, _fixture.Clock.Disposed);
        _fixture.PlaybackState.Verify(p => p.NotifyPlaybackStarted(), Times.Exactly(2));
        _fixture.PlaybackState.Verify(p => p.NotifyPlaybackCompleted(), Times.Exactly(2));
        _fixture.Pcm.Verify(p => p.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SpeakAsync_WhenTimeoutCueStartsAnotherPlayback_DoesNotHoldPlaybackGate()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Transport.SetReaders(call => call == 1 ? StallingReader(entered) : OneChunkReader());
        var runner = _fixture.CreateRunner();
        var nextCompleted = false;
        _fixture.Earcon.Setup(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>()))
            .Returns(() => new ValueTask(PlayNextAsync()));
        async Task PlayNextAsync()
        {
            Assert.Equal(1, _fixture.Clock.Disposed);
            await SpeakAsync(runner).WaitAsync(TimeSpan.FromSeconds(2));
            nextCompleted = true;
        }
        var first = SpeakAsync(runner);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();

        // Der verschachtelte neue Aufruf löst den bereits abgelaufenen Aufruf ab.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);

        Assert.True(nextCompleted);
        Assert.Equal(2, _fixture.Transport.Calls);
        Assert.Equal(2, _fixture.Transport.Disposed);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(23000)]
    [InlineData(60000)]
    public async Task SpeakAsync_WhenModelBudgetChanges_RegisteredRunnerUsesThatBudget(int milliseconds)
    {
        var model = VoiceInterfaceModelLoader.Load();
        model.FirstPcmEnqueueTimeoutMs = milliseconds;
        Assert.True(Sprechen.Mda.Contracts.V1.Preflight.VoiceInterfacePreflight.Validate(model).Ok);
        var catalog = new VoiceInterfaceModelCatalogCore(model);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSpeechGrpcInfrastructure(catalog.FirstPcmEnqueueTimeout, catalog.FirstPcmTimeoutEarconId);
        services.AddSingleton(_fixture.Transport.Client.Object);
        services.AddSingleton(_fixture.Pcm.Object);
        services.AddSingleton(_fixture.Earcon.Object);
        services.AddSingleton(_fixture.PlaybackState.Object);
        services.AddSingleton<IBargeInCoordinator>(_fixture.BargeIn);
        services.AddSingleton(Mock.Of<IUserLanguagePreferences>());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<TextToSpeechPlaybackRunner>();
        // Den per DI erzeugten Runner behalten und nur seine Uhr für den kontrollierten Ablauf ersetzen.
        typeof(TextToSpeechPlaybackRunner).GetProperty(nameof(TextToSpeechPlaybackRunner.TimeProvider),
            BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(runner, _fixture.Clock.Provider);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Transport.SetReader(StallingReader(entered));
        var task = SpeakAsync(runner);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), Assert.Single(_fixture.Clock.DueTimes));
        _fixture.Clock.ExpireFirst();
        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        _fixture.Earcon.Verify(p => p.PlayAsync(catalog.FirstPcmTimeoutEarconId, It.IsAny<CancellationToken>()), Times.Once);
    }
}

[Collection(nameof(TextToSpeechFirstPcmTimeoutTests))]
public sealed class TextToSpeechFirstPcmConsumerPolicyTests
{
    private readonly TextToSpeechFirstPcmTimeoutFixture _fixture = new();

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public async Task SpeakAsync_WhenIntentionalCancellationWins_DoesNotPlayTimeoutCue(int cause, bool expireFirst)
    {
        using var caller = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(async () =>
        {
            entered.TrySetResult();
            await finish.Task;
            throw new RpcException(new Status(StatusCode.Cancelled, "synthetic cancelled read"));
        });
        _fixture.Transport.SetReader(reader.Object);
        var task = SpeakAsync(_fixture.CreateRunner(), caller.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        if (expireFirst) _fixture.Clock.ExpireFirst();
        CancellationTokenSource? replacement = null;
        switch (cause)
        {
            case 0: caller.Cancel(); break;
            case 1: _fixture.BargeIn.BargeIn(); break;
            case 2: replacement = _fixture.Cancellation.Replace(); break;
        }
        finish.SetResult();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);

        _fixture.Earcon.Verify(p => p.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(1, _fixture.Transport.Calls);
        Assert.Equal(1, _fixture.Transport.Disposed);
        if (replacement is not null) _fixture.Cancellation.DisposeIfCurrent(replacement);
    }

    [Theory]
    [InlineData("selection")]
    [InlineData("form-speak")]
    [InlineData("form-observe")]
    public async Task PromptConsumers_WhenFirstPcmExpires_PropagateTechnicalFailure(string consumer)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _fixture.Transport.SetReader(StallingReader(entered));
        var player = new TextToSpeechPlayer(_fixture.CreateRunner(), Mock.Of<IMicGateState>());
        var form = new FormVoiceCommandPromptPlayback(player, NullLogger.Instance);
        var task = consumer switch
        {
            "selection" => new SelectionDialogPromptSpeaker(player, NullLogger.Instance).SpeakAsync(
                SelectionDialogPrompt.FromText("Synthetic prompt"), "de",
                new SelectionDialogInteractionSettings(1, 0, true, 85, 65), CancellationToken.None),
            "form-speak" => form.SpeakSafeAsync("Synthetic prompt", "de", new VoiceDialogSettings(), CancellationToken.None),
            "form-observe" => form.ObserveCompletionAsync(
                form.StartAsync("Synthetic prompt", "de", 1, CancellationToken.None), CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(consumer))
        };
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        _fixture.Clock.ExpireFirst();

        var error = await Assert.ThrowsAsync<SpeechErrorException>(() => task);

        Assert.Equal(SpeechErrorCode.ProviderFailure, error.ErrorCode);
        Assert.Equal(1, _fixture.Transport.Calls);
    }
}

internal sealed class TextToSpeechFirstPcmTimeoutFixture
{
    public Mock<IPcmAudioPlayer> Pcm { get; } = new(MockBehavior.Strict);
    public Mock<IEarconPlayer> Earcon { get; } = new(MockBehavior.Strict);
    public Mock<ITextToSpeechPlaybackState> PlaybackState { get; } = new(MockBehavior.Strict);
    public BargeInCoordinator BargeIn { get; } = new();
    public TextToSpeechPlaybackCancellationState Cancellation { get; } = new();
    public FirstPcmTimeoutClock Clock { get; } = new();
    public FirstPcmTimeoutTransport Transport { get; } = new();

    public TextToSpeechFirstPcmTimeoutFixture()
    {
        Pcm.Setup(p => p.InitializeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        Pcm.Setup(p => p.ResetAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Pcm.Setup(p => p.SetMakeupAsync(It.IsAny<double>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Pcm.Setup(p => p.EnqueuePcm16LeAsync(It.IsAny<byte[]>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Pcm.Setup(p => p.DrainAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Earcon.Setup(p => p.StopLoopingAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Earcon.Setup(p => p.PlayAsync(EarconId.ValidationAsrFail, It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        PlaybackState.Setup(p => p.NotifyPlaybackStarted());
        PlaybackState.Setup(p => p.NotifyPlaybackCompleted());
    }

    public TextToSpeechPlaybackRunner CreateRunner()
    {
        var preferences = new Mock<IUserLanguagePreferences>();
        return new TextToSpeechPlaybackRunner(new(Transport.Client.Object, preferences.Object),
            TextToSpeechPlaybackTestFixture.CreatePcmStreamPlayer(Pcm.Object),
            new(Earcon.Object, NullLogger<TextToSpeechEarconFeedback>.Instance, EarconId.ValidationAsrFail),
            new(BargeIn, PlaybackState.Object, Cancellation), TimeSpan.FromMilliseconds(50))
        { TimeProvider = Clock.Provider };
    }

    public static Task SpeakAsync(TextToSpeechPlaybackRunner runner, CancellationToken token = default)
        => runner.SpeakAsync("Synthetic prompt", "de", 1, SpokenAnnouncementKind.Prompt, token);

    public static AudioResponse Chunk() => new()
    {
        MimeType = AudioMimeType.AudioPcm,
        SampleRateHz = PcmAudioDefaults.DEFAULT_SAMPLE_RATE_HZ,
        Data = ByteString.CopyFrom(new byte[] { 1, 2, 3, 4 })
    };

    public static IAsyncStreamReader<AudioResponse> OneChunkReader()
    {
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.SetupGet(r => r.Current).Returns(Chunk());
        reader.SetupSequence(r => r.MoveNext(It.IsAny<CancellationToken>())).ReturnsAsync(true).ReturnsAsync(false);
        return reader.Object;
    }

    public static IAsyncStreamReader<AudioResponse> StallingReader(TaskCompletionSource entered)
    {
        var reader = new Mock<IAsyncStreamReader<AudioResponse>>(MockBehavior.Strict);
        reader.Setup(r => r.MoveNext(It.IsAny<CancellationToken>())).Returns(async (CancellationToken token) =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
            return false;
        });
        return reader.Object;
    }
}

internal sealed class FirstPcmTimeoutClock
{
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);
    private readonly List<Action> _callbacks = [];
    private readonly List<TimeSpan> _dueTimes = [];

    public FirstPcmTimeoutClock()
    {
        _clock.Setup(c => c.CreateTimer(It.IsAny<TimerCallback>(), It.IsAny<object?>(), It.IsAny<TimeSpan>(), Timeout.InfiniteTimeSpan))
            .Returns((TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan _) =>
            {
                var timer = new Mock<ITimer>(MockBehavior.Strict);
                timer.Setup(t => t.DisposeAsync()).Callback(() => Disposed++).Returns(ValueTask.CompletedTask);
                _callbacks.Add(() => callback(state));
                _dueTimes.Add(dueTime);
                return timer.Object;
            });
    }

    public TimeProvider Provider => _clock.Object;
    public IReadOnlyList<Action> Callbacks => _callbacks;
    public IReadOnlyList<TimeSpan> DueTimes => _dueTimes;
    public int Disposed { get; private set; }

    // Tests can deliver a captured expiry even after the first enqueue wins.
    public void ExpireFirst() => _callbacks[0]();
}

internal sealed class FirstPcmTimeoutTransport
{
    public Mock<SpeechGrpcClient> Client { get; } = new(MockBehavior.Strict, new NoOpCallInvoker());
    public int Calls { get; private set; }
    public int Disposed { get; private set; }

    public void SetReader(IAsyncStreamReader<AudioResponse> reader)
        => SetReaders(_ => reader);

    public void SetReaders(Func<int, IAsyncStreamReader<AudioResponse>> reader)
    {
        Client.Setup(c => c.TextToSpeechToStream(It.IsAny<TextRequest>(), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                Calls++;
                return new AsyncServerStreamingCall<AudioResponse>(reader(Calls), Task.FromResult(new Metadata()),
                    () => Status.DefaultSuccess, () => new Metadata(), () => Disposed++);
            });
    }
}
