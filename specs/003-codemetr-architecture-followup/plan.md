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
