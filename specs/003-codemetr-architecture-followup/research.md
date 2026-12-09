# Baseline research

Codemetr.CSharp 0.6.0 on `5a9995b343f4a0d1523408ab98a33437bdce8462` measured 4,765 C# files, zero standard findings, 38 cyclic type groups and 12,884 duplicated code lines. The ten-type gRPC strongly connected component and the Forms navigation pair are the two scoped cycles. Use the source graph for resolved static type references. Project and runtime behavior are covered by the existing build and tests.

- The URL builder reads only application and language from the model. Passing those two values and the requested form isolates URL construction and helps keep study identifiers out of the query.
- Both picker factories duplicate validation, trimming and result assignment. Their distinct enum values are the input to the common path. The public methods remain the call sites' named operations.
- Eight gRPC helpers refer to the facade for `ILogger<SpeechGrpcService>`. A service-owned singleton holder forwards the configured logger. Resolving the generic logger centrally preserves the existing category and filters without a string key or a second registration scheme.

## Verification result

The characterization run on the baseline passed seven cases. The candidate passed the complete Forms Tests (343), Service Tests (157) and Voice Assistant Dialogs Tests (4,953) suites in Release.

| Full-source measurement at 50 tokens | Before | Candidate |
| --- | ---: | ---: |
| Standard findings | 0 | 0 |
| Syntax errors | 0 | 0 |
| Cyclic type groups | 38 | 36 |
| Largest cyclic type group | 10 | 9 |
| Duplicated code lines | 12884 | 12864 |

The removed groups are the Forms navigation pair and the ten-type gRPC group. The comparison reports no newly cyclic or expanded group. Nine new cross-namespace type edges lie within already observed namespace pairs. The source fingerprint for measured candidate code is `2d30964a3261df39605a2f54dcf9ab1b4949edc6d5d8881cfbaf066b6ee00466`.

## PR142-GRPC-01

