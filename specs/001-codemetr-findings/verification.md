# Verification evidence

The integration snapshot is `190bb8a63ff22ac256c996268cea500c0b8484d5`.
The comparison snapshot on GitHub main is `1d603f3a75f408d1d11010cd49190e110979803b`.
All three runs use the published Codemetr 0.4.1 on every tracked C# file.
See [quickstart.md](quickstart.md) for reproduction.

| Measurement | GitHub main | Integration before | Candidate |
| --- | ---: | ---: | ---: |
| C# files | 3,903 | 3,912 | 3,927 |
| Threshold findings | 594 | 593 | 575 |
| Duplicate groups | 4,658 | 4,665 | 4,655 |
| Duplicated source lines | 58,876 | 58,933 | 58,694 |
| Eligible source lines | 238,048 | 237,824 | 237,617 |
| Duplicated source line percentage | 24.73% | 24.78% | 24.70% |
| Parse errors | 0 | 0 | 0 |

All six new or worsened findings on edited C# files relative to GitHub main are closed.

| Source scenario | Rule | Main | Integration before | Candidate |
| --- | --- | ---: | ---: | --- |
| Local session lifetime | Class coupling | 52 | 53 | Below limit |
| Assistant lifecycle | Class coupling | 45 | 49 | Below limit |
| Package integration | Class coupling | — | 45 | Below limit |
| Package integration | Maintainability | — | 12 | At or above minimum |
| Package integration | Public methods | — | 11 | At or below maximum |
| Capture client | Type lines | 1,237 | 1,250 | At or below maximum |

The same comparison by file, rule, fully qualified type, and member finds
18 resolved threshold findings, zero new findings, and zero worsened findings
relative to the integration snapshot. The package integration, callback release,
admission shutdown and capture-mode scenarios retain their 49 individual xUnit
facts. All 2,156 Speech Runtime tests passed under .NET 11.

The remaining 575 findings are tracked in the subsystem batches in [tasks.md](tasks.md).
