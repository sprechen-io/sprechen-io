using System.Collections.Immutable;
using Sprechen.Common.Cqrs;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Fordert die Zusammenfassung mit den für das Vorlesen aufbereiteten Werten an.
/// </summary>
internal sealed record GetFormSummaryItemsQuery : IQuery<ImmutableArray<FormSummaryItem>>;
