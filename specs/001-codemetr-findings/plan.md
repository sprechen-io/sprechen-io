# Implementation Plan: Codemetr findings on the capture integration

**Branch**: `001-codemetr-findings` | **Spec**: [spec.md](spec.md)

## Technical Context

The target is the GitHub integration branch at `190bb8a63ff22ac256c996268cea500c0b8484d5`.
The comparison is GitHub `main` at `1d603f3a75f408d1d11010cd49190e110979803b`.
The projects use .NET 11, xUnit and Moq. Codemetr.CSharp.Tool is installed from NuGet.org at 0.4.1.
The measurement is a full-tree `analyze --duplication --top 15` on each archived tree.

## Constitution Check

Preserve public behavior and verify the actual application entry points through the existing tests.
Keep the test assertion bodies intact when files move and reuse fixtures with the same contracts.
Use unchanged metric thresholds and count test sources in both measurements.

## Design

The branch has 26 threshold findings across C# files touched by the integration.
Six findings are new or worsened relative to the same type, rule and member on GitHub main.
The remaining findings are inherited. Prioritize the attribution result and the capture paths it touches.

- Put the package integration scenarios into classes for capture behavior and allocation.
- Give voice-input pause ordering and terminal release dedicated test classes.
- Separate capture-client lifecycle, playback-mode and activation-policy scenarios. Move their
  common setup to the same test project.
- Carry format, silence settings and cursor together within an admitted capture flow. Keep the idle
  cursor reset in the backlog reader next to the stale-cursor reset.
- Determine duplication from matched source spans. Preserve independent scenarios that happen
  to use similar language or test values.

## Verification

Compare metric findings by rule, type and member. When a type or helper moves, inspect its prior
and current measurements and test discovery. Check the before and after duplication counters
over the archived trees. Run the affected speech runtime tests with .NET 11, and include
the result and remaining scope in the delivery evidence.


## Inherited quality workstream

After the fifth follow-up, `60599e7869a1f90924f97d17fd8fc134ca6b3a3b` has 530 remaining
threshold findings and 57,380 duplicated lines out of 237,120. This commit is the
starting reference for the autonomous follow-up to SC-005 through SC-007.

- Keep the finding IDs and ownership in [tasks.md](tasks.md) and its inventory. Compare
  each work batch against the current integration tip using Codemetr 0.4.1.
- Take independent batches around actual responsibilities. Prioritize runtime lifecycle,
  contracts and cross-file duplication, alongside large test fixtures where shared
  setup reduces duplication. A test-only metric improvement still requires unchanged
  discovery, theory data, assertions and lifecycle coverage.
- Integrate measured improvements with green checks, record exact Git and test evidence,
  and choose the next batches from the current inventory. Where a public contract or a
  measured external constraint blocks a safe change, retain the finding and record the
  precise decision or missing evidence before assessing the final criteria.
