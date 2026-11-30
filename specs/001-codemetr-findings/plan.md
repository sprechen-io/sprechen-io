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
