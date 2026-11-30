# Requirements checklist — Versioned runtime contracts

**Purpose** — Review the specification and plan for implementation readiness.

**Created** — 2026-11-30

**Feature** — [Specification](../spec.md) · [Plan](../plan.md) · [Tasks](../tasks.md) · [Findings mapping](../findings.md)

Checked items record the planning review. Implementation, release and verification tasks have their own completion states in the task list.

## Scope and traceability

- [x] CHK001 The measured scope joins to exactly 28 distinct inherited IDs across 22 types with five T011 and 23 T010. [FR-001](../spec.md#functional-requirements) · [Provenance](../findings.md#provenance-and-counting)
- [x] CHK002 Each ID has a declaration, current source or consumer evidence, named task, owner, prerequisite, next action and measurable closure condition. Four constructors retain both rule IDs. [Findings mapping](../findings.md)
- [x] CHK003 The migration is independent of the capture feature integration and the existing feature package. The current assignment is planning only. [Scope](../spec.md#assumptions-and-scope)

## Contracts and behavior

- [x] CHK004 The plan specifies new responsibility groups, concrete CLR retirement points and coordinated caller changes. The first release forbids compatibility overloads, wrappers, aliases, fallback routes and parallel legacy API. [FR-002–FR-006](../spec.md#functional-requirements) · [Design](../plan.md#contract-design)
- [x] CHK005 The spec preserves JSON and schema, gRPC and HTTP contracts, state transitions, privacy, telemetry and defaults. The verification matrix covers omitted, explicit, invalid and protected cases. [FR-007](../spec.md#functional-requirements) · [Parity](../plan.md#behavioral-and-wire-parity)
- [x] CHK006 The stories have independent focused tests and measurable acceptance. The tasks explain which work packages may proceed independently and which precede integration. [Scenarios](../spec.md#user-scenarios--testing) · [Execution order](../tasks.md#dependencies--execution-order)

## Verification and release

- [x] CHK007 The plan requires the normalized API and behavioral diffs, clean cross-project and friend-assembly compilation, and a released default-limit 0.4.1 scan with zero scoped IDs. [Verification](../plan.md#verification)
- [x] CHK008 The plan requires all .NET suites, both Chromium checks, and same-revision Codacy code and coverage results. [CI gates](../plan.md#ci-gates)
- [x] CHK009 The release plan cites actual package and deployable boundaries, specifies how owners verify external consumers, and defines the version rule for both source-built outputs and any independently published package. [Release decision](../plan.md#release-boundary-and-version-decision)
- [x] CHK010 The release plan specifies a single activation and rehearsed previous-build rollback with health, artifact identity, privacy and contract checks. [Cutover and rollback](../plan.md#cutover-and-rollback)
