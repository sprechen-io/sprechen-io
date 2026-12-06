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
