# Feature Specification: Codemetr findings on the capture integration

**Feature branch**: `001-codemetr-findings`
**Integration branch**: `feature/microsharp-capture-liveness`

## User Scenarios & Testing

### US1: Maintain the capture tests (P1)

Maintainers can locate tests for session lifetime, terminal release, voice-input pause,
playback policies and the MicroSharp package boundary without navigating unrelated fixtures.
The same tests cover the same behaviors, including race and allocation observations.

### US2: Maintain the capture runtime (P2)

The capture entry point carries the settings for one attempt together. Continuous capture
clears and resets the cursor through the code that owns the ring and reads its backlog.
The admission, cancellation, tracing and terminal paths retain their observable behavior.

### US3: Reduce duplicated implementations (P2)

When two changed scenarios need the same setup or streaming operation, use a shared
implementation if they have the same inputs, ownership and cleanup contract.

## Requirements

- **FR-001** Measure GitHub `main` and the integration tip with the published Codemetr 0.4.1,
  across all tracked C# source, including tests.
- **FR-002** Address branch-attributable regressions and keep the inherited findings traceable.
- **FR-003** Preserve existing scenario assertions, PCM formats, session ownership, and cancellation order.
- **FR-004** Use the same analyzer options and default thresholds for the before and after measurements.
- **FR-005** Quantify repeated production or test setup removed, and review changes in both duplicated
  line counts and clone groups.

## Success Criteria

- **SC-001** Each of the six new or worsened integration findings is eliminated or brought below
  its value on GitHub `main`. Reorganized code introduces zero new threshold findings.
- **SC-002** Affected .NET tests pass, including the original terminal and allocation scenarios.
- **SC-003** Duplication decreases over the full source corpus and the result records both the count
  and denominator of measured lines.
- **SC-004** Source and deployment contracts remain compatible with the integration branch.


### Inherited findings and final acceptance

- **SC-005** Resolve the confirmed inherited findings on the integration branch under the
  published analyzer's existing limits. Every inventory entry has a measured resolution
  or a source-backed disposition accepted by the maintainer. Retain test and production
  sources in measurement and preserve the public contracts and scenario assertions.
- **SC-006** Measure meaningful duplication on the whole tree with the same corpus and
  token threshold. Compare duplicated lines, eligible lines and clone groups at every
  integration checkpoint. Inspect the largest remaining clone groups for shared
  responsibilities and document any intentional independent implementations. The integrated tree
  passes only when duplicated lines account for strictly less than 6% of eligible
  lines in the full tracked C# corpus, including all test and fixture sources.
- **SC-007** Run the appropriate .NET tests locally and verify the GitHub build, tests,
  Chromium and Codacy checks on each exact integration candidate. Keep the original
  inventory and evidence links available until final acceptance.

The maintainer assigned the 28 remaining contract findings to the separate
[breaking runtime contract migration](../002-versioned-runtime-contracts/spec.md).
That work owns implementation and release of the contract changes.