The confirmed P3 finding is bound to the review of `469913f0abcf6e26ded5319687526a592ff62e6c` and review result SHA-256 `eadf570d0ef5fc022c9fc6d030e7943388c83cd477b4d6d6ca0909cc9bf48d80`. Codex owns the follow-up in [T009](tasks.md#us3--grpc-diagnostics).

The [composition test](../../src/service/Sprechen.Service.Tests/Grpc/SpeechGrpcServiceCompositionTests.cs) uses the production registrations and the registered gRPC activator from a request scope. It checks singleton identity for all eight logging helpers across two scopes. The test only activates the service and uses a placeholder to satisfy Deepgram option validation.

Removing only the `SpeechToTextEndpoint` registration in a disposable clone yielded one expected failure and two passes in Release. The gRPC activator could not resolve the endpoint, while both existing mapper tests passed. The original registration was restored and checked against the pinned source.

The intact Release suites passed 158 Service, 343 Forms and 4,953 Voice Assistant Dialogs tests, including the new composition test. The PCM queue suite passed 15 tests. The composition test covers activation and service lifetime. The TTS cancellation logging branch reported with zero hits in the focused review lies outside this test's scope.

The full-source Codemetr.CSharp 0.6.0 comparison against the same baseline again found 36 cyclic type groups, a largest group of nine, zero syntax errors and zero standard findings. The nine additional type edges bind the new test to the facade and the eight helpers within an existing namespace pair. The source fingerprint is `f84570694c4dad336327a43cd9fcddb9a6bff6b0ff2be590828eca8e2e67b3da`. Whole-project and browser validation is tracked in the [PR checks](https://github.com/sprechen-io/sprechen-io/pull/142/checks).

## Second batch baseline

Published Codemetr.CSharp 0.8.0 measured GitHub main
`29ba26120b36dea0df86e061c0a28a1f10ecedae` with the 50-token clone threshold.
The separate standard check passed. The source-only dependency graph uses
resolved reference evidence within the scan. Platform-only compilation
diagnostics from the analyzer coexist with a successful build across the actual
projects. [Baseline GitHub CI](https://github.com/sprechen-io/sprechen-io/actions/runs/47667052706).

| Finding | Baseline evidence and design |
| --- | --- |
| `CM08-OUTBOX-LOGGER` | `EvaluationTelemetryTaskOutbox` reaches its infrastructure and state, which referenced the aggregate `EvaluationTelemetry` facade through the constructed logger type. Registration already supplied the typed logger. Use `ILogger` in both consumers, and verify filtering and the task-start payload through production registration. |
| `CM08-PROVIDER-LOGGER` | The prerecorded Deepgram client creates its diagnostics helper. The helper used the client type only as its logger category. The client still supplies the same logger instance. |
| `CM08-CAPTURE-LOGGER` | `ActiveCaptureTrace` referred back to `SpeechCaptureActiveCaptureCoordinator` through a constructor overload that only upcast the logger. Registration selects the category and retains the optional reporter. The surface feedback publisher uses the existing controller logger in the same way. |
| `CM08-DATE-BOUNDS` | `FormSpokenDateInput` depended on the temporal facade for the spelled-year range. The input helper applies and now owns the range. Explicit four-digit years use their existing separate path. |
| `CM08-LANGUAGE-STATE-CLONE` | The 152-token group duplicated the selected-language state in Behavior and client infrastructure. Both versions use the same normalized values and event semantics. Behavior now exercises the shipped implementation. |
| `CM08-WORD-MATCH-CLONE` | The 104-token group repeated the same ordinal search and complete-word boundary checks in text normalization and command scoring. The common text-normalization API supplies the first match index to the scorer. |

## Remaining observations

- The six-member wake-stitch group is the closed result family and its visitor.
  Each result dispatches itself to one visitor method. Keep the existing typed
  result contract. The JSON enum and ID converters also refer to the attributed
  types they serialize. Their static cycles express the existing wire format.
  [Visitor contract](../../src/speech/Sprechen.Speech.WakeWord.Contracts/IWakeStitchResultVisitor.cs)
  · [Input mode converter binding](../../src/mda/Sprechen.Mda.Contracts/V1/FormContracts/InputMode.cs).
- `CM08-WAKE-CONTEXT` remains assigned to [T016](tasks.md#assigned-follow-up).
  The adapter receives the full assistant context to assemble its runtime input,
  and the context owns interaction dependencies that point back to the adapter.
  [Wake effect](../../src/voice-assistant/Sprechen.VoiceAssistant.Orchestration/Dialogs/SpeechAssistant/ListenForWakeWordEffect.cs)
  · [Wake adapter](../../src/voice-assistant/Sprechen.VoiceAssistant.Orchestration/Dialogs/SpeechAssistant/SpeechAssistantWakeWordRuntime.cs).
- `CM08-FORM-NAMESPACE` remains assigned to [T017](tasks.md#assigned-follow-up).
  The seven-member strongly connected group contains the FormEngine
  `Dialogs.SpeechAssistant` namespace and its `FormEditing`, `FormFocus`,
  `FormNavigation`, `FormPrivacy`, `FormRules` and `FormStatus` CQRS
  namespaces. The reported witness traverses the root and FormEditing.
- The largest token matches include multilingual test data and schema catalog
  entries. A repeated row shape is expected for those tables. Retain the
  separately readable data records. Clone groups can overlap and their count
  describes candidate spans for review.

## Second batch verification

| Full-source measurement at 50 tokens | Before | Candidate |
| --- | ---: | ---: |
| Standard findings | 0 | 0 |
| Syntax errors | 0 | 0 |
| Cyclic type groups | 36 | 31 |
| Largest cyclic type group | 9 | 6 |
| Cyclic namespace groups | 10 | 10 |
| Clone groups | 950 | 948 |
| Duplicated code lines | 12864 | 12734 |
| Duplicated line percentage | 5.86% | 5.80% |

Full group membership confirms the four logging groups and the temporal group
are absent and no type or namespace group was added. Both targeted clone pairs
are absent. The candidate measures the same number of files because a redundant
test implementation was removed and a composition test file was added.

The baseline characterization and the candidate both emitted the structured
task-start record under the existing filtered category. The candidate passed
4,959 Dialogs, 2,215 Speech Runtime, 347 Voice App, 202 Deepgram and 156 Behavior
tests in Release. The pre-existing Behavior skip remains.
