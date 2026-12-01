using Sprechen.Common.Cqrs;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Fordert den Formularstatus mit der Momentaufnahme des fokussierten Felds an.
/// </summary>
internal sealed record GetFormStatusSnapshotQuery : IQuery<FormStatusSnapshot>;
