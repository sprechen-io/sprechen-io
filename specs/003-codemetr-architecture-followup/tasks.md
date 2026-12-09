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
- [X] T009 [US3] Close review finding `PR142-GRPC-01` (P3). Owner is Codex. Activate the facade through the registered gRPC service activator from a request scope and verify the eight helper identities across two scopes. Verify that removing the speech-to-text endpoint registration fails the new test while the mapper tests pass. See the [review follow-up evidence](research.md#pr142-grpc-01).

## Integration

- [X] T008 Run the three suites and compare complete source snapshots with Codemetr 0.6.0. Record results in `research.md`.

## Second batch — Codemetr 0.8.0

- [x] T010 Pin the second batch to `29ba26120b36dea0df86e061c0a28a1f10ecedae` and verify the standard check and source-graph witnesses.
- [x] T011 [US4] Prove the diagnostic category with registered outbox composition and remove the typed-facade dependency from its two consumers. Remove the analogous dependencies from Deepgram diagnostics, active capture tracing, and capture surface feedback. Run the outbox, consumer, and provider suites.
- [x] T012 [US5] Replace the Behavior duplicate language state with the shipped implementation. Run the complete Behavior suite.
- [x] T013 Verify source deltas and record the disposition of the reviewed observations. Owner for the second batch is Alexander Bleissem.
- [x] T014 [US6] Share the whole-word lookup, characterize its index, and run the complete command and normalization suites.
- [x] T015 [US7] Move the year limits to the common date input helper and verify parser and numeric boundary behavior.

## Assigned follow-up

- [x] **T016 `CM08-WAKE-CONTEXT` (P3), Alexander Bleissem.** The wake adapter traverses the entire assistant context to construct the wake request, while the context exposes the same adapter in its dependencies. Use the existing caller in `ListenForWakeWordEffect` to map the context to `WakeRuntimeContext`, then compare the resolved locale, politeness, incident thresholds, signal order, playback and report delivery against the current wake tests. Preserve the independent delivery decision in [VC015a](../002-versioned-runtime-contracts/tasks.md#phase-4--migrate-selection-and-wake-construction). Acceptance requires the four-member cycle to disappear and the existing wake and behavior suites to pass. [Evidence](research.md#remaining-observations)
- [x] **T017 `CM08-FORM-NAMESPACE` (P3), Alexander Bleissem.** The largest namespace group spans the form engine root and six CQRS feature namespaces. Map its observed edges to real project symbols and their current ownership, beginning with FormEditing. Propose a separate change only for an edge with a confirmed direction problem. Acceptance is a source-backed disposition for each of the seven namespace members and execution of the affected form tests for any proposed change. [Verification](research.md#assigned-follow-up--forms-cqrs-ownership-audit)
