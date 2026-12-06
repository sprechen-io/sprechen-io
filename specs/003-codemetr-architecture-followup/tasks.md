# Tasks — Codemetr architecture follow-up

[Specification](spec.md) · [Plan](plan.md) · [Baseline research](research.md) · [Validation](quickstart.md)

## Setup

- [X] T001 Identify both observed cycles and the duplicate factories at the exact GitHub baseline.

## US1 — Form navigation

- [X] T002 [US1] Exercise the exact URL and study-data omission through `src/forms/Sprechen.Forms.Tests/ViewComponents/FormNavigationUrlBuilderTests.cs`.
- [X] T003 [US1] Pass the three route values from `src/forms/Sprechen.Forms/ViewComponents/FormNavigationModel.cs` to `FormNavigationUrlBuilder.cs`.

## US2 — Voice exits

- [X] T004 [US2] Characterize both picker outcomes in `src/voice-assistant/Sprechen.VoiceAssistant.Dialogs.Tests/Dialogs/SpeechAssistant/VoiceCommandNavigationResultsTests.cs`.
- [X] T005 [US2] Share the picker construction in `src/speech/Sprechen.Speech.DialogRuntime.Contracts/Dialogs/SpeechAssistant/VoiceCommandNavigationResults.cs`.

## US3 — gRPC diagnostics

- [X] T006 [US3] Verify the existing warning and category through production DI in `src/service/Sprechen.Service.Tests/Grpc/Cross/ProviderExceptionToRpcMapperTests.cs`.
- [X] T007 [US3] Register `SpeechGrpcLog` in `src/service/Sprechen.Service/Extensions/HostExtensions.cs` and update the eight helpers and their existing test factories.

## Integration

- [X] T008 Run the three suites and compare complete source snapshots with Codemetr 0.6.0. Record results in `research.md`.
