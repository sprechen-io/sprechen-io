# Implementation plan — Codemetr architecture follow-up

**Branch** — `003-codemetr-architecture-followup`

**Inputs** — [Specification](spec.md), [baseline research](research.md) and [validation](quickstart.md).

## Technical context and constitution check

The GitHub repository targets .NET 11 and tests with xUnit. The relevant boundaries are the Forms route, the dialog result API and the service logging composition. Apply the behavior, privacy and logging preservation rules of the existing [versioned runtime contracts plan](../002-versioned-runtime-contracts/plan.md). The design keeps service and browser transport, public APIs and project references stable. Recheck those boundaries after implementation with the affected tests and a whole-source comparison.

## Design

1. Pass `ApplicationId`, `formId` and `Language` to the internal `FormNavigationUrlBuilder`. Keep the current `BuildFormUrl` entry point and exercise it with populated study fields.
2. Delegate both public picker methods to one private factory carrying the destination enum. Assert output fields, validation and the values-map reference. `SwitchForm` has an additional destination and keeps its existing path.
3. Register an internal `SpeechGrpcLog` singleton in `HostExtensions` using the existing `ILogger<SpeechGrpcService>` instance. The eight endpoint and infrastructure helpers use the holder's `ILogger`. Adapt the test composition at its existing factories. Test a real mapper warning through the host's logging registration and existing category filter.

## Verification

Run the characterization tests before each implementation. Run the affected .NET suites afterward. Compare two complete source trees at 50 tokens with the published Codemetr.CSharp 0.6.0 tool and verify that the two identified cyclic groups disappear. Record any new type edges and their owners. Use the existing GitHub workflow for all-project and browser validation.

## Second batch — Design and verification

1. Keep resolving the facade's typed logger in the existing scoped composition factory. Let the outbox infrastructure and delivery outcome method consume its `ILogger` interface. This follows the logging boundary already verified in the first batch and preserves the actual logger and its category. Exercise composition with a category-and-level filter, an in-memory store and a recording transport. The Deepgram client retains its existing injected typed logger and passes it through the untyped interface to its diagnostic helper. Its existing tests cover diagnostic fields, redaction and provider outcomes. Capture registration supplies the existing coordinator logger to its trace, retaining the scoped lifetime and optional reporter fallback. Surface composition keeps supplying the existing controller logger to its failure publisher.
2. Reference the existing client infrastructure project from Behavior tests and instantiate its `UserLanguageState`. The two implementations normalize and publish changes in the same order. Their politeness setters differ only in whether an assignment of the existing value is skipped while holding the private lock. The setter has no notification or callback. Retain the same fixture lifetime and scope.
3. Compare clean source snapshots at the published 0.8.0 default of 50 tokens. Keep the historical first-batch 0.6.0 evidence. Run the existing suites and use the repository's existing CI for integration.

4. Let the existing text normalization facade return the first full match index. Convert the boolean API into an index check and remove the private search in the command scorer. Keep position-based scoring and existing normalized inputs in CommandParsing.
5. Move the spelled-out year limits to the shared input helper that uses them. Exercise the boundary values and keep the existing date and time tests.

## Assigned follow-up

1. Build the existing `WakeRuntimeContext` inside `ListenForWakeWordEffect` in the same pause-cancellation callback. The runtime adapter accepts the prepared input. Prompt lookup receives only the language state and locale it already reads. Run the existing effect, guidance, cancellation and Behavior tests and compare clean source trees.
2. Enumerate the measured edges between the FormEngine root and its CQRS namespaces. Verify the owning declarations and build boundary for all edges. Review the design independently wherever the source evidence leaves an ownership decision. Exercise the affected Forms behavior after any repair.
