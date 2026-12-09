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

This section records the handoff after the second batch. The decisions and
verification for T016 and T017 are recorded below.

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

## Assigned follow-up — Forms CQRS ownership audit

The pinned baseline is `d71a9914ed59c82bd38c5905ebe18aa9feec7987`. All seven
namespaces belong to the same [FormEngine project](../../src/voice-assistant/Sprechen.VoiceAssistant.FormEngine/Sprechen.VoiceAssistant.FormEngine.csproj).
Write `Root` for `Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant`.
The other six names in the table are under `Root.Cqrs`. Joining the 0.8.0
dependency report's outgoing type edges to their target namespaces gives 100
unique references across 12 ordered pairs. Every pair touches Root.

| Feature namespace | Root → feature | Feature → Root | Disposition |
| --- | ---: | ---: | --- |
| FormEditing | 3 | 3 | Root composes the editing executor and implements its state port. The handlers and executor use the root transcript applicator. Keep the application boundary and the test-exercised state port. |
| FormFocus | 2 | 10 | Root composes the focus executor. Focus handlers use core state, navigation, input availability and snapshot projection. Keep both responsibilities. |
| FormNavigation | 22 | 18 | Root owns runtime ports and executor assembly. Commands use core policy and state. Remove the single separate edge from `FormNavigator` to `FocusNavigationTransitions` by retiring the unused synchronous neighbor-navigation entry points. |
| FormPrivacy | 2 | 7 | Root composes the executor. Privacy queries delegate readback decisions to the core privacy policy. Keep that policy owner. |
| FormRules | 2 | 6 | Root composes the executor. Rules commands use the core rule orchestrator and navigator. Keep those responsibilities. |
| FormStatus | 5 | 20 | Root supplies state ports and composes queries. Queries read core validation, visibility and projections. Keep the composition and the test-exercised status ports. |

The two opposing source reviews independently found that the synchronous
`TryMoveFocusNext` and `TryMoveFocusBack` declarations had only seven direct
callers, all in `FormNavigatorTests`. The shipped runtime ports call the
asynchronous navigation executor. Its operations already use the same
transition and publish session events. Keep those operations and retain their
next, previous, unavailable-field, no-focus and boundary coverage. Carry the
distinct original test inputs into the existing command handler theories.
There is no observed caller for the retired internal methods outside this
repository's tests. The seven-member namespace component can still describe
intentional composition across the feature namespaces.

[Runtime ports](../../src/voice-assistant/Sprechen.VoiceAssistant.FormEngine/Dialogs/SpeechAssistant/FormDialogRuntimeOwnedPorts.cs)
· [Composition](../../src/voice-assistant/Sprechen.VoiceAssistant.FormEngine/Dialogs/SpeechAssistant/FormRuntimeCompositionFactory.cs)
· [Navigation operations](../../src/voice-assistant/Sprechen.VoiceAssistant.FormEngine/Dialogs/SpeechAssistant/Cqrs/FormNavigation/FormNavigationOperations.cs)
· [Next](../../src/voice-assistant/Sprechen.VoiceAssistant.Dialogs.Tests/Cqrs/FormNavigation/NavigateNextCommandHandlerTests.cs)
· [Back](../../src/voice-assistant/Sprechen.VoiceAssistant.Dialogs.Tests/Cqrs/FormNavigation/NavigateBackCommandHandlerTests.cs).

The executor and its interface stay in the root. Both participate in runtime
composition and root consumers. Moving them would redistribute edges along
namespace labels. The composition factory supplies both navigation views
from the same current-state adapter. A separate change to split this argument
would add a second parameter to preserve the same state and ownership.
The audit found no reason to change that constructor or to retire the public
editing and status handler ports.

## Assigned follow-up — Wake context and delivery verification

The existing effect now forms the request inside the pause callback. The
adapter still forwards its outcome sink through the same shared wake runtime.
The explicit language and localized guidance continue to use the current
language state. The original wake-context group disappears.

VC015a's characterization read the diagnostic POST body and then timed out
waiting for the next activation while the handler held the HTTP response.
With the new reporter, the same held response allows one miss outcome, one
applicable earcon, and the next activation in order. The test verifies the
diagnostic session and correlation fields, aggregate values, and absence of
recognized speech. A production DI composition check binds that same scoped
reporter to the wake interaction. [Delivery design](../002-versioned-runtime-contracts/plan.md#vc015a--browser-diagnostic-delivery)

Both independent architecture reviews accepted the single in-flight state
and terminal closed state. Their test follow-up is covered by releasing the
first response and verifying that a fresh report arrives before any reports
attempted while the slot was occupied. Another case cancels an admitted
request and then verifies admission with a fresh token. Idle cancellation,
scope closure, synchronous success and transport failure are also covered.

Codemetr.CSharp 0.8.0 measured 31 → 30 cyclic type groups and 10 → 10
cyclic namespace groups. The Forms group retained its seven members and
12 ordered namespace pairs. Resolved type edges inside that namespace group
fell from 100 to 99. The sole removed edge was
`FormNavigator → FocusNavigationTransitions`. The two snapshots have zero
standard findings and syntax errors. Duplicated code lines fell from
12,734 to 12,691.

Release verification passed 2,222 Speech Runtime, 156 Behavior, 4,954 Dialogs,
343 Forms and 347 Voice App tests. Behavior reported the existing single
skip. This evidence covers the source tree
`2e2e8b8c5b32336a2e7cfa0cabbb9a3c0138e74a`.
